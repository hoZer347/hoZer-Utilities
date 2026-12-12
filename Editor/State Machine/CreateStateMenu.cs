using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.ProjectWindowCallback;
using UnityEngine;


namespace hoZer
{
	/// <summary>Adds the "Create > hoZer's Utilities" script entries, from the .cs.txt templates beside this file.</summary>
	public static class CreateStateMenu
	{
		// From this script's own folder, so the templates are found wherever the package moves.
		static readonly string editorDir = PackagePath.FolderOf();

		static readonly string templatePath           = $"{editorDir}/StateScriptTemplate.cs.txt";
		static readonly string machineTemplatePath    = $"{editorDir}/StateMachineScriptTemplate.cs.txt";
		static readonly string netMachineTemplatePath = $"{editorDir}/NetStateMachineScriptTemplate.cs.txt";
		static readonly string dialogueTemplatePath   = $"{editorDir}/DialogueManagerScriptTemplate.cs.txt";

		const string AssetsPrefix      = "Assets/";
		const string StatesFolderName  = "States";
		const string ProjectStatesRoot = AssetsPrefix + StatesFolderName;

		[MenuItem("Assets/Create/hoZer's Utilities/State", false, 80)]
		static void CreateState()
		{
			ProjectWindowUtil.CreateScriptAssetFromTemplateFile(templatePath, "St_NewState.cs");
		}

		// Greys the entry out rather than creating an empty script when the template is missing.
		[MenuItem("Assets/Create/hoZer's Utilities/State", true)]
		static bool CreateStateValidate()
		{
			return AssetDatabase.LoadAssetAtPath<TextAsset>(templatePath) != null;
		}

		// #SCRIPTNAME# fills the class name and the StateMachine<...> focus, so the built-in replacement is enough.
		[MenuItem("Assets/Create/hoZer's Utilities/State Machine", false, 81)]
		static void CreateStateMachine()
		{
			ProjectWindowUtil.CreateScriptAssetFromTemplateFile(machineTemplatePath, "NewStateMachine.cs");
		}

		[MenuItem("Assets/Create/hoZer's Utilities/State Machine", true)]
		static bool CreateStateMachineValidate()
		{
			return AssetDatabase.LoadAssetAtPath<TextAsset>(machineTemplatePath) != null;
		}

		[MenuItem("Assets/Create/hoZer's Utilities/Net State Machine", false, 82)]
		static void CreateNetStateMachine()
		{
			ProjectWindowUtil.CreateScriptAssetFromTemplateFile(netMachineTemplatePath, "NewNetStateMachine.cs");
		}

		[MenuItem("Assets/Create/hoZer's Utilities/Net State Machine", true)]
		static bool CreateNetStateMachineValidate()
		{
			return AssetDatabase.LoadAssetAtPath<TextAsset>(netMachineTemplatePath) != null;
		}

		[MenuItem("Assets/Create/hoZer's Utilities/Dialogue", false, 83)]
		static void CreateDialogue()
		{
			ProjectWindowUtil.CreateScriptAssetFromTemplateFile(dialogueTemplatePath, "NewDialogueManager.cs");
		}

		[MenuItem("Assets/Create/hoZer's Utilities/Dialogue", true)]
		static bool CreateDialogueValidate()
		{
			return AssetDatabase.LoadAssetAtPath<TextAsset>(dialogueTemplatePath) != null;
		}

		[MenuItem("Assets/Create/hoZer's Utilities/Static State Machine", false, 84)]
		static void CreateStaticStateMachine()
		{
			StaticStateMachinePrefab.Create();
		}

		// Greyed out once any prefab loads as Resources/StaticStateMachine: a second would make Resources.Load pick one arbitrarily.
		[MenuItem("Assets/Create/hoZer's Utilities/Static State Machine", true)]
		static bool CreateStaticStateMachineValidate()
		{
			return StaticStateMachinePrefab.All().Length == 0;
		}

		// Called by the StateReference UI: scaffolds a state typed to the machine's focus, in its states folder.
		public static void CreateFocusedState(
			UnityEngine.Object machine,
			UnityEngine.Object[] assignTargets = null,
			string startStatePath = null)
		{
			TextAsset template = AssetDatabase.LoadAssetAtPath<TextAsset>(templatePath);

			if (template == null
			    || machine == null)
				return;

			Type   focusType    = machine.GetType();
			string statesFolder = StatesFolder(machine);

			if (string.IsNullOrEmpty(statesFolder))
				return;

			DoCreateFocusedState action = ScriptableObject.CreateInstance<DoCreateFocusedState>();
			action.template       = template.text;
			action.focus          = focusType.Name;
			action.ns             = focusType.Namespace;
			action.assignTargets  = assignTargets;
			action.startStatePath = startStatePath;

			Texture2D icon = EditorGUIUtility.IconContent("cs Script Icon").image as Texture2D;

			ProjectWindowUtil.StartNameEditingIfProjectWindowExists(
				0,
				action,
				$"{statesFolder}/St_New{focusType.Name}State.cs",
				icon,
				null);
		}

