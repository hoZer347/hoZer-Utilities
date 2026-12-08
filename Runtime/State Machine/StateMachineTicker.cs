using System;
using System.Collections.Generic;
using UnityEngine;


namespace hoZer
{
	sealed internal class StateMachineTicker : MonoBehaviour
	{
		static public void Register(StateMachine machine)
		{
			if (!Application.isPlaying)
				return;

			if (instance == null)
			{
				GameObject host = new(nameof(StateMachineTicker));

				host.hideFlags = HideFlags.HideInHierarchy | HideFlags.HideInInspector;
				DontDestroyOnLoad(host);
				instance = host.AddComponent<StateMachineTicker>();
			};

			instance.machines.Add(machine);
		}

		#region Private Functionality

		enum Phase
		{
			Update,
			Physics,
			Late,
		};

		static StateMachineTicker instance;

		readonly List<StateMachine> machines = new();

		bool stale;

		void Update() => Drive(Phase.Update);

		void FixedUpdate() => Drive(Phase.Physics);

		void LateUpdate() => Drive(Phase.Late);

		void OnDestroy()
		{
			if (instance == this)
				instance = null;
		}

		void Drive(Phase phase)
		{
			int count = machines.Count;

			for (int i = 0; i < count; i++)
			{
				StateMachine machine = machines[i];

				if (machine == null)
				{
					stale = true;

					continue;
				};

				if (!machine.isActiveAndEnabled)
					continue;

				try
				{
					switch (phase)
					{
						case Phase.Update:
							machine.Pump();
							break;
						case Phase.Physics:
							machine.PumpPhysics();
							break;
						default:
							machine.PumpLate();
							break;
					};
				}
				catch (Exception exception)
				{
					Debug.LogException(exception, machine);
				};
			};

			if (stale)
			{
				stale = false;
				machines.RemoveAll(static machine => machine == null);
			};
		}

		#endregion
	};
};
