using System.Collections.Generic;
using UnityEngine;


namespace hoZer
{
	[DisallowMultipleComponent]
	sealed public class St_StatusEffects : StateMachine<St_StatusEffects>, IPoolable
	{
		public IReadOnlyList<StatusEffect> Active => active;
		public Health Health => health != null ? health : health = GetComponent<Health>();

		public void Apply(StatusEffect effect)
		{
			if (effect == null)
				return;

			for (int i = 0; i < active.Count; i++)
				if (active[i].GetType() == effect.GetType())
				{
					active[i].Renew(effect);
					return;
				};

			if (Current == null)
				SetState<St_Se_Clear>();

			AddParallel(effect);
		}

		public _Effect Find<_Effect>()
			where _Effect : StatusEffect
		{
			for (int i = 0; i < active.Count; i++)
				if (active[i] is _Effect found)
					return found;

			return null;
		}

		public GameObject Show(GameObject prefab)
		{
			if (prefab == null)
				return null;

			if (!pools.TryGetValue(prefab, out PrefabPool pool))
				pools[prefab] = pool = new(prefab, transform);

			return pool.Take(transform.position, prefab.transform.rotation);
		}

		public void Hide(
			GameObject prefab,
			GameObject shown)
		{
			if (prefab != null
			    && shown != null
			    && pools.TryGetValue(prefab, out PrefabPool pool))
				pool.Return(shown);
		}

		public void OnTaken() => SetState<St_Se_Clear>();

		public void OnReturned() { }

		internal void Track(StatusEffect effect) => active.Add(effect);

		internal void Forget(StatusEffect effect) => active.Remove(effect);

		#region Private Functionality

		readonly List<StatusEffect> active = new();
		readonly Dictionary<GameObject, PrefabPool> pools = new();

		Health health;

		void OnDestroy()
		{
			foreach (PrefabPool pool in pools.Values)
				pool.Clear();
		}

		#endregion
	};
};
