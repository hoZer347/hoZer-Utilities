using UnityEditor;
using UnityEngine;


namespace hoZer
{
	/// <summary>
	/// Where every Ping button in an editor window lands, and the only thing that decides which
	/// window to bring forward (Docs/DataModel/Utilities.md, the EditorPing entry).
	/// </summary>
	public static class EditorPing
	{
		/// <summary>Reveals an asset in the Project window. <paramref name="select"/> is what the Inspector opens.</summary>
		public static void Asset(
			Object reveal,
			params Object[] select)
		{
			if (reveal == null)
				return;

			// PingObject does nothing while the Project window is behind another tab.
			EditorUtility.FocusProjectWindow();

			Reveal(reveal, select);
		}

		/// <summary>Reveals a scene object in the Hierarchy, which Unity offers no way to bring forward.</summary>
		public static void InScene(
			Object node,
			params Object[] select)
		{
			if (node == null)
				return;

			Reveal(node, select);
		}

		#region Private Functionality

		static void Reveal(
			Object reveal,
			Object[] select)
		{
			if (select != null
			    && select.Length > 0)
				Selection.objects = select;

			EditorGUIUtility.PingObject(reveal);
		}

		#endregion
	};
};
