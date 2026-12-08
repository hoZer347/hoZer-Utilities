using System;
using UnityEngine;


namespace hoZer.Dialogue
{
	[Serializable]
	public class St_Dg_StreamRichText : State<DialogueManager>
	{
		[SerializeField] public string text;

		public override void OnUpdate()
		{
			base.OnUpdate();

			Focus.Lay(text);

			Proceed();
		}
	};
};
