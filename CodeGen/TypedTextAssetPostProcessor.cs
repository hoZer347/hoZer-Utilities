using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Unity.CompilationPipeline.Common.Diagnostics;
using Unity.CompilationPipeline.Common.ILPostProcessing;


namespace hoZer.CodeGen
{
	/// <summary>Runs <see cref="TypedTextAssetWeaver"/> over every assembly that can declare or use a TypedTextAsset field.</summary>
	sealed public class TypedTextAssetPostProcessor : ILPostProcessor
	{
		const string RuntimeAssembly = "hoZer.Utilities";

		public override ILPostProcessor GetInstance() => this;

		public override bool WillProcess(ICompiledAssembly compiledAssembly)
		{
			return compiledAssembly.Name == RuntimeAssembly
				|| compiledAssembly.References.Any(path => Path.GetFileNameWithoutExtension(path) == RuntimeAssembly);
		}

		public override ILPostProcessResult Process(ICompiledAssembly compiledAssembly)
		{
			byte[] symbols = compiledAssembly.InMemoryAssembly.PdbData;
			bool hasSymbols = symbols != null
				&& symbols.Length > 0;

			using ReferenceResolver resolver = new(compiledAssembly);
			ReaderParameters reading = new()
			{
				AssemblyResolver = resolver,
				ReadSymbols      = hasSymbols,
			};

			if (hasSymbols)
			{
				reading.SymbolReaderProvider = new PortablePdbReaderProvider();
				reading.SymbolStream         = new MemoryStream(symbols);
			}

			AssemblyDefinition assembly = AssemblyDefinition.ReadAssembly(
				new MemoryStream(compiledAssembly.InMemoryAssembly.PeData),
				reading);
			resolver.Add(assembly);

			List<DiagnosticMessage> diagnostics = new();
			bool changed = new TypedTextAssetWeaver(assembly.MainModule, diagnostics).Weave();

			if (!changed)
				return new ILPostProcessResult(null, diagnostics);

			MemoryStream wovenAssembly = new();
			MemoryStream wovenSymbols = new();
			WriterParameters writing = new() { WriteSymbols = hasSymbols };

			if (hasSymbols)
			{
				writing.SymbolWriterProvider = new PortablePdbWriterProvider();
				writing.SymbolStream         = wovenSymbols;
			}

			assembly.Write(wovenAssembly, writing);

			return new ILPostProcessResult(
				new InMemoryAssembly(
					wovenAssembly.ToArray(),
					hasSymbols ? wovenSymbols.ToArray() : symbols),
				diagnostics);
		}
	};
};
