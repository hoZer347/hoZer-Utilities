using hoZer.Dialogue;

using NUnit.Framework;
using TMPro;

using UnityEngine;


namespace hoZer
{
	sealed public class DialogueStreamTests
	{
		GameObject host;
		DialogueManager manager;

		[SetUp]
		public void Make()
		{
			host = new GameObject(nameof(DialogueStreamTests), typeof(RectTransform), typeof(Canvas));

			TextMeshProUGUI box = host.AddComponent<TextMeshProUGUI>();
			box.font = TMP_Settings.defaultFontAsset;
			box.textWrappingMode = TextWrappingModes.NoWrap;

			manager = host.AddComponent<DialogueManager>();
			manager.Attach(
				box,
				null,
				null);
			manager.Blank();
		}

		[TearDown]
		public void Clear()
		{
			Object.DestroyImmediate(host);
		}

		[Test]
		public void ACharacterThatIsNotASpaceWaitsForTheNextTick()
		{
			manager.Lay("ab");

			manager.StreamNext();

			Assert.AreEqual(1, manager.Shown);
			Assert.AreEqual(1, manager.TextMesh.maxVisibleCharacters);
		}

		[Test]
		public void ASpaceStreamsAndTheNextCharacterFollowsWithoutAWait()
		{
			manager.Lay("a b");

			manager.StreamNext();
			manager.StreamNext();

			Assert.AreEqual(3, manager.Shown);
			AssertShownAs("a b");
			Assert.AreEqual("a b", manager.TextMesh.text);
		}

		[Test]
		public void ConsecutiveSpacesAllStreamWithoutAWait()
		{
			manager.Lay("a   b");

			manager.StreamNext();
			manager.StreamNext();

			Assert.AreEqual(5, manager.Shown);
			AssertShownAs("a   b");
			Assert.AreEqual("a   b", manager.TextMesh.text);
		}

		[Test]
		public void ALeadingSpaceStreamsWithTheFirstCharacter()
		{
			manager.Lay(" ab");

			manager.StreamNext();

			Assert.AreEqual(2, manager.Shown);
			AssertShownAs(" a");
		}

		[Test]
		public void ATrailingSpaceStreamsAndEndsTheLine()
		{
			int end = manager.Lay("ab ");

			manager.StreamNext();
			manager.StreamNext();
			Assert.AreEqual(2, manager.Shown);

			manager.StreamNext();
			Assert.AreEqual(end, manager.Shown);
			AssertShownAs("ab ");
			Assert.AreEqual("ab ", manager.TextMesh.text);

			manager.StreamNext();
			Assert.AreEqual(end, manager.Shown);
		}

		[Test]
		public void ASegmentAfterASpaceStartsWithoutAWait()
		{
			manager.Lay("a ");
			manager.StreamNext();
			manager.StreamNext();

			manager.Lay("<b>");
			manager.StreamPastSpace();
			Assert.AreEqual(2, manager.Shown);

			manager.Lay("bc");
			manager.StreamPastSpace();

			Assert.AreEqual(3, manager.Shown);
			AssertShownAs("a b");
			Assert.AreEqual("a <b>bc", manager.TextMesh.text);
		}

		[Test]
		public void ASegmentAfterACharacterThatIsNotASpaceWaits()
		{
			manager.Lay("a");
			manager.StreamNext();

			manager.Lay("b");
			manager.StreamPastSpace();

			Assert.AreEqual(1, manager.Shown);
		}

		void AssertShownAs(string expected)
		{
			TMP_TextInfo info = manager.TextMesh.textInfo;
			char[] shown = new char[manager.Shown];

			for (int i = 0; i < shown.Length; i++)
				shown[i] = info.characterInfo[i].character;

			Assert.AreEqual(expected, new string(shown));
			Assert.AreEqual(manager.Shown, manager.TextMesh.maxVisibleCharacters);
		}
	};
};
