using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;


namespace hoZer
{
	sealed public class StateFieldTests
	{
		const string TypedField  = nameof(StateFieldTestHolder.Typed);
		const string PlainField  = nameof(StateFieldTestHolder.Plain);
		const string ListedField = nameof(StateFieldTestHolder.Listed);
		const string FirstListed = ListedField + ".Array.data[0]";
		const string ApplyName   = "Apply";
		const string Folder      = "Assets/StateFieldTests";
		const string AssetPath   = Folder + "/" + nameof(StateFieldTestHolder) + ".asset";
		const int    HeldValue   = 7;

		readonly List<Object> made = new();

		[TearDown]
		public void TearDown()
		{
			foreach (Object holder in made)
				if (holder != null)
					Object.DestroyImmediate(holder);

			made.Clear();
			AssetDatabase.DeleteAsset(Folder);
		}

		#region Type lists

		[Test]
		public void ATypedFieldListsOnlyStatesOfItsFocus()
		{
			List<Type> types = StateTypes.Assignable(typeof(State<StateFieldTestMachine>), typeof(StateFieldTestMachine));

			CollectionAssert.Contains(types, typeof(St_Test_FieldState));
			CollectionAssert.DoesNotContain(types, typeof(St_Test_Record));
			CollectionAssert.DoesNotContain(types, typeof(St_Custom));
			CollectionAssert.DoesNotContain(types, typeof(St_Sf_Idle));
		}

		[Test]
		public void ATypedFieldOnAnotherOwnerStillListsItsFocusStates()
		{
			List<Type> types = StateTypes.Assignable(typeof(State<StateFieldTestMachine>), typeof(St_SpriteFacing));

			CollectionAssert.Contains(types, typeof(St_Test_FieldState));
			CollectionAssert.DoesNotContain(types, typeof(St_Sf_Idle));
		}

		[Test]
		public void APlainFieldOnAMachineListsItsStatesAndUnfocusedOnes()
		{
			List<Type> types = StateTypes.Assignable(typeof(State), typeof(StateFieldTestMachine));

			CollectionAssert.Contains(types, typeof(St_Test_FieldState));
			CollectionAssert.Contains(types, typeof(St_Test_Record));
			CollectionAssert.Contains(types, typeof(St_Custom));
			CollectionAssert.DoesNotContain(types, typeof(St_Sf_Idle));
		}

		[Test]
		public void APlainFieldOffAMachineListsEveryState()
		{
			List<Type> types = StateTypes.Assignable(typeof(State), typeof(StateFieldTestHolder));

			CollectionAssert.Contains(types, typeof(St_Test_FieldState));
			CollectionAssert.Contains(types, typeof(St_Custom));
			CollectionAssert.Contains(types, typeof(St_Sf_Idle));
		}

		[Test]
		public void NoListHoldsGenericStatesOrStateItself()
		{
			List<Type> types = StateTypes.Assignable(typeof(State), null);

			CollectionAssert.DoesNotContain(types, typeof(State));
			CollectionAssert.DoesNotContain(types, typeof(State<StateFieldTestMachine>));
			Assert.IsFalse(types.Exists(t => t.IsGenericType), "a generic state is listed");
		}

		[Test]
		public void ListsAreSortedByName()
		{
			List<Type> types = StateTypes.Assignable(typeof(State), null);
			List<Type> sorted = new(types);

			sorted.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));

