<#
.SYNOPSIS
	Builds the Asset Store .unitypackage: the package under Assets, its EditMode and PlayMode tests, the Asset Store Validator, then the export.

.DESCRIPTION
	Writes Build~/<display name> <version>.unitypackage, Build~/validation.json and Build~/tests <platform>.xml beside the package.
	Exits non-zero when a test or a validator check fails.
#>
param(
	[string] $UnityVersion = ''
)

$ErrorActionPreference = 'Stop'

#region Constants

$AssetStoreTools = 'https://github.com/Unity-Technologies/com.unity.asset-store-tools.git?path=/com.unity.asset-store-tools#12.0.0'
$TestFramework = '1.6.0'
$AssetFolderName = 'hoZer Utilities'
$Category = 'Tools'
$CpuShare = 0.8
$TestsFailedExitCode = 2
$TestPlatforms = @('EditMode', 'PlayMode')
$Excluded = @('package.json', 'package.json.meta', 'CLAUDE.md', 'CLAUDE.md.meta', 'Tools~', 'Build~', '.git', '.gitignore', '.gitattributes', '.npmignore')

#endregion

#region Paths

$packageRoot = Split-Path $PSScriptRoot -Parent
$package = Get-Content (Join-Path $packageRoot 'package.json') -Raw | ConvertFrom-Json
$build = Join-Path $packageRoot 'Build~'
$project = Join-Path ([IO.Path]::GetTempPath()) "$($package.name)-asset-store"
$content = Join-Path $project "Assets\$AssetFolderName"

#endregion

#region Unity

function Find-Unity
{
	$hubEditors = Join-Path $env:ProgramFiles 'Unity\Hub\Editor'
	$secondary = Join-Path $env:APPDATA 'UnityHub\secondaryInstallPath.json'
	$roots = @($hubEditors)

	if (Test-Path $secondary)
	{
		$extra = (Get-Content $secondary -Raw | ConvertFrom-Json)
		if ($extra)
		{ $roots += $extra }
	}

	$wanted = if ($UnityVersion) { $UnityVersion } else { "$($package.unity)." }
	$editor = $roots | Where-Object { Test-Path $_ } | ForEach-Object { Get-ChildItem $_ -Directory } |
		Where-Object { $_.Name.StartsWith($wanted) } | Sort-Object { [version]($_.Name -replace '[a-z].*$', '') } | Select-Object -Last 1

	if (-not $editor)
	{ throw "No Unity $wanted editor is installed." }

	return Join-Path $editor.FullName 'Editor\Unity.exe'
}

function Invoke-Unity
{
	param(
		[string[]] $Arguments,
		[string] $Log
	)

	$workers = [Math]::Max(1, [int]([Environment]::ProcessorCount * $CpuShare))
	$all = @('-batchmode', '-nographics', '-projectPath', "`"$project`"", '-logFile', "`"$Log`"", '-job-worker-count', "$workers") + $Arguments
	$process = Start-Process -FilePath $unity -ArgumentList $all -WindowStyle Hidden -Wait -PassThru

	return $process.ExitCode
}

#endregion

#region Project

$unity = Find-Unity

if (Test-Path $project)
{ Remove-Item $project -Recurse -Force }

New-Item -ItemType Directory -Force (Join-Path $project 'Packages'), (Join-Path $project 'Assets\Editor'), $content, $build | Out-Null

$dependencies = [ordered]@{ 'com.unity.asset-store-tools' = $AssetStoreTools; 'com.unity.test-framework' = $TestFramework }
foreach ($dependency in $package.dependencies.PSObject.Properties)
{ $dependencies[$dependency.Name] = $dependency.Value }

[ordered]@{ dependencies = $dependencies } | ConvertTo-Json -Depth 5 | Set-Content (Join-Path $project 'Packages\manifest.json') -Encoding utf8

Get-ChildItem $packageRoot -Force | Where-Object { $Excluded -notcontains $_.Name } | Copy-Item -Destination $content -Recurse -Force
Get-ChildItem $content -Recurse -Force -Include 'CLAUDE.md', 'CLAUDE.md.meta' | Remove-Item -Force
Copy-Item (Join-Path $PSScriptRoot 'AssetStoreExport.cs') (Join-Path $project 'Assets\Editor')

#endregion

#region Tests

foreach ($platform in $TestPlatforms)
{
	$tests = Join-Path $build "tests $platform.xml"
	$log = Join-Path $build "tests $platform.log"
	$exit = Invoke-Unity -Arguments @('-runTests', '-testPlatform', $platform, '-testResults', "`"$tests`"") -Log $log

	if ($exit -eq $TestsFailedExitCode)
	{ throw "$platform tests failed, see $tests." }

	if ($exit -ne 0)
	{ throw "Unity exited with $exit running the $platform tests, see $log." }
}

#endregion

#region Validate and export

$env:HOZER_EXPORT_FOLDER = "Assets/$AssetFolderName"
$env:HOZER_EXPORT_CATEGORY = $Category
$env:HOZER_EXPORT_VALIDATION = Join-Path $build 'validation.json'
$env:HOZER_EXPORT_PACKAGE = Join-Path $build "$AssetFolderName $($package.version).unitypackage"

$exit = Invoke-Unity -Arguments @('-executeMethod', 'AssetStoreExport.Run') -Log (Join-Path $build 'export.log')

if ($exit -ne 0)
{ throw "Validation or export failed ($exit), see $(Join-Path $build 'export.log') and $env:HOZER_EXPORT_VALIDATION." }

Remove-Item $project -Recurse -Force
Write-Output $env:HOZER_EXPORT_PACKAGE

#endregion
