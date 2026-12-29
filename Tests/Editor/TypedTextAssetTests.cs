using System.Collections;
using System.IO;
using hoZer.Dialogue;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;


namespace hoZer
{
	public class TypedTextAssetTests
	{
		const string Line             = "Hello";
		const string Edited           = "Goodbye";
		const string TextPath         = "Assets/Typed Text Asset Test.txt";
		const string PrefabPath       = "Assets/Typed Text Asset Test.prefab";
		const string DialogueField    = nameof(TypedTextAssetHolder.Dialogue);
		const string DescriptionField = "description";

		GameObject owner;
		TypedTextAssetHolder holder;
		TextAsset source;

		[SetUp]
		public void SetUp()
		{
			File.WriteAllText(TextPath, Line);
			AssetDatabase.ImportAsset(TextPath);
			source = AssetDatabase.LoadAssetAtPath<TextAsset>(TextPath);
			owner  = new GameObject(nameof(TypedTextAssetTests));
			holder = owner.AddComponent<TypedTextAssetHolder>();
		}

		[TearDown]
		public void TearDown()
		{
			Object.DestroyImmediate(owner);
			AssetDatabase.DeleteAsset(PrefabPath);
			AssetDatabase.DeleteAsset(TextPath);
		}

		#region Picking

		[TestCase(DialogueField)]
		[TestCase(DescriptionField)]
		[TestCase("Pair.Dialogue")]
		[TestCase("Pair.Description")]
		[TestCase(nameof(TypedTextAssetHolder.Any))]
		[TestCase("<Property>k__BackingField")]
		public void APickedTextStays(string field)
		{
			Pick(holder, field);

			using SerializedObject reopened = new(holder);

			Assert.AreSame(source, reopened.FindProperty(field).objectReferenceValue);
		}

		[Test]
		public void APickedTextReadsAsItsDeclaredType()
		{
			Pick(holder, DialogueField);
			Pick(holder, DescriptionField);
			Pick(holder, "Pair.Description");
			Pick(holder, nameof(TypedTextAssetHolder.Any));

			Assert.AreEqual(typeof(DialogueTestAsset), holder.Dialogue.GetType());
			Assert.AreEqual(typeof(DescriptionTestAsset), holder.Description.GetType());
			Assert.AreEqual(typeof(DescriptionTestAsset), holder.Pair.Description.GetType());
			Assert.AreEqual(typeof(TypedTextAsset), holder.Any.GetType());
			Assert.AreEqual(Line, holder.Dialogue.text);
			Assert.AreEqual(Line, holder.Description.text);
			Assert.AreEqual(Line, holder.DialogueText);
			Assert.AreEqual(Line, holder.DialogueFromClosure().text);
			Assert.AreEqual(source.name, holder.Dialogue.name);
			CollectionAssert.AreEqual(source.bytes, holder.Dialogue.bytes);
		}

		[Test]
		public void ReadingTwiceGivesTheSameInstance()
		{
			Pick(holder, DialogueField);

			Assert.AreSame(holder.Dialogue, holder.Dialogue);
			Assert.AreSame(holder.Dialogue, holder.DialogueOr(null));
		}

		[Test]
		public void AnEmptyFieldReadsNull()
		{
			Assert.IsTrue(holder.Dialogue is null);
			Assert.IsNull(holder.DialogueText);
			Assert.IsNull(holder.DialogueOr(null));
		}

		#endregion

		#region Saving

		[Test]
		public void ASavedPrefabKeepsTheReferenceToTheFile()
		{
			Pick(holder, DialogueField);
			PrefabUtility.SaveAsPrefabAsset(owner, PrefabPath);
			AssetDatabase.ImportAsset(PrefabPath, ImportAssetOptions.ForceUpdate);

			TypedTextAssetHolder saved = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath).GetComponent<TypedTextAssetHolder>();

			StringAssert.Contains(AssetDatabase.AssetPathToGUID(TextPath), File.ReadAllText(PrefabPath));
			Assert.AreEqual(Line, saved.Dialogue.text);
		}

