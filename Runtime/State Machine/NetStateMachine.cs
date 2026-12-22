#if FISHNET_PRESENT
using FishNet.Object;
using UnityEngine;
using UnityEngine.Serialization;
#if UNITY_EDITOR
using System;
using System.Reflection;
#endif


namespace hoZer
{
	abstract public class NetStateMachine<_Focus> : NetStateMachine
		where _Focus : NetStateMachine<_Focus>, new()
	{ };

	/// <summary>NetworkBehaviour twin of <see cref="StateMachine"/>; both forward to one <see cref="StateMachineCore"/>.</summary>
	abstract public class NetStateMachine : NetworkBehaviour, IStateMachine, IStateMachineCoreOwner, ISerializationCallbackReceiver
	{
		[SerializeField, FormerlySerializedAs("m_startState")] StateReference _startState;

		[SerializeField, HideInInspector] StateFieldStore _stateFields = new();

#if UNITY_EDITOR
		/// <summary>Keep low or zero unless debugging.</summary>
		[SerializeField, FormerlySerializedAs("m_maxSavedStates")] int maxSavedStates = 0;
#endif

		StateMachineCore _core;

		protected StateMachineCore Core => _core ??= new StateMachineCore(this);

		StateMachineCore IStateMachineCoreOwner.Core => Core;

		public State Current => Core.Current;

		/// <summary>Optional hook to stand networking up in a scene that has none. The game assigns it; must be idempotent.</summary>
		public static System.Action EnsureNetworking;

		bool _begun;

		/// <summary>Gates the pump; override to run it only on the owning instance. Defaults true.</summary>
		protected virtual bool PumpActive => true;

		void ISerializationCallbackReceiver.OnBeforeSerialize() => _stateFields.Capture(this);

		void ISerializationCallbackReceiver.OnAfterDeserialize() => _stateFields.Restore(this);

		#region IStateMachine forwarding

		public _State SetState<_State>() where _State : State, new() => Core.SetState<_State>();
		public _State SetState<_State>(_State state) where _State : State => Core.SetState(state);
		public _State Push<_State>() where _State : State, new() => Core.Push<_State>();
		public _State Push<_State>(_State state) where _State : State => Core.Push(state);
		public _State PushFirst<_State>() where _State : State, new() => Core.PushFirst<_State>();
		public _State PushFirst<_State>(_State state) where _State : State => Core.PushFirst(state);
		public _State AddParallel<_State>() where _State : State, new() => Core.AddParallel<_State>();
		public _State AddParallel<_State>(_State state) where _State : State => Core.AddParallel(state);
		public State Proceed() => Core.Proceed();
		public void Clear() => Core.Clear();
		public void Disable() => Core.Disable();
		public void Enable() => Core.Enable();

		#endregion

		protected virtual void OnStart() { }

		protected virtual void OnUpdate() { }

		protected virtual void OnPhysics() { }

		protected virtual void OnLateUpdate() { }

		protected virtual void OnGizmos() { }

		protected void Start()
		{
#if UNITY_EDITOR
			Core.MaxSavedStates = maxSavedStates;
#endif
			// Stands up a NetworkManager in a bare scene; a no-op when one exists or no hook is registered.
			EnsureNetworking?.Invoke();

			OnStart();
			TryBegin();
		}

		// Deferred from Start because ownership (PumpActive) is often not known yet.
		void TryBegin()
		{
			if (_begun || !PumpActive)
				return;

			_begun = true;
			Core.Begin(_startState?.Create());
		}

		protected void Update()
		{
			if (!PumpActive)
				return;

			TryBegin();
			OnUpdate();
			Core.Tick(Time.deltaTime);
		}

		protected void FixedUpdate()
		{
			if (!PumpActive)
				return;

			OnPhysics();
			Core.Physics();
		}

		protected void LateUpdate()
		{
			if (!PumpActive)
				return;

			OnLateUpdate();
			Core.Late();
		}

		protected void OnDrawGizmos()
		{
			OnGizmos();
			Core.Gizmos();
		}

#if UNITY_EDITOR
		/// <summary>Editor hook used by the inspector's "Flush State History" button.</summary>
		public string FlushStateHistory() => Core.FlushStateHistory();

		/// <summary>Editor hook used by the State Machine Monitor to read the queue and history.</summary>
		public StateMachineCore Inspect => Core;
#endif
	};
};
#endif // FISHNET_PRESENT
