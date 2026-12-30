using System;
using System.Reflection;
using System.Collections.Generic;
using System.Text.RegularExpressions;

using TMPro;

using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace hoZer.Dialogue
{
	[Serializable]
	public class DialogueManager : StateMachine<DialogueManager>
	{
		[SerializeField] TextAsset _script;

		// Setup validation only; the face on screen comes from _startingTMPFont or the TMP component.
		[SerializeField] Font _startingFont;

		// Overrides the TMP component's own font; leave empty to keep it.
		[SerializeField] TMP_FontAsset _startingTMPFont;

		// Seconds per character.
		[SerializeField] float _startingTextSpeed = .03f;

		[SerializeField] TextMeshProUGUI _dialogueBox;

		[SerializeField] TextMeshProUGUI _continueText;

		[Tooltip("The colour of text between [Link] and [/Link].")]
		[SerializeField] Color _linkColour = DefaultLinkColour;

		static readonly Color DefaultLinkColour = new(0.25f, 0.55f, 1f);

		[Header("Voice (Banjo-Kazooie style)")]
		[Tooltip("Short blip played, pitched randomly, as each character streams in. Leave empty for silent text.")]
		[SerializeField] AudioClip _voiceClip;
		[Range(0f, 1f)] [SerializeField] float _voiceVolume = 0.5f;
		[Tooltip("Random pitch range for each blip: the wider the gap, the more babble-like the voice.")]
		[SerializeField] float _voicePitchMin = 0.85f;
		[SerializeField] float _voicePitchMax = 1.25f;
		[Tooltip("Play a blip every Nth visible character (1 = every character). Raise it to thin out fast text.")]
		[Min(1)] [SerializeField] int _voiceEvery = 2;

		// Its own source, so the per-blip pitch changes never bend any other audio.
		AudioSource _voiceSource;
		int         _voiceCharCount;

		/// <summary>How a game's own effects volume reaches the blip. Unset means full.</summary>
		public static Func<float> VoiceLevel;

		/// <summary>The level the next blip would play at: PlayOneShot's scale is write-only, so this is the only readable answer.</summary>
		public float VoiceOut => _voiceVolume * (VoiceLevel != null ? Mathf.Clamp01(VoiceLevel()) : 1f);

		/// <summary>The blip a character plays; a game's own box can answer another.</summary>
		protected virtual AudioClip Voice => _voiceClip;

		public AudioClip VoiceClip
		{
			get => _voiceClip;
			set => _voiceClip = value;
		}

		/// <summary>The script <see cref="Begin()"/> streams. The run already going keeps the text it queued.</summary>
		public TextAsset Script
		{
			get => _script;
			set
			{
				_script = value;

				if (value == null)
					IsReady = false;
			}
		}

		/// <summary>Overrides the box's own font, at once and at every <see cref="Begin()"/>; null keeps the box's font.</summary>
		public TMP_FontAsset TMPFont
		{
			get => _startingTMPFont;
			set
			{
				_startingTMPFont = value;

				if (value != null
				    && _dialogueBox != null)
					_dialogueBox.font = value;
			}
		}

		/// <summary>The box the dialogue streams into. A new box takes the page as it stands, so a run carries on where it was, and the old box is emptied.</summary>
		public TextMeshProUGUI TextMesh
		{
			get => _dialogueBox;
			set
			{
				if (ReferenceEquals(value, _dialogueBox))
					return;

				TextMeshProUGUI old = _dialogueBox;
				_dialogueBox = value;

				if (value == null)
				{
					IsReady = false;
					Shown = 0;
				}
				else
				{
					if (_startingTMPFont != null)
						value.font = _startingTMPFont;

					if (old != null)
						MovePage(old, value);
				};

				if (old != null
				    && old.TryGetComponent(out DialogueTextEffects oldEffects))
				{
					if (value != null)
						EffectsOf(value).TakeFrom(oldEffects);
					else
						oldEffects.Clear();
				};

				if (old != null)
				{
					old.text = string.Empty;
					old.maxVisibleCharacters = int.MaxValue;
				};
			}
		}

		void MovePage(
			TextMeshProUGUI from,
			TextMeshProUGUI to)
		{
			to.text = from.text;
			to.ForceMeshUpdate();

			Shown = Mathf.Min(Shown, to.textInfo.characterCount);
			to.maxVisibleCharacters = Shown;
		}

		/// <summary>Characters the box has streamed, counted the way TMP counts them rather than the way the string does.</summary>
		public int Shown { get; private set; }

		/// <summary>
		/// Puts a segment into the mesh whole, hidden past <see cref="Shown"/>, and answers the
		/// character count it brings the box to. TMP wraps on the text it holds, so a line grown
		/// a letter at a time re-wraps as each word grows; laid out whole, the wrap is settled
		/// before the first letter is visible.
		/// </summary>
		public int Lay(string segment)
		{
			if (_dialogueBox == null)
				return Shown;

			_dialogueBox.maxVisibleCharacters = Shown;
			_dialogueBox.text += segment;

			// The count is read off the layout, so the layout has to have happened.
			_dialogueBox.ForceMeshUpdate();

			return _dialogueBox.textInfo.characterCount;
		}

		/// <summary>Reveals up to the given character and answers the last one revealed, which is the one to voice.</summary>
		public char Show(int characters)
		{
			if (_dialogueBox == null)
				return '\0';

			TMP_TextInfo info = _dialogueBox.textInfo;

			Shown = Mathf.Clamp(characters, 0, info.characterCount);
			_dialogueBox.maxVisibleCharacters = Shown;

			return Shown > 0 ? info.characterInfo[Shown - 1].character : '\0';
		}

		const char Space = ' ';

		/// <summary>The last character shown is a space with more to follow, so the next one streams without a wait.</summary>
		bool AtSpace =>
			_dialogueBox != null
			&& Shown > 0
			&& Shown < _dialogueBox.textInfo.characterCount
			&& _dialogueBox.textInfo.characterInfo[Shown - 1].character == Space;

		/// <summary>Streams and voices the next character. A space streams like any other but holds no wait, so the one after it follows at once.</summary>
		public void StreamNext()
		{
			do
				Speak(Show(Shown + 1));
			while (AtSpace);
		}

		/// <summary>Streams on at once when the last segment ended on a space, so a tag after a space never brings back the wait.</summary>
		public void StreamPastSpace()
		{
			if (AtSpace)
				StreamNext();
		}

		/// <summary>Empties the box and puts the stream back at the start. Every emptying goes through here, or the reveal is counting characters that are gone.</summary>
		public void Blank()
		{
			Shown = 0;

			if (_dialogueBox == null)
				return;

			if (_dialogueBox.TryGetComponent(out DialogueTextEffects effects))
				effects.Clear();

			_dialogueBox.text = string.Empty;
			_dialogueBox.maxVisibleCharacters = int.MaxValue;
		}

		public TextMeshProUGUI ContinueText
		{
			get => _continueText;
			set => _continueText = value;
		}

		float _textSpeed;

		public float textSpeed => _textSpeed;

		// Begin() ensures this itself, so callers never wait on it.
		public bool IsReady { get; private set; }

		/// <summary>Whether the dialogue has reached its end. Every Begin puts it back to false.</summary>
		public bool IsFinished { get; internal set; }

		// OnStart may run a frame later; this stops it re-queueing over a manual start.
		bool _begun;

		// Re-fills the queue every call, so the full text streams however the last run left it.
		public void Begin()
		{
			IsFinished = false;

			Build();
			if (!IsReady) return;

			_begun = true;
			QueueScript();
			Proceed();
		}

		public void Speak(char c)
		{
			AudioClip voice = Voice;

			if (voice == null
			    || char.IsWhiteSpace(c))
				return;

			if (_voiceCharCount++ % Mathf.Max(1, _voiceEvery) != 0)
				return;

			float level = VoiceOut;

			if (level <= 0f)
				return;

			if (_voiceSource == null)
			{
				_voiceSource = gameObject.AddComponent<AudioSource>();
				_voiceSource.playOnAwake = false;
				_voiceSource.spatialBlend = 0f;
			};

			_voiceSource.pitch = UnityEngine.Random.Range(_voicePitchMin, _voicePitchMax);
			_voiceSource.PlayOneShot(voice, level);
		}

		// A script's [Pause] maps to Pause(); [TextSpeed, 0.1f] passes the argument.
		[DialogueBinding] new void Proceed() => base.Proceed();

		[DialogueBinding] new void Clear() => Blank();

		[DialogueBinding] void Pause() => PushFirst<St_Dg_WaitForInput>();

		[DialogueBinding] void TextSpeed(float speed) => _textSpeed = speed;

		[DialogueBinding] void TextSpeed(string speed)
		{
			switch (speed)
			{
				case "Slow":	_textSpeed = _startingTextSpeed * 2;	break;
				case "Normal":	_textSpeed = _startingTextSpeed;		break;
				case "Fast":	_textSpeed = _startingTextSpeed / 2;	break;
				case "Default":	_textSpeed = _startingTextSpeed;		break;
				default:
					Debug.LogWarning($"[Dialogue] Unrecognized text speed '{ speed }'.");
					break;
			};
		}

		[DialogueBinding] void Worm() => BeginEffect(DialogueTextEffects.Effect.Worm);

		[DialogueBinding("/Worm")] void EndWorm() => EndEffect(DialogueTextEffects.Effect.Worm);

		[DialogueBinding] void Rainbow() => BeginEffect(DialogueTextEffects.Effect.Rainbow);

		[DialogueBinding("/Rainbow")] void EndRainbow() => EndEffect(DialogueTextEffects.Effect.Rainbow);

		[DialogueBinding] void Link() => Lay($"<u><color=#{ ColorUtility.ToHtmlStringRGBA(_linkColour) }>");

		[DialogueBinding("/Link")] void EndLink() => Lay(LinkClose);

		const string LinkClose = "</color></u>";

		public Color LinkColour
		{
			get => _linkColour;
			set => _linkColour = value;
		}

		/// <summary>The effects on the box, added the first time a script asks for one.</summary>
		public DialogueTextEffects Effects => _dialogueBox != null ? EffectsOf(_dialogueBox) : null;

		static DialogueTextEffects EffectsOf(TextMeshProUGUI box)
		{
			return box.TryGetComponent(out DialogueTextEffects effects)
				? effects
				: box.gameObject.AddComponent<DialogueTextEffects>();
		}

		// A binding runs once the segment before it has fully streamed, so Shown is where the effect starts.
		void BeginEffect(DialogueTextEffects.Effect effect) => Effects?.Begin(effect, Shown);

		void EndEffect(DialogueTextEffects.Effect effect)
		{
			if (_dialogueBox != null
			    && _dialogueBox.TryGetComponent(out DialogueTextEffects effects))
				effects.End(effect, Shown);
		}

		// Streams one arbitrary line rather than the assigned script; same parse, same bindings.
		public void Begin(string text)
		{
			IsFinished = false;

			Build();
			if (!IsReady) return;

			_begun = true;
			Queue(text);
			Proceed();
		}

		// Splits a script into [Binding, Arg...] commands, TMP <rich> markup and the plain text between.
		static readonly Regex TokenRegex = new Regex(@"(\[[^\]]*\]|<[^>]*>)");

		const BindingFlags MethodFlags =
			BindingFlags.Instance
			| BindingFlags.Static
			| BindingFlags.Public
			| BindingFlags.NonPublic;

		// binding name -> method, built from this manager's [DialogueBinding] functions.
		readonly Dictionary<string, MethodInfo> _bindings = new(StringComparer.OrdinalIgnoreCase);

		void DisableFromBadSetup()
		{
			Disable();

#if UNITY_EDITOR
			Selection.activeObject = gameObject;
			EditorGUIUtility.PingObject(gameObject);
#endif
		}

		protected override void OnStart()
		{
			// The script may be assigned later; Begin() reports it when it is still missing.
			if (_dialogueBox != null
			    && _script == null)
				return;

			Build();
			// Fills the queue for an auto-begin dialogue, but never clobbers a Begin() that ran first.
			if (IsReady
			    && !_begun) QueueScript();
		}

		// No-ops once IsReady, so Begin() may call it after having beaten OnStart to the punch.
		void Build()
		{
			if (IsReady) return;

			if (_dialogueBox == null)
			{
				Debug.LogError("[Dialogue] - Dialogue Box is not assigned.");
				DisableFromBadSetup();
				return;
			};


			if (_script == null)
			{
				Debug.LogError("[Dialogue] - Script is not assigned.");
				DisableFromBadSetup();
				return;
			};

			if (_startingFont == null
			    && _startingTMPFont == null)
				Debug.LogWarning("[Dialogue] No Starting Font assigned, so the dialogue box will use its current TMP font.");

			base.OnStart();

			foreach (KeyValuePair<string, MethodInfo> binding in BindingsOf(GetType()))
				_bindings[binding.Key] = binding.Value;

			// Apply the font now, so the box shows the right face before the first Begin().
			if (_startingTMPFont != null) _dialogueBox.font = _startingTMPFont;

			IsReady = true;
		}

		void QueueScript() => Queue(_script.text);

		void Queue(string text)
		{
			_textSpeed = _startingTextSpeed;
			if (_startingTMPFont != null) _dialogueBox.font = _startingTMPFont;

			base.Clear();
			Blank();

			foreach (string split in Tokens(text))
			{
				if (IsBinding(split))
					Push<St_Dg_InvokeBinding>().binding = () => InvokeBinding(split.Substring(1, split.Length - 2));

				else if (IsRichText(split))
					Push<St_Dg_StreamRichText>().text = split;

				else Push<St_Dg_StreamPlainText>().text = split;
			};

			Push<St_Dg_DialogueEnd>();
		}

		public static List<string> Tokens(string text)
		{
			List<string> tokens = new();

			// An emptied box takes no leading whitespace, or the file's line breaks stream as text.
			bool pageStart = true;

			foreach (string split in TokenRegex.Split(text ?? string.Empty))
			{
				if (string.IsNullOrWhiteSpace(split))
					continue;

				if (IsBinding(split))
				{
					tokens.Add(split);
					if (IsClearBinding(split)) pageStart = true;
					continue;
				};

				if (IsRichText(split))
				{
					tokens.Add(split);
					continue;
				};

				string plain = pageStart ? split.TrimStart() : split;

				if (plain.Length == 0)
					continue;

				tokens.Add(plain);
				pageStart = false;
			};

			return tokens;
		}

		static bool IsBinding(string token) => token.StartsWith("[") && token.EndsWith("]");

		static bool IsRichText(string token) => token.StartsWith("<") && token.EndsWith(">");

		static readonly Dictionary<Type, Dictionary<string, MethodInfo>> BindingCache = new();

		/// <summary>The bindings a manager type holds, by name, derived over base. Cached per type.</summary>
		public static IReadOnlyDictionary<string, MethodInfo> BindingsOf(Type manager)
		{
			if (BindingCache.TryGetValue(manager, out Dictionary<string, MethodInfo> cached))
				return cached;

			// DeclaredOnly up the chain: GetMethods hides a base class's private bindings from a subclass.
			List<Type> chain = new();
			for (Type type = manager; type != null && typeof(DialogueManager).IsAssignableFrom(type); type = type.BaseType)
				chain.Add(type);

			Dictionary<string, MethodInfo> table = new(StringComparer.OrdinalIgnoreCase);

			// Base-first, so a derived [DialogueBinding] wins over a base one of the same name.
			for (int i = chain.Count - 1; i >= 0; i--)
				foreach (MethodInfo method in chain[i].GetMethods(MethodFlags | BindingFlags.DeclaredOnly))
				{
					DialogueBindingAttribute attr = method.GetCustomAttribute<DialogueBindingAttribute>();

					if (attr == null)
						continue;

					table[attr.Name ?? method.Name] = method;
				};

			BindingCache[manager] = table;

			return table;
		}

		/// <summary>Whether a bracketed token names a binding the given manager type holds.</summary>
		public static bool HasBinding(
			Type manager,
			string token)
		{
			return IsBinding(token)
			       && BindingsOf(manager).ContainsKey(BindingName(token.Substring(1, token.Length - 2)));
		}

		static string BindingName(string content)
		{
			int comma = content.IndexOf(',');

			return (comma < 0 ? content : content.Substring(0, comma)).Trim();
		}

		static bool IsClearBinding(string token)
		{
			string content = token.Substring(1, token.Length - 2);
			int comma = content.IndexOf(',');

			return (comma < 0 ? content : content.Substring(0, comma))
				.Trim()
				.Equals(nameof(Clear), StringComparison.OrdinalIgnoreCase);
		}

		// content is a binding token without its brackets: "BindingName, Arg1, Arg2, ...".
		void InvokeBinding(string content)
		{
			int comma = content.IndexOf(',');

			string name    = BindingName(content);
			string argList = comma < 0 ? "" : content.Substring(comma + 1);

			if (!_bindings.TryGetValue(name, out MethodInfo method))
			{
				Debug.LogWarning($"[Dialogue] No binding named '{ name }'.");

				return;
			};

			ParameterInfo[] parameters = method.GetParameters();
			object[]        args       = DialogueArgs.Bind(parameters, DialogueArgs.Split(argList));

			method.Invoke(this, args);
		}
	};
};
