using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;


namespace hoZer
{
	[CustomPropertyDrawer(typeof(StateReference))]
	public class StateReferenceDrawer : PropertyDrawer
	{
		const string HeldState = "_state";

		public override void OnGUI(
			Rect position,
			SerializedProperty property,
			GUIContent label)
		{
			// Only offer states whose focus is this state machine, so e.g. a
			// CameraStats machine doesn't list St_Pl2D_* (State<Player2D>) states.
			Type machineType = property.serializedObject.targetObject?.GetType();

			StateField.Draw(
				position,
				property.FindPropertyRelative(HeldState),
				label,
				() => StateTypes.Focused(machineType),
				machineType);
		}

		public override float GetPropertyHeight(
			SerializedProperty property,
			GUIContent label)
		{
			return StateField.Height(property.FindPropertyRelative(HeldState));
		}
	};

	/// <summary>A State field, State&lt;T&gt; or plain, picked from every state type it can hold.</summary>
	[CustomPropertyDrawer(typeof(State), true)]
	public class StateFieldDrawer : PropertyDrawer
	{
		public override void OnGUI(
			Rect position,
			SerializedProperty property,
			GUIContent label)
		{
			SerializedProperty held = Held(property);

			if (held == null)
			{
				EditorGUI.LabelField(position, label);

				return;
			};

			Type fieldType = DeclaredType(fieldInfo.FieldType);
			Type ownerType = property.serializedObject.targetObject?.GetType();

			StateField.Draw(
				position,
				held,
				label,
				() => StateTypes.Assignable(fieldType, ownerType),
				StateTypes.NewStateFocus(fieldType, ownerType));
		}

		public override float GetPropertyHeight(
			SerializedProperty property,
			GUIContent label)
		{
			SerializedProperty held = Held(property);

			return held == null
				? EditorGUIUtility.singleLineHeight
				: StateField.Height(held);
		}

		/// <summary>The managed reference holding the field's state: the field itself, or for a [SerializeField] one its entry in the machine's <see cref="StateFieldStore"/>. Null off a machine.</summary>
		internal static SerializedProperty Held(SerializedProperty property)
		{
			if (property.propertyType == SerializedPropertyType.ManagedReference)
				return property;

			SerializedProperty entries = property.serializedObject.FindProperty($"{StateFieldStore.FieldName}.{StateFieldStore.EntriesName}");

			if (entries == null)
				return null;

			for (int i = 0; i < entries.arraySize; i++)
			{
				SerializedProperty entry = entries.GetArrayElementAtIndex(i);

				if (entry.FindPropertyRelative(StateFieldStore.PathName).stringValue == property.propertyPath)
					return entry.FindPropertyRelative(StateFieldStore.StateName);
			};

			return null;
		}

		// A list or array of states is drawn an element at a time, so the element type is the one to fill.
		internal static Type DeclaredType(Type fieldType)
		{
			if (fieldType.IsArray)
				return fieldType.GetElementType();

			return fieldType.IsGenericType
			       && fieldType.GetGenericTypeDefinition() == typeof(List<>)
				? fieldType.GetGenericArguments()[0]
				: fieldType;
		}
	};

	/// <summary>The header both drawers share: a searchable dropdown and a New button over the picked state's own fields.</summary>
	static class StateField
	{
		const float NewButtonWidth = 44f;
		const float Spacing        = 2f;
		const string NewButton     = "New";
		const string NoneName      = "<None>";

