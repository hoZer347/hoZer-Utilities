using System;
using System.Collections.Generic;
using UnityEngine;
#if FISHNET_PRESENT && STATIC_STATEMACHINE_NET
using StaticStateMachineBase = hoZer.NetStateMachine;
#else
using StaticStateMachineBase = hoZer.StateMachine;
#endif


namespace hoZer
{
	/// <summary>Boots itself into a DontDestroyOnLoad host: one placed in a scene, else the <c>Resources/StaticStateMachine</c> prefab if one exists. Drive it through its static members: <c>StaticStateMachine.Push&lt;St_Loading&gt;()</c>.</summary>
	// Define STATIC_STATEMACHINE_NET alongside FishNet to swap the base to NetStateMachine.
	// Its states go straight into Assets/States, not the Assets/States/<machine> other package machines get.
	[StateScriptFolder("Assets/States")]
	sealed public partial class StaticStateMachine : StaticStateMachineBase
	{
		#region Host

		/// <summary>Resources path of the host prefab. Any Resources folder will do.</summary>
		public const string ResourcePath = nameof(StaticStateMachine);

		const string NoHostMessage    = "StaticStateMachine only has a host in play mode.";
		const string DontDestroyScene = "DontDestroyOnLoad";

		static StaticStateMachine _instance;

		// The live host: one already in a scene, else spawned on demand so a call before the boot hook still works. Null outside play mode.
		static StaticStateMachine Instance
		{
			get
			{
				// Never spawn a host outside play mode: it would litter the open scene.
				if (_instance == null
				    && Application.isPlaying)
				{
					StaticStateMachine placed = FindAnyObjectByType<StaticStateMachine>();

					Adopt(placed != null ? placed : Spawn());
				};

				return _instance;
			}
		}

		static StaticStateMachine Spawn()
		{
			GameObject prefab = Resources.Load<GameObject>(ResourcePath);

			GameObject host = prefab != null
				? Instantiate(prefab)
				: new GameObject(nameof(StaticStateMachine));

			// Instantiate tacks "(Clone)" on, and this object is found by name often enough.
			host.name = nameof(StaticStateMachine);

			StaticStateMachine machine = host.GetComponent<StaticStateMachine>();

			// A prefab that has lost (or never had) the component still boots.
			return machine != null ? machine : host.AddComponent<StaticStateMachine>();
		}

		// Makes machine the host and carries it across scene loads, whether it was spawned or placed in a scene.
		static void Adopt(StaticStateMachine machine)
		{
			_instance = machine;

			GameObject host = machine.gameObject;

			// DontDestroyOnLoad only keeps root objects.
			if (host.transform.parent != null)
				host.transform.SetParent(null, true);

			if (host.scene.name != DontDestroyScene)
				DontDestroyOnLoad(host);

#if FISHNET_PRESENT && STATIC_STATEMACHINE_NET
			if (host.GetComponent<FishNet.Object.NetworkObject>() == null)
				host.AddComponent<FishNet.Object.NetworkObject>();
#endif
		}

		// A scene-placed host takes over when there is none yet; any later one, such as the same scene loading again, stands down before it starts.
		void Awake()
		{
			if (_instance == null)
			{
				Adopt(this);

				return;
			};

			if (_instance == this)
				return;

			gameObject.SetActive(false);
			Destroy(gameObject);
		}

		/// <summary>Runs once the host exists, before any scene Awake; the host's start state is applied after, in Start. A host placed in the first scene is adopted rather than a second one spawned.</summary>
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

		// Unity's null check, so a destroyed host reads as none.
		static IStateMachine Running => Instance != null ? Instance : null;

		static IStateMachine Host => Running ?? throw new InvalidOperationException(NoHostMessage);

		#endregion

		#region Static API

		/// <summary>The running state, or null with no host.</summary>
		static public new State Current => Running?.Current;

		static public new _State SetState<_State>() where _State : State, new() => Host.SetState<_State>();
		static public new _State SetState<_State>(_State state) where _State : State => Host.SetState(state);
		static public new State[] SetParallel(params State[] states) => Host.SetParallel(states);
		static public new State[] SetParallel(IEnumerable<State> states) => Host.SetParallel(states);
		static public new _State Push<_State>() where _State : State, new() => Host.Push<_State>();
		static public new _State Push<_State>(_State state) where _State : State => Host.Push(state);
		static public new _State PushFirst<_State>() where _State : State, new() => Host.PushFirst<_State>();
		static public new _State PushFirst<_State>(_State state) where _State : State => Host.PushFirst(state);
		static public new State[] PushParallel(params State[] states) => Host.PushParallel(states);
		static public new State[] PushParallel(IEnumerable<State> states) => Host.PushParallel(states);
		static public (_State1, _State2) PushParallel<_State1, _State2>() where _State1 : State, new() where _State2 : State, new() => Host.PushParallel<_State1, _State2>();
		static public (_State1, _State2, _State3) PushParallel<_State1, _State2, _State3>() where _State1 : State, new() where _State2 : State, new() where _State3 : State, new() => Host.PushParallel<_State1, _State2, _State3>();
		static public (_State1, _State2, _State3, _State4) PushParallel<_State1, _State2, _State3, _State4>() where _State1 : State, new() where _State2 : State, new() where _State3 : State, new() where _State4 : State, new() => Host.PushParallel<_State1, _State2, _State3, _State4>();
		static public (_State1, State) PushParallel<_State1>(State passed1) where _State1 : State, new() => Host.PushParallel<_State1>(passed1);
		static public (_State1, State, State) PushParallel<_State1>(State passed1, State passed2) where _State1 : State, new() => Host.PushParallel<_State1>(passed1, passed2);
		static public (_State1, State, State, State) PushParallel<_State1>(State passed1, State passed2, State passed3) where _State1 : State, new() => Host.PushParallel<_State1>(passed1, passed2, passed3);
		static public (_State1, _State2, State) PushParallel<_State1, _State2>(State passed1) where _State1 : State, new() where _State2 : State, new() => Host.PushParallel<_State1, _State2>(passed1);
		static public (_State1, _State2, State, State) PushParallel<_State1, _State2>(State passed1, State passed2) where _State1 : State, new() where _State2 : State, new() => Host.PushParallel<_State1, _State2>(passed1, passed2);
		static public (_State1, _State2, _State3, State) PushParallel<_State1, _State2, _State3>(State passed1) where _State1 : State, new() where _State2 : State, new() where _State3 : State, new() => Host.PushParallel<_State1, _State2, _State3>(passed1);
		static public new State[] PushParallelFirst(params State[] states) => Host.PushParallelFirst(states);
		static public new State[] PushParallelFirst(IEnumerable<State> states) => Host.PushParallelFirst(states);
		static public new _State AddParallel<_State>() where _State : State, new() => Host.AddParallel<_State>();
		static public new _State AddParallel<_State>(_State state) where _State : State => Host.AddParallel(state);
		static public new State Proceed() => Host.Proceed();
		static public new void Clear() => Host.Clear();
		static public new void Disable() => Host.Disable();
		static public new void Enable() => Host.Enable();

		#endregion
	};
};
