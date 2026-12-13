using System;
using UnityEngine;


namespace hoZer
{
	/// <summary>How a global is set on the GPU.</summary>
	public enum ShaderGlobalType
	{
		Float,
		Integer,
		Vector,
	};

	/// <summary>One global uniform declared in a shader include, and the value pushed for it.</summary>
	[Serializable]
	sealed public class ShaderGlobal
	{
		[SerializeField] string           m_name;
		[SerializeField] ShaderGlobalType m_type;
		[SerializeField] int              m_components;
		[SerializeField] Vector4          m_default;
		[SerializeField] Vector4          m_value;

		/// <summary>The uniform's name in the shader, such as <c>_PixelSize</c>.</summary>
		public string Name => m_name;

		public ShaderGlobalType Type => m_type;

		/// <summary>1 for <see cref="ShaderGlobalType.Float"/> and <see cref="ShaderGlobalType.Integer"/>, 2 to 4 for a vector.</summary>
		public int Components => m_components;

		/// <summary>The include's initialiser, zero when it has none.</summary>
		public Vector4 Default => m_default;

		public Vector4 Value
		{
			get => m_value;
			set => m_value = value;
		}

		public ShaderGlobal(
			string name,
			ShaderGlobalType type,
			int components,
			Vector4 defaultValue)
		{
			m_name       = name;
			m_type       = type;
			m_components = components;
			m_default    = defaultValue;
			m_value      = defaultValue;
		}

		/// <summary>Pushes <see cref="Value"/> to every shader.</summary>
		public void Apply()
		{
			switch (m_type)
			{
				case ShaderGlobalType.Float:
					Shader.SetGlobalFloat(m_name, m_value.x);
					break;

				case ShaderGlobalType.Integer:
					Shader.SetGlobalInteger(m_name, Mathf.RoundToInt(m_value.x));
					break;

				case ShaderGlobalType.Vector:
					Shader.SetGlobalVector(m_name, m_value);
					break;
			};
		}
	};
};
