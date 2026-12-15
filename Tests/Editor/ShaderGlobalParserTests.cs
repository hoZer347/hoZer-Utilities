using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;


namespace hoZer
{
	sealed public class ShaderGlobalParserTests
	{
		const string PixelSize = "_PixelSize";
		const float PixelSizeDefault = 6;

		[Test]
		public void FloatWithInitializerIsFound()
		{
			ShaderGlobal global = Single("float _PixelSize = 6;");

			Assert.AreEqual(PixelSize, global.Name);
			Assert.AreEqual(ShaderGlobalType.Float, global.Type);
			Assert.AreEqual(1, global.Components);
			Assert.AreEqual(PixelSizeDefault, global.Default.x);
			Assert.AreEqual(global.Default, global.Value);
		}

		[Test]
		public void TrustNooneStandardGlobalsYieldsOnlyPixelSize()
		{
			const string source =
				"#ifndef TNO_COMMON_INCLUDED\r\n"
				+ "#define TNO_COMMON_INCLUDED\r\n"
				+ "\r\n"
				+ "float _PixelSize = 6;\r\n"
				+ "\r\n"
				+ "float2 RectPixels(float2 uv)\r\n"
				+ "{\r\n"
				+ "\treturn 1 / float2(\r\n"
				+ "\t\tlength(float2(ddx(uv.x), ddy(uv.x))),\r\n"
				+ "\t\tlength(float2(ddx(uv.y), ddy(uv.y))));\r\n"
				+ "}\r\n"
				+ "\r\n"
				+ "float2 CellCount(float2 uv)\r\n"
				+ "{\r\n"
				+ "\treturn max(round(RectPixels(uv) / _PixelSize), 1);\r\n"
				+ "}\r\n"
				+ "\r\n"
				+ "#endif\r\n";

			ShaderGlobal global = Single(source);

			Assert.AreEqual(PixelSize, global.Name);
			Assert.AreEqual(PixelSizeDefault, global.Default.x);
		}

		[Test]
		public void FloatWithoutInitializerDefaultsToZero()
		{
			Assert.AreEqual(Vector4.zero, Single("float _Speed;").Default);
		}

		[TestCase("half _A = 0.5;", 0.5f)]
		[TestCase("fixed _A = .25;", 0.25f)]
		[TestCase("float _A = 1.5f;", 1.5f)]
		[TestCase("float _A = -2;", -2f)]
		[TestCase("uniform float _A = 3;", 3f)]
		[TestCase("float   _A   =   4  ;", 4f)]
		public void ScalarFloatSpellings(
			string source,
			float expected)
		{
			ShaderGlobal global = Single(source);

			Assert.AreEqual(ShaderGlobalType.Float, global.Type);
			Assert.AreEqual(expected, global.Default.x, Mathf.Epsilon);
		}

		[TestCase("int _A = 3;", 3f)]
		[TestCase("uint _A = 7;", 7f)]
		[TestCase("bool _A = true;", 1f)]
		[TestCase("bool _A = false;", 0f)]
		public void IntegerTypes(
			string source,
			float expected)
		{
			ShaderGlobal global = Single(source);

			Assert.AreEqual(ShaderGlobalType.Integer, global.Type);
			Assert.AreEqual(1, global.Components);
			Assert.AreEqual(expected, global.Default.x);
		}

		[Test]
		public void VectorConstructorInitializer()
		{
			ShaderGlobal global = Single("float4 _Tint = float4(1, 2, 3, 4);");

			Assert.AreEqual(ShaderGlobalType.Vector, global.Type);
			Assert.AreEqual(4, global.Components);
			Assert.AreEqual(new Vector4(1, 2, 3, 4), global.Default);
		}

		[Test]
		public void VectorBraceInitializerLeavesTheRestZero()
		{
			ShaderGlobal global = Single("half3 _Dir = {0.5, -1, 2};");

			Assert.AreEqual(3, global.Components);
			Assert.AreEqual(new Vector4(0.5f, -1, 2, 0), global.Default);
		}

		[Test]
		public void VectorScalarInitializerBroadcasts()
		{
			ShaderGlobal global = Single("float2 _Size = 3;");

			Assert.AreEqual(2, global.Components);
			Assert.AreEqual(new Vector4(3, 3, 0, 0), global.Default);
		}

