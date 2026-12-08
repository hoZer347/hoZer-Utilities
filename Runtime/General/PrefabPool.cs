using System.Collections.Generic;
using UnityEngine;


namespace hoZer
{
	sealed public class PrefabPool
	{
		public int Idle => idle.Count;
		public int Live => live.Count;

		public PrefabPool(
			GameObject prefab,
			Transform parent = null)
		{
			this.prefab = prefab;
			this.parent = parent;
		}

		public GameObject Take(
			Vector3 position,
			Quaternion rotation)
		{
			GameObject instance = TakeIdle();

			if (instance == null)
			{
				instance = Object.Instantiate(prefab, position, rotation);
				Seat(instance);
				members[instance] = instance.GetComponentsInChildren<IPoolable>(true);
				live.Add(instance);

				return instance;
			};

			Unseat(instance.transform);
			instance.transform.SetPositionAndRotation(position, rotation);
			Seat(instance);
			live.Add(instance);
			instance.SetActive(true);

			IPoolable[] poolables = members[instance];

			for (int i = 0; i < poolables.Length; i++)
				poolables[i].OnTaken();

			return instance;
		}

		public bool Return(GameObject instance)
		{
			if (instance == null
			    || !live.Remove(instance))
				return false;

			IPoolable[] poolables = members[instance];

			for (int i = 0; i < poolables.Length; i++)
				poolables[i].OnReturned();

			instance.SetActive(false);
			Seat(instance);
			idle.Push(instance);

			return true;
		}

		public void Clear()
		{
			foreach (GameObject instance in live)
				Discard(instance);

			while (idle.Count > 0)
				Discard(idle.Pop());

			live.Clear();
			members.Clear();
		}

		#region Private Functionality

		readonly GameObject prefab;
		readonly Transform parent;
		readonly Stack<GameObject> idle = new();
		readonly HashSet<GameObject> live = new();
		readonly Dictionary<GameObject, IPoolable[]> members = new();

		GameObject TakeIdle()
		{
			while (idle.Count > 0)
			{
				GameObject instance = idle.Pop();

				if (instance != null)
					return instance;
			};

			return null;
		}

		void Seat(GameObject instance)
		{
			const bool KeepWorldPose = true;

			if (parent != null
			    && instance.transform.parent != parent)
				instance.transform.SetParent(parent, KeepWorldPose);
		}

		void Unseat(Transform seated)
		{
			const bool KeepWorldPose = false;

			if (parent == null
			    || (seated.parent == parent
			        && seated.lossyScale == prefab.transform.localScale))
				return;

			seated.SetParent(null, KeepWorldPose);
			seated.localScale = prefab.transform.localScale;
		}

		static void Discard(GameObject instance)
		{
			if (instance == null)
				return;

			if (Application.isPlaying)
				Object.Destroy(instance);
			else
				Object.DestroyImmediate(instance);
		}

		#endregion
	};
};
