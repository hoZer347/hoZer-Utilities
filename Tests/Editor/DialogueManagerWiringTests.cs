using hoZer.Dialogue;

using NUnit.Framework;
using TMPro;

using UnityEngine;
using UnityEngine.TestTools;

using System.Reflection;


namespace hoZer
{
	sealed public class DialogueManagerWiringTests
	{
		const string FontFamily = "Arial";
		const string FontStyle = "Regular";
		const int ClipSamples = 1;
		const int ClipChannels = 1;
		const int ClipFrequency = 1000;
		const string Line = "abc";
		const string OtherScript = "Other";
		const string StartMethod = "OnStart";
		const string NoBox = "[Dialogue] - Dialogue Box is not assigned.";
		const string NoScript = "[Dialogue] - Script is not assigned.";

		GameObject host;
		DialogueManager manager;
		TextMeshProUGUI first;
		TextMeshProUGUI second;
		TextAsset script;
		TMP_FontAsset font;

		[SetUp]
		public void Make()
		{
			host = new GameObject(nameof(DialogueManagerWiringTests), typeof(RectTransform), typeof(Canvas));

			first = MakeBox(nameof(first));
			second = MakeBox(nameof(second));
			script = new TextAsset(Line);
			font = TMP_FontAsset.CreateFontAsset(FontFamily, FontStyle);

			manager = host.AddComponent<DialogueManager>();
			manager.TextMesh = first;
			manager.Script = script;
		}

		[TearDown]
		public void Clear()
		{
			Object.DestroyImmediate(host);
			Object.DestroyImmediate(script);
			Object.DestroyImmediate(font);
		}

		[Test]
		public void AttachIsGone() => Assert.IsNull(typeof(DialogueManager).GetMethod("Attach"));

		[Test]
		public void TheWiringReadsBackAsAssigned()
		{
			Assume.That(font, Is.Not.Null);

			AudioClip clip = AudioClip.Create(
				nameof(clip),
				ClipSamples,
				ClipChannels,
				ClipFrequency,
				false);

			manager.ContinueText = second;
			manager.VoiceClip = clip;
			manager.TMPFont = font;

			Assert.AreSame(first, manager.TextMesh);
			Assert.AreSame(second, manager.ContinueText);
			Assert.AreSame(script, manager.Script);
			Assert.AreSame(clip, manager.VoiceClip);
			Assert.AreSame(font, manager.TMPFont);

			Object.DestroyImmediate(clip);
		}

		[Test]
		public void ANewBoxTakesThePageMidRun()
		{
			manager.Begin(Line);
			manager.StreamNext();

			manager.TextMesh = second;

			Assert.AreEqual(Line, second.text);
			Assert.AreEqual(1, manager.Shown);
			Assert.AreEqual(1, second.maxVisibleCharacters);
			Assert.AreEqual(string.Empty, first.text);
		}

		[Test]
		public void TheRunStreamsOnInTheNewBox()
		{
			manager.Begin(Line);
			manager.StreamNext();

			manager.TextMesh = second;
			manager.StreamNext();

			Assert.AreEqual(2, manager.Shown);
			Assert.AreEqual(2, second.maxVisibleCharacters);
			Assert.AreEqual(string.Empty, first.text);
		}

		[Test]
		public void ANewBoxTakesTheFont()
		{
			Assume.That(font, Is.Not.Null);

			manager.TMPFont = font;

			manager.TextMesh = second;

			Assert.AreSame(font, second.font);
		}

		[Test]
		public void ANewFontReachesTheBoxAtOnce()
		{
			Assume.That(font, Is.Not.Null);

			manager.TMPFont = font;

			Assert.AreSame(font, first.font);
		}

		[Test]
		public void ClearingTheFontKeepsTheBoxFont()
		{
			TMP_FontAsset own = first.font;

			manager.TMPFont = null;
			manager.Begin(Line);

			Assert.AreSame(own, first.font);
		}

		[Test]
		public void ANewScriptStreamsAtTheNextBegin()
		{
			TextAsset other = new(OtherScript);

			manager.Begin();
			manager.Script = other;
			manager.Begin();

			Assert.AreEqual(OtherScript, (manager.Current as St_Dg_StreamPlainText)?.text);

			Object.DestroyImmediate(other);
		}

		[Test]
		public void ClearingTheBoxFailsTheNextBegin()
		{
			manager.Begin(Line);

			manager.TextMesh = null;

			LogAssert.Expect(LogType.Error, NoBox);
			manager.Begin(Line);

			Assert.AreEqual(0, manager.Shown);
			Assert.IsFalse(manager.IsReady);
		}

		[Test]
		public void ClearingADestroyedBoxFailsTheNextBegin()
		{
			manager.Begin(Line);
			Object.DestroyImmediate(first.gameObject);

			manager.TextMesh = null;

			Assert.IsFalse(manager.IsReady);
		}

		[Test]
		public void ClearingTheScriptFailsTheNextBegin()
		{
			manager.Begin(Line);

			manager.Script = null;

			LogAssert.Expect(LogType.Error, NoScript);
			manager.Begin(Line);

			Assert.IsFalse(manager.IsReady);
		}

		[Test]
		public void AScriptAssignedAfterTheStartStreamsAtTheNextBegin()
		{
			manager.Script = null;

			typeof(DialogueManager)
				.GetMethod(StartMethod, BindingFlags.Instance | BindingFlags.NonPublic)
				.Invoke(manager, null);

			manager.Script = script;
			manager.Begin();

			Assert.IsTrue(manager.IsReady);
			Assert.AreEqual(Line, (manager.Current as St_Dg_StreamPlainText)?.text);
		}

		[Test]
		public void FixingTheWiringAfterAFailedBeginRunsTheNextOne()
		{
			manager.TextMesh = null;

			LogAssert.Expect(LogType.Error, NoBox);
			manager.Begin(Line);

			manager.TextMesh = second;
			manager.Begin(Line);

			Assert.IsTrue(manager.IsReady);
			Assert.AreEqual(Line, (manager.Current as St_Dg_StreamPlainText)?.text);
			Assert.AreEqual(Line, second.text);
		}

		TextMeshProUGUI MakeBox(string name)
		{
			GameObject box = new(name, typeof(RectTransform));
			box.transform.SetParent(host.transform);

			TextMeshProUGUI text = box.AddComponent<TextMeshProUGUI>();
			text.font = TMP_Settings.defaultFontAsset;
			text.textWrappingMode = TextWrappingModes.NoWrap;

			return text;
		}
	};
};
