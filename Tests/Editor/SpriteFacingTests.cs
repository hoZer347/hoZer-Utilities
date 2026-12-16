using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;


namespace hoZer
{
	sealed public class SpriteFacingTests
	{
		[TearDown]
		public void TearDown()
		{
			foreach (GameObject made in created)
				if (made != null)
					Object.DestroyImmediate(made);

			created.Clear();
		}

		[Test]
		public void FacingOfMapsEachHeadingWithTheCameraLookingAlongZ()
		{
			AssertCardinals(Vector3.forward);
		}

		[Test]
		public void FacingOfMapsEachHeadingWithTheCameraTiltedDown()
		{
			AssertCardinals(new Vector3(0f, -1f, 1f));
		}

		[Test]
		public void FacingOfAZeroHeadingIsDown() => Assert.AreEqual(Facing.Down, St_SpriteFacing.FacingOf(Vector3.zero, Vector3.forward));

		[Test]
		public void FacingOfFollowsACameraTurnedNinetyDegrees()
		{
			Assert.AreEqual(Facing.Up, St_SpriteFacing.FacingOf(Vector3.right, Vector3.right));
			Assert.AreEqual(Facing.Right, St_SpriteFacing.FacingOf(Vector3.back, Vector3.right));
			Assert.AreEqual(Facing.Down, St_SpriteFacing.FacingOf(Vector3.left, Vector3.right));
			Assert.AreEqual(Facing.Left, St_SpriteFacing.FacingOf(Vector3.forward, Vector3.right));
		}

		[Test]
		public void FacingOfSendsEqualMagnitudesToUpOrDown()
		{
			Assert.AreEqual(Facing.Up, St_SpriteFacing.FacingOf(new Vector3(1f, 0f, 1f), Vector3.forward));
			Assert.AreEqual(Facing.Up, St_SpriteFacing.FacingOf(new Vector3(-1f, 0f, 1f), Vector3.forward));
			Assert.AreEqual(Facing.Down, St_SpriteFacing.FacingOf(new Vector3(1f, 0f, -1f), Vector3.forward));
			Assert.AreEqual(Facing.Down, St_SpriteFacing.FacingOf(new Vector3(-1f, 0f, -1f), Vector3.forward));
		}

		[Test]
		public void FacingClipsRowReturnsEachRow()
		{
			FacingClips clips = new(10, 11, 12, 13, 5f);

			Assert.AreEqual(10, clips.Row(Facing.Down));
			Assert.AreEqual(11, clips.Row(Facing.Left));
			Assert.AreEqual(12, clips.Row(Facing.Right));
			Assert.AreEqual(13, clips.Row(Facing.Up));
		}

		[Test]
		public void FacingClipsSpeedIsTheConstructedSpeed() => Assert.AreEqual(5f, new FacingClips(0, 1, 2, 3, 5f).Speed);

		[Test]
		public void RigStartsIdleOnTheDownRowAtThreeFps()
		{
			St_SpriteFacing rig = NewRig();

			Assert.IsInstanceOf<St_Sf_Idle>(rig.Current);
			Assert.AreEqual(IdleDown, SpritesOf(rig).Clip);
			Assert.AreEqual(IdleSpeed, SpritesOf(rig).AnimationSpeed);
		}

		[Test]
		public void RigWalksTheRowOfEachDirection()
		{
			AssertWalk(Vector3.forward, WalkUp);
			AssertWalk(Vector3.back, WalkDown);
			AssertWalk(Vector3.right, WalkRight);
			AssertWalk(Vector3.left, WalkLeft);
		}

		[Test]
		public void RigAStopShorterThanTheDelayStaysWalking()
		{
			St_SpriteFacing rig = NewRig();

			Step(rig, Vector3.left * WalkStep);
			Step(rig, Vector3.zero, rig.StopDelay * 0.5f);

			Assert.IsInstanceOf<St_Sf_Walk>(rig.Current);
		}

		[Test]
		public void RigAStopLongerThanTheDelayGoesIdleOnTheLastFacing()
		{
			St_SpriteFacing rig = NewRig();

			Step(rig, Vector3.left * WalkStep);
			Step(rig, Vector3.zero, rig.StopDelay * 2f);

			Assert.IsInstanceOf<St_Sf_Idle>(rig.Current);
			Assert.AreEqual(IdleLeft, SpritesOf(rig).Clip);
			Assert.AreEqual(IdleSpeed, SpritesOf(rig).AnimationSpeed);
		}

		[Test]
		public void RigFlipsTheIdleRowWhenTheCameraTurnsAround()
		{
			St_SpriteFacing rig = NewRig();

			Step(rig, Vector3.left * WalkStep);
			Step(rig, Vector3.zero, rig.StopDelay * 2f);

			Assert.AreEqual(IdleLeft, SpritesOf(rig).Clip);

			camera.transform.rotation = Quaternion.Euler(HalfTurn.x, HalfTurn.y, HalfTurn.z) * camera.transform.rotation;
			Step(rig, Vector3.zero);

			Assert.AreEqual(IdleRight, SpritesOf(rig).Clip);
		}

		[Test]
		public void RigIgnoresVerticalMovement()
		{
			St_SpriteFacing rig = NewRig();

			Step(rig, Vector3.up * WalkStep);

			Assert.IsInstanceOf<St_Sf_Idle>(rig.Current);
			Assert.AreEqual(0f, rig.Speed);
		}