		[UnityTest]
		public IEnumerator AScriptReloadKeepsThePick()
		{
			Pick(holder, DialogueField);
			Pick(holder, DescriptionField);
			Assert.AreEqual(Line, holder.Dialogue.text);

			EditorUtility.RequestScriptReload();
			yield return new WaitForDomainReload();

			owner  = GameObject.Find(nameof(TypedTextAssetTests));
			holder = owner.GetComponent<TypedTextAssetHolder>();

			Assert.AreEqual(Line, holder.Dialogue.text);
			Assert.AreEqual(Line, holder.Description.text);
			Assert.AreEqual(typeof(DialogueTestAsset), holder.Dialogue.GetType());
		}

		[Test]
		public void APrefabOverrideReadsItsText()
		{
			GameObject prefab = PrefabUtility.SaveAsPrefabAsset(owner, PrefabPath);
			GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);

			try
			{
				TypedTextAssetHolder overridden = instance.GetComponent<TypedTextAssetHolder>();
				Pick(overridden, DialogueField);

				using SerializedObject serialized = new(overridden);

				Assert.IsTrue(serialized.FindProperty(DialogueField).prefabOverride);
				Assert.AreEqual(Line, overridden.Dialogue.text);
			}
			finally
			{
				Object.DestroyImmediate(instance);
			}
		}

		[Test]
		public void AnAssignmentFromCodeStoresTheFile()
		{
			Pick(holder, DialogueField);

			TypedTextAssetHolder other = owner.AddComponent<TypedTextAssetHolder>();
			other.Dialogue = holder.Dialogue;

			using SerializedObject serialized = new(other);

			Assert.AreSame(source, serialized.FindProperty(DialogueField).objectReferenceValue);

			other.Dialogue = null;

			Assert.IsTrue(other.Dialogue is null);
		}

		[Test]
		public void ACloneReadsTheSameText()
		{
			Pick(holder, DialogueField);
			GameObject clone = Object.Instantiate(owner);

			try
			{
				Assert.AreSame(holder.Dialogue, clone.GetComponent<TypedTextAssetHolder>().Dialogue);
			}
			finally
			{
				Object.DestroyImmediate(clone);
			}
		}

		[Test]
		public void AnUnserializedFieldIsLeftAlone()
		{
			Pick(holder, DialogueField);
			holder.Unserialized = holder.Dialogue;

			Assert.AreSame(holder.Dialogue, holder.Unserialized);
			Assert.AreEqual(typeof(DialogueTestAsset), typeof(TypedTextAssetHolder).GetField(nameof(TypedTextAssetHolder.Unserialized)).FieldType);
		}

		#endregion

		#region Text

		[Test]
		public void AnEditedFileReachesACopyAlreadyHeld()
		{
			Pick(holder, DialogueField);
			DialogueTestAsset held = holder.Dialogue;

			File.WriteAllText(TextPath, Edited);
			AssetDatabase.ImportAsset(TextPath);

			Assert.AreEqual(Edited, held.text);
			Assert.AreEqual(Edited, holder.Dialogue.text);

			Pick(holder, DialogueField);
			Assert.AreSame(held, holder.Dialogue);
		}

		[Test]
		public void ADestroyedCopyIsMadeAgain()
		{
			Pick(holder, DialogueField);
			Object.DestroyImmediate(holder.Dialogue);

			Assert.AreEqual(Line, holder.Dialogue.text);
		}

		[Test]
		public void AFieldGoesWhereATextAssetIsExpected()
		{
			Pick(holder, DialogueField);
			DialogueManager manager = owner.AddComponent<DialogueManager>();
			manager.Script = holder.Dialogue;

			Assert.AreEqual(Line, manager.Script.text);
		}

		#endregion

		#region Picker

		[Test]
		public void TheQueryKeepsToTheFolderOfTheType()
		{
			Assert.AreEqual($"{TypedTextAssetDrawer.TextQuery} dir:\"Text/Dialogues\"", TypedTextAssetDrawer.Query(typeof(DialogueTestAsset)));
			Assert.AreEqual(TypedTextAssetDrawer.TextQuery, TypedTextAssetDrawer.Query(typeof(TypedTextAsset)));
		}

		#endregion

		void Pick(
			Object target,
			string field)
		{
			using SerializedObject serialized = new(target);
			serialized.FindProperty(field).objectReferenceValue = source;
			serialized.ApplyModifiedPropertiesWithoutUndo();
		}
	};
};
