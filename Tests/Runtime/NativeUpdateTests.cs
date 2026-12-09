using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;


namespace hoZer
{
	sealed public class NativeUpdateTests
	{
		const string TickerName = "StateMachineTicker";
		const int FramesToRun = 3;

		GameObject m_host;

		[TearDown]
		public void TearDown()
		{
			if (m_host != null)
				Object.Destroy(m_host);
		}

		[UnityTest]
		public IEnumerator StatesTickThroughTheMachinesOwnMessages()
		{
			Sm_Test_Native machine = Spawn();
			St_Test_Count state = machine.SetState(new St_Test_Count());

			yield return RunFrames();

			Assert.Greater(state.Updates, 0, "Update");
			Assert.Greater(state.Physics, 0, "FixedUpdate");
			Assert.Greater(state.Lates, 0, "LateUpdate");
			Assert.Greater(machine.Updates, 0, "OnUpdate");
			Assert.Greater(machine.Physics, 0, "OnPhysics");
			Assert.Greater(machine.Lates, 0, "OnLateUpdate");
		}

		[UnityTest]
		public IEnumerator NoHiddenTickerObjectIsCreated()
		{
			Sm_Test_Native machine = Spawn();
			machine.SetState(new St_Test_Count());

			yield return RunFrames();

			bool ticker = Resources.FindObjectsOfTypeAll<GameObject>()
				.Any(static gameObject => gameObject.name == TickerName);

			Assert.IsFalse(ticker);
		}

		[UnityTest]
		public IEnumerator ADisabledComponentDoesNotTick()
		{
			Sm_Test_Native machine = Spawn();
			St_Test_Count state = machine.SetState(new St_Test_Count());

			yield return null;

			machine.enabled = false;
			int updates = state.Updates;
			int physics = state.Physics;
			int lates = state.Lates;
			int hooks = machine.Updates;

			yield return RunFrames();

			Assert.AreEqual(updates, state.Updates, "Update");
			Assert.AreEqual(physics, state.Physics, "FixedUpdate");
			Assert.AreEqual(lates, state.Lates, "LateUpdate");
			Assert.AreEqual(hooks, machine.Updates, "OnUpdate");
		}

		[UnityTest]
		public IEnumerator DisableStopsStatesAndEnableResumesThem()
		{
			Sm_Test_Native machine = Spawn();
			St_Test_Count state = machine.SetState(new St_Test_Count());

			yield return null;

			machine.Disable();
			int updates = state.Updates;

			yield return RunFrames();

			Assert.AreEqual(updates, state.Updates, "ticked while disabled");

			machine.Enable();

			yield return RunFrames();

			Assert.Greater(state.Updates, updates, "did not resume");
		}

		[UnityTest]
		public IEnumerator TheStaticMachineTicksThroughItsOwnMessages()
		{
			St_Test_Count state = StaticStateMachine.Instance.SetState(new St_Test_Count());

			yield return RunFrames();

			Assert.Greater(state.Updates, 0, "Update");
			Assert.Greater(state.Physics, 0, "FixedUpdate");
			Assert.Greater(state.Lates, 0, "LateUpdate");

			StaticStateMachine.Instance.Clear();
			StaticStateMachine.Instance.Proceed();
		}

		Sm_Test_Native Spawn()
		{
			m_host = new GameObject(nameof(Sm_Test_Native));

			return m_host.AddComponent<Sm_Test_Native>();
		}

		static IEnumerator RunFrames()
		{
			for (int frame = 0; frame < FramesToRun; frame++)
			{
				yield return new WaitForFixedUpdate();
				yield return null;
			};
		}
	};
};
