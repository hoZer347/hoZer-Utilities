using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEditor;
using UnityEngine;


namespace hoZer
{
	/// <summary>The state rows the monitor and the inspector both draw, held once so the two cannot drift apart.</summary>
	static class StateRows
	{
		/// <summary>What the Record buttons set a machine's history depth to. Deep enough to read a fight back.</summary>
		public const int DefaultDepth = 64;

		public static bool OpenAll;

		/// <summary>Width of the ping button, taken off a state's own row rather than given one.</summary>
		const float ScriptButton = 20f;

		static readonly GUIContent ScriptLabel = new("↗", "Ping this state's script in the Project");

		// Keyed on reference identity: a history entry's index shifts as the buffer rolls over.
		static readonly HashSet<int> _opened = new();

		static readonly Dictionary<Type, FieldInfo[]> _fieldsByType = new();
		static readonly Dictionary<Type, MonoScript> _scriptByType = new();

		[InitializeOnLoadMethod]
		static void Hook() => EditorApplication.playModeStateChanged += change =>
		{
			// The keys are state instances, which do not survive the run that made them.
			if (change == PlayModeStateChange.ExitingPlayMode)
				_opened.Clear();
		};

		public static void Current(IStateMachine machine)
		{
			if (!Application.isPlaying)
			{
				EditorGUILayout.LabelField("Current", "(play mode only)");

				return;
			};

			Row("Current", machine.Current);
		}

		public static void Queue(StateMachineCore core)
		{
			IReadOnlyList<State> queued = core.Queued;

			EditorGUILayout.LabelField("Queue", queued.Count == 0 ? "empty" : $"{queued.Count} waiting");

			EditorGUI.indentLevel++;

			for (int i = 0; i < queued.Count; i++)
				Row($"{i + 1}.", queued[i]);

			EditorGUI.indentLevel--;
		}

		public static void History(
			IStateMachine machine,
			StateMachineCore core,
			int depth)
		{
			if (core.MaxSavedStates <= 0)
			{
				using (new EditorGUILayout.HorizontalScope())
				{
					EditorGUILayout.LabelField("History", "not recorded");

					using (new EditorGUI.DisabledScope(!Application.isPlaying))
						if (GUILayout.Button($"Record {depth}", EditorStyles.miniButton, GUILayout.Width(80)))
							core.MaxSavedStates = depth;
				};

				return;
			};

			List<(float Time, State State)> entries = new(core.History);

			EditorGUILayout.LabelField("History", $"{entries.Count} / {core.MaxSavedStates}");

			EditorGUI.indentLevel++;

			// Proceed records a state as it enters, so the last entry is the one still running.
			foreach ((float time, State state) in entries)
				Row($"[{time:0.00}]", state, ReferenceEquals(state, machine.Current) ? "  ← current" : "");

			EditorGUI.indentLevel--;
		}

		public static void Row(
			string label,
			State state,
			string suffix = "")
		{
			string title = $"{label}  {Name(state)}{suffix}";

			FieldInfo[] fields = state == null ? Array.Empty<FieldInfo>() : FieldsOf(state.GetType());
			IReadOnlyList<State> subStates = state == null ? null : StateMachineCore.SubStatesOf(state);

			Rect row = EditorGUILayout.GetControlRect(false, EditorGUIUtility.singleLineHeight);
			Rect left = new(row.x, row.y, row.width - ScriptButton, row.height);

			DrawScriptButton(new(row.xMax - ScriptButton, row.y, ScriptButton, row.height), state);

			if (fields.Length == 0
			    && subStates == null)
			{
				EditorGUI.LabelField(left, title);

				return;
			};

			int key = RuntimeHelpers.GetHashCode(state);
			bool wants = EditorGUI.Foldout(left, _opened.Contains(key) || OpenAll, title, true);

			if (wants)
				_opened.Add(key);
			else
			{
				_opened.Remove(key);

				return;
			};

			EditorGUI.indentLevel++;

			foreach (FieldInfo field in fields)
				EditorGUILayout.LabelField(Pretty(field.Name), Value(field, state));

			if (subStates != null)
				foreach (State sub in subStates)
					Row("‖", sub);

			EditorGUI.indentLevel--;
		}

		public static string Name(State state) => state == null ? "<None>" : state.GetType().Name;

		// A State is a plain class, so MonoScript.FromMonoBehaviour is no help; look the asset up by type.
		static void DrawScriptButton(
			Rect rect,
			State state)
		{
			if (state == null)
				return;

			MonoScript script = ScriptOf(state.GetType());

			using (new EditorGUI.DisabledScope(script == null))
				if (GUI.Button(rect, ScriptLabel, EditorStyles.miniButton))
				{
					EditorPing.Asset(script);
				};
		}

		static MonoScript ScriptOf(Type type)
		{
			if (_scriptByType.TryGetValue(type, out MonoScript cached))
				return cached;

			MonoScript found = null;

			// A script asset's file name is the type it declares, so the name search narrows the walk.
			foreach (string guid in AssetDatabase.FindAssets($"{type.Name} t:MonoScript"))
			{
				MonoScript script = AssetDatabase.LoadAssetAtPath<MonoScript>(AssetDatabase.GUIDToAssetPath(guid));

				if (script != null
				    && script.GetClass() == type)
				{
					found = script;

					break;
				};
			};

			return _scriptByType[type] = found;
		}

		static FieldInfo[] FieldsOf(Type type)
		{
			if (_fieldsByType.TryGetValue(type, out FieldInfo[] cached))
				return cached;

			List<FieldInfo> found = new();

			// Private fields too, and the walk stops at State, whose own two fields every state shares.
			for (Type walk = type; walk != null && walk != typeof(State); walk = walk.BaseType)
				found.AddRange(walk.GetFields(
					BindingFlags.Instance
					| BindingFlags.Public
					| BindingFlags.NonPublic
					| BindingFlags.DeclaredOnly));

			return _fieldsByType[type] = found.ToArray();
		}

		const string MemberPrefix = "m_";

		// An auto-property's backing field is named "<Thing>k__BackingField"; a private field may carry an m_ prefix.
		static string Pretty(string field)
		{
			int close = field.IndexOf('>');

			if (field.Length > 0 && field[0] == '<' && close > 1)
				return field.Substring(1, close - 1);

			return field.StartsWith(MemberPrefix) ? field.Substring(MemberPrefix.Length) : field;
		}

		static string Value(
			FieldInfo field,
			State state)
		{
			object value;

			try
			{
				value = field.GetValue(state);
			}
			catch (Exception e)
			{
				return $"<{e.GetType().Name}>";
			};

			return value switch
			{
				null => "null",
				float f => f.ToString("0.###"),
				double d => d.ToString("0.###"),
				Vector2 v => v.ToString("0.###"),
				Vector3 v => v.ToString("0.###"),
				string text => text,
				State inner => inner.GetType().Name,
				// A destroyed object is not null as a reference but is null to Unity's operator.
				UnityEngine.Object obj => obj == null ? "null" : obj.name,
				ICollection collection => $"{collection.Count} items",
				_ => value.ToString(),
			};
		}
	};
};
