using UnityEngine;


namespace hoZer
{
	[RequireComponent(typeof(SpriteManager))]
	public sealed class St_SpriteFacing : StateMachine<St_SpriteFacing>
	{
		public Facing Facing
		{
			get
			{
				Camera current = View;

				return FacingOf(heading, current != null ? current.transform.forward + current.transform.up : Vector3.forward);
			}
		}

		public float Speed { get; private set; }
		public bool Fast => Speed >= walkSpeed;
		public bool Still => Speed < Mathf.Min(standSpeed, walkSpeed);
		public float StopDelay => stopDelay;
		public FacingClips Idle => idle;
		public FacingClips Walk => walk;

		public static Facing FacingOf(
			Vector3 heading,
			Vector3 viewForward)
		{
			Vector3 forward = new Vector3(viewForward.x, 0f, viewForward.z).normalized;
			Vector3 right = new(forward.z, 0f, -forward.x);
			float across = Vector3.Dot(heading, right);
			float along = Vector3.Dot(heading, forward);

			if (across == 0f
			    && along == 0f)
				return Facing.Down;

			if (Mathf.Abs(across) > Mathf.Abs(along))
				return across > 0f ? Facing.Right : Facing.Left;

			return along > 0f ? Facing.Up : Facing.Down;
		}

		public void Sense(float deltaTime)
		{
			Vector3 now = transform.position;
			Vector3 moved = new(now.x - last.x, 0f, now.z - last.z);

			last = now;
			Speed = deltaTime > 0f ? moved.magnitude / deltaTime : 0f;

			if (Fast
			    && Turned(moved))
				heading = moved.normalized;
		}

		public void Show(FacingClips clips)
		{
			if (Sprites.AnimationSpeed != clips.Speed)
				Sprites.AnimationSpeed = clips.Speed;

			Sprites.Clip = clips.Row(Facing);
			Sprites.Face(heading, clips.Rows);
		}

		public void Restart()
		{
			last = transform.position;
			heading = Vector3.zero;
			Speed = 0f;
			SetState<St_Sf_Idle>();
		}

		protected override void OnStart() => last = transform.position;

		#region Private Functionality

		const string MainCameraTag = "MainCamera";

		static Camera shared;

		static Camera Shared
		{
			get
			{
				if (shared == null
				    || !shared.isActiveAndEnabled
				    || !shared.CompareTag(MainCameraTag))
					shared = Camera.main;

				return shared;
			}
		}

		SpriteManager sprites;
		Vector3 last;
		Vector3 heading;

		SpriteManager Sprites => sprites ??= GetComponent<SpriteManager>();
		Camera View => view != null ? view : Shared;

		bool Turned(Vector3 moved)
			=> heading == Vector3.zero
			   || Vector3.Angle(heading, moved) > turnAngle;

		[SerializeField, Tooltip("Camera the facing is judged against, or none for the main camera")]
		Camera view;

		[SerializeField, Tooltip("Rows played while standing")]
		FacingClips idle = new(0, 1, 2, 3, 3f);

		[SerializeField, Tooltip("Rows played while walking")]
		FacingClips walk = new(4, 5, 6, 7, 8f);

		[SerializeField, Min(0f), Tooltip("Flat speed, in units per second, at or above which the sprite walks")]
		float walkSpeed = 0.2f;

		[SerializeField, Min(0f), Tooltip("Flat speed, in units per second, below which a walking sprite starts counting towards standing. Kept under the walking speed so speed hovering near one threshold does not flicker")]
		float standSpeed = 0.1f;

		[SerializeField, Range(0f, 90f), Tooltip("Degrees the movement must turn from the current heading before the sprite turns with it, so a path along a diagonal does not flicker between facings")]
		float turnAngle = 30f;

		[SerializeField, Min(0f), Tooltip("Seconds spent below walking speed before the sprite stands, so a brief stop does not flicker")]
		float stopDelay = 0.15f;

		#endregion
	};
};
