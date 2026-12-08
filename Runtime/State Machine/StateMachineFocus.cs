namespace hoZer
{
	/// <summary>
	/// Self-typed <see cref="StateMachine"/>, so <c>State&lt;_Focus&gt;.Focus</c> resolves to the
	/// concrete machine. It lives in its own file because Godot's source generator maps one
	/// node class per script and rejects two same-named classes sharing a file.
	/// </summary>
	abstract public partial class StateMachine<_Focus> : StateMachine
		where _Focus : StateMachine<_Focus>, new()
	{ };
};
