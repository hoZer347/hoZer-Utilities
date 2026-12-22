using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;


namespace hoZer
{
	/// <summary>Keeps a machine's [SerializeField] State fields as managed references, so they hold the state subclass they were given.</summary>
	[Serializable]
	public sealed class StateFieldStore
	{
		public const string FieldName   = "_stateFields";
		public const string EntriesName = nameof(entries);
		public const string PathName    = nameof(Entry.path);
		public const string StateName   = nameof(Entry.state);

		const string ElementPath = "{0}.Array.data[{1}]";
		const BindingFlags Declared = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

		static readonly ConcurrentDictionary<Type, FieldInfo[]> s_fields = new();

		[Serializable]
		sealed class Entry
		{
			public string path;
			[SerializeReference] public State state;
		};

		[SerializeField] List<Entry> entries = new();

		/// <summary>Records every state the owner's fields hold, under the property path Unity gives each one.</summary>
		public void Capture(object owner)
		{
			int count = 0;

			foreach (FieldInfo field in Fields(owner.GetType()))
			{
				object value = field.GetValue(owner);

				if (value is IList list)
				{
					for (int i = 0; i < list.Count; i++)
						Set(
							count++,
							string.Format(ElementPath, field.Name, i),
							list[i] as State);
				}
				else if (!IsCollection(field.FieldType))
					Set(
						count++,
						field.Name,
						value as State);
			};

			entries.RemoveRange(count, entries.Count - count);
		}

		/// <summary>Gives the owner's fields back the states recorded for them, in place of the base State Unity rebuilt.</summary>
		public void Restore(object owner)
		{
			if (entries.Count == 0)
				return;

			Dictionary<string, State> held = new(entries.Count);

			foreach (Entry entry in entries)
				held[entry.path] = entry.state;

			foreach (FieldInfo field in Fields(owner.GetType()))
			{
				object value = field.GetValue(owner);

				if (value is IList list)
				{
					for (int i = 0; i < list.Count; i++)
						if (held.TryGetValue(string.Format(ElementPath, field.Name, i), out State state))
							list[i] = state;
				}
				else if (!IsCollection(field.FieldType)
				         && held.TryGetValue(field.Name, out State state))
					field.SetValue(owner, state);
			};
		}

		void Set(
			int index,
			string path,
			State state)
		{
			if (index == entries.Count)
				entries.Add(new Entry());

			entries[index].path  = path;
			entries[index].state = state;
		}

		/// <summary>The owner's fields Unity serializes by value whose type is a State, or an array or List of one, base classes' private fields included.</summary>
		internal static FieldInfo[] Fields(Type ownerType) => s_fields.GetOrAdd(ownerType, Collect);

		static FieldInfo[] Collect(Type ownerType)
		{
			List<FieldInfo> found = new();

			for (Type type = ownerType; type != null && type != typeof(object); type = type.BaseType)
			{
				List<FieldInfo> own = new();

				foreach (FieldInfo field in type.GetFields(Declared))
					if (IsByValueStateField(field))
						own.Add(field);

				found.InsertRange(0, own);
			};

			return found.ToArray();
		}

		static bool IsByValueStateField(FieldInfo field)
		{
			if (field.IsStatic
			    || field.IsInitOnly
			    || field.IsDefined(typeof(NonSerializedAttribute))
			    || field.IsDefined(typeof(SerializeReference))
			    || (!field.IsPublic && !field.IsDefined(typeof(SerializeField))))
				return false;

			return typeof(State).IsAssignableFrom(ElementType(field.FieldType));
		}

		static bool IsCollection(Type type) =>
			type.IsArray
			|| (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>));

		static Type ElementType(Type type)
		{
			if (type.IsArray)
				return type.GetElementType();

			return IsCollection(type) ? type.GetGenericArguments()[0] : type;
		}
	};
};
