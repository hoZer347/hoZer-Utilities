using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;


namespace hoZer
{
	/// <summary>Inspector shared by every machine base; a new base subclasses this and names itself in <see cref="MachineBase"/>.</summary>
	[CustomEditor(typeof(StateMachineBase), true)]
	[CanEditMultipleObjects]
	public class StateMachineEditor : Editor
	{
		/// <summary>Fields declared on it and above are drawn as machine fields; the rest as subclass fields.</summary>
		protected virtual Type MachineBase => typeof(StateMachineBase);

		HashSet<string> _baseFields;

		HashSet<string> BaseFields => _baseFields ??= BuildBaseFields(MachineBase);

		override public void OnInspectorGUI()
		{
			IStateMachine machine = (IStateMachine)target;

			serializedObject.Update();

			SerializedProperty startState = serializedObject.FindProperty("_startState");

			if (startState != null)
			{
				EditorGUILayout.PropertyField(startState, true);
				EditorGUILayout.Space();
				HorizontalLine();
				EditorGUILayout.Space();
			};

			bool drewSubclass = false;

			SerializedProperty it = serializedObject.GetIterator();
			bool enterChildren = true;

			while (it.NextVisible(enterChildren))
			{
				enterChildren = false;

				if (BaseFields.Contains(it.name))
					continue;

				EditorGUILayout.PropertyField(it, true);
				drewSubclass = true;
			};

			if (drewSubclass)
			{
				EditorGUILayout.Space();
				HorizontalLine();
				EditorGUILayout.Space();
			}

			// The rows are per machine, so a multi-selection gets the one-liner instead.
			if (targets.Length == 1)
			{
				StateRows.Current(machine);
				StateRows.Queue(machine.Inspect);
				StateRows.History(machine, machine.Inspect, StateRows.DefaultDepth);
			}
			else
				using (new EditorGUI.DisabledScope(true))
				{
					string current = CurrentStateName(machine);
					bool mixed = false;

					for (int i = 1; i < targets.Length; i++)
						if (CurrentStateName((IStateMachine)targets[i]) != current)
						{
							mixed = true;

							break;
						};

					EditorGUI.showMixedValue = mixed;
					EditorGUILayout.TextField("Current State", mixed ? "-" : current);
					EditorGUI.showMixedValue = false;
				};

			it = serializedObject.GetIterator();
			enterChildren = true;

			while (it.NextVisible(enterChildren))
			{
				enterChildren = false;

				if (it.name == "m_Script"
				    || it.name == "_startState"
				    || !BaseFields.Contains(it.name))
					continue;

				EditorGUILayout.PropertyField(it, true);
			};

			serializedObject.ApplyModifiedProperties();

			EditorGUILayout.Space();

			if (GUILayout.Button("Flush State History To Text"))
			{
				List<UnityEngine.Object> written = new();

				foreach (UnityEngine.Object obj in targets)
				{
					UnityEngine.Object asset = FlushToText((IStateMachine)obj);

					if (asset != null)
						written.Add(asset);
				};

				Reveal(written);
			};
		}

		override public bool RequiresConstantRepaint() => Application.isPlaying;

		static HashSet<string> BuildBaseFields(Type machineBase)
		{
			HashSet<string> set = new() { "m_Script" };

			// Stops at MonoBehaviour, so a NetworkBehaviour base folds its own serialized fields in too.
			for (Type type = machineBase; type != null && type != typeof(MonoBehaviour); type = type.BaseType)
				foreach (FieldInfo field in type.GetFields(
					BindingFlags.Instance
					| BindingFlags.Public
					| BindingFlags.NonPublic
					| BindingFlags.DeclaredOnly))
					set.Add(field.Name);

			return set;
		}

		static void HorizontalLine()
		{
			Rect rect = EditorGUILayout.GetControlRect(false, 1);
			EditorGUI.DrawRect(rect, new Color(0.35f, 0.35f, 0.35f, 1f));
		}

		static string CurrentStateName(IStateMachine machine)
		{
			if (!Application.isPlaying)
				return "(play mode only)";

			return machine.Current?.GetType().Name ?? "<None>";
		}

		static UnityEngine.Object FlushToText(IStateMachine machine)
		{
			string text = machine.FlushStateHistory();

			if (string.IsNullOrEmpty(text))
			{
				Debug.Log($"{machine.gameObject.name}: no state history to flush.", machine.gameObject);

				return null;
			};

			if (!AssetDatabase.IsValidFolder("Assets/Logs"))
				AssetDatabase.CreateFolder("Assets", "Logs");

			string path = $"Assets/Logs/{machine.gameObject.name}_StateHistory.txt";

			File.WriteAllText(path, text);
			AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);

			return AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path);
		}

		static void Reveal(List<UnityEngine.Object> assets)
		{
			if (assets.Count == 0)
				return;

			UnityEngine.Object[] written = assets.ToArray();

			// Focusing and re-selecting inside OnInspectorGUI tears this editor down mid-layout.
			EditorApplication.delayCall += () =>
			{
				EditorPing.Asset(written[written.Length - 1], written);
			};
		}
	};

#if FISHNET_PRESENT
	/// <summary>The same inspector pointed at the NetworkBehaviour base; this exists only to name it.</summary>
	[CustomEditor(typeof(NetStateMachine), true)]
	[CanEditMultipleObjects]
	public class NetStateMachineEditor : StateMachineEditor
	{
		protected override Type MachineBase => typeof(NetStateMachine);
	};
#endif
};