		[Test]
		public void IntVectorIsAVector()
		{
			ShaderGlobal global = Single("int2 _Cells = int2(4, 5);");

			Assert.AreEqual(ShaderGlobalType.Vector, global.Type);
			Assert.AreEqual(new Vector4(4, 5, 0, 0), global.Default);
		}

		[Test]
		public void UnparseableInitializerDefaultsToZero()
		{
			Assert.AreEqual(Vector4.zero, Single("float _A = _Time.y * 2;").Default);
		}

		[TestCase("static const float MinRadius = 0.0001f;")]
		[TestCase("static float _Hidden = 1;")]
		[TestCase("const float _Fixed = 1;")]
		[TestCase("float _Array[4];")]
		[TestCase("groupshared float _Shared;")]
		[TestCase("float4x4 _Matrix;")]
		[TestCase("sampler2D _MainTex;")]
		[TestCase("float Square(float x);")]
		[TestCase("#define _NotAGlobal 1")]
		[TestCase("// float _Commented = 1;")]
		[TestCase("/* float _Commented = 1; */")]
		public void NotGlobals(string source)
		{
			CollectionAssert.IsEmpty(ShaderGlobalParser.Parse(source));
		}

		[Test]
		public void FunctionBodiesAndStructsAreSkipped()
		{
			const string source =
				"struct appdata\n{\n\tfloat4 vertex : POSITION;\n\tfloat _Inner;\n};\n"
				+ "float Twice(float x)\n{\n\tfloat _Local = x;\n\treturn _Local * 2;\n}\n"
				+ "float _Outer = 1;\n";

			Assert.AreEqual("_Outer", Single(source).Name);
		}

		[Test]
		public void MultiLineDefineIsSkipped()
		{
			const string source =
				"#define BLOCK \\\n\tfloat _Inside = 1; \\\n\tfloat _Also = 2;\n"
				+ "float _Outside = 3;\n";

			Assert.AreEqual("_Outside", Single(source).Name);
		}

		[Test]
		public void CBufferContentsAreGlobals()
		{
			const string source =
				"cbuffer Settings\n{\n\tfloat _InCBuffer = 2;\n};\n"
				+ "CBUFFER_START(UnityPerMaterial)\n\tfloat4 _InMacro;\nCBUFFER_END\n"
				+ "float _After = 1;\n";

			CollectionAssert.AreEqual(
				new[] { "_InCBuffer", "_InMacro", "_After" },
				Names(ShaderGlobalParser.Parse(source)));
		}

		[Test]
		public void OrderFollowsTheFileAndDuplicatesKeepTheFirst()
		{
			const string source = "float _B = 1;\nfloat _A = 2;\nfloat _B = 3;\n";

			List<ShaderGlobal> globals = ShaderGlobalParser.Parse(source);

			CollectionAssert.AreEqual(new[] { "_B", "_A" }, Names(globals));
			Assert.AreEqual(1, globals[0].Default.x);
		}

		[Test]
		public void SeveralDeclaratorsInOneStatement()
		{
			List<ShaderGlobal> globals = ShaderGlobalParser.Parse("float _A = 1, _B, _C = 3;\nfloat2 _D = float2(4, 5), _E = 6;");

			CollectionAssert.AreEqual(new[] { "_A", "_B", "_C", "_D", "_E" }, Names(globals));
			Assert.AreEqual(1, globals[0].Default.x);
			Assert.AreEqual(0, globals[1].Default.x);
			Assert.AreEqual(3, globals[2].Default.x);
			Assert.AreEqual(new Vector4(4, 5, 0, 0), globals[3].Default);
			Assert.AreEqual(new Vector4(6, 6, 0, 0), globals[4].Default);
		}

		[Test]
		public void TrailingCommentAfterDeclaration()
		{
			Assert.AreEqual(2, Single("float _A = 2; // two\n").Default.x);
		}

		[Test]
		public void FunctionMacroFromAnIncludeExpands()
		{
			ShaderGlobal global = Single("float4 _Tint = rgb(0.5f, 0.25f, 0.125f);", ColourText);

			Assert.AreEqual(new Vector4(0.5f, 0.25f, 0.125f, 1), global.Default);
		}

		[Test]
		public void FunctionMacroInTheSameFileExpands()
		{
			ShaderGlobal global = Single("#define rgba(r, g, b, a) float4(r, g, b, a)\nfloat4 _Tint = rgba(0.1, 0.2, 0.3, 0.4);");

			Assert.AreEqual(new Vector4(0.1f, 0.2f, 0.3f, 0.4f), global.Default);
		}

