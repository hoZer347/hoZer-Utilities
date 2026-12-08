using System;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Events;


namespace hoZer
{
	[Serializable]
	public class Tr_UnityEvent : AttributeTrigger
	{
		[SerializeField, FormerlySerializedAs("m_onInvalidate")] UnityEvent onInvalidate;

		Tr_UnityEvent() { }
		public Tr_UnityEvent(UnityEvent onInvalidate) { this.onInvalidate = onInvalidate; }

		public override void Execute() => onInvalidate?.Invoke();
	};

	[Serializable]
	public class Tr_Invalidate : AttributeTrigger
	{
		[SerializeReference] AttributeBase target;

		Tr_Invalidate() { }
		public Tr_Invalidate(AttributeBase target) { this.target = target; }

		public override void Execute() => target?.Invalidate();
	};

	[Serializable]
	public class Tr_Log : AttributeTrigger
	{
		[SerializeField, FormerlySerializedAs("m_label")] string label;

		Tr_Log() { }
		public Tr_Log(string label) { this.label = label; }

		public override void Execute() => Debug.Log($"[Attribute] {label} invalidated");
	};
};
