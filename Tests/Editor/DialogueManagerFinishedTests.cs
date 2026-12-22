using hoZer.Dialogue;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;


namespace hoZer
{
	sealed public class DialogueManagerFinishedTests
	{
		const string FontFamily = "Arial";
		const string FontStyle = "Regular";
		const string Script = "Scripted";
		const string First = "First";
		const string Second = "Second";
		const string Paused = "First [Pause] then more";
		const string NoBox = "[Dialogue] - Dialogue Box is not assigned.";

		GameObject owner;
		DialogueManager manager;
		TMP_FontAsset font;
		TextAsset script;

		[SetUp]
		public void SetUp()
		{
			owner = new(nameof(DialogueManagerFinishedTests));
			manager = owner.AddComponent<DialogueManager>();

			GameObject box = new(nameof(TextMeshProUGUI));
			box.transform.SetParent(owner.transform);

			font = TMP_FontAsset.CreateFontAsset(FontFamily, FontStyle);
			script = new TextAsset(Script);

			manager.TextMesh = box.AddComponent<TextMeshProUGUI>();
			manager.Script = script;
			manager.TMPFont = font;
		}

		[TearDown]
		public void TearDown()
		{
			Object.DestroyImmediate(owner);
			Object.DestroyImmediate(font);
			Object.DestroyImmediate(script);
		}

		[Test]
		public void TheFontIsBuilt() => Assert.IsNotNull(font);

		[Test]
		public void IsNotFinishedBeforeAnyDialogue() => Assert.IsFalse(manager.IsFinished);

		[Test]
		public void CannotBeSetFromOutside()
		{
			Assert.IsNull(typeof(DialogueManager).GetProperty(nameof(DialogueManager.IsFinished)).GetSetMethod());
		}

		[Test]
		public void IsNotFinishedWhileTheDialogueRuns()
		{
			manager.Begin(First);

			Assert.IsFalse(manager.IsFinished);
		}

		[Test]
		public void IsFinishedOnceTheDialogueReachesItsEnd()
		{
			manager.Begin(First);
			manager.Proceed();

			Assert.IsInstanceOf<St_Dg_DialogueEnd>(manager.Current);
			Assert.IsTrue(manager.IsFinished);
		}

		[Test]
		public void IsFinishedOnceTheScriptReachesItsEnd()
		{
			manager.Begin();
			manager.Proceed();

			Assert.IsTrue(manager.IsFinished);
		}

		[Test]
		public void BeginningTextAgainResetsIt()
		{
			Finish();

			manager.Begin(Second);

			Assert.IsFalse(manager.IsFinished);
		}

		[Test]
		public void BeginningTheScriptAgainResetsIt()
		{
			Finish();

			manager.Begin();

			Assert.IsFalse(manager.IsFinished);
		}

		[Test]
		public void ABeginThatFailsSetupStillResetsIt()
		{
			Finish();

			manager.TextMesh = null;

			LogAssert.Expect(LogType.Error, NoBox);
			manager.Begin(Second);

			Assert.IsFalse(manager.IsFinished);
		}

		[Test]
		public void BeginningMidRunStartsTheNewDialogue()
		{
			manager.Begin(First);
			manager.Begin(Second);

			Assert.IsFalse(manager.IsFinished);
			Assert.AreEqual(Second, (manager.Current as St_Dg_StreamPlainText)?.text);
		}

		[Test]
		public void AnInterruptedRunFinishesOnlyAtTheNewEnd()
		{
			manager.Begin(Paused);
			manager.Begin(Second);
			manager.Proceed();

			Assert.IsInstanceOf<St_Dg_DialogueEnd>(manager.Current);
			Assert.IsTrue(manager.IsFinished);
		}

		[Test]
		public void AnInterruptedRunLeavesNothingQueuedAfterTheNewEnd()
		{
			manager.Begin(Paused);
			manager.Begin(Second);
			manager.Proceed();
			manager.Proceed();

			Assert.IsNull(manager.Current);
		}

		void Finish()
		{
			manager.Begin(First);
			manager.Proceed();

			Assert.IsTrue(manager.IsFinished);
		}
	};
};