		public static void Draw(
			Rect position,
			SerializedProperty stateProp,
			GUIContent label,
			Func<List<Type>> types,
			Type newStateFocus)
		{
			Rect line = position;
			line.height = EditorGUIUtility.singleLineHeight;

			Rect contentRect = EditorGUI.PrefixLabel(line, label);
			bool canCreate   = newStateFocus != null;

			Rect dropdownRect = new(
				contentRect.x,
				contentRect.y,
				canCreate ? contentRect.width - NewButtonWidth - Spacing : contentRect.width,
				contentRect.height);

			Rect newButtonRect = new(
				dropdownRect.xMax + Spacing,
				contentRect.y,
				NewButtonWidth,
				contentRect.height);

			UnityEngine.Object   owner   = stateProp.serializedObject.targetObject;
			UnityEngine.Object[] targets = stateProp.serializedObject.targetObjects;
			string               path    = stateProp.propertyPath;

			EditorGUI.showMixedValue = stateProp.hasMultipleDifferentValues;

			if (EditorGUI.DropdownButton(dropdownRect, new GUIContent(DisplayName(stateProp)), FocusType.Keyboard))
			{
				StateDropdown dropdown = new(new AdvancedDropdownState(), types(), canCreate);

				dropdown.OnPicked = picked => Assign(targets, path, picked);

				// <New> scaffolds a state script and, once it compiles, assigns it to this
				// field on every selected object (see CreateStateMenu.PendingState).
				dropdown.OnCreateNew = () => CreateStateMenu.CreateFocusedState(owner, newStateFocus, targets, path);

				dropdown.Show(dropdownRect);
			};

			EditorGUI.showMixedValue = false;

			// Scaffolds a new focus-typed state script, but (unlike picking <New> in the
			// dropdown) leaves the field untouched.
			if (canCreate
			    && GUI.Button(newButtonRect, NewButton))
				CreateStateMenu.CreateFocusedState(owner, newStateFocus);

			// Body: the selected state's own serialized fields, drawn without
			// the default managed-reference foldout header (the dropdown is our header).
			if (stateProp.managedReferenceValue == null)
				return;

			float y = position.y + EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;

			EditorGUI.indentLevel++;

			foreach (SerializedProperty child in Children(stateProp))
			{
				float h = EditorGUI.GetPropertyHeight(child, true);

				EditorGUI.PropertyField(new Rect(position.x, y, position.width, h), child, true);

				y += h + EditorGUIUtility.standardVerticalSpacing;
			};

			EditorGUI.indentLevel--;
		}

		public static float Height(SerializedProperty stateProp)
		{
			float height = EditorGUIUtility.singleLineHeight;

			if (stateProp.managedReferenceValue == null)
				return height;

			height += EditorGUIUtility.standardVerticalSpacing;

			foreach (SerializedProperty child in Children(stateProp))
				height += EditorGUI.GetPropertyHeight(child, true) + EditorGUIUtility.standardVerticalSpacing;

			return height;
		}

		/// <summary>Gives the state at <paramref name="path"/> a fresh <paramref name="picked"/> on every target, so multi-object editing assigns them all, not just the one drawing the field.</summary>
		internal static void Assign(
			UnityEngine.Object[] targets,
			string path,
			Type picked)
		{
			foreach (UnityEngine.Object obj in targets)
			{
				SerializedObject so = new(obj);

				so.FindProperty(path).managedReferenceValue = picked == null
					? null
					: Activator.CreateInstance(picked);

				so.ApplyModifiedProperties();
			};
		}

		// Iterates the immediate visible children of a property (the state's fields).
		static IEnumerable<SerializedProperty> Children(SerializedProperty property)
		{
			SerializedProperty iterator = property.Copy();
			SerializedProperty end      = iterator.GetEndProperty();

			bool enterChildren = true;

			while (iterator.NextVisible(enterChildren)
			       && !SerializedProperty.EqualContents(iterator, end))
			{
				enterChildren = false;

				yield return iterator.Copy();
			};
		}

		static string DisplayName(SerializedProperty stateProp)
		{
			object value = stateProp.managedReferenceValue;

			return value == null
				? NoneName
				: value.GetType().Name;
		}
	};

	/// <summary>
	/// AdvancedDropdown ships with a search field, giving us the searchable picker for free.
	/// </summary>
	public class StateDropdown : AdvancedDropdown
	{
		const string RootName = "States";
		const string NoneName = "<None>";
		const string NewName  = "<New>";
		const float MinHeight = 240f;

		public Action<Type> OnPicked;
		public Action OnCreateNew;

		private readonly List<Type> _types;
		private readonly bool _canCreate;

		public StateDropdown(
			AdvancedDropdownState state,
			List<Type> types,
			bool canCreate) : base(state)
		{
			minimumSize = new Vector2(0f, MinHeight);
			_types      = types;
			_canCreate  = canCreate;
		}

		protected override AdvancedDropdownItem BuildRoot()
		{
			AdvancedDropdownItem root = new(RootName);

			root.AddChild(new StateItem(NoneName, null));

			if (_canCreate)
				root.AddChild(new StateItem(NewName, null, true));

			foreach (Type type in _types)
				root.AddChild(new StateItem(type.Name, type));

			return root;
		}

		protected override void ItemSelected(AdvancedDropdownItem item)
		{
			if (item is not StateItem stateItem)
				return;

			if (stateItem.CreateNew)
				OnCreateNew?.Invoke();
			else
				OnPicked?.Invoke(stateItem.Type);
		}

		private class StateItem : AdvancedDropdownItem
		{
			public Type Type { get; }
			public bool CreateNew { get; }

			public StateItem(
				string name,
				Type type,
				bool createNew = false) : base(name)
			{
				Type = type;
				CreateNew = createNew;
			}
		};
	};
};
