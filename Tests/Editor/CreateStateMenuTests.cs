using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;


namespace hoZer
{
	public class CreateStateMenuTests
	{
		const string MenuRoot = "Assets/Create/hoZer's Utilities/";

		static readonly string[] Expected =
		{
			"State",
			"State Machine",
			"Net State Machine",
			"Dialogue",
		};

		static IEnumerable<string> Entries => Validators().Keys;

		[Test]
		public void EveryExpectedEntryHasAValidator()
		{
			CollectionAssert.IsSubsetOf(Expected, Entries.ToArray());
		}

		[TestCaseSource(nameof(Entries))]
		public void EntryIsEnabled(string entry)
		{
			Assert.IsTrue((bool)Validators()[entry].Invoke(null, null), $"{MenuRoot}{entry} is greyed out: its template does not load");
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
