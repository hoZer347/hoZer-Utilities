using System;
using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;


namespace hoZer
{
	public class ComponentsOnTopTests
	{
		const int BelowTransform = 1;
		const int BelowFirst = 2;
		const int FramesToWait = 10;

		GameObject host;

		[SetUp]
		public void SetUp()
		{
			host = new("ComponentsOnTop");
			Undo.RegisterCreatedObjectUndo(host, "Create host");
			host.AddComponent<BoxCollider>();
			host.AddComponent<AudioSource>();
			Undo.IncrementCurrentGroup();
		}

		[TearDown]
		public void TearDown()
		{
			UnityEngine.Object.DestroyImmediate(host);
		}

		[Test]
		public void MoveToTopPutsTheComponentUnderTransform()
		{
			var light = host.AddComponent<Light>();

			ComponentsOnTop.MoveToTop(light);

			Assert.AreSame(light, host.GetComponents<Component>()[BelowTransform]);
		}

		[UnityTest]
		public IEnumerator AnEditorAddedComponentGoesUnderTransform()
		{
			var light = ObjectFactory.AddComponent<Light>(host);

			yield return WaitForTop(light);

			Assert.AreSame(light, host.GetComponents<Component>()[BelowTransform]);
		}

		[UnityTest]
		public IEnumerator ARequiredComponentGoesAboveTheOldOnesToo()
		{
			var hinge = ObjectFactory.AddComponent<HingeJoint>(host);

			yield return WaitForTop(hinge);

			var components = host.GetComponents<Component>();

			Assert.IsInstanceOf<HingeJoint>(components[BelowTransform]);
			Assert.IsInstanceOf<Rigidbody>(components[BelowFirst]);
		}

		[UnityTest]
		public IEnumerator OneUndoRemovesTheAddedComponent()
		{
			var light = ObjectFactory.AddComponent<Light>(host);

			yield return WaitForTop(light);

			Undo.PerformUndo();

			var types = Array.ConvertAll(host.GetComponents<Component>(), component => component.GetType());

			CollectionAssert.AreEqual(new[] { typeof(Transform), typeof(BoxCollider), typeof(AudioSource) }, types);
		}

		#region Private Functionality

		IEnumerator WaitForTop(Component component)
		{
			for (var frame = 0; frame < FramesToWait && host.GetComponents<Component>()[BelowTransform] != component; ++frame)
				yield return null;
		}

		#endregion
	};
};
