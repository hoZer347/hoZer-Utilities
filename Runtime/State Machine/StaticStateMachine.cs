using System;
using UnityEngine;
#if FISHNET_PRESENT && STATIC_STATEMACHINE_NET
using StaticStateMachineBase = hoZer.NetStateMachine;
#else
using StaticStateMachineBase = hoZer.StateMachine;
#endif


namespace hoZer
{
	/// <summary>Boots itself into a DontDestroyOnLoad host, from the <c>Resources/StaticStateMachine</c> prefab if one exists.</summary>
	// Define STATIC_STATEMACHINE_NET alongside FishNet to swap the base to NetStateMachine.
	// Its own script lives in the package, so <New> would otherwise scaffold states in there.
	[StateScriptFolder("Assets/States")]
	sealed public partial class StaticStateMachine : StaticStateMachineBase
	{
		/// <summary>Resources path of the host prefab. Any Resources folder will do.</summary>
		public const string ResourcePath = nameof(StaticStateMachine);

		static StaticStateMachine _instance;

		/// <summary>The live host, created on demand so a call before the boot hook still works.</summary>
		static public StaticStateMachine Instance
		{
			get
			{
				// Never spawn a host outside play mode: it would litter the open scene.
				if (_instance == null
				    && Application.isPlaying)
				{
					GameObject prefab = Resources.Load<GameObject>(ResourcePath);

					GameObject host = prefab != null
						? Instantiate(prefab)
						: new GameObject(nameof(StaticStateMachine));

					// Instantiate tacks "(Clone)" on, and this object is found by name often enough.
					host.name = nameof(StaticStateMachine);

					DontDestroyOnLoad(host);

#if FISHNET_PRESENT && STATIC_STATEMACHINE_NET
					if (host.GetComponent<FishNet.Object.NetworkObject>() == null)
						host.AddComponent<FishNet.Object.NetworkObject>();
#endif

					_instance = host.GetComponent<StaticStateMachine>();

					// A prefab that has lost (or never had) the component still boots.
					if (_instance == null)
						_instance = host.AddComponent<StaticStateMachine>();
				};

				return _instance;
			}
		}

		/// <summary>Runs once the host exists, before any scene Awake; the prefab's start state is applied after, in Start.</summary>
		static public Action OnBoot;

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
		static void Boot()
		{
			_ = Instance;

			OnBoot?.Invoke();
		}

		void OnDestroy()
		{
			if (_instance == this)
				_instance = null;
		}
	};
};
