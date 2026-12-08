using System.Collections.Generic;
using UnityEngine;


namespace hoZer
{
	public static class SoundVoices
	{
		public static bool TryStart(
			AudioClip clip,
			float seconds,
			int most,
			float gap,
			double now)
		{
			if (clip == null
			    || most <= 0)
				return false;

			if (!voices.TryGetValue(clip, out Voices playing))
				voices[clip] = playing = new();

			playing.Drop(now);

			if (playing.Ends.Count >= most
			    || now - playing.LastStart < gap)
				return false;

			playing.Ends.Add(now + seconds);
			playing.LastStart = now;

			return true;
		}

		public static int Playing(
			AudioClip clip,
			double now)
		{
			if (clip == null
			    || !voices.TryGetValue(clip, out Voices playing))
				return 0;

			playing.Drop(now);

			return playing.Ends.Count;
		}

		#region Private Functionality

		static readonly Dictionary<AudioClip, Voices> voices = new();

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		static void Forget() => voices.Clear();

		sealed class Voices
		{
			public readonly List<double> Ends = new();
			public double LastStart = double.NegativeInfinity;

			public void Drop(double now)
			{
				for (int i = Ends.Count - 1; i >= 0; i--)
					if (Ends[i] <= now)
						Ends.RemoveAt(i);
			}
		};

		#endregion
	};
};
