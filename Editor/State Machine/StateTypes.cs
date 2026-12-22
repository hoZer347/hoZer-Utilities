using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;


namespace hoZer
{
	/// <summary>The state types a state field or a machine's start state can be given.</summary>
	static class StateTypes
	{
		/// <summary>The T of the State&lt;T&gt; a type is or derives from, or null for a plain State.</summary>
		public static Type Focus(Type type)
		{
			for (Type baseType = type; baseType != null; baseType = baseType.BaseType)
				if (baseType.IsGenericType
				    && baseType.GetGenericTypeDefinition() == typeof(State<>))
					return baseType.GetGenericArguments()[0];

			return null;
		}

		/// <summary>Start states of a machine: focused states whose focus is it or one of its bases. Everything focused when there is no machine.</summary>
		public static List<Type> Focused(Type machineType)
		{
			return Concrete()
				.Where(t =>
				{
					Type focus = Focus(t);

					return focus != null
					       && (machineType == null || focus.IsAssignableFrom(machineType));
				})
				.ToList();
		}

		/// <summary>Everything a field declared as <paramref name="fieldType"/> can hold. A field with no focus of its own, on a machine, leaves out states focused on another machine.</summary>
		public static List<Type> Assignable(
			Type fieldType,
			Type ownerType)
		{
			Type machine = Focus(fieldType) == null
			               && ownerType != null
			               && typeof(IStateMachine).IsAssignableFrom(ownerType)
				? ownerType
				: null;

			return Concrete()
				.Where(t =>
				{
					Type focus = Focus(t);

					return fieldType.IsAssignableFrom(t)
					       && (machine == null || focus == null || focus.IsAssignableFrom(machine));
				})
				.ToList();
		}

		/// <summary>The focus a state scaffolded for this field gets: the field's own, else the machine owning it. Null when neither has one.</summary>
		public static Type NewStateFocus(
			Type fieldType,
			Type ownerType)
		{
			Type focus = Focus(fieldType);

			if (focus != null)
				return focus;

			return ownerType != null
			       && typeof(IStateMachine).IsAssignableFrom(ownerType)
				? ownerType
				: null;
		}

		static IEnumerable<Type> Concrete()
		{
			return TypeCache.GetTypesDerivedFrom<State>()
				.Where(t => !t.IsAbstract
				            && !t.IsGenericType
				            && t.GetConstructor(Type.EmptyTypes) != null)
				.OrderBy(t => t.Name);
		}
	};
};
