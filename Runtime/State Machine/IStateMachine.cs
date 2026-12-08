using System.Collections.Generic;
using UnityEngine;


namespace hoZer
{
	/// <summary>
	/// The base-agnostic surface a <see cref="State"/> drives its owner through, so a
	/// single State hierarchy can run on any machine base (MonoBehaviour, NetworkBehaviour,
	/// ...). Both <see cref="StateMachine"/> and its generated networked twin implement
	/// this, which is what lets <c>State&lt;_Focus&gt;.Focus</c> resolve to either one.
	/// </summary>
	public interface IStateMachine
	{
		GameObject gameObject { get; }
		State Current { get; }

		_State SetState<_State>() where _State : State, new();
		_State SetState<_State>(_State state) where _State : State;
		State[] SetParallel(params State[] states);
		State[] SetParallel(IEnumerable<State> states);
		_State Push<_State>() where _State : State, new();
		_State Push<_State>(_State state) where _State : State;
		_State PushFirst<_State>() where _State : State, new();
		_State PushFirst<_State>(_State state) where _State : State;
		State[] PushParallel(params State[] states);
		State[] PushParallel(IEnumerable<State> states);
		State[] PushParallelFirst(params State[] states);
		State[] PushParallelFirst(IEnumerable<State> states);
		_State AddParallel<_State>() where _State : State, new();
		_State AddParallel<_State>(_State state) where _State : State;
		State Proceed();
		void Clear();
		void Disable();
		void Enable();

#if UNITY_EDITOR
		/// <summary>Editor hook used by the inspector's "Flush State History" button.</summary>
		string FlushStateHistory();
		/// <summary>The pump itself, so the monitor window can read one machine's queue and history.</summary>
		StateMachineCore Inspect { get; }

#endif
	};
};
