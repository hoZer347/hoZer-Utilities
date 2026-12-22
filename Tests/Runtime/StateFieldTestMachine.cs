using System.Collections.Generic;
using UnityEngine;


namespace hoZer
{
	sealed public class StateFieldTestMachine : StateMachine<StateFieldTestMachine>
	{
		[SerializeField] State<StateFieldTestMachine> typed;

		public State Plain;
		public List<State> Listed = new();

		[SerializeReference] public State Referenced;

		public State<StateFieldTestMachine> Typed
		{
			get => typed;
			set => typed = value;
		}
	};
};
