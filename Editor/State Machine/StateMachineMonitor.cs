using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;


namespace hoZer
{
	/// <summary>Live window over every machine in the loaded scenes, found by <see cref="IStateMachine"/> so a new base needs no change here.</summary>
	public class StateMachineMonitor : EditorWindow
	{
		/// <summary>Walking every loaded object is not free, so the list is rebuilt on a timer, not per repaint.</summary>
		const double RescanInterval = 0.5;

		[MenuItem("Window/hoZer's Utilities/State Machines", false, 79)]
		static void Open() => GetWindow<StateMachineMonitor>("State Machines").minSize = new Vector2(420f, 320f);

		readonly List<IStateMachine> _machines = new();
		readonly HashSet<int> _collapsed = new();

		double _nextScan;
		string _filter = "";
		int _depth = StateRows.DefaultDepth;
		Vector2 _scroll;

		GUIStyle _right;

		void OnEnable()
		{
			titleContent = new GUIContent("State Machines");

			EditorApplication.hierarchyChanged += Invalidate;

			Invalidate();
		}

		void OnDisable() => EditorApplication.hierarchyChanged -= Invalidate;

		// hierarchyChanged feeds back into itself if answered with hierarchy work, so only mark it stale.
		void Invalidate() => _nextScan = 0;

		void OnInspectorUpdate() => Repaint();

		void OnGUI()
		{
			_right ??= new GUIStyle(EditorStyles.miniLabel) { alignment = TextAnchor.MiddleRight };

			Rescan();
			Toolbar();

			if (_machines.Count == 0)
			{
				EditorGUILayout.HelpBox(
					Application.isPlaying
						? "No state machines in the loaded scenes."
						: "No state machines in the open scenes. Machines only run in play mode.",
					MessageType.Info);

				return;
			};

			_scroll = EditorGUILayout.BeginScrollView(_scroll);

			string scene = null;

			foreach (IStateMachine machine in _machines)
			{
				MonoBehaviour behaviour = machine as MonoBehaviour;

				if (behaviour == null
				    || !Matches(behaviour))
					continue;

				string owning = SceneName(behaviour);

				if (owning != scene)
				{
					scene = owning;

					EditorGUILayout.Space();
					EditorGUILayout.LabelField(scene, EditorStyles.miniBoldLabel);
				};

				Draw(machine, behaviour);
			};

			EditorGUILayout.EndScrollView();
		}

		void Rescan()
		{
			if (EditorApplication.timeSinceStartup < _nextScan)
				return;

			_nextScan = EditorApplication.timeSinceStartup + RescanInterval;

			_machines.Clear();

			// FindObjectsOfTypeAll, not FindObjectsByType: it also reaches inactive, hidden and DontDestroyOnLoad objects.
			foreach (MonoBehaviour behaviour in Resources.FindObjectsOfTypeAll<MonoBehaviour>())
			{
				if (behaviour is not IStateMachine machine)
					continue;

				// Prefab assets and machines on no scene at all are not running anything.
				if (EditorUtility.IsPersistent(behaviour)
				    || !behaviour.gameObject.scene.IsValid())
					continue;

				_machines.Add(machine);
			};

			_machines.Sort((a, b) =>
			{
				MonoBehaviour x = (MonoBehaviour)a;
				MonoBehaviour y = (MonoBehaviour)b;

				int scene = string.CompareOrdinal(SceneName(x), SceneName(y));

				return scene != 0 ? scene : string.CompareOrdinal(x.name, y.name);
			});
		}

		bool Matches(MonoBehaviour behaviour)
			=> _filter.Length == 0
			|| behaviour.name.IndexOf(_filter, StringComparison.OrdinalIgnoreCase) >= 0
			|| behaviour.GetType().Name.IndexOf(_filter, StringComparison.OrdinalIgnoreCase) >= 0;

		// A DontDestroyOnLoad object's scene has no name, and that is where the shared owners live.
		static string SceneName(MonoBehaviour behaviour)
		{
			string name = behaviour.gameObject.scene.name;

			return string.IsNullOrEmpty(name) ? "DontDestroyOnLoad" : name;
		}

		void Toolbar()
		{
			using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
			{
				_filter = GUILayout.TextField(_filter, EditorStyles.toolbarSearchField, GUILayout.MinWidth(60));

				StateRows.OpenAll = GUILayout.Toggle(
					StateRows.OpenAll,
					"Open All",
					EditorStyles.toolbarButton,
					GUILayout.Width(60));

				GUILayout.FlexibleSpace();

				GUILayout.Label("Depth", EditorStyles.miniLabel, GUILayout.Width(38));

				_depth = Mathf.Max(0, EditorGUILayout.IntField(_depth, EditorStyles.toolbarTextField, GUILayout.Width(44)));

				using (new EditorGUI.DisabledScope(!Application.isPlaying))
					if (GUILayout.Button("Record All", EditorStyles.toolbarButton, GUILayout.Width(76)))
						foreach (IStateMachine machine in _machines)
							machine.Inspect.MaxSavedStates = _depth;
			};
		}

		void Draw(
			IStateMachine machine,
			MonoBehaviour behaviour)
		{
			int id = behaviour.GetInstanceID();
			bool open = !_collapsed.Contains(id);
			StateMachineCore core = machine.Inspect;

			using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
			{
				open = Header(machine, core, behaviour, open);

				if (open)
					_collapsed.Remove(id);
				else
				{
					_collapsed.Add(id);

					return;
				};

				EditorGUI.indentLevel++;

				StateRows.Current(machine);
				StateRows.Queue(core);
				StateRows.History(machine, core, _depth);

				EditorGUI.indentLevel--;
			};
		}

		// Split by hand: Foldout takes no layout options and would eat the whole width.
		bool Header(
			IStateMachine machine,
			StateMachineCore core,
			MonoBehaviour behaviour,
			bool open)
		{
			Rect row = EditorGUILayout.GetControlRect(false, EditorGUIUtility.singleLineHeight);

			float summary = Mathf.Min(row.width * 0.45f, 220f);
			float ping = 38f;

			Rect left = new(row.x, row.y, row.width - summary - ping, row.height);
			Rect right = new(row.xMax - summary - ping, row.y, summary, row.height);
			Rect button = new(row.xMax - ping, row.y, ping, row.height);

			bool wants = EditorGUI.Foldout(
				left,
				open,
				$"{behaviour.name}  ·  {behaviour.GetType().Name}",
				true);

			EditorGUI.LabelField(right, Summary(machine, core, behaviour), _right);

			if (GUI.Button(button, "Ping", EditorStyles.miniButton))
			{
				EditorPing.InScene(behaviour, behaviour);
			};

			return wants;
		}

		static string Summary(
			IStateMachine machine,
			StateMachineCore core,
			MonoBehaviour behaviour)
		{
			if (!Application.isPlaying)
				return "stopped";

			if (!behaviour.isActiveAndEnabled)
				return "inactive";

			if (core.IsDisabled)
				return "disabled";

			int queued = core.Queued.Count;

			return queued > 0
				? $"{StateRows.Name(machine.Current)}  +{queued}"
				: StateRows.Name(machine.Current);
		}
	};
};