		[Test]
		public void ObjectMacroExpands()
		{
			Assert.AreEqual(PixelSizeDefault, Single("#define PIXELS 6\nfloat _PixelSize = PIXELS;").Default.x);
		}

		[Test]
		public void MacrosExpandInsideMacros()
		{
			const string source =
				"#define OPAQUE 1.0f\n"
				+ "#define grey(v) rgb(v, v, v)\n"
				+ "#define rgb(r, g, b) float4(r, g, b, OPAQUE)\n"
				+ "float4 _Grey = grey((0.5f));\n";

			Assert.AreEqual(new Vector4(0.5f, 0.5f, 0.5f, 1), Single(source).Default);
		}

		[Test]
		public void ContinuedFunctionMacroExpands()
		{
			const string source =
				"#define rgb(r, g, b) \\\n\tfloat4(r, g, b, 1)\n"
				+ "float4 _Tint = rgb(1, 2, 3);\n";

			Assert.AreEqual(new Vector4(1, 2, 3, 1), Single(source).Default);
		}

		[Test]
		public void SelfReferentialMacroStopsExpanding()
		{
			const string source = "#define loop(x) loop(x)\n#define _A _A\nfloat _A = 2;\nfloat _B = loop(3);\n";

			List<ShaderGlobal> globals = ShaderGlobalParser.Parse(source);

			CollectionAssert.AreEqual(new[] { "_A", "_B" }, Names(globals));
			Assert.AreEqual(2, globals[0].Default.x);
			Assert.AreEqual(0, globals[1].Default.x);
		}

		[Test]
		public void FunctionMacroWithTheWrongArgumentCountStaysUnexpanded()
		{
			Assert.AreEqual(Vector4.zero, Single("float4 _Tint = rgb(1, 2);", ColourText).Default);
		}

		[Test]
		public void FunctionMacroNameWithoutCallStaysAName()
		{
			Assert.AreEqual(Vector4.zero, Single("float4 _Tint = rgb;", ColourText).Default);
		}

		[Test]
		public void IncludesGiveMacrosButNoGlobals()
		{
			ShaderGlobal global = Single("float _A = 1;", "float _FromInclude = 2;\n#define UNUSED 3\n");

			Assert.AreEqual("_A", global.Name);
		}

		[Test]
		public void TrustNoonePaletteReadsItsColours()
		{
			const string palette =
				"#ifndef TNO_PALETTE\n"
				+ "#define TNO_PALETTE\n"
				+ "\n"
				+ "#include \"Colour.cginc\"\n"
				+ "\n"
				+ "float4 _Color01 = rgb(0.5029f, 0.2582f, 0.3050f);\n"
				+ "float4 _Color02 = rgba(0.3095f, 0.0704f, 0.1683f, 0.5f);\n"
				+ "\n"
				+ "#endif\n";

			List<ShaderGlobal> globals = ShaderGlobalParser.Parse(palette, new[] { ColourText });

			CollectionAssert.AreEqual(new[] { "_Color01", "_Color02" }, Names(globals));
			Assert.AreEqual(new Vector4(0.5029f, 0.2582f, 0.3050f, 1), globals[0].Default);
			Assert.AreEqual(new Vector4(0.3095f, 0.0704f, 0.1683f, 0.5f), globals[1].Default);
		}

		#region Private Functionality

		const string ColourText =
			"#ifndef TNO_COLOUR\r\n"
			+ "#define TNO_COLOUR\r\n"
			+ "\r\n"
			+ "#define rgba(r, g, b, a) float4(r, g, b, a)\r\n"
			+ "#define rgb(r, g, b) float4(r, g, b, 1.0f)\r\n"
			+ "\r\n"
			+ "#endif\r\n";

		static ShaderGlobal Single(
			string source,
			string include)
		{
			List<ShaderGlobal> globals = ShaderGlobalParser.Parse(source, new[] { include });

			Assert.AreEqual(1, globals.Count, string.Join(", ", Names(globals)));

			return globals[0];
		}

		static ShaderGlobal Single(string source)
		{
			List<ShaderGlobal> globals = ShaderGlobalParser.Parse(source);

			Assert.AreEqual(1, globals.Count, string.Join(", ", Names(globals)));

			return globals[0];
		}

		static string[] Names(List<ShaderGlobal> globals)
		{
			return globals.ConvertAll(global => global.Name).ToArray();
		}

		#endregion
	};
};
