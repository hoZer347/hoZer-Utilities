using System;
using UnityEditor;
using UnityEngine;


namespace hoZer
{
	/// <summary>Window over the <see cref="StaticStateMachine"/>, which has no scene object to select: the prefab while editing, the live host while playing.</summary>
	public class StaticStateMachineWindow : EditorWindow
	{
		Editor _editor;
		UnityEngine.Object _target;
		Vector2 _scroll;
		string[] _hosts = Array.Empty<string>();

		[MenuItem("Window/hoZer's Utilities/Static State Machine", false, 80)]
		static void Open() => GetWindow<StaticStateMachineWindow>("State Machine");

		void OnEnable()
		{
			FindHosts();

			EditorApplication.projectChanged += FindHosts;
		}

		void OnDisable()
		{
			EditorApplication.projectChanged -= FindHosts;

			Discard();
		}

		void OnInspectorUpdate()
		{
			if (Application.isPlaying)
				Repaint();
		}

		void OnGUI()
		{
			UnityEngine.Object target = Target(Application.isPlaying);

			DrawDuplicates();

			if (target == null)
			{
				DrawMissing();

				return;
			};

			if (_editor == null
			    || _target != target)
			{
				Discard();

				_target = target;
				_editor = Editor.CreateEditor(target);
			};

			using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
			{
				GUILayout.Label(Application.isPlaying ? "Live Host" : "Prefab", EditorStyles.miniBoldLabel);
				GUILayout.FlexibleSpace();

				if (GUILayout.Button("Ping", EditorStyles.toolbarButton))
				{
					if (Application.isPlaying)
						EditorPing.InScene(_target);
					else
						EditorPing.Asset(_target);
				};
			};

			_scroll = EditorGUILayout.BeginScrollView(_scroll);

			EditorGUILayout.Space();

			EditorGUI.BeginChangeCheck();

			_editor.OnInspectorGUI();

			// Edits land on the prefab asset, which nothing else is going to save for us.
			if (EditorGUI.EndChangeCheck()
			    && !Application.isPlaying)
			{
				EditorUtility.SetDirty(_target);
				AssetDatabase.SaveAssetIfDirty(Prefab());
			};

			EditorGUILayout.EndScrollView();
		}

		void DrawMissing()
		{
			EditorGUILayout.HelpBox(
				Application.isPlaying
					? "The host has not booted yet."
					: $"No Resources/{StaticStateMachine.ResourcePath} prefab. The machine still runs; it just falls back to a bare GameObject with nothing to edit.",
				MessageType.Info);

			if (Application.isPlaying)
				return;

			if (GUILayout.Button("Create Prefab"))
			{
				StaticStateMachinePrefab.Create();

				Discard();
			};
		}

		void Discard()
		{
			if (_editor != null)
				DestroyImmediate(_editor);

			_editor = null;
			_target = null;
		}

		void DrawDuplicates()
		{
			string warning = StaticStateMachinePrefab.DuplicateWarning(_hosts);

			if (warning != null)
				EditorGUILayout.HelpBox(warning, MessageType.Warning);
		}

		void FindHosts()
		{
			_hosts = StaticStateMachinePrefab.All();

			Repaint();
		}

		internal static StaticStateMachine Target(bool playing) => playing
			? FindAnyObjectByType<StaticStateMachine>()
			: Prefab()?.GetComponent<StaticStateMachine>();

		static GameObject Prefab() => Resources.Load<GameObject>(StaticStateMachine.ResourcePath);
	};
};
