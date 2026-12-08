using System;
using UnityEngine;


namespace hoZer
{
	public struct Duration
	{
		/// <summary>Resets the clock. A negative duration becomes zero.</summary>
		public void Reset(float newDuration = -1f)
		{
			if (newDuration < 0f)
				startingDuration = 0f;
			else startingDuration = newDuration;

			current = 0f;
		}

		/// <summary>Ticks by deltaTime; true once past the duration.</summary>
		public bool Tick()
		{
			current += Time.deltaTime;

			return current > startingDuration;
		}

		/// <summary>The same tick at a multiple of real time: 2 runs the clock twice as fast.</summary>
		public bool Tick(float scale)
		{
			current += Time.deltaTime * scale;

			return current > startingDuration;
		}

		/// <summary>How far through, clamped 0..1. A zero-length duration reports 1.</summary>
		public float Progress => startingDuration <= 0f ? 1f : Mathf.Clamp01(current / startingDuration);

		public float StartingDuration => startingDuration;

		public Duration(float duration)
		{
			startingDuration = duration;
			current = 0f;
		}

		float startingDuration;
		float current;
	};
};
