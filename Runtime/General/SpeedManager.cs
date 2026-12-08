using UnityEngine;


namespace hoZer
{
	public class SpeedManager
	{
		Vector3 _velocity;
		public Vector3 Velocity => _velocity;
		public float Speed => _velocity.magnitude;

		public void Reset() => _velocity = Vector3.zero;

		public void ApplyAcceleration(
			Transform transform,
			Vector3 direction,
			Gait gait)
		{
			Vector3 target = Vector3.ClampMagnitude(
				direction,
				1f)
				* gait.MaxSpeed;

			_velocity = Vector3.MoveTowards(
				_velocity,
				target,
				gait.Acceleration
				* Time.deltaTime);

			Move(transform);
		}

		public void ApplyFriction(
			Transform transform,
			float friction)
		{
			_velocity = Vector3.MoveTowards(
				_velocity,
				Vector3.zero,
				friction
				* Time.deltaTime);

			Move(transform);
		}

		void Move(Transform transform)
			=> transform.Translate(
				_velocity
				* Time.deltaTime,
				Space.World);
	};
};
