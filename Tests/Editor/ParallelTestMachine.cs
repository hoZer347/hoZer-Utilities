using UnityEngine;


namespace hoZer
{
	sealed public class ParallelTestMachine : IStateMachine, IStateMachineCoreOwner
	{
		public ParallelTestMachine(GameObject owner)
		{
			gameObject = owner;
			Inspect = new StateMachineCore(this);
		}

		public GameObject gameObject { get; }

		public StateMachineCore Inspect { get; }

		StateMachineCore IStateMachineCoreOwner.Core => Inspect;

		public State Current => Inspect.Current;

		public _State SetState<_State>() where _State : State, new() => Inspect.SetState<_State>();
		public _State SetState<_State>(_State state) where _State : State => Inspect.SetState(state);
		public _State Push<_State>() where _State : State, new() => Inspect.Push<_State>();
		public _State Push<_State>(_State state) where _State : State => Inspect.Push(state);
		public _State PushFirst<_State>() where _State : State, new() => Inspect.PushFirst<_State>();
		public _State PushFirst<_State>(_State state) where _State : State => Inspect.PushFirst(state);
		public _State AddParallel<_State>() where _State : State, new() => Inspect.AddParallel<_State>();
		public _State AddParallel<_State>(_State state) where _State : State => Inspect.AddParallel(state);
		public State Proceed() => Inspect.Proceed();
		public void Clear() => Inspect.Clear();
		public void Disable() => Inspect.Disable();
		public void Enable() => Inspect.Enable();
		public string FlushStateHistory() => Inspect.FlushStateHistory();
	};
};
