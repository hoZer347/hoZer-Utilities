using hoZer.Dialogue;

using NUnit.Framework;
using TMPro;

using UnityEngine;


namespace hoZer
{
	sealed public class DialogueTextEffectsTests
	{
		const float Start = 0f;
		const int MaxSteps = 64;

		static readonly Color32 BoxColour = Color.white;

		GameObject host;
		DialogueManager manager;

		[SetUp]
		public void Make()
		{
			host = new GameObject(nameof(DialogueTextEffectsTests), typeof(RectTransform), typeof(Canvas));

			TextMeshProUGUI box = host.AddComponent<TextMeshProUGUI>();
			box.font = TMP_Settings.defaultFontAsset;
			box.textWrappingMode = TextWrappingModes.NoWrap;
			box.color = BoxColour;

			manager = host.AddComponent<DialogueManager>();
			manager.TextMesh = box;
			manager.Script = new TextAsset(string.Empty);
		}

		[TearDown]
		public void Clear()
		{
			Object.DestroyImmediate(manager.Script);
			Object.DestroyImmediate(host);
		}

		[TestCase("Worm")]
		[TestCase("/Worm")]
		[TestCase("Rainbow")]
		[TestCase("/Rainbow")]
		[TestCase("Link")]
		[TestCase("/Link")]
		public void TheBaseManagerHoldsTheBinding(string binding)
		{
			Assert.IsTrue(DialogueManager.HasBinding(typeof(DialogueManager), $"[{ binding }]"));
		}

		[Test]
		public void WormLiftsOnlyTheLettersInsideIt()
		{
			Run("ab[Worm]cd[/Worm]ef[Pause]");

			float[] lifts = Lifts();

			Assert.AreEqual(0f, lifts[0]);
			Assert.AreEqual(0f, lifts[1]);
			Assert.Greater(lifts[2], 0f);
			Assert.AreEqual(0f, lifts[4]);
			Assert.AreEqual(0f, lifts[5]);
		}

		[Test]
		public void WormLiftsByWholeUnits()
		{
			Run("[Worm]abcd[Pause]");

			foreach (float lift in Lifts())
				Assert.AreEqual(Mathf.Round(lift), lift, 1e-4f);
		}

		[Test]
		public void WormCrestTravelsAlongTheLine()
		{
			Run("[Worm]abcdefgh[Pause]");

			DialogueTextEffects effects = manager.Effects;
			float atStart = Lifts()[0];
			float later = Lifts(effects.WormWidth / effects.WormSpeed)[0];

			Assert.Greater(atStart, 0f);
			Assert.AreEqual(0f, later);
		}

		[Test]
		public void RainbowPaintsOnlyTheLettersInsideIt()
		{
			Run("ab[Rainbow]cd[/Rainbow]ef[Pause]");

			Color32[] colours = Colours();

			Assert.AreEqual(BoxColour, colours[0]);
			Assert.AreEqual(BoxColour, colours[1]);
			Assert.AreNotEqual(BoxColour, colours[2]);
			Assert.AreNotEqual(BoxColour, colours[3]);
			Assert.AreEqual(BoxColour, colours[4]);
			Assert.AreEqual(BoxColour, colours[5]);
		}

		[Test]
		public void RainbowGivesNeighboursDifferentHues()
		{
			Run("[Rainbow]ab[Pause]");

			Color32[] colours = Colours();

			Assert.AreNotEqual(colours[0], colours[1]);
		}

		[Test]
		public void BothEffectsCanOverlap()
		{
			Run("[Worm][Rainbow]ab[/Rainbow][/Worm][Pause]");

			Assert.Greater(Lifts()[0], 0f);
			Assert.AreNotEqual(BoxColour, Colours()[0]);
		}

		[Test]
		public void AnOpenEffectStopsAtATypedNewline()
		{
			Run("[Rainbow]ab\ncd[Pause]");

			Color32[] colours = Colours();

			Assert.AreNotEqual(BoxColour, colours[0]);
			Assert.AreEqual(BoxColour, colours[3]);
		}

		[Test]
		public void AnUnstreamedLetterIsNotPainted()
		{
			Run("[Rainbow]ab[Pause]");

			TextMeshProUGUI box = manager.TextMesh;
			box.maxVisibleCharacters = 1;
			box.ForceMeshUpdate();

			TMP_CharacterInfo hidden = box.textInfo.characterInfo[1];
			Color32 before = box.textInfo.meshInfo[hidden.materialReferenceIndex].colors32[hidden.vertexIndex];

			manager.Effects.Apply(Start);

			Assert.AreEqual(before, box.textInfo.meshInfo[hidden.materialReferenceIndex].colors32[hidden.vertexIndex]);
		}

		[Test]
		public void ReopeningAnEffectClosesTheFirstSpan()
		{
			Run("[Rainbow]ab[Rainbow]cd[/Rainbow]ef[Pause]");

			Color32[] colours = Colours();

			Assert.AreNotEqual(BoxColour, colours[0]);
			Assert.AreNotEqual(BoxColour, colours[3]);
			Assert.AreEqual(BoxColour, colours[4]);
		}

