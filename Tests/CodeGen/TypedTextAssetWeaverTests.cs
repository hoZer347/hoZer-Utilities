using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using hoZer.CodeGen;
using Mono.Cecil;
using NUnit.Framework;
using Unity.CompilationPipeline.Common.Diagnostics;
using Unity.CompilationPipeline.Common.ILPostProcessing;
using UnityEngine;


namespace hoZer
{
	public class TypedTextAssetWeaverTests
	{
		#region Samples

		sealed class SampleKind : TypedTextAsset {};

		abstract class AbstractKind : TypedTextAsset {};

		/// <summary>Kept out of this assembly's own weaving by NonSerialized, which each test takes off again.</summary>
		[Serializable]
		sealed class Sample
		{
			[NonSerialized] public SampleKind Single;
			[NonSerialized] public SampleKind[] Array;
			[NonSerialized] public List<SampleKind> List;
			[NonSerialized] public AbstractKind Abstract;
			[NonSerialized] public SampleKind ByRef;
			[NonSerialized] public TextAsset Plain;

			public string Read() => Single.text;

			public void Fill() => Set(out ByRef);

			static void Set(out SampleKind asset) => asset = null;
		};

		[Serializable]
		sealed class GenericSample<T> where T : TypedTextAsset
		{
			[NonSerialized] public T Generic;
		};

		sealed class Compiled : ICompiledAssembly
		{
			public InMemoryAssembly InMemoryAssembly { get; }
			public string Name { get; }
			public string[] References { get; }
			public string[] Defines { get; } = System.Array.Empty<string>();

			public Compiled(byte[] assembly)
			{
				InMemoryAssembly = new InMemoryAssembly(assembly, null);
				Name             = typeof(TypedTextAssetWeaverTests).Assembly.GetName().Name;
				References       = AppDomain.CurrentDomain
					.GetAssemblies()
					.Where(loaded => !loaded.IsDynamic && loaded.Location.Length > 0)
					.Select(loaded => loaded.Location)
					.ToArray();
			}
		};

		#endregion

		[Test]
		public void ASerializedFieldIsStoredAsATextAssetAndMarked()
		{
			ILPostProcessResult result = Weave(typeof(Sample), nameof(Sample.Single));
			using AssemblyDefinition woven = AssemblyDefinition.ReadAssembly(new MemoryStream(result.InMemoryAssembly.PeData));
			FieldDefinition field = FieldOf(woven, typeof(Sample), nameof(Sample.Single));

			Assert.IsEmpty(result.Diagnostics);
			Assert.AreEqual(typeof(TextAsset).FullName, field.FieldType.FullName);
			Assert.IsTrue(field.CustomAttributes.Any(mark => mark.AttributeType.Name == nameof(TypedTextAssetFieldAttribute)));
		}

		[Test]
		public void APlainTextAssetFieldIsLeftAlone()
		{
			ILPostProcessResult result = Weave(typeof(Sample), nameof(Sample.Plain));

			Assert.IsNull(result.InMemoryAssembly);
			Assert.IsEmpty(result.Diagnostics);
		}

		[TestCase(typeof(Sample), nameof(Sample.Array))]
		[TestCase(typeof(Sample), nameof(Sample.List))]
		[TestCase(typeof(Sample), nameof(Sample.Abstract))]
		[TestCase(typeof(Sample), nameof(Sample.ByRef))]
		[TestCase(typeof(GenericSample<>), nameof(GenericSample<TypedTextAsset>.Generic))]
		public void AFieldUnityWouldNullIsACompileError(
			Type owner,
			string field)
		{
			DiagnosticMessage message = Weave(owner, field).Diagnostics.Single();

			Assert.AreEqual(DiagnosticType.Error, message.DiagnosticType);
			StringAssert.Contains(field, message.MessageData);
		}

		static ILPostProcessResult Weave(
			Type owner,
			string field)
		{
			byte[] compiled = File.ReadAllBytes(typeof(TypedTextAssetWeaverTests).Assembly.Location);
			using AssemblyDefinition assembly = AssemblyDefinition.ReadAssembly(new MemoryStream(compiled));
			using MemoryStream serialized = new();

			FieldOf(assembly, owner, field).IsNotSerialized = false;
			assembly.Write(serialized);

			return new TypedTextAssetPostProcessor().Process(new Compiled(serialized.ToArray()));
		}

		static FieldDefinition FieldOf(
			AssemblyDefinition assembly,
			Type owner,
			string field)
		{
			return assembly.MainModule
				.GetType(typeof(TypedTextAssetWeaverTests).FullName)
				.NestedTypes.Single(type => type.Name == owner.Name)
				.Fields.Single(found => found.Name == field);
		}
	};
};
