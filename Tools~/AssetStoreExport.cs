using System;
using System.Collections;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;


public static class AssetStoreExport
{
	const string ToolsAssembly = "asset-store-tools-editor";
	const string SettingsType = "AssetStoreTools.Validator.Data.CurrentProjectValidationSettings";
	const string ValidatorType = "AssetStoreTools.Validator.CurrentProjectValidator";
	const string ValidationType = "AssetStoreTools.Validator.Data.ValidationType";
	const string UnityPackageValidation = "UnityPackage";
	const string FolderVariable = "HOZER_EXPORT_FOLDER";
	const string CategoryVariable = "HOZER_EXPORT_CATEGORY";
	const string ValidationVariable = "HOZER_EXPORT_VALIDATION";
	const string PackageVariable = "HOZER_EXPORT_PACKAGE";
	const int FailStatus = 2;
	const int PassedExitCode = 0;
	const int FailedExitCode = 1;

	public static void Run()
	{
		string folder = Environment.GetEnvironmentVariable(FolderVariable);
		JObject result = Validate(folder, Environment.GetEnvironmentVariable(CategoryVariable));

		File.WriteAllText(Environment.GetEnvironmentVariable(ValidationVariable), result.ToString(Formatting.Indented));

		string[] failed = result["Tests"]
			.Where(t => (int)t["Result"]["Status"] == FailStatus)
			.Select(t => (string)t["Title"])
			.ToArray();

		if (result["Exception"].Type != JTokenType.Null
		    || failed.Length > 0)
		{
			Debug.LogError($"Validation failed: {string.Join(", ", failed)} {result["Exception"]}");
			EditorApplication.Exit(FailedExitCode);
			return;
		}

		AssetDatabase.ExportPackage(folder, Environment.GetEnvironmentVariable(PackageVariable), ExportPackageOptions.Recurse);
		EditorApplication.Exit(PassedExitCode);
	}

	static JObject Validate(
		string folder,
		string category)
	{
		var tools = AppDomain.CurrentDomain.GetAssemblies().First(a => a.GetName().Name == ToolsAssembly);
		var settingsType = tools.GetType(SettingsType);
		object settings = Activator.CreateInstance(settingsType);

		settingsType.GetField("Category").SetValue(settings, category);
		((IList)settingsType.GetField("ValidationPaths").GetValue(settings)).Add(folder);
		settingsType.GetField("ValidationType").SetValue(settings, Enum.Parse(tools.GetType(ValidationType), UnityPackageValidation));

		object validator = Activator.CreateInstance(tools.GetType(ValidatorType), settings);
		object result = validator.GetType().GetMethod("Validate").Invoke(validator, null);
		var serialiser = new JsonSerializerSettings
		{
			ReferenceLoopHandling = ReferenceLoopHandling.Ignore,
			Error = (_, e) => e.ErrorContext.Handled = true
		};

		return JObject.Parse(JsonConvert.SerializeObject(result, serialiser));
	}
};
