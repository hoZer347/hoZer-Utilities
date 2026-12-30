# Changelog

## [4.4.0] - 2026-12-29

- Derive from `TypedTextAsset`, a `TextAsset`, for a field type that holds one kind of text: `[Serializable, TextAssetFolder("Text/Dialogues")] public sealed class DialogueAsset : TypedTextAsset { };`. The field's picker lists only the .txt files under that folder, and a picked file stays through a save, a reload and a build.
- Such a field works in a single field only. An array, a list, a generic field, or passing the field by `ref` or `out` is a compile error.
- New dependency: `com.unity.nuget.mono-cecil`, for the `CodeGen` assembly that stores these fields as `TextAsset`.
- Fixed: a `DialogueManager` that starts without a `Script` waits for one instead of logging an error and disabling itself. `Begin` still reports a missing script.

## [4.3.0] - 2026-12-22

- Assets > Create > Text makes an empty .txt in the selected Project folder and starts renaming it, like Unity's own Create entries.

## [4.2.0] - 2026-12-22

- A `[SerializeField]` State field on a machine, `State<T>` or plain, single or in a list, gets the state dropdown and keeps the picked state's type and values. A `State<T>` field used to not serialize at all, and a plain one held only a bare `State`.

## [4.1.0] - 2026-12-22

- `DialogueManager` has `[Worm]`/`[/Worm]` (a crest travelling along the letters) and `[Rainbow]`/`[/Rainbow]` (cycling hues), drawn by the new `DialogueTextEffects` component on the text box. `[Clear]`, the end of a dialogue and a new `TextMesh` carry or drop them as expected.
- `[Link]`/`[/Link]` underline their text in `LinkColour`.

## [4.0.0] - 2026-12-22

- A `[SerializeReference]` State field on any object, `State<T>` or plain, single or in a list, is picked from a searchable dropdown of every state type it can hold, with the picked state's fields under it. A `State<T>` field lists the states focused on T. A plain State field on a machine lists its own states and unfocused ones, elsewhere every state.
- `<New>` and New on such a field scaffold a state focused on the field's T, or on the owning machine for a plain field, and `<New>` assigns it once it compiles.
- Breaking: `StateDropdown` takes the types to list and whether to offer `<New>` instead of the machine type. `CreateStateMenu.CreateFocusedState` takes the focus type and the full path of the field to fill.

## [3.1.0] - 2026-12-22

- Scripts from Create > hoZer's Utilities (State, State Machine, Net State Machine, Dialogue) are no longer wrapped in `namespace hoZer`. They start with `using hoZer;` in its own group instead.
- A state created from a machine's StateReference field lands in the global namespace and brings the machine's namespace in as a `using`. A machine in a project namespace used to get a state that could not see `State` and did not compile.

## [3.0.0] - 2026-12-22

- Breaking: `SetParallel`, `PushParallel` and `PushParallelFirst` are gone from `IStateMachine`, every machine, `State` and `StaticStateMachine`. `SetState`, `Push` and `PushFirst` take two to eight type arguments instead and return the group as a typed tuple: `var (a, b, x) = Push<St_A, St_B, St_X>(x);`. Type arguments past the passed states are created with `new()`, and passed states come back after them, typed as passed.
- A group set with `SetState` runs at once even when states are queued. `SetParallel` used to queue the group last, so the first queued state ran instead.

## [2.16.0] - 2026-12-22

- Breaking: `DialogueManager.Attach` is gone. Set the wiring directly instead, at any time: `TextMesh`, `ContinueText`, `Script`, `TMPFont` and `VoiceClip`.
- A new `TextMesh` takes the page as it stands, so a running dialogue streams on in the new box, and the old box is emptied. A new `TMPFont` reaches the box at once. A new `Script` streams from the next `Begin()`.
- Setting `TextMesh` or `Script` to null makes the next `Begin` report it and stop, as a manager wired without them does.

## [2.15.0] - 2026-12-16

- `Proceed()` with nothing queued exits the current state once and leaves the machine with no state (`Current` is null). The state used to get `OnExit` but stay current, so it kept updating and was exited again on every later `Proceed()`.
- A parallel group whose states have all proceeded exits too, instead of staying current with nothing in it.
- `Proceed()` from inside an `OnExit` no longer exits the same state again; the outer `Proceed()` enters whatever is first in the queue once `OnExit` returns, so `SetState` or `Push` there routes the machine.
- A state is taken off the queue before its `OnEnter`, so `PushFirst` there queues behind it and `Proceed()` there moves on once.

