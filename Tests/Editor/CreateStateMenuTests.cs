using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;


namespace hoZer
{
	public class CreateStateMenuTests
	{
		const string MenuRoot = "Assets/Create/hoZer's Utilities/";
		const string StaticEntry = "Static State Machine";
		const string AssetsPrefix = "Assets/";
		const string ProjectStates = "Assets/States";
		const string MachineStates = ProjectStates + "/" + nameof(St_StatusEffects);

		static readonly string[] TemplateEntries =
		{
			"State",
			"State Machine",
			"Net State Machine",
			"Dialogue",
		};

		[Test]
		public void EveryExpectedEntryHasAValidator()
		{
			CollectionAssert.IsSubsetOf(TemplateEntries.Append(StaticEntry), Validators().Keys.ToArray());
		}

		[TestCaseSource(nameof(TemplateEntries))]
		public void EntryIsEnabled(string entry)
		{
			Assert.IsTrue((bool)Validators()[entry].Invoke(null, null), $"{MenuRoot}{entry} is greyed out: its template does not load");
		}

		[Test]
		public void PackageMachineStatesGoUnderAssets()
		{
			GameObject owner = new(nameof(PackageMachineStatesGoUnderAssets));
			bool hadStates = AssetDatabase.IsValidFolder(ProjectStates);
			bool hadMachineStates = AssetDatabase.IsValidFolder(MachineStates);

			try
			{
				St_StatusEffects machine = owner.AddComponent<St_StatusEffects>();
				string script = AssetDatabase.GetAssetPath(MonoScript.FromMonoBehaviour(machine));

				Assume.That(script, Does.Not.StartWith(AssetsPrefix), "The package is embedded under Assets.");

				string folder = CreateStateMenu.StatesFolder(machine);

				Assert.AreEqual(MachineStates, folder);
				Assert.IsTrue(AssetDatabase.IsValidFolder(folder));
			}
			finally
			{
				Object.DestroyImmediate(owner);

				if (!hadStates)
					AssetDatabase.DeleteAsset(ProjectStates);
				else if (!hadMachineStates)
					AssetDatabase.DeleteAsset(MachineStates);
			};
		}

		#region Private Functionality

		static Dictionary<string, MethodInfo> Validators()
		{
			return typeof(CreateStateMenu)
				.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
				.SelectMany(m => m.GetCustomAttributes<MenuItem>().Select(a => (method: m, item: a)))
				.Where(p => p.item.validate && p.item.menuItem.StartsWith(MenuRoot))
				.ToDictionary(p => p.item.menuItem.Substring(MenuRoot.Length), p => p.method);
		}

		#endregion
	};
};
