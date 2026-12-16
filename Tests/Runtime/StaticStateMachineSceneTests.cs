using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;


namespace hoZer
{
	sealed public class StaticStateMachineSceneTests
	{
		const string DontDestroyScene = "DontDestroyOnLoad";
		const string InstanceFieldName = "_instance";

		static readonly FieldInfo InstanceField = typeof(StaticStateMachine).GetField(InstanceFieldName, BindingFlags.Static | BindingFlags.NonPublic);

		GameObject m_parent;
		GameObject m_placed;

		[TearDown]
		public void TearDown()
		{
			if (m_placed != null)
				Object.Destroy(m_placed);

			if (m_parent != null)
				Object.Destroy(m_parent);
		}

		[UnityTest]
		public IEnumerator APlacedHostWithOneRunningStandsDown()
		{
			StaticStateMachine running = Running();

			StaticStateMachine placed = Place();

			yield return null;

			Assert.AreSame(running, Running());
			Assert.IsTrue(placed == null);
			Assert.AreEqual(1, Object.FindObjectsByType<StaticStateMachine>(FindObjectsSortMode.None).Length);
		}

		[UnityTest]
		public IEnumerator APlacedHostWithNoneRunningMovesToDontDestroyOnLoad()
		{
			yield return RemoveRunningHost();

			m_parent = new(nameof(m_parent));

			StaticStateMachine placed = Place(m_parent.transform);

			Assert.AreSame(placed, Running());
			Assert.IsNull(placed.transform.parent);
			Assert.AreEqual(DontDestroyScene, placed.gameObject.scene.name);
		}

		[UnityTest]
		public IEnumerator AStaticCallUsesAHostAlreadyInTheSceneRatherThanSpawning()
		{
			yield return RemoveRunningHost();

			StaticStateMachine placed = Place();

			InstanceField.SetValue(null, null);

			Assert.AreSame(placed, Running());
			Assert.AreEqual(1, Object.FindObjectsByType<StaticStateMachine>(FindObjectsSortMode.None).Length);
		}

		#region Private Functionality

		StaticStateMachine Place(Transform parent = null)
		{
			m_placed = new(nameof(m_placed));
			m_placed.transform.SetParent(parent, false);

			return m_placed.AddComponent<StaticStateMachine>();
		}

		// Any static call boots the host; the field then holds it.
		static StaticStateMachine Running()
		{
			_ = StaticStateMachine.Current;

			return (StaticStateMachine)InstanceField.GetValue(null);
		}

		static IEnumerator RemoveRunningHost()
		{
			Object.Destroy(Running().gameObject);

			yield return null;
		}

		#endregion
	};
};
