using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;


namespace hoZer
{
	public class CreateTextMenuTests
	{
		const string AssetsRoot    = "Assets";
		const string TextExtension = ".txt";
		const string TextFilter    = "t:TextAsset";

		readonly List<string> m_created = new();

		[TearDown]
		public void TearDown()
		{
			foreach (string path in m_created)
				AssetDatabase.DeleteAsset(path);

			m_created.Clear();
		}

		[Test]
		public void EntryIsUnderAssetsCreate()
		{
			MenuItem item = typeof(CreateTextMenu)
				.GetMethods(BindingFlags.Static | BindingFlags.NonPublic)
				.SelectMany(m => m.GetCustomAttributes<MenuItem>())
				.SingleOrDefault(a => !a.validate);

			Assert.IsNotNull(item);
			Assert.AreEqual(CreateTextMenu.MenuPath, item.menuItem);
		}

		[Test]
		public void EntryCreatesAnEmptyTextFile()
		{
			Assume.That(AssetDatabase.AssetPathExists($"{AssetsRoot}/{CreateTextMenu.DefaultName}"), Is.False, "The project already has the default name taken.");

			string path = Create();

			Assert.AreEqual(CreateTextMenu.DefaultName, Path.GetFileName(path));
			Assert.AreEqual(string.Empty, File.ReadAllText(path));
			Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<TextAsset>(path));
		}

		[Test]
		public void EachUseMakesANewFile()
		{
			string first  = Create();
			string second = Create();

			Assert.AreNotEqual(first, second);
			Assert.AreEqual(TextExtension, Path.GetExtension(second));
		}

		#region Private Functionality

		string Create()
		{
			Assume.That(Application.isBatchMode, "Only batch mode, with no Project window to rename in, writes the file at once, into Assets.");

			HashSet<string> before = TextFiles();

			Assert.IsTrue(EditorApplication.ExecuteMenuItem(CreateTextMenu.MenuPath), $"{CreateTextMenu.MenuPath} did not run.");

			string[] added = TextFiles().Except(before).ToArray();

			m_created.AddRange(added);

			Assert.AreEqual(1, added.Length, $"{CreateTextMenu.MenuPath} added {added.Length} text files.");

			return added[0];
		}

		static HashSet<string> TextFiles()
		{
			return AssetDatabase
				.FindAssets(TextFilter, new[] { AssetsRoot })
				.Select(AssetDatabase.GUIDToAssetPath)
				.Where(p => Path.GetExtension(p) == TextExtension)
				.ToHashSet();
		}

		#endregion
	};
};
