using System;
using UnityEngine;
using UnityEngine.Serialization;


namespace hoZer
{
	/// <summary>A serializable reference to a State, configured inline in the inspector and cloned fresh at runtime.</summary>
	[Serializable]
	public class StateReference
	{
		// The configured template. The property drawer swaps its concrete type.
		[SerializeReference, FormerlySerializedAs("m_state")] private State _state;

		public Type StateType => _state?.GetType();

		bool handedOut;

		public State Create()
		{
			if (_state == null)
				return null;

			if (!handedOut)
			{
				handedOut = true;

				return _state;
			};

			State copy = (State)Activator.CreateInstance(_state.GetType());
			JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(_state), copy);

			return copy;
		}
	};
};
