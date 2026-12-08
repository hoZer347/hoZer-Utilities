using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;


namespace hoZer
{
	public class ScriptableObjectConstructionTests
	{
		static readonly string[] projectAssemblies = { "Assembly-CSharp", "Assembly-CSharp-Editor" };
		const string UtilitiesPrefix = "hoZer.";

		static IEnumerable<Type> Creatable() => AppDomain.CurrentDomain
			.GetAssemblies()
			.Where(a => projectAssemblies.Contains(a.GetName().Name) || a.GetName().Name.StartsWith(UtilitiesPrefix))
			.SelectMany(a => a.GetTypes())
			.Where(t => typeof(ScriptableObject).IsAssignableFrom(t) && !typeof(Editor).IsAssignableFrom(t))
			.Where(t => !t.IsAbstract && !t.ContainsGenericParameters)
			.OrderBy(t => t.FullName);

		[TestCaseSource(nameof(Creatable))]
		public void CreatesWithoutErrors(Type type)
		{
			ScriptableObject instance = ScriptableObject.CreateInstance(type);

			UnityEngine.Object.DestroyImmediate(instance);

			LogAssert.NoUnexpectedReceived();
		}
	};
};
