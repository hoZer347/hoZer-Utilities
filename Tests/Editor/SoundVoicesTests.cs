using NUnit.Framework;
using UnityEngine;


namespace hoZer
{
	sealed public class SoundVoicesTests
	{
		[SetUp]
		public void Make()
		{
			clip = MakeClip();
			other = MakeClip();
		}

		[TearDown]
		public void Clear()
		{
			Object.DestroyImmediate(clip);
			Object.DestroyImmediate(other);
		}

		[Test]
		public void AStartIsCountedAsPlaying()
		{
			Assert.IsTrue(SoundVoices.TryStart(clip, Length, Most, Gap, Start));
			Assert.AreEqual(1, SoundVoices.Playing(clip, Start));
		}

		[Test]
		public void AStartInsideTheGapIsRefused()
		{
			SoundVoices.TryStart(clip, Length, Most, Gap, Start);

			Assert.IsFalse(SoundVoices.TryStart(clip, Length, Most, Gap, Start));
			Assert.IsFalse(SoundVoices.TryStart(clip, Length, Most, Gap, Start + Gap / 2f));
			Assert.AreEqual(1, SoundVoices.Playing(clip, Start));
		}

		[Test]
		public void AStartAfterTheGapIsTaken()
		{
			SoundVoices.TryStart(clip, Length, Most, Gap, Start);

			Assert.IsTrue(SoundVoices.TryStart(clip, Length, Most, Gap, Start + Gap));
			Assert.AreEqual(2, SoundVoices.Playing(clip, Start + Gap));
		}

		[Test]
		public void NoMoreThanTheMostPlayAtOnce()
		{
			for (int i = 0; i < Most; i++)
				Assert.IsTrue(SoundVoices.TryStart(clip, Length, Most, Gap, Start + Gap * i));

			Assert.IsFalse(SoundVoices.TryStart(clip, Length, Most, Gap, Start + Gap * Most));
			Assert.AreEqual(Most, SoundVoices.Playing(clip, Start + Gap * Most));
		}

		[Test]
		public void AVoiceFreesOnceItsSoundEnds()
		{
			SoundVoices.TryStart(clip, Length, 1, Gap, Start);

			Assert.IsFalse(SoundVoices.TryStart(clip, Length, 1, Gap, Start + Length / 2f));
			Assert.IsTrue(SoundVoices.TryStart(clip, Length, 1, Gap, Start + Length));
			Assert.AreEqual(1, SoundVoices.Playing(clip, Start + Length));
		}

		[Test]
		public void NothingPlaysOnceEverySoundHasEnded()
		{
			SoundVoices.TryStart(clip, Length, Most, Gap, Start);

			Assert.AreEqual(0, SoundVoices.Playing(clip, Start + Length));
		}

		[Test]
		public void EachClipIsCountedApart()
		{
			SoundVoices.TryStart(clip, Length, 1, Gap, Start);

			Assert.IsTrue(SoundVoices.TryStart(other, Length, 1, Gap, Start));
			Assert.AreEqual(1, SoundVoices.Playing(clip, Start));
			Assert.AreEqual(1, SoundVoices.Playing(other, Start));
		}

		[Test]
		public void NoClipNeverStarts()
		{
			Assert.IsFalse(SoundVoices.TryStart(null, Length, Most, Gap, Start));
			Assert.AreEqual(0, SoundVoices.Playing(null, Start));
		}

		[Test]
		public void AMostOfNoneNeverStarts()
		{
			Assert.IsFalse(SoundVoices.TryStart(clip, Length, 0, Gap, Start));
			Assert.IsFalse(SoundVoices.TryStart(clip, Length, -1, Gap, Start));
			Assert.AreEqual(0, SoundVoices.Playing(clip, Start));
		}

		[Test]
		public void ANoGapLetsSameMomentStartsUpToTheMost()
		{
			for (int i = 0; i < Most; i++)
				Assert.IsTrue(SoundVoices.TryStart(clip, Length, Most, 0f, Start));

			Assert.IsFalse(SoundVoices.TryStart(clip, Length, Most, 0f, Start));
		}

		#region Private Functionality

		const float Length = 0.5f;
		const float Gap = 0.05f;
		const int Most = 3;
		const double Start = 10.0;
		const int Frequency = 48000;
		const int Samples = 4800;

		AudioClip clip;
		AudioClip other;

		static AudioClip MakeClip() => AudioClip.Create(nameof(SoundVoicesTests), Samples, 1, Frequency, false);

		#endregion
	};
};
