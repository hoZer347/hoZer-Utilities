using System;
using UnityEngine;


namespace hoZer
{
	/// <summary>Tuning for one movement style: how fast it goes and how hard it accelerates.</summary>
	[Serializable]
	public struct Gait
	{
		[SerializeField] float maxSpeed;
		[SerializeField] float acceleration;

		public float MaxSpeed => maxSpeed;
		public float Acceleration => acceleration;
	};
};
