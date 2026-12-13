using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;


namespace hoZer
{
	/// <summary>Every global uniform declared in its shader includes, pushed with <c>Shader.SetGlobal*</c> in edit mode and play mode. The list comes from the includes: add <c>float _Foo = 3;</c> to one and <c>_Foo</c> appears here. Boots from <c>Resources/GlobalShaderSettings</c>.</summary>
	sealed public class GlobalShaderSettings : ScriptableObject
	{
		/// <summary>Resources path of the asset. Any Resources folder will do.</summary>
		public const string ResourcePath = nameof(GlobalShaderSettings);

		[SerializeField] List<Object>       m_sources = new();
		[SerializeField] List<ShaderGlobal> m_globals = new();

		/// <summary>The include assets (.cginc, .hlsl) the globals are read from.</summary>
		public IReadOnlyList<Object> Sources => m_sources;

		public IReadOnlyList<ShaderGlobal> Globals => m_globals;

		public void SetSources(IEnumerable<Object> sources)
		{
			m_sources = sources.ToList();
		}

		public void SetGlobals(IEnumerable<ShaderGlobal> globals)
		{
			m_globals = globals.ToList();
		}

		/// <summary>The global named <paramref name="name"/>, or null.</summary>
		public ShaderGlobal Find(string name)
		{
			return m_globals.FirstOrDefault(global => global.Name == name);
		}

		/// <summary>Pushes every global.</summary>
		public void Apply()
		{
			foreach (ShaderGlobal global in m_globals)
				global.Apply();
		}

		void OnEnable() => Apply();

		void OnValidate() => Apply();

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
		static void Boot()
		{
			GlobalShaderSettings settings = Resources.Load<GlobalShaderSettings>(ResourcePath);

			if (settings != null)
				settings.Apply();
		}
	};
};
