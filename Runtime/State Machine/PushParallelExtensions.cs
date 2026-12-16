namespace hoZer
{
	/// <summary>Type arguments are states to create, arguments states already made; the tuple holds the created ones first, in group order.</summary>
	static public class PushParallelExtensions
	{
		static public (_State1, _State2) PushParallel<_State1, _State2>(this IStateMachine machine)
			where _State1 : State, new()
			where _State2 : State, new()
		{
			(_State1, _State2) states = (new(), new());

			machine.PushParallel(
				states.Item1,
				states.Item2);

			return states;
		}

		static public (_State1, _State2, _State3) PushParallel<_State1, _State2, _State3>(this IStateMachine machine)
			where _State1 : State, new()
			where _State2 : State, new()
			where _State3 : State, new()
		{
			(_State1, _State2, _State3) states = (new(), new(), new());

			machine.PushParallel(
				states.Item1,
				states.Item2,
				states.Item3);

			return states;
		}

		static public (_State1, _State2, _State3, _State4) PushParallel<_State1, _State2, _State3, _State4>(this IStateMachine machine)
			where _State1 : State, new()
			where _State2 : State, new()
			where _State3 : State, new()
			where _State4 : State, new()
		{
			(_State1, _State2, _State3, _State4) states = (new(), new(), new(), new());

			machine.PushParallel(
				states.Item1,
				states.Item2,
				states.Item3,
				states.Item4);

			return states;
		}

		static public (_State1, State) PushParallel<_State1>(
			this IStateMachine machine,
			State passed1)
			where _State1 : State, new()
		{
			(_State1, State) states = (new(), passed1);

			machine.PushParallel(
				states.Item1,
				states.Item2);

			return states;
		}

		static public (_State1, State, State) PushParallel<_State1>(
			this IStateMachine machine,
			State passed1,
			State passed2)
			where _State1 : State, new()
		{
			(_State1, State, State) states = (new(), passed1, passed2);

			machine.PushParallel(
				states.Item1,
				states.Item2,
				states.Item3);

			return states;
		}

		static public (_State1, State, State, State) PushParallel<_State1>(
			this IStateMachine machine,
			State passed1,
			State passed2,
			State passed3)
			where _State1 : State, new()
		{
			(_State1, State, State, State) states = (new(), passed1, passed2, passed3);

			machine.PushParallel(
				states.Item1,
				states.Item2,
				states.Item3,
				states.Item4);

			return states;
		}

		static public (_State1, _State2, State) PushParallel<_State1, _State2>(
			this IStateMachine machine,
			State passed1)
			where _State1 : State, new()
			where _State2 : State, new()
		{
			(_State1, _State2, State) states = (new(), new(), passed1);

			machine.PushParallel(
				states.Item1,
				states.Item2,
				states.Item3);

			return states;
		}

		static public (_State1, _State2, State, State) PushParallel<_State1, _State2>(
			this IStateMachine machine,
			State passed1,
			State passed2)
			where _State1 : State, new()
			where _State2 : State, new()
		{
			(_State1, _State2, State, State) states = (new(), new(), passed1, passed2);

			machine.PushParallel(
				states.Item1,
				states.Item2,
				states.Item3,
				states.Item4);

			return states;
		}

		static public (_State1, _State2, _State3, State) PushParallel<_State1, _State2, _State3>(
			this IStateMachine machine,
			State passed1)
			where _State1 : State, new()
			where _State2 : State, new()
			where _State3 : State, new()
		{
			(_State1, _State2, _State3, State) states = (new(), new(), new(), passed1);

			machine.PushParallel(
				states.Item1,
				states.Item2,
				states.Item3,
				states.Item4);

			return states;
		}
	};
};
