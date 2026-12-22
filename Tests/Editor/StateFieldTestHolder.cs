using System.Collections.Generic;
using UnityEngine;


namespace hoZer
{
	sealed public class StateFieldTestHolder : ScriptableObject
	{
		[SerializeReference] public State<StateFieldTestMachine> Typed;
		[SerializeReference] public State Plain;
		[SerializeReference] public List<State> Listed = new();
	};
};
