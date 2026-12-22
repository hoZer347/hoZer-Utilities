using System;


namespace hoZer
{
	[Serializable]
	sealed public class St_Test_FieldState : State<StateFieldTestMachine>
	{
		public int Value;
	};
};
