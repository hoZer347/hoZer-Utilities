using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Serialization;


namespace hoZer
{
	// One pump shared by StateMachine and NetStateMachine; C# cannot inherit a type parameter.
	public sealed class StateMachineCore
	{
		readonly IStateMachine _owner;

		public StateMachineCore(IStateMachine owner) => _owner = owner;

		State current;
		public State Current => current;

		State disabledState = null;

		bool disabled;

		State running;

		State exiting;

		float elapsedTime = 0f;

		List<State> _stateQueue = new();

		public void Begin(State startState)
		{
			if (startState != null)
				SetState(startState);
		}

		public void Tick(float deltaTime)
		{
			elapsedTime += deltaTime;
			Run(static state => state.OnUpdate());
		}

		public void Physics() => Run(static state => state.OnPhysics());

		public void Late() => Run(static state => state.OnLateUpdate());

		public void Gizmos() => Run(static state => state.OnGizmos());

		public _State SetState<_State>()
			where _State : State, new()
		{
			var state = new _State();

			PushFirst(state);
			Proceed();

			return state;
		}

		public _State SetState<_State>(_State state)
			where _State : State
		{
			PushFirst(state);
			Proceed();
			return state;
		}

		public State[] SetParallel(params State[] states)
		{
			var ret = PushParallel(states);

			Proceed();

			return ret;
		}

		public State[] SetParallel(IEnumerable<State> states)
		{
			var ret = PushParallel(states);

			Proceed();

			return ret;
		}

		/// <summary>Appends a state to the end of the queue, so it runs last.</summary>
		public _State Push<_State>()
			where _State : State, new()
		{
			_stateQueue.Add(new _State());

			return _stateQueue.Last() as _State;
		}

		/// <summary>Appends a state to the end of the queue, so it runs last.</summary>
		public _State Push<_State>(_State state)
			where _State : State
		{
			_stateQueue.Add(state);

			return _stateQueue.Last() as _State;
		}

		/// <summary>Inserts a state at the front of the queue, so it runs next.</summary>
		public _State PushFirst<_State>()
			where _State : State, new()
		{
			_stateQueue.Insert(0, new _State());

			return _stateQueue.First() as _State;
		}

		/// <summary>Inserts a state at the front of the queue, so it runs next.</summary>
		public _State PushFirst<_State>(_State state)
			where _State : State
		{
			_stateQueue.Insert(0, state);

			return _stateQueue.First() as _State;
		}

		public State[] PushParallel(params State[] states)
		{
			_stateQueue.Add(new St_Parallel()
			{
				SubStates = new(states),
			});

			return states;
		}

		public State[] PushParallel(IEnumerable<State> states)
		{
			_stateQueue.Add(new St_Parallel()
			{
				SubStates = new(states),
			});

			return states.ToArray();
		}

		public State[] PushParallelFirst(params State[] states)
		{
			_stateQueue.Insert(0, new St_Parallel()
			{
				SubStates = new(states),
			});

			return states;
		}

		public State[] PushParallelFirst(IEnumerable<State> states)
		{
			_stateQueue.Insert(0, new St_Parallel()
			{
				SubStates = new(states),
			});

			return states.ToArray();
		}

		public _State AddParallel<_State>()
			where _State : State, new()
				=> AddParallel(new _State());

		public _State AddParallel<_State>(_State state)
			where _State : State
		{
			Bind(state);

			ref State host = ref disabled ? ref disabledState : ref current;

			if (host == null)
			{
				host = state;
				state.OnEnter(null);

				return state;
			};

			if (host is not St_Parallel parallel)
			{
				parallel = new St_Parallel()
				{
					SubStates = new() { host },
				};

				Bind(parallel);

				if (running == host)
					parallel.Adopt(host);

				host = parallel;
			};

			parallel.Add(state);

			return state;
		}

		public State Proceed()
		{
			if (exiting != null)
				return Head();

			if (current is St_Parallel parallel
			    && parallel.Detach() is State finished)
			{
				Exit(finished, null);

				if (parallel.SubStates.Count > 0)
					return Head();
			};

			State previousState = current;

			if (previousState != null)
				Exit(previousState, Head());

			if (_stateQueue.Count == 0)
			{
				current = null;

				return null;
			};

			State entering = _stateQueue[0];

			_stateQueue.RemoveAt(0);

#if UNITY_EDITOR
			_stateStack.Enqueue((elapsedTime, entering));

			if (_stateStack.Count > MaxSavedStates)
				_stateStack.Dequeue();
#endif

			current = entering;
			Bind(entering);

			if (entering is St_Parallel enteringParallel)
				foreach (var state in enteringParallel.SubStates)
					Bind(state);

			State caller = running;

			running = entering;
			entering.OnEnter(previousState);
			Release(entering, caller);

			return Head();
		}

