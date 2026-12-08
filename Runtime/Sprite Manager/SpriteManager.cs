using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;


namespace hoZer
{
	// The quad hangs off the pivot: grounding it on measured ink makes the sprite hop between clips.
	[ExecuteAlways]
	[DisallowMultipleComponent]
	[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
	public class SpriteManager : MonoBehaviour
	{

		[Header("Sheet")]
		[Tooltip("Sheet to draw from. Read as a plain grid of cells, with no Sprite assets and no import slicing involved.")]
		[SerializeField, FormerlySerializedAs("m_sheet")] Texture2D sheet;

		[Tooltip("Size of one cell, in sheet pixels.")]
		[SerializeField, FormerlySerializedAs("m_spriteSize")] Vector2Int spriteSize = new(100, 100);

		[Tooltip("Sheet pixels per world unit. Sizes the quad; has no say in which cell is sampled.")]
		[SerializeField, FormerlySerializedAs("m_pixelsPerUnit")] float pixelsPerUnit = 100f;

		[Tooltip("Multiplies the sprite's natural size, which is cell size divided by pixels per unit.")]
		[SerializeField, FormerlySerializedAs("m_scale")] float scale = 1f;

		[Tooltip("Where the transform sits inside the cell, normalised. (0.5, 0) puts the origin at the bottom middle.")]
		[SerializeField, FormerlySerializedAs("m_pivot")] Vector2 pivot = new(0.5f, 0f);

		[Header("Animation")]
		[Tooltip("Row of the sheet to play, counted from the top.")]
		[SerializeField, FormerlySerializedAs("m_clip")] int clip;

		[Tooltip("Frames in the current clip. Filled in for you when the sheet has been sectioned.")]
		[SerializeField, FormerlySerializedAs("m_animationLength")] int animationLength = 1;

		[Tooltip("Playback rate, in frames per second. Zero freezes the sprite on frame 0.")]
		[SerializeField, FormerlySerializedAs("m_animationSpeed")] float animationSpeed = 12f;

		[Tooltip("Off makes this a one-shot: it runs from when it was started and parks on its last frame.")]
		[SerializeField, FormerlySerializedAs("m_loop")] bool loop = true;

		[Header("Sectioning")]
		[Tooltip("Frames per clip, indexed by row. Measured from the sheet; hand edits stick until it is measured again.")]
		[SerializeField, FormerlySerializedAs("m_clipLengths")] int[] clipLengths = Array.Empty<int>();

		[Tooltip("Re-measure whenever the sheet or the cell size changes, rather than trusting the lengths already stored.")]
		[SerializeField, FormerlySerializedAs("m_autoDetectClipLengths")] bool autoDetectClipLengths = true;

		[Tooltip("Alpha at or above which a pixel counts as ink while measuring.")]
		[SerializeField, FormerlySerializedAs("m_emptyAlphaThreshold"), Range(1, 255)] int emptyAlphaThreshold = 1;

		[SerializeField, FormerlySerializedAs("m_scannedSheet"), HideInInspector] Texture2D scannedSheet;
		[SerializeField, FormerlySerializedAs("m_scannedSize"), HideInInspector] Vector2Int scannedSize;

		[Header("Draw")]
		[Tooltip("Mirrors horizontally about the pivot.")]
		[SerializeField, FormerlySerializedAs("m_flipX")] bool flipX;

		[Tooltip("Mirrors vertically about the pivot.")]
		[SerializeField, FormerlySerializedAs("m_flipY")] bool flipY;

		[Tooltip("Turns the sprite in the plane it is drawn on, in degrees. A billboard squares itself to the camera and throws the transform's rotation away, so anything that must point somewhere says so here.")]
		[SerializeField, FormerlySerializedAs("m_spin")] float spin;

		[Tooltip("Multiplied over the sprite. Alpha fades it.")]
		[SerializeField, FormerlySerializedAs("m_color")] Color color = Color.white;

		[Tooltip("Shadow projected onto the ground. Alpha 0 turns it off, and skips its draw altogether.")]
		[SerializeField] Color shadowColor = new(0f, 0f, 0f, 0f);

		[Tooltip("Ring drawn around the sprite's silhouette. Alpha 0 turns it off.")]
		[SerializeField, FormerlySerializedAs("m_outline")] Color outline = new(0f, 0f, 0f, 0f);

		[Tooltip("How thick that ring is, in sheet pixels, so it holds its thickness relative to the art at any Scale.")]
		[SerializeField, FormerlySerializedAs("m_outlineWidth"), Min(0f)] float outlineWidth = 2f;

		[Tooltip("Sorting layer the quad draws in.")]
		[SerializeField, FormerlySerializedAs("m_sortingLayer")] string sortingLayer = "Default";

		[Tooltip("Draw order within the sorting layer. Higher draws in front.")]
		[SerializeField, FormerlySerializedAs("m_sortingOrder")] int sortingOrder;

		public Texture2D Sheet
		{
			get => sheet;
			set
			{
				if (sheet == value)
					return;

				sheet = value;

				Section();
				Push();
			}
		}

		public Vector2Int SpriteSize
		{
			get => spriteSize;
			set { spriteSize = value; Section(); Push(); }
		}

		public float PixelsPerUnit
		{
			get => pixelsPerUnit;
			set { pixelsPerUnit = Mathf.Max(0.0001f, value); Push(); }
		}

		public float Scale
		{
			get => scale;
			set { scale = value; Push(); }
		}

		public Vector2 Pivot
		{
			get => pivot;
			set { pivot = value; Push(); }
		}

		public int Clip
		{
			get => clip;
			set
			{
				if (clip == value)
					return;

				clip = value;

				AdoptLength();
				Restart();
			}
		}

		// Restarts even when it is already the current clip; Clip ignores a same-value assignment.
		public void Play(int newClip)
		{
			clip = newClip;

			AdoptLength();
			Restart();
		}

		public int AnimationLength
		{
			get => animationLength;
			set { animationLength = Mathf.Max(1, value); Push(); }
		}

		public float AnimationSpeed
		{
			get => animationSpeed;
			set { animationSpeed = value; Push(); }
		}

		public bool Loop
		{
			get => loop;
			set { loop = value; Push(); }
		}

		public bool FlipX
		{
			get => flipX;
			set { flipX = value; Push(); }
		}

		public bool FlipY
		{
			get => flipY;
			set { flipY = value; Push(); }
		}

		public float Spin
		{
			get => spin;
			set { spin = value; Push(); }
		}

		public const string ShadowPassTag = "ForwardBase";

		public Color Color
		{
			get => color;
			set { color = value; Push(); }
		}

		public Color ShadowColor
		{
			get => shadowColor;
			set { shadowColor = value; Push(); }
		}

		public Color Outline
		{
			get => outline;
			set { outline = value; Push(); }
		}

		public float OutlineWidth
		{
			get => outlineWidth;
			set { outlineWidth = Mathf.Max(0f, value); Push(); }
		}

		public int SortingOrder
		{
			get => sortingOrder;
			set { sortingOrder = value; Push(); }
		}

		public int ClipCount => clipLengths != null ? clipLengths.Length : 0;

		public int MeasuredLengthOf(int index)
			=> clipLengths != null && index >= 0 && index < clipLengths.Length ? clipLengths[index] : 0;

		public Vector2 WorldSize
			=> new Vector2(spriteSize.x, spriteSize.y) / Mathf.Max(0.0001f, pixelsPerUnit) * scale;

		public bool Finished =>
			!loop
			&& animationSpeed > 0f
			&& (Clock - startTime) * animationSpeed >= Mathf.Max(1, animationLength);

		public void Restart()
		{
			startTime = Clock;

			Push();
		}

		// Hands the row choice to the shader, which judges heading against whichever camera draws.
		public void Face(
			Vector3 heading,
			Vector4 rows)
		{
			Vector4 facing = new(heading.x, heading.z, 0f, 1f);

			if (facing == facingVector
			    && rows == facingRows)
				return;

			facingVector = facing;
			facingRows = rows;

			Push();
		}

		// Measured from the pixels, so the sheet needs Read/Write; without it stored lengths stand.
		public bool Section()
		{
			if (sheet == null
			    || spriteSize.x <= 0
			    || spriteSize.y <= 0
			    || !sheet.isReadable)
				return false;

			int[] lengths = SpriteSheetScanner.Measure(sheet, spriteSize, (byte)emptyAlphaThreshold);

			if (lengths == null
			    || lengths.Length == 0)
				return false;

			clipLengths = lengths;
			scannedSheet = sheet;
			scannedSize = spriteSize;

			AdoptLength();
			Push();

			return true;
		}

		#region Private Functionality

		bool NeedsSectioning => autoDetectClipLengths
			&& sheet != null
			&& (sheet != scannedSheet || spriteSize != scannedSize);

		static float Clock
		{
			get
			{
#if UNITY_EDITOR
				if (!Application.isPlaying)
					return (float)UnityEditor.EditorApplication.timeSinceStartup;
#endif

				return Time.timeSinceLevelLoad;
			}
		}

		Vector4 CellSizeVector => new(spriteSize.x, spriteSize.y, 0f, 0f);

		Vector4 AnimVector => new(clip, Mathf.Max(1, animationLength), animationSpeed, 0f);

		Vector4 PlayVector => new(loop ? 1f : 0f, startTime, 0f, 0f);

		Vector4 FlipVector => new(flipX ? 1f : 0f, flipY ? 1f : 0f, 0f, 0f);

		Vector4 facingVector;
		Vector4 facingRows;

		// The rect the shader stretches the shared mesh into: middle in XY, size in ZW, local units.
		Vector4 QuadVector
		{
			get
			{
				Vector2 size = WorldSize;

				return new Vector4(
					size.x * (0.5f - pivot.x),
					size.y * (0.5f - pivot.y),
					size.x,
					size.y);
			}
		}

		void AdoptLength()
		{
			int measured = MeasuredLengthOf(clip);

			if (measured > 0)
				animationLength = measured;
		}

		void Push()
		{
			if (meshRenderer == null
			    || meshFilter == null)
				Cache();

			if (meshRenderer == null)
				return;

			block ??= new MaterialPropertyBlock();

			meshRenderer.GetPropertyBlock(block);

			if (sheet != null)
			{
				block.SetTexture(MainTexId, sheet);
				block.SetVector(SheetSizeId, new Vector4(sheet.width, sheet.height, 0f, 0f));
			}
			else block.SetVector(SheetSizeId, new Vector4(1f, 1f, 0f, 0f));

			block.SetVector(CellSizeId, CellSizeVector);
			block.SetVector(AnimId, AnimVector);
			block.SetVector(PlayId, PlayVector);
			block.SetVector(FlipId, FlipVector);
			block.SetVector(FacingId, facingVector);
			block.SetVector(FacingRowsId, facingRows);
			block.SetVector(QuadId, QuadVector);
			block.SetFloat(SpinId, spin * Mathf.Deg2Rad);
			block.SetColor(ColorId, color);
			block.SetColor(ShadowColorId, shadowColor);
			block.SetColor(OutlineId, outline);
			block.SetFloat(OutlineWidthId, Mathf.Max(0f, outlineWidth));

			meshRenderer.SetPropertyBlock(block);

			// The shared mesh is a unit quad, so its own bounds cull a scaled-up sprite too early.
			Vector4 quad = QuadVector;

			float reach = new Vector2(
				Mathf.Abs(quad.x) + Mathf.Abs(quad.z) * 0.5f,
				Mathf.Abs(quad.y) + Mathf.Abs(quad.w) * 0.5f).magnitude;

			meshRenderer.localBounds = new Bounds(
				new Vector3(quad.x, quad.y, 0f),
				new Vector3(Mathf.Abs(quad.z), Mathf.Abs(quad.w), reach * 2f));

			if (!string.IsNullOrEmpty(sortingLayer))
				meshRenderer.sortingLayerName = sortingLayer;

			meshRenderer.sortingOrder = sortingOrder;

			ApplyMaterial();
		}

		void ApplyMaterial()
		{
			if (!Application.isPlaying
			    && (gameObject.hideFlags & HideFlags.DontSaveInEditor) == 0)
				return;

			Material current = meshRenderer.sharedMaterial;

			if (current != null
			    && current != plainHeld
			    && current.shader != null
			    && current.shader.name == FlipbookShader
			    && current.GetShaderPassEnabled(ShadowPassTag))
				sourceMaterial = current;

			if (sourceMaterial == null)
				return;

			if (shadowColor.a > 0f)
			{
				if (current != sourceMaterial)
					meshRenderer.sharedMaterial = sourceMaterial;

				ReleasePlain();

				return;
			}

			Material plain = AcquirePlain(sourceMaterial);

			if (current != plain)
				meshRenderer.sharedMaterial = plain;
		}

		Material AcquirePlain(Material source)
		{
			if (plainHeld != null)
			{
				if (plainSource == source)
					return plainHeld;

				ReleasePlain();
			}

			if (!PlainVariants.TryGetValue(source, out PlainVariant variant))
			{
				Material made = new(source) { name = source.name + PlainSuffix, hideFlags = HideFlags.DontSave };

				made.SetShaderPassEnabled(ShadowPassTag, false);

				variant = new PlainVariant { material = made };

				PlainVariants.Add(source, variant);
			}

			variant.users++;
			plainSource = source;
			plainHeld = variant.material;

			return plainHeld;
		}

		void ReleasePlain()
		{
			if (plainHeld == null)
				return;

			PlainVariant variant = PlainVariants[plainSource];

			plainHeld = null;

			if (--variant.users > 0)
				return;

			PlainVariants.Remove(plainSource);

			if (Application.isPlaying)
				Destroy(variant.material);
			else
				DestroyImmediate(variant.material);
		}

		void OnDisable()
		{
			if (plainHeld != null
			    && meshRenderer != null
			    && sourceMaterial != null)
				meshRenderer.sharedMaterial = sourceMaterial;

			ReleasePlain();
		}

		void Cache()
		{
			meshFilter = GetComponent<MeshFilter>();
			meshRenderer = GetComponent<MeshRenderer>();

			if (meshFilter != null
			    && meshFilter.sharedMesh != SharedQuad)
				meshFilter.sharedMesh = SharedQuad;

			if (meshRenderer == null)
				return;

			// Unity hands a new MeshRenderer the built-in Default-Material, so null is not the test.
			Shader current = meshRenderer.sharedMaterial != null ? meshRenderer.sharedMaterial.shader : null;

			if (current != null
			    && current.name == FlipbookShader)
				return;

			Material material = Resources.Load<Material>(DefaultMaterial);

			if (material != null)
				meshRenderer.sharedMaterial = material;
		}

		void OnEnable()
		{
			Cache();
			Restart();
		}

#if UNITY_EDITOR
		// Deferred a tick because sectioning may reimport the texture, which OnValidate may not do.
		void OnValidate()
		{
			spriteSize = new Vector2Int(Mathf.Max(1, spriteSize.x), Mathf.Max(1, spriteSize.y));
			pixelsPerUnit = Mathf.Max(0.0001f, pixelsPerUnit);
			animationLength = Mathf.Max(1, animationLength);
			clip = Mathf.Max(0, clip);
			outlineWidth = Mathf.Max(0f, outlineWidth);

			bool stale = NeedsSectioning;

			UnityEditor.EditorApplication.delayCall += () =>
			{
				if (this == null)
					return;

				if (stale)
					Section();

				AdoptLength();
				Push();

				UnityEditor.SceneView.RepaintAll();
			};
		}

		void Reset()
		{
			Cache();

			if (meshRenderer == null)
				return;

			meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
			meshRenderer.receiveShadows = false;
			meshRenderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
			meshRenderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
		}

		// A stopped editor does not redraw on its own, so the clip would sit on one frame.
		void Update()
		{
			if (Application.isPlaying
			    || animationSpeed <= 0f)
				return;

			UnityEditor.SceneView.RepaintAll();
		}
#endif

		static Mesh SharedQuad => Resources.GetBuiltinResource<Mesh>("Quad.fbx");

		static readonly int MainTexId = Shader.PropertyToID("_MainTex");
		static readonly int SheetSizeId = Shader.PropertyToID("_SheetSize");
		static readonly int CellSizeId = Shader.PropertyToID("_CellSize");
		static readonly int AnimId = Shader.PropertyToID("_Anim");
		static readonly int PlayId = Shader.PropertyToID("_Play");
		static readonly int FlipId = Shader.PropertyToID("_Flip");
		static readonly int FacingId = Shader.PropertyToID("_Facing");
		static readonly int FacingRowsId = Shader.PropertyToID("_FacingRows");
		static readonly int QuadId = Shader.PropertyToID("_Quad");
		static readonly int SpinId = Shader.PropertyToID("_Spin");
		static readonly int ColorId = Shader.PropertyToID("_Color");
		static readonly int ShadowColorId = Shader.PropertyToID("_ShadowColor");
		static readonly int OutlineId = Shader.PropertyToID("_Outline");
		static readonly int OutlineWidthId = Shader.PropertyToID("_OutlineWidth");

		const string DefaultMaterial = "Flipbook";

		const string FlipbookShader = "hoZer/Flipbook";

		const string PlainSuffix = " (No Shadow)";

		sealed class PlainVariant
		{
			public Material material;
			public int users;
		};

		static readonly Dictionary<Material, PlainVariant> PlainVariants = new();

		Material sourceMaterial;
		Material plainSource;
		Material plainHeld;

		MeshFilter meshFilter;
		MeshRenderer meshRenderer;
		MaterialPropertyBlock block;
		float startTime;

		#endregion
	};
};