		// The folder named by [StateScriptFolder], else a "States" subfolder beside the machine's script.
		// A machine whose script is in a package gets Assets/States/<machine>: the package folder is read-only once installed.
		internal static string StatesFolder(UnityEngine.Object machine)
		{
			StateScriptFolderAttribute attribute = machine
				.GetType()
				.GetCustomAttribute<StateScriptFolderAttribute>(true);

			if (attribute != null)
				return EnsureFolder(attribute.Folder);

			string folder = ScriptFolder(machine);

			if (string.IsNullOrEmpty(folder))
				return null;

			return EnsureFolder(folder.StartsWith(AssetsPrefix, StringComparison.Ordinal)
				? $"{folder}/{StatesFolderName}"
				: $"{ProjectStatesRoot}/{machine.GetType().Name}");
		}

		static string ScriptFolder(UnityEngine.Object machine)
		{
			MonoScript script = machine is MonoBehaviour mb ? MonoScript.FromMonoBehaviour(mb) : null;
			string     path   = script != null ? AssetDatabase.GetAssetPath(script) : null;

			return string.IsNullOrEmpty(path) ? null : Path.GetDirectoryName(path).Replace('\\', '/');
		}

		// Creates the folder and any missing parents. Bottoms out at "Assets", which always exists.
		static string EnsureFolder(string folder)
		{
			if (AssetDatabase.IsValidFolder(folder))
				return folder;

			string parent = Path.GetDirectoryName(folder).Replace('\\', '/');

			if (string.IsNullOrEmpty(parent))
				return null;

			EnsureFolder(parent);
			AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));

			return folder;
		}
	};

	class DoCreateFocusedState : EndNameEditAction
	{
		public string template;
		public string focus;
		public string ns;
		public UnityEngine.Object[] assignTargets;
		public string startStatePath;

		public override void Action(
			int instanceId,
			string pathName,
			string resourceFile)
		{
			string className = Path.GetFileNameWithoutExtension(pathName);

			string content = template
				.Replace("#SCRIPTNAME# : State", $"#SCRIPTNAME# : State<{focus}>")
				.Replace("#SCRIPTNAME#", className);

			// Match the machine's namespace so the short State<focus> reference resolves.
			if (!string.IsNullOrEmpty(ns))
				content = content.Replace("namespace hoZer", $"namespace {ns}");

			// Through Unity's own script creation, so line endings and NewScriptStyle apply as for the Create menu.
			UnityEngine.Object asset = ProjectWindowUtil.CreateScriptAssetWithContent(pathName, content);

			ProjectWindowUtil.ShowCreatedAsset(asset);

			// Assign after the reload: the freshly written script has not compiled yet.
			if (assignTargets != null
			    && assignTargets.Length > 0
			    && !string.IsNullOrEmpty(startStatePath))
			{
				string fullName = string.IsNullOrEmpty(ns) ? className : $"{ns}.{className}";
				PendingStartState.Queue(fullName, startStatePath, assignTargets);
			}
		}
	};

	/// <summary>Defers the start-state assignment across the compile: SessionState survives the reload, GlobalObjectId re-resolves the targets.</summary>
	static class PendingStartState
	{
		const string TypeKey    = "hoZer.PendingStartState.type";
		const string PathKey    = "hoZer.PendingStartState.path";
		const string TargetsKey = "hoZer.PendingStartState.targets";

		public static void Queue(
			string fullTypeName,
			string path,
			UnityEngine.Object[] targets)
		{
			string ids = string.Join("|", targets
				.Where(t => t != null)
				.Select(t => GlobalObjectId.GetGlobalObjectIdSlow(t).ToString()));

			SessionState.SetString(TypeKey, fullTypeName);
			SessionState.SetString(PathKey, path);
			SessionState.SetString(TargetsKey, ids);
		}

		[UnityEditor.Callbacks.DidReloadScripts]
		static void Apply()
		{
			string fullTypeName = SessionState.GetString(TypeKey, "");

			if (string.IsNullOrEmpty(fullTypeName))
				return;

			string path       = SessionState.GetString(PathKey, "");
			string targetsRaw = SessionState.GetString(TargetsKey, "");

			// Clear first so a later, unrelated reload can't replay this assignment.
			SessionState.EraseString(TypeKey);
			SessionState.EraseString(PathKey);
			SessionState.EraseString(TargetsKey);

			Type type = ResolveType(fullTypeName);

			if (type == null)
				return;

			foreach (string idStr in targetsRaw.Split('|', StringSplitOptions.RemoveEmptyEntries))
			{
				if (!GlobalObjectId.TryParse(idStr, out GlobalObjectId gid))
					continue;

				UnityEngine.Object obj = GlobalObjectId.GlobalObjectIdentifierToObjectSlow(gid);

				if (obj == null)
					continue;

				SerializedObject     so        = new(obj);
				SerializedProperty   stateProp = so.FindProperty(path)?.FindPropertyRelative("_state");

				if (stateProp == null)
					continue;

				stateProp.managedReferenceValue = Activator.CreateInstance(type);
				so.ApplyModifiedProperties();
			};
		}

		static Type ResolveType(string fullName)
		{
			foreach (System.Reflection.Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
			{
				Type t = asm.GetType(fullName);

				if (t != null)
					return t;
			};

			return null;
		}
	};
};