		[Test]
		public void RigKeepsItsFacingThroughATurnSmallerThanTheTurnAngle()
		{
			St_SpriteFacing rig = NewRig();

			Step(rig, Quaternion.Euler(0f, -ShallowTurn, 0f) * Vector3.right * WalkStep);
			Step(rig, Quaternion.Euler(0f, -SteepTurn, 0f) * Vector3.right * WalkStep);

			Assert.AreEqual(Facing.Right, rig.Facing);
			Assert.AreEqual(WalkRight, SpritesOf(rig).Clip);
		}

		[Test]
		public void RigTurnsWithATurnPastTheTurnAngle()
		{
			St_SpriteFacing rig = NewRig();

			Step(rig, Vector3.right * WalkStep);
			Step(rig, Vector3.forward * WalkStep);

			Assert.AreEqual(WalkUp, SpritesOf(rig).Clip);
		}

		[Test]
		public void RigBetweenStandingAndWalkingSpeedKeepsWalking()
		{
			St_SpriteFacing rig = NewRig();

			Step(rig, Vector3.left * WalkStep);

			for (int step = 0; step < CreepSteps; step++)
				Step(rig, Vector3.left * CreepStep);

			Assert.IsInstanceOf<St_Sf_Walk>(rig.Current);
		}

		[Test]
		public void ShowHandsTheHeadingAndRowsToTheShader()
		{
			St_SpriteFacing rig = NewRig();
			MaterialPropertyBlock block = new();

			Step(rig, Vector3.left * WalkStep);
			rig.GetComponent<MeshRenderer>().GetPropertyBlock(block);

			Assert.AreEqual(new Vector4(-1f, 0f, 0f, 1f), block.GetVector(FacingProperty));
			Assert.AreEqual(new Vector4(WalkDown, WalkLeft, WalkRight, WalkUp), block.GetVector(FacingRowsProperty));
		}

		[Test]
		public void ShowWithTheSameSpeedTwiceKeepsTheAnimationSpeed()
		{
			St_SpriteFacing rig = NewRig();

			rig.Show(rig.Walk);
			rig.Show(rig.Walk);

			Assert.AreEqual(WalkSpeed, SpritesOf(rig).AnimationSpeed);
		}

		#region Private Functionality

		const int IdleDown = 0;
		const int IdleLeft = 1;
		const int IdleRight = 2;
		const int WalkDown = 4;
		const int WalkLeft = 5;
		const int WalkRight = 6;
		const int WalkUp = 7;
		const float IdleSpeed = 3f;
		const float WalkSpeed = 8f;
		const float Tick = 0.1f;
		const float WalkStep = 0.1f;
		const float CreepStep = 0.015f;
		const int CreepSteps = 4;
		const float ShallowTurn = 40f;
		const float SteepTurn = 50f;
		const string FacingProperty = "_Facing";
		const string FacingRowsProperty = "_FacingRows";
		const string MainCameraTag = "MainCamera";
		const string StartStateField = "_startState._state";
		const string ViewField = "view";
		static readonly Vector3 HalfTurn = new(0f, 180f, 0f);

		readonly List<GameObject> created = new();
		Camera camera;

		static void AssertCardinals(Vector3 viewForward)
		{
			Assert.AreEqual(Facing.Up, St_SpriteFacing.FacingOf(Vector3.forward, viewForward));
			Assert.AreEqual(Facing.Down, St_SpriteFacing.FacingOf(Vector3.back, viewForward));
			Assert.AreEqual(Facing.Right, St_SpriteFacing.FacingOf(Vector3.right, viewForward));
			Assert.AreEqual(Facing.Left, St_SpriteFacing.FacingOf(Vector3.left, viewForward));
		}

		static SpriteManager SpritesOf(St_SpriteFacing rig) => rig.GetComponent<SpriteManager>();

		static void Step(
			St_SpriteFacing rig,
			Vector3 move,
			float deltaTime = Tick)
		{
			rig.transform.position += move;

			if (rig.Current is St_Sf_Walk walking)
				walking.Tick(deltaTime);
			else
				((St_Sf_Idle)rig.Current).Tick(deltaTime);
		}

		void AssertWalk(
			Vector3 direction,
			int row)
		{
			St_SpriteFacing rig = NewRig();

			Step(rig, direction * WalkStep);

			Assert.IsInstanceOf<St_Sf_Walk>(rig.Current);
			Assert.AreEqual(row, SpritesOf(rig).Clip);
			Assert.AreEqual(WalkSpeed, SpritesOf(rig).AnimationSpeed);
		}

		St_SpriteFacing NewRig()
		{
			if (camera == null)
			{
				camera = new GameObject(nameof(Camera)).AddComponent<Camera>();
				camera.tag = MainCameraTag;
				camera.transform.position = new Vector3(0f, 10f, -10f);
				camera.transform.LookAt(Vector3.zero);
				created.Add(camera.gameObject);
			};

			GameObject body = new(nameof(St_SpriteFacing));
			St_SpriteFacing rig = body.AddComponent<St_SpriteFacing>();
			SerializedObject fields = new(rig);

			created.Add(body);
			fields.FindProperty(StartStateField).managedReferenceValue = new St_Sf_Idle();
			fields.FindProperty(ViewField).objectReferenceValue = camera;
			fields.ApplyModifiedPropertiesWithoutUndo();
			typeof(StateMachineBase).GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(rig, null);

			return rig;
		}

		#endregion
	};
};
