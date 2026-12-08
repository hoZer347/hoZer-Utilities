# Sprite Manager

A replacement for `SpriteRenderer`. It draws one cell of a sprite sheet on a shared quad and walks
that cell along its row over time. The walking happens in the shader; the component only pushes
parameters when something changes.

| File | Does |
| --- | --- |
| `SpriteManager.cs` | The component. Owns the authored values, pushes them into a `MaterialPropertyBlock`, measures clip lengths. |
| `SpriteSheetScanner.cs` | Reads a sheet's pixels. `Measure` is the only part of it anything calls. |
| `Flipbook.shader` | `hoZer/Flipbook`. Picks the cell, samples it, draws the outline and the ground shadow. |
| `Resources/Flipbook.mat` | The one shared material. Every sprite uses it; per-sprite values ride in a property block. |
| `Facing/St_SpriteFacing.cs` | A state machine beside a `SpriteManager` that plays idle or walk rows facing the way the object moves, judged against the camera. |

There is no custom inspector. `SpriteFacingTests` covers the Facing machine; the component itself has
no tests. The Enemy prefab carries one on its `Sprite` child.

## Three things that fail quietly

**Cell size is authored, not measured.** `spriteSize` is a serialized `Vector2Int`, and the sheet is
read as a plain grid of it: no Sprite assets, no import slicing, nothing to look at in the Sprite
Editor. Several cell sizes divide a sheet evenly and only one is right, and nothing tells you which.

**What is measured is clip lengths, and that needs Read/Write Enabled.** `Section()` reads the
pixels through `SpriteSheetScanner.Measure`. On a texture imported without Read/Write it returns
false having touched nothing, so the stored `clipLengths` stand: a sheet swapped in under a
non-readable import keeps the previous sheet's timing and says so nowhere. Nothing decodes the
source PNG as a fallback.

**The quad hangs off the pivot and is deliberately not grounded on ink.** Grounding a clip on its
own measured footing looks like the fix and makes the sprite hop between clips, because a lunge
reaches further down its cell than an idle does. `MeasureContent` and `MeasureClipContent` are what
such a scheme would read; both sit on the scanner and nothing in the tree calls either.

## Reading the sheet

- **Row 0 is the top of the sheet.** The scanner and the shader both count clip rows downward from
  the top, so a clip index reads the way the sheet looks in an image editor. Pixel row 0 is the
  bottom, so both convert.
- A clip runs to its **last** non-empty cell, so a deliberate blank frame mid-animation survives
  while trailing padding is trimmed. `emptyAlphaThreshold` is the alpha at or above which a pixel
  counts as ink.
- `Section()` records what it measured against, in `scannedSheet` and `scannedSize`. `OnValidate`
  re-measures when either has moved and `autoDetectClipLengths` is on. That field is read only by
  `NeedsSectioning`, which `OnValidate` asks: the `Sheet` and `SpriteSize` setters call `Section()`
  either way.
- Measuring adopts the current clip's length into `animationLength`, and so does changing `Clip`. A
  hand-set `AnimationLength` stands only until one of those happens.
- **A frame count longer than its row makes the sprite blink.** The shader walks `animationLength`
  frames along the row regardless of how many were drawn, so the overshoot samples empty cells and
  the sprite vanishes for exactly those frames. On a prefab instance the count is a serialized
  override, so it outlives the clip and the sheet it was measured for.

## The quad

- `_Quad` is the rect the shader stretches the shared mesh into: middle in XY, size in ZW, local
  units. `pivot` says where the transform sits inside the cell, normalised, and `(0.5, 0)` puts the
  origin at the feet.
- **Never generate a mesh per sprite.** Every sprite shares Unity's built-in quad. A generated
  `Mesh` cannot be serialised, so on a prefab instance the `MeshFilter` override records
  `m_Mesh: null` and the sprite blanks every time Unity reapplies the instance.
- The shared mesh's own bounds say nothing about how big this sprite draws, so `Push` writes
  `localBounds` by hand and gives it depth for the billboard's reach. Flatten that back and a tilted
  sprite is culled by the very tilt that made it visible.
- `Scale` multiplies the sprite's natural size on the quad rather than on `Transform.localScale`,
  and the quad grows away from the pivot, so with the pivot at the feet they stay planted.
