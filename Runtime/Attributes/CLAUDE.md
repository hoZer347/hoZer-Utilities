# Attributes

Moved out of the root `CLAUDE.md`.

## Attributes

`Attribute<T>` is a base value plus stacking modifiers and triggers.

- **Never poll an attribute to see if it changed.** `AttributeBase.Changed` fires on every
  invalidation. Subscribe in `OnEnable`, unsubscribe in `OnDisable`. C# events are dropped by
  domain reloads, so that placement re-wires itself after a recompile and `Awake` does not.
- `AttributeBase.TryGetNumbers` returns **false** for value types that are not numbers; handle
  that rather than printing a zero.
- Prefer `Md_ScaleInt` over `Md_MulInt` for anything that turns a ratio into a stat. `Md_MulInt`
  truncates, which eats the whole bonus on small numbers: an ATK of 2 scaled by 1.41 is still 2.
