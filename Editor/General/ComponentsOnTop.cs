using UnityEditor;
using UnityEditorInternal;
using UnityEngine;


namespace hoZer
{
	[InitializeOnLoad]
	public static class ComponentsOnTop
	{
		public static void MoveToTop(Component component)
		{
			while (ComponentUtility.MoveComponentUp(component))
			{
			}
		}

		#region Private Functionality

		static ComponentsOnTop()
		{
			ObjectFactory.componentWasAdded += OnAdded;
		}

		static void OnAdded(Component component)
		{
			var group = Undo.GetCurrentGroup();

			EditorApplication.CallbackFunction move = null;

			move = () =>
			{
				EditorApplication.update -= move;

				if (component == null)
					return;

				MoveToTop(component);
				Undo.CollapseUndoOperations(group);
			};
			EditorApplication.update += move;
		}

		#endregion
	};
};
