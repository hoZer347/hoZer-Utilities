Shader "hoZer/Health Bar"
{
	Properties
	{
		[PerRendererData] _Fill ("Fill (0..1)", Float) = 1
		[PerRendererData] _FillColor ("Fill Colour", Color) = (0.2, 0.85, 0.25, 1)
		[PerRendererData] _BackColor ("Back Colour", Color) = (0.1, 0.1, 0.1, 0.8)
		[PerRendererData] _Size ("Size (world units)", Vector) = (0.8, 0.1, 0, 0)
		[PerRendererData] _Lift ("Lift (world units)", Float) = 1.1
	}

	SubShader
	{
		Tags
		{
			"Queue" = "Transparent+10"
			"RenderType" = "Transparent"
			"DisableBatching" = "True"
			"IgnoreProjector" = "True"
			"PreviewType" = "Plane"
		}

		Cull Off
		Lighting Off
		ZWrite Off
		Blend SrcAlpha OneMinusSrcAlpha

		Pass
		{
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#pragma multi_compile_instancing
			#include "UnityCG.cginc"

			struct appdata
			{
				float4 vertex : POSITION;
				float2 uv : TEXCOORD0;
				UNITY_VERTEX_INPUT_INSTANCE_ID
			};

			struct v2f
			{
				float4 pos : SV_POSITION;
				float2 uv : TEXCOORD0;
				UNITY_VERTEX_INPUT_INSTANCE_ID
				UNITY_VERTEX_OUTPUT_STEREO
			};

			UNITY_INSTANCING_BUFFER_START(Props)
				UNITY_DEFINE_INSTANCED_PROP(float, _Fill)
				UNITY_DEFINE_INSTANCED_PROP(fixed4, _FillColor)
				UNITY_DEFINE_INSTANCED_PROP(fixed4, _BackColor)
				UNITY_DEFINE_INSTANCED_PROP(float4, _Size)
				UNITY_DEFINE_INSTANCED_PROP(float, _Lift)
			UNITY_INSTANCING_BUFFER_END(Props)

			v2f vert (appdata v)
			{
				v2f o;

				UNITY_SETUP_INSTANCE_ID(v);
				UNITY_TRANSFER_INSTANCE_ID(v, o);
				UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

				float3 pivot = UnityObjectToViewPos(float3(0.0, 0.0, 0.0)) + float3(0.0, UNITY_ACCESS_INSTANCED_PROP(Props, _Lift), 0.0);
				float2 corner = v.vertex.xy * UNITY_ACCESS_INSTANCED_PROP(Props, _Size).xy;

				o.pos = mul(UNITY_MATRIX_P, float4(pivot + float3(corner, 0.0), 1.0));
				o.uv = v.uv;

				return o;
			}

			fixed4 frag (v2f i) : SV_Target
			{
				UNITY_SETUP_INSTANCE_ID(i);

				return i.uv.x < UNITY_ACCESS_INSTANCED_PROP(Props, _Fill)
					? UNITY_ACCESS_INSTANCED_PROP(Props, _FillColor)
					: UNITY_ACCESS_INSTANCED_PROP(Props, _BackColor);
			}
			ENDCG
		}
	}
}
