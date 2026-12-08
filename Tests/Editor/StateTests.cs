using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;


namespace hoZer
{
	public class StateTests
	{
		// ?? Constructors ??

		// The inspector, StateReference.Create and the new() constraint all build states
		// parameterlessly, so a constructor taking arguments can never run — the fields it was meant
		// to set stay at their defaults and nothing says so. Caught here rather than at the crash.
		[Test]
		public void NoStateDeclaresAConstructorWithArguments()
		{
			List<string> offenders = new();

			foreach (Type state in States())
			{
				ConstructorInfo[] declared = state.GetConstructors(
					BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

				foreach (ConstructorInfo constructor in declared)
				{
					if (constructor.GetParameters().Length > 0)
						offenders.Add($"{state.FullName}({constructor.GetParameters().Length} args)");
				};
			};

			Assert.IsEmpty(offenders, $"set these through an object initializer instead: {string.Join(", ", offenders)}");
		}

		[Test]
		public void EveryStateCanBeBuiltParameterlessly()
		{
			foreach (Type state in States())
				Assert.DoesNotThrow(() => Activator.CreateInstance(state), state.FullName);
		}

		static IEnumerable<Type> States()
		{
			return AppDomain.CurrentDomain
				.GetAssemblies()
				.SelectMany(Types)
				.Where(type => type.IsSubclassOf(typeof(State)))
				.Where(type => !type.IsAbstract && !type.IsGenericTypeDefinition);
		}

		// A half-loaded assembly still yields the types that did load.
		static IEnumerable<Type> Types(Assembly assembly)
		{
			try
			{
				return assembly.GetTypes();
			}
			catch (ReflectionTypeLoadException error)
			{
				return error.Types.Where(type => type != null);
			};
		}
	};
};