			CollectionAssert.AreEqual(sorted, types);
		}

		[Test]
		public void StartStatesStayFocusedOnTheMachine()
		{
			List<Type> types = StateTypes.Focused(typeof(StateFieldTestMachine));

			CollectionAssert.Contains(types, typeof(St_Test_FieldState));
			CollectionAssert.DoesNotContain(types, typeof(St_Custom));
			CollectionAssert.DoesNotContain(types, typeof(St_Sf_Idle));
		}

		[Test]
		public void FocusReadsTheTypeItselfAndItsBases()
		{
			Assert.AreEqual(typeof(StateFieldTestMachine), StateTypes.Focus(typeof(State<StateFieldTestMachine>)));
			Assert.AreEqual(typeof(StateFieldTestMachine), StateTypes.Focus(typeof(St_Test_FieldState)));
			Assert.IsNull(StateTypes.Focus(typeof(State)));
			Assert.IsNull(StateTypes.Focus(typeof(St_Custom)));
		}

		#endregion

		#region New state focus

		[Test]
		public void ANewStateForATypedFieldTakesTheFieldsFocus()
		{
			Assert.AreEqual(typeof(StateFieldTestMachine), StateTypes.NewStateFocus(typeof(State<StateFieldTestMachine>), typeof(St_SpriteFacing)));
		}

		[Test]
		public void ANewStateForAPlainFieldTakesTheMachine()
		{
			Assert.AreEqual(typeof(St_SpriteFacing), StateTypes.NewStateFocus(typeof(State), typeof(St_SpriteFacing)));
		}

		[Test]
		public void APlainFieldOffAMachineCannotScaffoldAState()
		{
			Assert.IsNull(StateTypes.NewStateFocus(typeof(State), typeof(StateFieldTestHolder)));
		}

		#endregion

		#region Declared type

		[Test]
		public void TheDeclaredTypeOfAListOrArrayIsItsElement()
		{
			Assert.AreEqual(typeof(State<StateFieldTestMachine>), StateFieldDrawer.DeclaredType(typeof(List<State<StateFieldTestMachine>>)));
			Assert.AreEqual(typeof(State<StateFieldTestMachine>), StateFieldDrawer.DeclaredType(typeof(State<StateFieldTestMachine>[])));
			Assert.AreEqual(typeof(State<StateFieldTestMachine>), StateFieldDrawer.DeclaredType(typeof(State<StateFieldTestMachine>)));
		}

		[Test]
		public void TheDrawerCoversEveryStateField()
		{
			CustomPropertyDrawer attribute = typeof(StateFieldDrawer).GetCustomAttribute<CustomPropertyDrawer>();
			FieldInfo type = typeof(CustomPropertyDrawer).GetField("m_Type", BindingFlags.Instance | BindingFlags.NonPublic);
			FieldInfo children = typeof(CustomPropertyDrawer).GetField("m_UseForChildren", BindingFlags.Instance | BindingFlags.NonPublic);

			Assert.AreEqual(typeof(State), type.GetValue(attribute));
			Assert.IsTrue((bool)children.GetValue(attribute));
		}

		#endregion

		#region Assigning

		[Test]
		public void ATypedFieldIsSerializedAsAManagedReference()
		{
			SerializedObject so = new(Holder());

			Assert.AreEqual(SerializedPropertyType.ManagedReference, so.FindProperty(TypedField).propertyType);
		}

		[Test]
		public void PickingAStateFillsTheField()
		{
			StateFieldTestHolder holder = Holder();

			StateField.Assign(new Object[] { holder }, TypedField, typeof(St_Test_FieldState));

			Assert.IsInstanceOf<St_Test_FieldState>(holder.Typed);
		}

		[Test]
		public void PickingNoneClearsTheField()
		{
			StateFieldTestHolder holder = Holder();
			holder.Typed = new St_Test_FieldState();

			StateField.Assign(new Object[] { holder }, TypedField, null);

			Assert.IsNull(holder.Typed);
		}

		[Test]
		public void PickingFillsEverySelectedObjectWithItsOwnState()
		{
			StateFieldTestHolder holder = Holder();
			StateFieldTestHolder other  = Holder();

			StateField.Assign(new Object[] { holder, other }, PlainField, typeof(St_Custom));

			Assert.IsInstanceOf<St_Custom>(holder.Plain);
			Assert.IsInstanceOf<St_Custom>(other.Plain);
			Assert.AreNotSame(holder.Plain, other.Plain);
		}

		[Test]
		public void PickingFillsAListElement()
		{
			StateFieldTestHolder holder = Holder();
			holder.Listed.Add(null);

			StateField.Assign(new Object[] { holder }, FirstListed, typeof(St_Test_FieldState));

			Assert.IsInstanceOf<St_Test_FieldState>(holder.Listed[0]);
		}

		[Test]
		public void APickedStateKeepsItsTypeAndValuesThroughSerialization()
		{
			StateFieldTestHolder holder = Holder();
			holder.Typed = new St_Test_FieldState { Value = HeldValue };

			StateFieldTestHolder copy = Holder();

			EditorUtility.CopySerialized(holder, copy);

			St_Test_FieldState state = copy.Typed as St_Test_FieldState;

			Assert.IsNotNull(state);
			Assert.AreEqual(HeldValue, state.Value);
		}

		[Test]
		public void ANewStateIsAssignedToTheFieldAfterTheReload()
		{
			AssetDatabase.CreateFolder("Assets", Folder.Substring("Assets/".Length));

			StateFieldTestHolder saved = ScriptableObject.CreateInstance<StateFieldTestHolder>();

			AssetDatabase.CreateAsset(saved, AssetPath);

			PendingState.Queue(typeof(St_Test_FieldState).FullName, TypedField, new Object[] { saved });

			typeof(PendingState)
				.GetMethod(ApplyName, BindingFlags.Static | BindingFlags.NonPublic)
				.Invoke(null, null);

			Assert.IsInstanceOf<St_Test_FieldState>(saved.Typed);
		}

		#endregion

		StateFieldTestHolder Holder()
		{
			StateFieldTestHolder holder = ScriptableObject.CreateInstance<StateFieldTestHolder>();

			made.Add(holder);

			return holder;
		}
	};
};