- The shader tags `DisableBatching`. Its vertices are built in object space around the object's own
  origin, and dynamic batching bakes the transform into them and draws with an identity
  object-to-world, which puts the sprite at the wrong size in the wrong place.

## The shader

- **Looping clips are stateless.** The frame cursor comes from `_Time.y`, the one clock every draw
  in the frame shares, so two sprites at the same rate are in phase however far apart they started
  and the CPU ticks nothing. A one-shot has no shared phase to ride, so it measures from the start
  time `Restart()` stamps and parks on its last frame.
- `_Anim.w` offsets one sprite out of that lockstep. The component always pushes zero and exposes
  nothing for it, so a crowd driven by `SpriteManager` marches as a chorus line.
- Billboarding is the material's `_Billboard` toggle, on by default. The vertex shader places the
  corners around the pivot's position in view space and throws the object's rotation away, so the
  sprite squares to the camera at any pitch and `spin` is how anything that must point somewhere
  says so.
- The outline is a neighbourhood test inside the sprite pass, not a pass of its own: a fragment the
  art does not cover takes eight taps around itself and draws `outline` where one lands on ink.
  Width is in sheet pixels, so the ring holds its thickness relative to the art at any `Scale`.
  Alpha 0 turns it off. The tint's alpha multiplies it, so a sprite fading out takes its ring with
  it rather than leaving a hard shape behind.
- **The shadow pass is present and always clips out, before rasterising.** A transparent
  `_ShadowColor` collapses the shadow quad in the vertex stage, so no fragment is shaded for it. It projects the same silhouette onto the
  ground as a real directional shadow, read off the `_FlipbookSun` shader global. Nothing in this
  tree sets that global, and `Push` writes `_ShadowColor` fully transparent with no field behind it.
  Turning the shadow on means pushing both, and the global has to stay a global: a material property
  would take precedence over it and pin every scene to whatever angle the shared asset was last
  saved with.
- `SampleCell` reads outside the cell as empty, so no frame bleeds into the one next door and art
  running right to the cell edge is ringed up to that edge and no further.
- **The material must be the Flipbook material.** A `MeshRenderer` never arrives with a null
  material; Unity hands it `Default-Material`, which ignores every property the component sets and
  draws a blank lit quad that looks exactly like nothing happening. `Cache()` replaces anything not
  running `hoZer/Flipbook`.

## In the editor

`[ExecuteAlways]`, so the sprite draws with the game stopped.

- **The editor only ticks the component when something asks for a repaint**, so after setting sheets
  from a script expect the old art until an `Update` runs.
- `OnValidate` defers its work by a tick, because sectioning can reimport the texture and
  `OnValidate` may not.
- Nothing compares last-pushed state against the fields. Values reach the shader through the
  property setters and through `OnValidate`, so a script writing a serialized field directly, or an
  animation clip driving one, changes nothing until a setter runs.

## Using it

- `Clip` ignores an assignment of the value it already holds, so a looping clip is never stuttered
  by a redundant one. Re-triggering a one-shot is `Play(clip)`, which restarts either way.
- `Finished` answers for a one-shot only, and reads false while `animationSpeed` is zero.
- `WorldSize` is the drawn size in world units; `ClipCount` and `MeasuredLengthOf` report what the
  last section found.

## Facing

- `St_SpriteFacing` senses its own flat movement each `LateUpdate`, so whatever moves the object
  needs no hook into it. At or above `walkSpeed` it walks, and it stands once below `standSpeed`
  for `stopDelay`, so speed hovering near one threshold does not flicker.
- Facing is the heading against the camera's flattened forward: mostly across is `Left` or
  `Right`, mostly along is `Up` or `Down`. The heading only updates while walking, so a standing
  sprite keeps the way it last went, and only once movement turns past `turnAngle`, so a
  diagonal path does not flicker between facings.
- `Show` hands the heading and the clip's rows to the Flipbook shader through `_Facing` and
  `_FacingRows`, and the shader picks the row against whichever camera draws it, so the Scene
  and Game views both read right.
- `FacingClips` names the row per facing and the frame rate. The defaults fit the Larchrow sheets:
  idle rows 0 to 3, walk rows 4 to 7, in the order down, left, right, up.
