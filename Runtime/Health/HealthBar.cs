using UnityEngine;


namespace hoZer
{
	[RequireComponent(typeof(MeshRenderer))]
	sealed public class HealthBar : MonoBehaviour
	{
		[Tooltip("Width and height of the bar in world units")]
		public Attribute<Vector2> Size = new(new Vector2(0.8f, 0.1f));

		[Tooltip("Height of the bar's centre above this object's origin, up the screen the way billboarded sprites stand, in world units")]
		public Attribute<float> Lift = new(1.1f);

		public Health Health => health;

		#region Private Functionality

		static readonly int FillId = Shader.PropertyToID("_Fill");
		static readonly int FillColorId = Shader.PropertyToID("_FillColor");
		static readonly int BackColorId = Shader.PropertyToID("_BackColor");
		static readonly int SizeId = Shader.PropertyToID("_Size");
		static readonly int LiftId = Shader.PropertyToID("_Lift");

		MaterialPropertyBlock block;

		void OnEnable()
		{
			if (health != null)
				health.Changed += Draw;

			Size.Changed += Draw;
			Lift.Changed += Draw;
			Draw();
		}

		void OnDisable()
		{
			if (health != null)
				health.Changed -= Draw;

			Size.Changed -= Draw;
			Lift.Changed -= Draw;
		}

		void Draw(Health _) => Draw();

		void Draw()
		{
			if (health == null
			    || !TryGetComponent(out MeshRenderer meshRenderer))
				return;

			block ??= new();

			meshRenderer.GetPropertyBlock(block);
			block.SetFloat(FillId, health.Fraction);
			block.SetColor(FillColorId, fill);
			block.SetColor(BackColorId, back);
			block.SetVector(SizeId, Size.Value);
			block.SetFloat(LiftId, Lift.Value);
			meshRenderer.SetPropertyBlock(block);
		}

#if UNITY_EDITOR
		void OnValidate()
		{
			if (health != null
			    && TryGetComponent(out MeshRenderer _))
				Draw();
		}
#endif

		[SerializeField, Tooltip("The health this bar shows")]
		Health health;

		[SerializeField, Tooltip("Colour of the part of the bar that is left")]
		Color fill = new(0.2f, 0.85f, 0.25f, 1f);

		[SerializeField, Tooltip("Colour of the part of the bar that is lost")]
		Color back = new(0.1f, 0.1f, 0.1f, 0.8f);

		#endregion
	};
};
