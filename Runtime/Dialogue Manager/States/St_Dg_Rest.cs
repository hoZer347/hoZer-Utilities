using System;


namespace hoZer.Dialogue
{
	/// <summary>A caption's last state: it never proceeds, so [Hide] and Finished never come. Nothing may wait on Finished after one.</summary>
	[Serializable]
	public sealed class St_Dg_Rest : State<DialogueManager>
	{
	};
};