		[Test]
		public void ClosingAnEffectThatIsNotOpenDoesNothing()
		{
			Run("ab[/Worm][/Rainbow][Pause]");

			Assert.IsFalse(manager.TextMesh.TryGetComponent(out DialogueTextEffects _));
		}

		[Test]
		public void ClearDropsEveryEffect()
		{
			Run("[Rainbow]ab[Clear]cd[Pause]");

			Assert.AreEqual(BoxColour, Colours()[0]);
		}

		[Test]
		public void TheEndOfTheDialogueDropsEveryEffect()
		{
			Run("[Rainbow]ab");

			Assert.IsInstanceOf<St_Dg_DialogueEnd>(manager.Current);

			manager.TextMesh.text = "ab";
			manager.TextMesh.maxVisibleCharacters = int.MaxValue;

			Assert.AreEqual(BoxColour, Colours()[0]);
		}

		[Test]
		public void TextSetPastTheManagerDropsStaleSpans()
		{
			Run("abcd[Rainbow]ef[Pause]");

			manager.Effects.Apply(Start);

			manager.TextMesh.text = "xyz";
			manager.TextMesh.maxVisibleCharacters = int.MaxValue;
			manager.Effects.Apply(Start);

			manager.TextMesh.text = "abcdefgh";

			Assert.AreEqual(BoxColour, Colours()[5]);
		}

		[Test]
		public void TextEmptiedPastTheManagerDropsEverySpan()
		{
			Run("ab[Rainbow]cd[Pause]");

			manager.TextMesh.text = string.Empty;
			manager.Effects.Apply(Start);

			manager.TextMesh.text = "abcdef";
			manager.TextMesh.maxVisibleCharacters = int.MaxValue;

			Assert.AreEqual(BoxColour, Colours()[2]);
		}

		[Test]
		public void LinkWrapsItsTextInAnUnderlineAndTheLinkColour()
		{
			manager.LinkColour = Color.red;

			Run("see [Link]here[/Link] now[Pause]");

			Assert.AreEqual("see <u><color=#FF0000FF>here</color></u> now", manager.TextMesh.text);
		}

		[Test]
		public void ANewBoxTakesTheRunningEffects()
		{
			Run("[Rainbow]ab[Pause]");

			DialogueTextEffects old = manager.Effects;

			GameObject other = new GameObject("Other", typeof(RectTransform), typeof(Canvas));

			try
			{
				TextMeshProUGUI box = other.AddComponent<TextMeshProUGUI>();
				box.font = TMP_Settings.defaultFontAsset;
				box.textWrappingMode = TextWrappingModes.NoWrap;
				box.color = BoxColour;

				manager.TextMesh = box;

				Assert.AreNotSame(old, manager.Effects);
				Assert.AreNotEqual(BoxColour, Colours()[0]);
			}
			finally
			{
				Object.DestroyImmediate(other);
			}
		}

		// Streams every segment and runs every binding up to the first wait or the end.
		void Run(string script)
		{
			manager.Begin(script);

			for (int step = 0; step < MaxSteps; step++)
			{
				switch (manager.Current)
				{
					case St_Dg_StreamPlainText:
						manager.Show(int.MaxValue);
						manager.Proceed();
						break;

					case St_Dg_WaitForInput:
					case St_Dg_DialogueEnd:
						return;

					default:
						manager.Current.OnUpdate();
						break;
				};
			};

			Assert.Fail($"'{ script }' never reached a wait.");
		}

		float[] Lifts(float time = Start)
		{
			TextMeshProUGUI box = manager.TextMesh;
			box.ForceMeshUpdate();

			TMP_TextInfo info = box.textInfo;
			float[] flat = new float[info.characterCount];

			for (int i = 0; i < flat.Length; i++)
				flat[i] = Bottom(info, i);

			manager.Effects.Apply(time);

			float[] lifts = new float[flat.Length];

			for (int i = 0; i < lifts.Length; i++)
				lifts[i] = Bottom(box.textInfo, i) - flat[i];

			return lifts;
		}

		Color32[] Colours()
		{
			TextMeshProUGUI box = manager.TextMesh;
			box.ForceMeshUpdate();

			if (box.TryGetComponent(out DialogueTextEffects effects))
				effects.Apply(Start);

			TMP_TextInfo info = box.textInfo;
			Color32[] colours = new Color32[info.characterCount];

			for (int i = 0; i < colours.Length; i++)
			{
				TMP_CharacterInfo character = info.characterInfo[i];

				colours[i] = character.isVisible
					? info.meshInfo[character.materialReferenceIndex].colors32[character.vertexIndex]
					: BoxColour;
			}

			return colours;
		}

		static float Bottom(
			TMP_TextInfo info,
			int index)
		{
			TMP_CharacterInfo character = info.characterInfo[index];

			return character.isVisible
				? info.meshInfo[character.materialReferenceIndex].vertices[character.vertexIndex].y
				: 0f;
		}
	};
};
