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
	"com.hozer.utilities": "1.1.0"
}
```

It then shows in the Package Manager under My Registries.

## Contents

- `Runtime/State Machine`: `StateMachine<_Focus>`, `State<_Focus>`, `StaticStateMachine`, `NetStateMachine` (FishNet only).
- `Runtime/Attributes`: `Attribute<T>` fields and their modifiers.
- `Runtime/Dialogue Manager`: a dialogue runner built on the state machine.
- `Runtime/General`: `Duration`, `Gait`, `SpeedManager`, scene references.
- `Runtime/Sprite Manager`: a GPU sprite flipbook. See its README.
- `Editor`: inspectors, the state machine monitor (Window > hoZer's Utilities > State Machines) and the Create menu templates.
- `Tests/Editor` and `Tests/Runtime`: EditMode and PlayMode tests. List the package under `testables` in `Packages/manifest.json` to run them.

## Licence

MIT, see `LICENSE.md`. Third-party code is listed in `Third Party Notices.md`.