		State Head() => _stateQueue.Count > 0 ? _stateQueue[0] : null;

		void Exit(
			State state,
			State nextState)
		{
			State outer = exiting;

			exiting = state;

			try
			{
				state.OnExit(nextState);
			}
			finally
			{
				exiting = outer;
			};
		}

		public void Clear() => _stateQueue.Clear();

		public void Disable()
		{
			disabledState = current;
			current = null;
			disabled = true;
		}

		public void Enable()
		{
			current = disabledState;
			disabled = false;
		}

		void Bind(State state)
		{
			state.gameObject = _owner.gameObject;
			state.stateMachine = _owner;
		}

		void Run(Action<State> callback)
		{
			if (current == null)
				return;

			State target = current;
			State caller = running;

			running = target;
			callback(target);
			Release(target, caller);
		}

		void Release(
			State target,
			State caller)
		{
			running = caller;
			(current as St_Parallel)?.Release(target);
			(disabledState as St_Parallel)?.Release(target);
		}

		/// <summary>Does not Proceed until every Sub-State has; each exits as it calls Proceed, not all at once.</summary>
		sealed class St_Parallel : State
		{
			[SerializeField, FormerlySerializedAs("m_subStates"), HideInInspector] List<State> _subStates = new();

			/// <summary>Set via an object initializer: States take no constructors.</summary>
			public List<State> SubStates
			{
				get => _subStates;
				set => _subStates = value;
			}

			State _active;

			public void Adopt(State state) => _active = state;

			public void Release(State state)
			{
				if (_active == state)
					_active = null;
			}

			public void Add(State state)
			{
				State caller = _active;

				_subStates.Add(state);
				_active = state;
				state.OnEnter(null);
				_active = caller;
			}

			public State Detach()
			{
				if (_active == null
				    || !_subStates.Remove(_active))
					return null;

				State finished = _active;
				_active = null;

				return finished;
			}

			public override void OnEnter(State lastState)
			{
				foreach (var state in _subStates.ToArray())
				{
					_active = state;
					state?.OnEnter(lastState);
					_active = null;
				};
			}

			public override void OnUpdate() => Each(Phase.Update);

			public override void OnPhysics() => Each(Phase.Physics);

			public override void OnLateUpdate() => Each(Phase.Late);

			enum Phase
			{
				Update,
				Physics,
				Late,
			};

			void Each(Phase phase)
			{
				int end = _subStates.Count;
				int index = 0;

				while (index < end
				       && index < _subStates.Count)
				{
					State state = _subStates[index];

					_active = state;

					switch (phase)
					{
						case Phase.Update:
							state?.OnUpdate();
							break;
						case Phase.Physics:
							state?.OnPhysics();
							break;
						default:
							state?.OnLateUpdate();
							break;
					};

					_active = null;

					if (index < _subStates.Count
					    && _subStates[index] == state)
						index++;
					else
						end--;
				};
			}

			public override void OnExit(State nextState)
			{
				foreach (var state in _subStates.ToArray())
					state?.OnExit(nextState);
			}
		};

#if UNITY_EDITOR
		/// <summary>States waiting to run, next first. The current state is not among them.</summary>
		public IReadOnlyList<State> Queued => _stateQueue;

		/// <summary>Entered states with the time they were entered, oldest first. Empty unless MaxSavedStates is above zero.</summary>
		public IReadOnlyCollection<(float Time, State State)> History => _stateStack;

		public bool IsDisabled => disabledState != null && current == null;

		public float ElapsedTime => elapsedTime;

		/// <summary>What a parallel state is running at once, or null for an ordinary state.</summary>
		static public IReadOnlyList<State> SubStatesOf(State state) => (state as St_Parallel)?.SubStates;
#endif

#if UNITY_EDITOR
		/// <summary>How many past states to keep. Keep low or zero unless debugging.</summary>
		public int MaxSavedStates { get; set; } = 0;

		Queue<(float, State)> _stateStack = new();

		/// <summary>Serializes the recorded states, oldest first, and clears the history.</summary>
		public string FlushStateHistory()
		{
			System.Text.StringBuilder builder = new();

			while (_stateStack.Count > 0)
			{
				(float time, State state) = _stateStack.Dequeue();

				if (state == null)
					continue;

				builder.AppendLine($"[{time:0.000}] {state.GetType().Name}: {JsonUtility.ToJson(state)}");
			};

			return builder.ToString();
		}
#endif
	};
};
