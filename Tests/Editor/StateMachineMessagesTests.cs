using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;


namespace hoZer
{
	sealed public class StateMachineMessagesTests
	{
		static readonly string[] Messages = { "Start", "Update", "FixedUpdate", "LateUpdate", "OnDrawGizmos" };

		const BindingFlags Declared = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

		[Test]
		public void NoMachineHidesTheMessagesThatDriveIt()
		{
			List<string> offenders = new();

			foreach (Type machine in Machines())
			{
				foreach (string message in Messages)
				{
					if (machine.GetMethod(message, Declared, null, Type.EmptyTypes, null) != null)
						offenders.Add($"{machine.FullName}.{message}");
				};
			};

			Assert.IsEmpty(offenders, $"override the On* hook instead: {string.Join(", ", offenders)}");
		}

		[Test]
		public void TheBaseMachineDeclaresEveryMessage()
		{
			foreach (string message in Messages)
				Assert.IsNotNull(typeof(StateMachineBase).GetMethod(message, Declared, null, Type.EmptyTypes, null), message);
		}

		static IEnumerable<Type> Machines()
		{
			return AppDomain.CurrentDomain
				.GetAssemblies()
				.SelectMany(Types)
				.Where(IsMachine);
		}

		static bool IsMachine(Type type)
		{
			for (Type parent = type.BaseType; parent != null; parent = parent.BaseType)
			{
				if (parent == typeof(StateMachineBase)
				    || parent.FullName == "hoZer.NetStateMachine")
					return true;
			};

			return false;
		}

		static IEnumerable<Type> Types(Assembly assembly)
		{
			try
			{
				return assembly.GetTypes();
			}
			catch (ReflectionTypeLoadException error)
			{
				return error.Types.Where(static type => type != null);
			};
		}
	};
};
