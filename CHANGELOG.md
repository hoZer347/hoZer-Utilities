# Changelog

## [1.1.0] - 2026-12-09

- State machines run on their own `Update`, `FixedUpdate` and `LateUpdate`. The hidden `StateMachineTicker` object is gone.
- A machine's Unity messages are protected, so a subclass declaring its own `Update` gets a compiler warning. Override `OnUpdate`, `OnPhysics` and `OnLateUpdate` instead.

## [1.0.0] - 2026-12-08

- First release: state machines, attributes and modifiers, a dialogue manager, a GPU sprite flipbook, algorithms (A*, flood fill, line of sight), health, sound voices, spells and status effects.
- The state machine monitor opens from Window > hoZer's Utilities > State Machines.
