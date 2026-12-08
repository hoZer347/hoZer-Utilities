using System.Collections.Generic;
using UnityEngine;


namespace hoZer
{
	sealed public class ParallelTestMachine : IStateMachine
	{
		public ParallelTestMachine(GameObject owner)
		{
			gameObject = owner;
			Inspect = new StateMachineCore(this);
		}

		public GameObject gameObject { get; }

		public StateMachineCore Inspect { get; }

		public State Current => Inspect.Current;

		public _State SetState<_State>() where _State : State, new() => Inspect.SetState<_State>();
		public _State SetState<_State>(_State state) where _State : State => Inspect.SetState(state);
		public State[] SetParallel(params State[] states) => Inspect.SetParallel(states);
		public State[] SetParallel(IEnumerable<State> states) => Inspect.SetParallel(states);
		public _State Push<_State>() where _State : State, new() => Inspect.Push<_State>();
		public _State Push<_State>(_State state) where _State : State => Inspect.Push(state);
		public _State PushFirst<_State>() where _State : State, new() => Inspect.PushFirst<_State>();
		public _State PushFirst<_State>(_State state) where _State : State => Inspect.PushFirst(state);
		public State[] PushParallel(params State[] states) => Inspect.PushParallel(states);
		public State[] PushParallel(IEnumerable<State> states) => Inspect.PushParallel(states);
		public State[] PushParallelFirst(params State[] states) => Inspect.PushParallelFirst(states);
		public State[] PushParallelFirst(IEnumerable<State> states) => Inspect.PushParallelFirst(states);
		public _State AddParallel<_State>() where _State : State, new() => Inspect.AddParallel<_State>();
		public _State AddParallel<_State>(_State state) where _State : State => Inspect.AddParallel(state);
		public State Proceed() => Inspect.Proceed();
		public void Clear() => Inspect.Clear();
		public void Disable() => Inspect.Disable();
		public void Enable() => Inspect.Enable();
		public string FlushStateHistory() => Inspect.FlushStateHistory();
	};
};
