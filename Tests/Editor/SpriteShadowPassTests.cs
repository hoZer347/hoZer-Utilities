using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;


namespace hoZer
{
	sealed public class SpriteShadowPassTests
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
		public void ATransparentShadowUsesAMaterialWithTheShadowPassDisabled()
		{
			SpriteManager sprite = NewSprite();

			Assert.IsFalse(PassEnabled(sprite));
		}

		[Test]
		public void AVisibleShadowSwitchesToAMaterialWithThePassEnabled()
		{
			SpriteManager sprite = NewSprite();

			sprite.ShadowColor = Visible;

			Assert.IsTrue(PassEnabled(sprite));
		}

		[Test]
		public void ClearingTheShadowSwitchesBackToTheDisabledMaterial()
		{
			SpriteManager sprite = NewSprite();

			sprite.ShadowColor = Visible;
			sprite.ShadowColor = new Color(0f, 0f, 0f, 0f);

			Assert.IsFalse(PassEnabled(sprite));
		}

		[Test]
		public void SpritesWithTheSameShadowStateShareOneMaterial()
		{
			SpriteManager first = NewSprite();
			SpriteManager second = NewSprite();

			Assert.AreSame(MaterialOf(first), MaterialOf(second));

			first.ShadowColor = Visible;
			second.ShadowColor = Visible;

			Assert.AreSame(MaterialOf(first), MaterialOf(second));
		}

		[Test]
		public void SpritesWithDifferentShadowStatesUseDifferentMaterials()
		{
			SpriteManager first = NewSprite();
			SpriteManager second = NewSprite();

			second.ShadowColor = Visible;

			Assert.AreNotSame(MaterialOf(first), MaterialOf(second));
		}

		[Test]
		public void TheDisabledMaterialSurvivesWhileAnySpriteStillUsesIt()
		{
			SpriteManager first = NewSprite();
			SpriteManager second = NewSprite();

			Object.DestroyImmediate(first.gameObject);

			Assert.IsTrue(MaterialOf(second) != null);
			Assert.IsFalse(PassEnabled(second));
		}

		[Test]
		public void ASpriteThatCanBeSavedKeepsItsMaterialInEditMode()
		{
			SpriteManager sprite = NewSprite(HideFlags.None);
			Material before = MaterialOf(sprite);

			sprite.ShadowColor = Visible;
			sprite.ShadowColor = new Color(0f, 0f, 0f, 0f);

			Assert.AreSame(before, MaterialOf(sprite));
			Assert.IsTrue(PassEnabled(sprite));
		}

		static readonly Color Visible = new(0f, 0f, 0f, 0.5f);

		readonly List<GameObject> created = new();

		SpriteManager NewSprite(HideFlags flags = HideFlags.DontSave)
		{
			GameObject made = new("Sprite") { hideFlags = flags };

			created.Add(made);

			return made.AddComponent<SpriteManager>();
		}

		static Material MaterialOf(SpriteManager sprite) => sprite.GetComponent<MeshRenderer>().sharedMaterial;

		static bool PassEnabled(SpriteManager sprite) => MaterialOf(sprite).GetShaderPassEnabled(SpriteManager.ShadowPassTag);
	};
};
