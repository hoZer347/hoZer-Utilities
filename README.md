# hoZer's Utilities

Unity package `com.hozer.utilities`, namespace `hoZer`, for Unity 6000.3 or newer.

## Install

Add OpenUPM as a scoped registry in `Packages/manifest.json`, then the package:

```json
"scopedRegistries":
[
	{
		"name": "OpenUPM",
		"url": "https://package.openupm.com",
		"scopes": [ "com.hozer" ]
	}
],
"dependencies":
{
	"com.hozer.utilities": "2.3.0"
}
```

It then shows in the Package Manager under My Registries.

## Contents

- `Runtime/State Machine`: `StateMachine<_Focus>`, `State<_Focus>`, `StaticStateMachine`, `NetStateMachine` (FishNet only).
- `Runtime/Attributes`: `Attribute<T>` fields and their modifiers.
- `Runtime/Dialogue Manager`: a dialogue runner built on the state machine.
- `Runtime/General`: `Duration`, `Gait`, `SpeedManager`, scene references, `TypedTextAsset` for text fields kept to one folder.
- `Runtime/Shader Globals`: `GlobalShaderSettings`, the global uniforms of your shader includes as one asset.
- `Runtime/Sprite Manager`: a GPU sprite flipbook. See its README.
- `Editor`: inspectors, the state machine monitor (Window > hoZer's Utilities > State Machines), the Create menu templates and Assets > Create > Text, a new empty .txt named in place.
- `Editor/Script Style`: every script Unity creates comes out tab indented. Files from Unity's own Create menu templates use the Allman, comment-free versions in `Templates`.
- `Tests/Editor` and `Tests/Runtime`: EditMode and PlayMode tests. List the package under `testables` in `Packages/manifest.json` to run them.

## Custom state

`St_Custom` is a state built from callbacks instead of a subclass. Each hook (`onEnter`, `onUpdate`, `onPhysics`, `onLateUpdate`, `onGizmos`, `onExit`) is an `Action`. Its `With` twin is given the state itself: `onUpdateWith` takes an `Action<State>`, and `onEnterWith` and `onExitWith` an `Action<State, State>` given the last or next state (null when there is none) and then itself. Both run, the plain one first. Every hook starts as an empty callback, and one set to null does nothing.

```csharp
St_Custom state = StaticStateMachine.Push<St_Custom>();
state.onEnter = () => SceneManager.LoadScene(path);
state.onUpdate = () => StaticStateMachine.Proceed();
state.onExitWith = (next, self) => Debug.Log(next);
```

## Static state machine

`StaticStateMachine` is one machine for the whole game, hosted on a DontDestroyOnLoad object: one placed in a scene, or one it creates on first use. Drive it through its static members:

```csharp
StaticStateMachine.Push<St_Loading>();
StaticStateMachine.Push(new St_Loading());
StaticStateMachine.Proceed();

State running = StaticStateMachine.Current;
```

`SetState`, `Push` and `PushFirst` with two to eight type arguments run those states side by side as one group, and return them as a typed tuple. Type arguments with no matching argument are created with `new()`, so they can be set up before the group enters. States already made go in as arguments and come back after the created ones, typed as passed. When every state is passed, the types are inferred:

```csharp
var (fadeOut, musicFade) = StaticStateMachine.Push<St_Fade, St_Custom>();
fadeOut.Duration = 0.5f;

var (fadeIn, music) = StaticStateMachine.Push<St_Fade, St_Custom>(musicState);
var (left, right) = StaticStateMachine.SetState(leftState, rightState);
```

Any machine has the same overloads, and a `State` reaches them through its own `SetState`, `Push` and `PushFirst`.

Every `IStateMachine` operation is there: `SetState`, `Push`, `PushFirst`, `AddParallel`, `Proceed`, `Clear`, `Disable`, `Enable` and `Current`. The host only exists in play mode: outside it `Current` is null and the operations throw `InvalidOperationException`.

The host is a `StaticStateMachine` already in a scene when there is one, moved to DontDestroyOnLoad; any later one stands down. Otherwise it boots from a `Resources/StaticStateMachine` prefab when the project has one, else from a bare GameObject. Create it with Assets > Create > hoZer's Utilities > Static State Machine, or Create Prefab in Window > hoZer's Utilities > Static State Machine: both save it into a `Resources` folder in the selected Project folder, or `Assets/Resources` when nothing under Assets is selected. The entry greys out once one exists, and a console warning lists every path when two or more load as `Resources/StaticStateMachine`.

## Global shader settings

`GlobalShaderSettings` holds every global uniform declared in the shader includes (.cginc, .hlsl) you give it, and sets them with `Shader.SetGlobal*` in edit mode and play mode. Create it with Assets > Create > hoZer's Utilities > Global Shader Settings (select an include first to use it as the source), then add more includes in the inspector.

```hlsl
float _PixelSize = 6;
float4 _Tint = float4(1, 1, 1, 1);
```

Each declaration becomes a row with the initialiser as its default and a reset button. Adding or removing a declaration updates the asset when the include is saved. `float`, `half`, `fixed`, `int`, `uint` and `bool` with an optional 2 to 4 suffix are read; `static`, `const`, arrays, matrices and textures are skipped, as is anything inside a function or struct. Initialisers may use `#define` macros, object-like or function-like (`#define rgb(r, g, b) float4(r, g, b, 1)`), from the include itself or any project include it pulls in; editing one of those refreshes the asset too. The asset must stay at `Resources/GlobalShaderSettings`, where it is applied before the first scene loads, and only one may exist.

## Bare shader includes

A shader can write `#include "Standard Globals.cginc"` for any .cginc, .hlsl or .glslinc under Assets, wherever it lives. The package writes a one line stub with that file name at the project root (`#include "Assets/VFX/Standard Globals.cginc"`), which Unity's include search finds last, and a shader that uses a bare name reimports when its stub changes. Stubs are kept in step when an include is added, moved or deleted, and after a domain reload. A file next to the including shader still wins, and `#include "Assets/..."` paths work as before.

Two includes with the same file name make a stub that stops compilation with an error naming both paths, and the console lists them. An include named like one of Unity's own (`UnityCG.cginc`) is never reachable by bare name, because Unity's version always wins; the console reports it and it needs renaming. A file at the root that the package did not generate is never overwritten or deleted.

The stubs are generated, so add `/*.cginc`, `/*.hlsl` and `/*.glslinc` to the project's .gitignore.

## Licence

MIT, see `LICENSE.md`. Third-party code is listed in `Third Party Notices.md`.
