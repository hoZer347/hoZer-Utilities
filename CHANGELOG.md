# Changelog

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
