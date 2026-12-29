using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Mono.Cecil.Rocks;
using Unity.CompilationPipeline.Common.Diagnostics;


namespace hoZer.CodeGen
{
	/// <summary>
	/// Unity loads a .txt as a TextAsset and nulls any serialized reference to it whose field has a derived type.
	/// This retypes each serialized TypedTextAsset field to TextAsset under its own name and converts at every read and write, so the source keeps the type it declared.
	/// </summary>
	sealed class TypedTextAssetWeaver
	{
		#region Names

		const string BaseType      = "hoZer.TypedTextAsset";
		const string Conversions   = "hoZer.TypedTextAssets";
		const string Marker        = "hoZer.TypedTextAssetFieldAttribute";
		const string UnityObject   = "UnityEngine.Object";
		const string SerializeName = "UnityEngine.SerializeField";
		const string GeneratedName = "System.Runtime.CompilerServices.CompilerGeneratedAttribute";
		const string ListName      = "System.Collections.Generic.List`1";
		const string ReadName      = "Read";
		const string StoreName     = "Store";
		const string ConstructName = "Construct";

		#endregion

		readonly struct Use
		{
			public readonly MethodDefinition  Method;
			public readonly Instruction       Instruction;
			public readonly FieldReference    Field;

			public Use(
				MethodDefinition method,
				Instruction instruction,
				FieldReference field)
			{
				Method      = method;
				Instruction = instruction;
				Field       = field;
			}
		};

		readonly ModuleDefinition module;
		readonly List<DiagnosticMessage> diagnostics;
		readonly Dictionary<string, TypeDefinition> bases = new();

		TypeReference   textAsset;
		MethodReference read;
		MethodReference store;
		MethodReference marker;

		public TypedTextAssetWeaver(
			ModuleDefinition module,
			List<DiagnosticMessage> diagnostics)
		{
			this.module      = module;
			this.diagnostics = diagnostics;
		}

		/// <summary>True when the module changed and has to be written back.</summary>
		public bool Weave()
		{
			List<TypeDefinition> types = module.GetAllTypes().ToList();
			List<FieldDefinition> fields = types.SelectMany(type => type.Fields).Where(IsStoredAsText).ToList();
			List<Use> uses = types.SelectMany(type => type.Methods).Where(method => method.HasBody).SelectMany(Uses).ToList();

			foreach (TypeDefinition type in types)
				CheckCollections(type);

			bool constructed = WriteConstruct();

			if (fields.Count == 0
				&& uses.Count == 0)
				return constructed;

			Import(fields.Select(field => field.FieldType).Concat(uses.Select(use => use.Field.FieldType)).First());

			foreach (IGrouping<MethodDefinition, Use> group in uses.GroupBy(use => use.Method))
				Convert(group.Key, group.ToList());

			foreach (FieldDefinition field in fields)
				Retype(field);

			return true;
		}

		#region Finding

		/// <summary>The TypedTextAsset base of a type, or null for any other type.</summary>
		TypeDefinition BaseOf(TypeReference type)
		{
			if (type == null
				|| type.IsPrimitive
				|| type.IsValueType
				|| type is TypeSpecification
				|| type is GenericParameter)
				return null;

			string key = $"{type.Scope.Name}/{type.FullName}";

			if (bases.TryGetValue(key, out TypeDefinition known))
				return known;

			TypeDefinition current = type.Resolve();

			while (current != null
				&& current.FullName != BaseType)
				current = current.BaseType?.Resolve();

			bases.Add(key, current);

			return current;
		}

		bool IsKind(TypeReference type) => BaseOf(type) != null;

		static bool Has(
			ICustomAttributeProvider provider,
			string attribute)
		{
			return provider.HasCustomAttributes
				&& provider.CustomAttributes.Any(found => found.AttributeType.FullName == attribute);
		}

		static bool IsSerialized(FieldDefinition field)
		{
			return !field.IsStatic
				&& !field.IsInitOnly
				&& !field.IsNotSerialized
				&& (field.IsPublic || Has(field, SerializeName))
				&& !Has(field.DeclaringType, GeneratedName);
		}

		bool IsStoredAsText(FieldDefinition field)
		{
			return IsSerialized(field)
				&& IsKind(field.FieldType);
		}

		IEnumerable<Use> Uses(MethodDefinition method)
		{
			foreach (Instruction instruction in method.Body.Instructions)
				if (instruction.Operand is FieldReference field
					&& IsKind(field.FieldType)
					&& IsConverted(field))
					yield return new Use(method, instruction, field);
		}

		/// <summary>Looked up by name: a referenced assembly may be woven already, and its field a TextAsset.</summary>
		bool IsConverted(FieldReference field)
		{
			FieldDefinition definition = field.DeclaringType.Resolve()?.Fields.FirstOrDefault(found => found.Name == field.Name);

			return definition != null
				&& (Has(definition, Marker) || IsStoredAsText(definition));
		}

		#endregion

		#region Rewriting