## [2.14.0] - 2026-12-16

- `DialogueManager` streams a space and goes straight on to the next character, with no wait after it, including across a rich text tag. `StreamNext` reveals and voices one step of the stream.

## [2.13.0] - 2026-12-16

- `DialogueManager.IsFinished` reads true once a dialogue reaches its end. Each `Begin` puts it back to false.
- `Begin` during a running dialogue starts the new one straight away. The old run's queued states used to play first, and its end then stuck the new run.

## [2.12.0] - 2026-12-16

- Breaking: `St_Custom` hooks are plain delegate fields again, so `=` takes bare lambdas: `onEnter = () => Load()`. Each hook is an `Action`, and its `With` twin gets the state: `onUpdateWith = self => ...`, `onEnterWith = (last, self) => ...`, `onExitWith = (next, self) => ...`. Both run, the plain one first. Every hook starts as an empty `() => { }` callback, and one set to null does nothing. `StateHook` and `TransitionHook` are gone.

## [2.11.0] - 2026-12-16

- Scenes, prefabs and assets that saved a `CustomState` in a `StateReference` load it as `St_Custom` again; 2.9.0 left them null.
- `St_Custom` hooks take an `Action`, an `Action<State>` (the state itself) or, for `onEnter` and `onExit`, an `Action<State, State>` (the last or next state, null when there is none, then itself). Add them with `+=`, remove them with `-=`, or list them in an initialiser: `new St_Custom { onUpdate = { () => Tick(), self => self.stateMachine.Proceed() } }`. `=` takes a delegate value or `null` to clear.
- Breaking: a bare lambda or method group can no longer be assigned with `=` (CS1660 and CS0428: C# can't convert either to a non-delegate type); use `+=` or the initialiser form. A hook is invoked with `.Invoke(...)` rather than called directly, and never reads as null. `St_Custom` is now sealed.
- `St_Custom` gains `onLateUpdate` and `onGizmos`. A hook left unset or set to null does nothing instead of throwing `NullReferenceException`, including on instances Unity deserialises.

## [2.10.0] - 2026-12-16

- `PushParallel<A, B>()`, up to four type arguments, creates the states, queues them as one parallel group and returns them as a typed tuple to set up before they enter. States already made can follow as arguments, `PushParallel<A>(made)`, and come back after the created ones as `State`. On every machine, `StaticStateMachine` and inside a `State`.

## [2.9.0] - 2026-12-16

- Breaking: `CustomState` is renamed `St_Custom`, matching its file and the other states.

## [2.8.0] - 2026-12-15

- `State.Focus`: a plain `State` reaches its machine as a `StateMachineBase`, the new MonoBehaviour base every `StateMachine` derives from. `State<T>.Focus` still returns `T`. A plain `State` on a `NetStateMachine` gets null; use `State<T>` there.

## [2.7.0] - 2026-12-15

- Breaking: `StaticStateMachine.Instance` is no longer public. Drive the machine through its static members; the host component is private to the class.

## [2.6.0] - 2026-12-14

- Global Shader Settings: initialisers expand `#define` macros, object-like and function-like, so `float4 _Tint = rgb(0.5, 0.25, 0.1);` reads its colour. Macros come from the include and every project include it pulls in, found the way bare shader includes are, and saving any include refreshes the settings.

## [2.5.0] - 2026-12-13

- Shader regions: `#pragma region` and `#pragma endregion` in a .shader no longer raise Unity's "Unrecognized #pragma directive" warning. Unity's pragma list is fixed, so a shader holding them is compiled again with those lines commented out, when the editor loads, after every asset refresh and whenever Unity logs the warning. Other warnings stay, with their line numbers.
- Fixed: `PackagePath.FolderOf` threw `ArgumentOutOfRangeException` (breaking new script styling and the state Create menu) when the package assembly had been compiled at another location, such as after switching the manifest from a local folder to git. The folder is now found from the asset database.
- The built-in include names are read once per domain instead of on every shader import and sync.

## [2.4.0] - 2026-12-13

- Bare shader includes: `#include "Standard Globals.cginc"` in a .shader, .compute or .raytrace finds any .cginc, .hlsl or .glslinc under Assets by file name. The package writes a generated one line stub per include at the project root, and a shader reimports when a stub it uses changes.
- Two includes sharing a file name make the stub a compile error naming both paths; an include named like a Unity built-in (`UnityCG.cginc`) is reported in the console, as Unity's own always wins. Projects should gitignore `/*.cginc`, `/*.hlsl` and `/*.glslinc`.

## [2.3.0] - 2026-12-12

- Global Shader Settings: Assets > Create > hoZer's Utilities > Global Shader Settings creates `Resources/GlobalShaderSettings`, an asset listing every global uniform (`float`, `half`, `fixed`, `int`, `uint`, `bool` and their 2 to 4 component vectors) declared in the .cginc or .hlsl includes it points at. Adding `float _Foo = 3;` to an include makes `_Foo` appear with default 3, with no C# change.
- Values are pushed with `Shader.SetGlobal*` in edit mode (on import, after a domain reload and on every inspector edit) and in play mode (before the first scene loads). Edited values survive an include being edited; each row has a reset button back to the include's default.
- The Create entry greys out once one exists. Selecting an include first adds it as the source.
- Create menu folder helpers moved to `ProjectFolders`, shared with the Static State Machine prefab.

## [2.2.0] - 2026-12-12

- Every script Unity creates (Create menu, `ProjectWindowUtil.CreateScriptAssetWithContent`, `AssetDatabase.CreateAsset`) comes out tab indented, in every project using the package and every editor version.
- A script made from one of Unity's built-in Create menu templates (MonoBehaviour, ScriptableObject, Empty C#, test, Playables, StateMachineBehaviour, Scene Template Pipeline, asmdef, asmref and the shaders) gets the package's version instead: tabs, Allman, no template comments, one parameter per line.
- A project's own `Assets/ScriptTemplates` and other packages' templates are kept, only their indentation becomes tabs. Scripts already in a project are never touched.
- The `<New>` state scaffold goes through Unity's script creation, so it gets the project's line endings too.

## [2.1.0] - 2026-12-11

- Assets > Create > hoZer's Utilities > Static State Machine creates the `Resources/StaticStateMachine` host prefab in a `Resources` folder in the selected Project folder, or `Assets/Resources`. It greys out once one exists.
- A console warning, and a warning in the Static State Machine window, list every prefab that loads as `Resources/StaticStateMachine` when there are two or more.
- Fixed: Create Prefab in the Static State Machine window saved into the package's own folder, which is read-only when the package is installed from git or a registry. It now shares the Create menu's location.
- Fixed: `<New>` on a state reference of a machine whose script is in the package (`DialogueManager`, `St_Spell`, `St_SpriteFacing`, `St_StatusEffects`) scaffolded the state into the package. It now goes to `Assets/States/<machine>`.
- A `StaticStateMachine` already in a scene becomes the host instead of a second one spawning, and moves to DontDestroyOnLoad (out of its parent if it has one). A host placed after one is running, such as its scene loading again, stands down.
- The package no longer ships a `StaticStateMachine` prefab. It had no start state, so the host boots the same without it.

## [2.0.0] - 2026-12-09

- `StaticStateMachine` is driven through static members: `StaticStateMachine.Push<St_Loading>()` instead of `StaticStateMachine.Instance.Push<St_Loading>()`. Every `IStateMachine` operation and `Current` is static.
- Breaking: the operations are no longer reachable through `StaticStateMachine.Instance`, nor through `Focus` in a `State<StaticStateMachine>`. Call the static members instead. `Instance` stays as the host component.
- Without a host (outside play mode) the operations throw `InvalidOperationException` and `Current` is null.
- With `STATIC_STATEMACHINE_NET`, the editor and test assemblies reference FishNet, so the editor window and tests compile against the networked host.

## [1.1.0] - 2026-12-09

- State machines run on their own `Update`, `FixedUpdate` and `LateUpdate`. The hidden `StateMachineTicker` object is gone.
- A machine's Unity messages are protected, so a subclass declaring its own `Update` gets a compiler warning. Override `OnUpdate`, `OnPhysics` and `OnLateUpdate` instead.

## [1.0.0] - 2026-12-08

- First release: state machines, attributes and modifiers, a dialogue manager, a GPU sprite flipbook, algorithms (A*, flood fill, line of sight), health, sound voices, spells and status effects.
- The state machine monitor opens from Window > hoZer's Utilities > State Machines.
