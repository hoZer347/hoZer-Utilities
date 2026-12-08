// Unlit sprite-sheet shader. The animation runs entirely on the GPU.
//
// The quad is always a plain 0..1 UV rect; this shader picks which cell of the
// sheet that rect samples. Cell (0,0) is the TOP-LEFT of the sheet so that a
// clip index reads the same way the sheet looks in an image editor.
//
// The frame cursor comes from _Time.y, the one clock every draw in the frame
// shares, so any two sprites on the same rate march in lockstep for free, with
// no CPU tick and nothing to drift. _Anim.w offsets an individual sprite out of
// that lockstep when you want a crowd to look less like a chorus line.
//
// Every per-sprite property is instanced, so a whole army driven by
// MaterialPropertyBlocks still batches on one material.
//
// _Billboard turns the quad to face the camera in the vertex shader rather than
// on the transform: the sprite keeps its authored rotation of zero, nothing has
// to be re-aimed when the camera moves, and it costs no CPU at all.
//
// _Outline rings the silhouette: the sprite pass tests the neighbourhood of every
// transparent pixel, and draws the ring colour where a neighbour is ink. It costs no
// extra pass and no extra draw, and being measured in sheet pixels it holds its
// thickness however the sprite is scaled.
//
// The shadow is a second pass over the same silhouette, projected onto the
// ground the sprite stands on. It is drawn, never baked. Sheets that ship a
// shadow in the art have it standing upright with the billboard, which is the
// one thing a shadow must never do.
Shader "hoZer/Flipbook"
{
	Properties
	{
		[PerRendererData] _MainTex ("Sprite Sheet", 2D) = "white" {}
		[PerRendererData] _SheetSize ("Sheet Size (px)", Vector) = (256, 256, 0, 0)
		[PerRendererData] _CellSize ("Sprite Size (px)", Vector) = (32, 32, 0, 0)
		[PerRendererData] _Anim ("Anim (clip, length, fps, offset)", Vector) = (0, 1, 12, 0)
		[PerRendererData] _Play ("Play (loop, start time)", Vector) = (1, 0, 0, 0)
		[PerRendererData] _Flip ("Flip (x, y)", Vector) = (0, 0, 0, 0)
		[PerRendererData] _Facing ("Facing (heading x, heading z, unused, on)", Vector) = (0, 0, 0, 0)
		[PerRendererData] _FacingRows ("Facing Rows (down, left, right, up)", Vector) = (0, 0, 0, 0)
		[PerRendererData] _Quad ("Quad (middle xy, size zw)", Vector) = (0, 0, 1, 1)
		[PerRendererData] _Spin ("Spin (radians)", Float) = 0
		[PerRendererData] _ShadowColor ("Shadow Tint", Color) = (0, 0, 0, 0)
		[PerRendererData] _Outline ("Outline Tint", Color) = (0, 0, 0, 0)
		[PerRendererData] _OutlineWidth ("Outline Width (sheet px)", Float) = 0
		_ShadowLift ("Shadow Lift Off The Ground", Float) = 0.01
		[Toggle] _Billboard ("Face The Camera", Float) = 1
		_Color ("Tint", Color) = (1, 1, 1, 1)
		_Cutoff ("Alpha Cutoff", Range(0, 1)) = 0.01
	}

	SubShader
	{
		Tags
		{
			"Queue" = "Transparent"
			"RenderType" = "Transparent"

			// Every vertex here is built in object space: the quad's corners come from
			// _Quad, and the billboard places them around the object's own origin via
			// UnityObjectToViewPos(0). Dynamic batching bakes each transform into the
			// vertices and draws the lot with an identity object-to-world, which leaves
			// that origin at the world origin and ObjectScale reading 1, so a batched
			// sprite is drawn at the wrong size, in the wrong place.
			//
			// Whether Unity decides to batch changes with what else is on screen and how the
			// editor is rendering, so the symptom comes and goes: sprites that swell and
			// snap back when the game is paused.
			"DisableBatching" = "True"
			"IgnoreProjector" = "True"
			"PreviewType" = "Plane"
		}

		Cull Off
		Lighting Off
		ZWrite Off
		Blend SrcAlpha OneMinusSrcAlpha

		CGINCLUDE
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

		sampler2D _MainTex;
		float _Cutoff;
		float _Billboard;
		// Set globally, never on the material: a material property would take precedence
		// over the global and pin every scene to whatever the asset was last saved with.
		float4 _FlipbookSun;
		float _ShadowLift;

		UNITY_INSTANCING_BUFFER_START(Props)
			UNITY_DEFINE_INSTANCED_PROP(fixed4, _Color)
			UNITY_DEFINE_INSTANCED_PROP(float4, _SheetSize)
			UNITY_DEFINE_INSTANCED_PROP(float4, _CellSize)
			UNITY_DEFINE_INSTANCED_PROP(float4, _Anim)
			UNITY_DEFINE_INSTANCED_PROP(float4, _Play)
			UNITY_DEFINE_INSTANCED_PROP(float4, _Flip)
			UNITY_DEFINE_INSTANCED_PROP(float4, _Facing)
			UNITY_DEFINE_INSTANCED_PROP(float4, _FacingRows)
			UNITY_DEFINE_INSTANCED_PROP(float4, _Quad)
			UNITY_DEFINE_INSTANCED_PROP(float, _Spin)
			UNITY_DEFINE_INSTANCED_PROP(fixed4, _ShadowColor)
			UNITY_DEFINE_INSTANCED_PROP(fixed4, _Outline)
			UNITY_DEFINE_INSTANCED_PROP(float, _OutlineWidth)
		UNITY_INSTANCING_BUFFER_END(Props)

		/// Samples one cell at a coordinate local to it, 0..1 from its bottom-left.
		/// Anything outside the cell reads as empty rather than as the neighbouring
		/// frame, so a cell is never contaminated by the one next to it.
		fixed4 SampleCell(float2 local, float2 origin, float2 cell, float2 texel)
		{
			if (any(local < 0.0) || any(local > 1.0))
				return fixed4(0.0, 0.0, 0.0, 0.0);

			float2 uv = origin + local * cell;

			// Half-texel inset: without it bilinear filtering bleeds the
			// neighbouring frame in along the cell seams.
			uv = clamp(uv, origin + texel * 0.5, origin + cell - texel * 0.5);

			return tex2D(_MainTex, uv);
		}

		/// Frame cursor for this sprite, in [0, length).
		float CurrentFrame(float4 anim, float4 play)
		{
			float count = max(anim.y, 1.0);
			float fps = anim.z;

			if (fps <= 0.0 || count <= 1.0)
				return 0.0;

			// Looping clips ride the shared clock, so equal rates stay in phase
			// no matter when each sprite spawned. One-shots measure from their
			// own start time instead and park on the last frame.
			if (play.x > 0.5)
			{
				float elapsed = (_Time.y + anim.w) * fps;
				float frame = fmod(floor(elapsed), count);

				return frame < 0.0 ? frame + count : frame;
			}

			float shot = floor((_Time.y - play.y) * fps);

			return clamp(shot, 0.0, count - 1.0);
		}

		/// The clip row, or with _Facing on, the row facing the heading as this camera sees it.
		/// The view's flattened forward plus up keeps a direction for a camera looking straight
		/// down as well as one looking level.
		float ClipRow(float clip)
		{
			float4 facing = UNITY_ACCESS_INSTANCED_PROP(Props, _Facing);
			float2 forward = UNITY_MATRIX_V[1].xz - UNITY_MATRIX_V[2].xz;

			if (facing.w < 0.5
			    || dot(forward, forward) < 1e-8)
				return clip;

			forward = normalize(forward);

			float4 rows = UNITY_ACCESS_INSTANCED_PROP(Props, _FacingRows);
			float across = dot(facing.xy, float2(forward.y, -forward.x));
			float along = dot(facing.xy, forward);

			if (abs(across) > abs(along))
				return across > 0.0 ? rows.z : rows.y;

			return along > 0.0 ? rows.w : rows.x;
		}

		/// The sheet, untinted, at this point of the quad. Both passes read the same
		/// pixels: the shadow is the sprite's own silhouette on the frame it is
		/// currently showing, so it animates with it for free.
		fixed4 SampleSprite(float2 uv)
		{
			float4 anim = UNITY_ACCESS_INSTANCED_PROP(Props, _Anim);
			float4 play = UNITY_ACCESS_INSTANCED_PROP(Props, _Play);

			float2 sheet = max(UNITY_ACCESS_INSTANCED_PROP(Props, _SheetSize).xy, 1.0);
			float2 cell = max(UNITY_ACCESS_INSTANCED_PROP(Props, _CellSize).xy, 1.0) / sheet;
			float2 index = float2(CurrentFrame(anim, play), ClipRow(anim.x));
			float2 flip = saturate(UNITY_ACCESS_INSTANCED_PROP(Props, _Flip).xy);

			// Mirroring is a UV flip, so it pivots on the quad exactly the way
			// SpriteRenderer.flipX/flipY pivots on the sprite's centering point.
			float2 local = lerp(uv, 1.0 - uv, flip);

			// Row 0 sits at the top of the sheet, hence the 1 - (...) on Y.
			float2 origin = float2(index.x * cell.x, 1.0 - (index.y + 1.0) * cell.y);

			return SampleCell(local, origin, cell, 1.0 / sheet);
		}

		/// Where this vertex sits on the quad, in the sprite's own units.
		///
		/// The mesh is Unity's built-in quad, spanning -0.5..0.5 and shared by every
		/// sprite; _Quad stretches and shifts it into place. Generating a mesh per
		/// sprite instead writes an unserialisable reference into MeshFilter, which
		/// on a prefab instance is recorded as a null override and blanks the sprite
		/// every time Unity reapplies it.
		float2 QuadCorner(float2 vertex)
		{
			float4 quad = UNITY_ACCESS_INSTANCED_PROP(Props, _Quad);

			float2 corner = vertex * quad.zw + quad.xy;

			// Turned in the plane the sprite is drawn on, which for a billboard is the
			// screen. The object's own rotation is discarded below to square the quad to the
			// camera, so anything that needs to point somewhere (an arrow along its flight)
			// has to say so here instead.
			float spin = UNITY_ACCESS_INSTANCED_PROP(Props, _Spin);

			if (abs(spin) > 0.0001)
			{
				float s, c;
				sincos(spin, s, c);

				corner = float2(corner.x * c - corner.y * s, corner.x * s + corner.y * c);
			}

			return corner;
		}

		/// The transform's own scale on X and Y. Both the billboard and the ground
		/// projection throw the object's rotation away, and its scale goes with it
		/// unless it is put back by hand. The sprite's own Scale rides on _Quad and
		/// is already in the corner.
		float2 ObjectScale()
		{
			return float2(
				length(unity_ObjectToWorld._m00_m10_m20),
				length(unity_ObjectToWorld._m01_m11_m21));
		}

		/// The sprite's width axis in world space, flattened onto the ground so the
		/// shadow is exactly as wide as the sprite standing on it.
		float3 SpriteRight()
		{
			// Row 0 of the view matrix is the camera's right in world space.
			float3 right = _Billboard > 0.5
				? UNITY_MATRIX_V._m00_m01_m02
				: unity_ObjectToWorld._m00_m10_m20;

			right.y = 0.0;

			float len = length(right);

			return len > 0.0001 ? right / len : float3(1.0, 0.0, 0.0);
		}

		v2f vert (appdata v)
		{
			v2f o;

			UNITY_SETUP_INSTANCE_ID(v);
			UNITY_TRANSFER_INSTANCE_ID(v, o);
			UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

			float2 corner = QuadCorner(v.vertex.xy);

			if (_Billboard > 0.5)
			{
				// View space has the camera's own axes: X right, Y up, Z into the screen.
				// Placing the corners around the pivot's view position and skipping the
				// object rotation entirely is what squares the sprite to the camera, at any
				// pitch, since a plain Y-axis spin would still lie back under a tilted camera.
				//
				// The pivot is the sprite's feet (see SpriteManager's _Quad), so the sprite
				// tips about its ground contact and stays planted on its tile.
				float3 pivot = UnityObjectToViewPos(float3(0.0, 0.0, 0.0));

				o.pos = mul(UNITY_MATRIX_P, float4(pivot + float3(corner * ObjectScale(), 0.0), 1.0));
			}
			else o.pos = UnityObjectToClipPos(float4(corner, v.vertex.z, 1.0));

			o.uv = v.uv;

			return o;
		}

		/// The same quad, cast flat onto the ground the pivot stands on.
		///
		/// This is the real projection of a directional light, not a squash: a point at
		/// height y lands _ShadowDir.xz / -_ShadowDir.y further along the ground for
		/// every unit of that height, so the length and the lean of the shadow both
		/// come out of where the light is, and the feet, at y = 0, never move.
		v2f vertShadow (appdata v)
		{
			v2f o;

			UNITY_SETUP_INSTANCE_ID(v);
			UNITY_TRANSFER_INSTANCE_ID(v, o);
			UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

			if (UNITY_ACCESS_INSTANCED_PROP(Props, _ShadowColor).a <= 0.0)
			{
				o.pos = float4(0.0, 0.0, 0.0, 0.0);
				o.uv = float2(0.0, 0.0);

				return o;
			}

			float2 corner = QuadCorner(v.vertex.xy) * ObjectScale();
			float3 pivot = mul(unity_ObjectToWorld, float4(0.0, 0.0, 0.0, 1.0)).xyz;

			// _WorldSpaceLightPos0 is not available here: it only reaches a lit pass, and
			// tagging this one ForwardBase stops it drawing at all. SpriteManager pushes the
			// scene's directional light into _FlipbookSun instead. An empty vector means no
			// light has been found yet, and normalize() would hand back NaN for it.
			float3 sun = _FlipbookSun.xyz;

			sun = dot(sun, sun) > 0.0001 ? normalize(sun) : float3(0.35, -0.86, 0.37);

			// A light at the horizon throws a shadow of infinite length. Floor how low it
			// is allowed to get, or a sunset stretches the sprite across the whole map.
			float2 lean = sun.xz / max(-sun.y, 0.25);

			float3 world =
				pivot
				+ SpriteRight() * corner.x
				+ float3(lean.x, 0.0, lean.y) * corner.y;

			// Flat on the ground is flat inside the ground: the lift is what keeps the
			// shadow out of a depth fight with the floor it is lying on.
			world.y = pivot.y + _ShadowLift;

			o.pos = UnityWorldToClipPos(world);
			o.uv = v.uv;

			return o;
		}

		/// The silhouette as a hard 0 or 1. Soft edges decide where the sprite is, never
		/// how solid it is, so the outline ends exactly where the shadow's does.
		float SpriteMask(float2 uv)
		{
			return step(_Cutoff, SampleSprite(uv).a);
		}

		/// The ring colour at a point the sprite itself does not cover: opaque wherever one
		/// of eight taps around it lands on ink, clear everywhere else.
		///
		/// The quad spans exactly one cell, so a sheet pixel is 1 / _CellSize of its UV and
		/// a width given in sheet pixels stays the same thickness relative to the art at
		/// any Scale. Eight taps rather than four because four leaves the ring visibly
		/// thinner on diagonals, which reads as a gap on a sprite drawn at an angle.
		///
		/// The ring lives in the cell's padding, and SampleCell reads outside the cell as
		/// empty, so a sheet whose art runs right to the cell edge is outlined up to that
		/// edge and no further, rather than picking up the frame next door.
		fixed4 Outline(float2 uv)
		{
			fixed4 tint = UNITY_ACCESS_INSTANCED_PROP(Props, _Outline);
			float width = UNITY_ACCESS_INSTANCED_PROP(Props, _OutlineWidth);

			if (tint.a <= 0.0 || width <= 0.0)
				return fixed4(0.0, 0.0, 0.0, 0.0);

			float2 span = width / max(UNITY_ACCESS_INSTANCED_PROP(Props, _CellSize).xy, 1.0);
			float2 diag = span * 0.70710678;

			float hit = max(
				max(
					max(SpriteMask(uv + float2(span.x, 0.0)), SpriteMask(uv - float2(span.x, 0.0))),
					max(SpriteMask(uv + float2(0.0, span.y)), SpriteMask(uv - float2(0.0, span.y)))),
				max(
					max(SpriteMask(uv + diag), SpriteMask(uv - diag)),
					max(SpriteMask(uv + float2(diag.x, -diag.y)), SpriteMask(uv + float2(-diag.x, diag.y)))));

			return fixed4(tint.rgb, tint.a * hit);
		}

		fixed4 frag (v2f i) : SV_Target
		{
			UNITY_SETUP_INSTANCE_ID(i);

			fixed4 col = SampleSprite(i.uv);
			fixed4 tint = UNITY_ACCESS_INSTANCED_PROP(Props, _Color);

			// Outside the silhouette is where a ring can go. Testing the untinted alpha
			// keeps the outline the same shape however the sprite is tinted or faded.
			if (col.a < _Cutoff)
			{
				fixed4 edge = Outline(i.uv);

				// The tint's alpha fades the whole sprite, ring included. A unit fading out
				// that kept a hard outline around it would read as a bug rather than as a fade.
				edge.a *= tint.a;

				clip(edge.a - 0.001);

				return edge;
			}

			col *= tint;

			clip(col.a - _Cutoff);

			return col;
		}

		fixed4 fragShadow (v2f i) : SV_Target
		{
			UNITY_SETUP_INSTANCE_ID(i);

			fixed4 tint = UNITY_ACCESS_INSTANCED_PROP(Props, _ShadowColor);

			// The silhouette's own alpha only decides where the shadow is, never how dark
			// it is, since a sprite drawn with soft edges would otherwise cast a shadow that
			// faded out at its outline instead of ending at it.
			float mask = step(_Cutoff, SampleSprite(i.uv).a);

			clip(mask * tint.a - 0.001);

			return fixed4(tint.rgb, tint.a);
		}
		ENDCG

		// The shadow goes down first so the sprite draws over its own feet. Both passes
		// belong to one material, and Unity runs a material's passes in order.
		Pass
		{
			Tags { "LightMode" = "ForwardBase" }

			Offset -1, -1

			CGPROGRAM
			#pragma vertex vertShadow
			#pragma fragment fragShadow
			ENDCG
		}

		Pass
		{
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			ENDCG
		}
	}

	Fallback "Sprites/Default"
}
