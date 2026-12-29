using System.Collections.Generic;
using System.IO;
using Mono.Cecil;
using Unity.CompilationPipeline.Common.ILPostProcessing;


namespace hoZer.CodeGen
{
	/// <summary>Finds the assemblies a compiled assembly references by the paths Unity compiled it with.</summary>
	sealed class ReferenceResolver : IAssemblyResolver
	{
		readonly Dictionary<string, string> paths = new();
		readonly Dictionary<string, AssemblyDefinition> loaded = new();

		public ReferenceResolver(ICompiledAssembly assembly)
		{
			foreach (string path in assembly.References)
				paths[Path.GetFileNameWithoutExtension(path)] = path;
		}

		/// <summary>Answers for the assembly being processed, which references may point back to.</summary>
		public void Add(AssemblyDefinition assembly) => loaded[assembly.Name.Name] = assembly;

		public AssemblyDefinition Resolve(AssemblyNameReference name) => Resolve(name, new ReaderParameters());

		public AssemblyDefinition Resolve(
			AssemblyNameReference name,
			ReaderParameters parameters)
		{
			if (loaded.TryGetValue(name.Name, out AssemblyDefinition assembly))
				return assembly;

			if (!paths.TryGetValue(name.Name, out string path))
				return null;

			parameters.AssemblyResolver = this;
			parameters.ReadSymbols      = false;
			assembly = AssemblyDefinition.ReadAssembly(new MemoryStream(File.ReadAllBytes(path)), parameters);
			loaded.Add(name.Name, assembly);

			return assembly;
		}

		public void Dispose()
		{
			foreach (AssemblyDefinition assembly in loaded.Values)
				assembly.Dispose();
		}
	};
};