		void Import(TypeReference kind)
		{
			TypeDefinition typed = BaseOf(kind);
			ModuleDefinition runtime = typed.Module;
			TypeDefinition conversions = runtime.GetType(Conversions);

			textAsset = module.ImportReference(typed.BaseType);
			read      = module.ImportReference(conversions.Methods.Single(method => method.Name == ReadName));
			store     = module.ImportReference(conversions.Methods.Single(method => method.Name == StoreName));
			marker    = module.ImportReference(runtime.GetType(Marker).GetConstructors().Single(method => !method.IsStatic));
		}

		void Convert(
			MethodDefinition method,
			List<Use> uses)
		{
			MethodBody body = method.Body;
			ILProcessor code = body.GetILProcessor();

			body.SimplifyMacros();

			foreach (Use use in uses)
			{
				Instruction instruction = use.Instruction;
				FieldReference stored = use.Field is FieldDefinition
					? use.Field
					: new FieldReference(use.Field.Name, textAsset, use.Field.DeclaringType);

				if (instruction.OpCode == OpCodes.Ldfld)
				{
					GenericInstanceMethod typedRead = new(read);
					typedRead.GenericArguments.Add(use.Field.FieldType);

					instruction.Operand = stored;
					code.InsertAfter(instruction, code.Create(OpCodes.Call, typedRead));
				}
				else if (instruction.OpCode == OpCodes.Stfld)
				{
					instruction.OpCode  = OpCodes.Call;
					instruction.Operand = store;
					code.InsertAfter(instruction, code.Create(OpCodes.Stfld, stored));
				}
				else if (instruction.OpCode == OpCodes.Ldtoken)
					instruction.Operand = stored;
				else Report($"{Name(use.Field)} can't be passed by ref or out: it is stored as a TextAsset. Copy it to a local first.", method, instruction);
			}

			body.OptimizeMacros();
		}

		void Retype(FieldDefinition field)
		{
			TypeReference kind = field.FieldType;

			if (kind.Resolve().IsAbstract)
				Report($"{Name(field)} can't be serialized: {kind.Name} is abstract.");

			CustomAttribute mark = new(marker);
			mark.ConstructorArguments.Add(new CustomAttributeArgument(marker.Parameters[0].ParameterType, kind));

			field.CustomAttributes.Add(mark);
			field.FieldType = textAsset;
		}

		/// <summary>Writes the call of TextAsset's byte constructor that TypedTextAssets declares, in the assembly that holds it.</summary>
		bool WriteConstruct()
		{
			MethodDefinition construct = module.GetType(Conversions)?.Methods.Single(method => method.Name == ConstructName);

			if (construct == null)
				return false;

			TypeReference bytes = construct.Parameters[1].ParameterType;
			MethodDefinition constructor = module.GetType(BaseType).BaseType.Resolve().GetConstructors().Single(
				method => method.Parameters.Count == 1
					&& method.Parameters[0].ParameterType.FullName == bytes.FullName);

			construct.Body = new MethodBody(construct);
			ILProcessor code = construct.Body.GetILProcessor();
			code.Emit(OpCodes.Ldarg_0);
			code.Emit(OpCodes.Ldarg_1);
			code.Emit(OpCodes.Call, module.ImportReference(constructor));
			code.Emit(OpCodes.Ret);

			return true;
		}

		#endregion

		#region Diagnostics

		/// <summary>Unity would null these without a word.</summary>
		void CheckCollections(TypeDefinition type)
		{
			foreach (FieldDefinition field in type.Fields)
				if (IsSerialized(field)
					&& (type.IsSerializable || IsUnityObject(type) || Has(field, SerializeName))
					&& IsKind(Element(field.FieldType)))
					Report($"{Name(field)} can't be serialized: Unity loads a text file only as a TextAsset. Declare a single field, or a collection of TextAsset.");
		}

		static TypeReference Element(TypeReference type)
		{
			switch (type)
			{
				case ArrayType array:
					return array.ElementType;

				case GenericInstanceType list when list.ElementType.FullName == ListName:
					return list.GenericArguments[0];

				case IModifierType modified:
					return modified.ElementType;

				case GenericParameter parameter when parameter.HasConstraints:
					return parameter.Constraints[0].ConstraintType;

				default:
					return null;
			}
		}

		static bool IsUnityObject(TypeDefinition type)
		{
			TypeDefinition current = type;

			while (current != null
				&& current.FullName != UnityObject)
				current = current.BaseType?.Resolve();

			return current != null;
		}

		static string Name(FieldReference field) => $"{field.DeclaringType.Name}.{field.Name}";

		void Report(
			string message,
			MethodDefinition method = null,
			Instruction instruction = null)
		{
			SequencePoint point = method?.DebugInformation.SequencePoints.LastOrDefault(found => found.Offset <= instruction.Offset);

			diagnostics.Add(new DiagnosticMessage
			{
				DiagnosticType = DiagnosticType.Error,
				MessageData    = message,
				File           = point?.Document.Url,
				Line           = point?.StartLine ?? 0,
				Column         = point?.StartColumn ?? 0,
			});
		}

		#endregion
	};
};
