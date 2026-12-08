using System;
using UnityEngine;


namespace hoZer
{
	[Serializable]
	public struct FacingClips
	{
		public float Speed => speed;
		public Vector4 Rows => new(down, left, right, up);

		public FacingClips(
			int down,
			int left,
			int right,
			int up,
			float speed)
		{
			this.down = down;
			this.left = left;
			this.right = right;
			this.up = up;
			this.speed = speed;
		}

		public int Row(Facing facing) => facing switch
		{
			Facing.Left => left,
			Facing.Right => right,
			Facing.Up => up,
			_ => down
		};

		#region Private Functionality

		[SerializeField, Min(0), Tooltip("Sheet row played facing the camera")]
		int down;

		[SerializeField, Min(0), Tooltip("Sheet row played facing the camera's left")]
		int left;

		[SerializeField, Min(0), Tooltip("Sheet row played facing the camera's right")]
		int right;

		[SerializeField, Min(0), Tooltip("Sheet row played facing away from the camera")]
		int up;

		[SerializeField, Min(0f), Tooltip("Frames per second these rows play at")]
		float speed;

		#endregion
	};
};
