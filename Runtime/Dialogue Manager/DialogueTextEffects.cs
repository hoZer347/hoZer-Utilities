using System.Collections.Generic;

using TMPro;

using UnityEngine;


namespace hoZer.Dialogue
{
	// Rebuilt from TMP's own mesh every frame, so nothing accumulates. Spans count visible characters, not string indices.
	[RequireComponent(typeof(TMP_Text))]
	public sealed class DialogueTextEffects : MonoBehaviour
	{
		public enum Effect { Worm, Rainbow };

		[Header("Worm")]
		[Tooltip("How far a letter lifts at the crest, in TMP units.")]
		public float WormHeight = 9f;

		[Tooltip("Characters the crest travels per second.")]
		public float WormSpeed = 11f;

		[Tooltip("How many characters the crest is wide. Under two and letters jump on their own rather than as a wave.")]
		public float WormWidth = 3.5f;

		[Tooltip("Characters of flat text between one pass and the next.")]
		public float WormGap = 7f;

		[Header("Rainbow")]
		[Tooltip("Full turns of the colour wheel per second.")]
		public float RainbowSpeed = 0.5f;

		[Tooltip("How much of the wheel one character advances.")]
		public float RainbowSpread = 0.03f;

		[Range(0f, 1f)] public float RainbowSaturation = 0.7f;
		[Range(0f, 1f)] public float RainbowValue = 1f;

		/// <summary>Starts an effect at the given visible character, open until <see cref="End"/>.</summary>
		public void Begin(
			Effect effect,
			int at)
		{
			End(effect, at);
			m_spans.Add(new Span { Effect = effect, From = at, To = Open });
		}

		public void End(
			Effect effect,
			int at)
		{
			for (int i = 0; i < m_spans.Count; i++)
			{
				if (m_spans[i].Effect != effect
				    || m_spans[i].To != Open)
					continue;

				Span span = m_spans[i];
				span.To = at;
				m_spans[i] = span;
			}
		}

		public void Clear()
		{
			m_spans.Clear();
			m_lastCount = 0;
		}

		/// <summary>Takes another box's spans, as when the page moves to this box, and empties the other.</summary>
		public void TakeFrom(DialogueTextEffects other)
		{
			m_spans.Clear();
			m_spans.AddRange(other.m_spans);
			m_lastCount = 0;

			other.Clear();
		}

		#region Private Functionality

		#region Span Tracking

		struct Span
		{
			public Effect Effect;
			public int From;
			public int To;
		};

		const int Open = int.MaxValue;

		const char Newline = '\n';

		const int QuadCorners = 4;

		const float MinTrack = 1f;

		const float HalfWidth = 0.5f;

		const float FullTurn = 1f;

		readonly List<Span> m_spans = new();

		TMP_Text m_text;

		int m_lastCount;

		TMP_Text Text => m_text != null ? m_text : m_text = GetComponent<TMP_Text>();

		// The box lays a segment out whole and shows a prefix, so this is not the mesh's character count.
		int Streamed => Mathf.Min(Text.maxVisibleCharacters, Text.textInfo.characterCount);

		#endregion

		#region Mesh Effects

		// Late, because TMP rebuilds its own mesh during Update and throws away anything written before.
		void LateUpdate() => Apply(Time.time);

		internal void Apply(float time)
		{
			if (m_spans.Count == 0)
				return;

			if (string.IsNullOrEmpty(Text.text))
			{
				Clear();
				return;
			}

			Text.ForceMeshUpdate();

			TMP_TextInfo info = Text.textInfo;

			// Text set past Blank restarted the indices, so every held span points at other text.
			if (info.characterCount < m_lastCount)
			{
				Clear();
				return;
			}

			m_lastCount = info.characterCount;

			bool touched = false;

			foreach (Span span in m_spans)
			{
				bool open = span.To == Open;
				int last = Mathf.Min(span.To, Streamed);

				for (int i = span.From; i < last; i++)
				{
					TMP_CharacterInfo character = info.characterInfo[i];

					// An open span ends at the typed newline, not at a word-wrap line change.
					if (open
					    && character.character == Newline)
						break;

					// A space has no quad: asking for one walks off the end of the vertex array.
					if (!character.isVisible)
						continue;

					TMP_MeshInfo mesh = info.meshInfo[character.materialReferenceIndex];
					int offset = i - span.From;

					if (span.Effect == Effect.Worm)
						Lift(mesh.vertices, character.vertexIndex, Crest(offset, time));
					else
						Paint(mesh.colors32, character.vertexIndex, Hue(offset, time));

					touched = true;
				}
			}

			if (touched)
				Text.UpdateVertexData(TMP_VertexDataUpdateFlags.All);
		}

		float Crest(
			int offset,
			float time)
		{
			float track = Mathf.Max(WormWidth + WormGap, MinTrack);
			float head = Mathf.Repeat(time * WormSpeed, track);
			float distance = Mathf.Abs(offset - head);

			// The crest wraps, so a letter at the start is close to a head at the far end too.
			distance = Mathf.Min(distance, track - distance);

			return distance > WormWidth * HalfWidth
				? 0f
				: WormHeight * Mathf.Cos(distance / WormWidth * Mathf.PI);
		}

		Color32 Hue(
			int offset,
			float time)
		{
			return Color.HSVToRGB(
				Mathf.Repeat(time * RainbowSpeed + offset * RainbowSpread, FullTurn),
				RainbowSaturation,
				RainbowValue);
		}

		// Whole units only: a bitmap face moved by a fraction is resampled, dropping or doubling a row.
		static void Lift(
			Vector3[] vertices,
			int vertex,
			float height)
		{
			if (height == 0f)
				return;

			Vector3 lift = new(0f, Mathf.Round(height), 0f);

			for (int corner = 0; corner < QuadCorners; corner++)
				vertices[vertex + corner] += lift;
		}

		static void Paint(
			Color32[] colours,
			int vertex,
			Color32 colour)
		{
			for (int corner = 0; corner < QuadCorners; corner++)
				colours[vertex + corner] = colour;
		}

		#endregion

		#endregion
	};
};
