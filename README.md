# Driftline

A little hovering droid, one long line of light, and a very long drop.

---

## About

Driftline is a short 3D platformer. You play a small hovering droid running one
continuous course made of floating slabs, strung out over a dark and foggy void.
There are gaps to clear, lifts to ride, laser beams sweeping across the path,
crushers that drop on you, and a volley of homing shots in the back half.
Scattered along the way are light shards, and about half of them sit somewhere
you probably shouldn't go.

This is my first real go at 3D in Unity. I kept it small on purpose. One level,
one goal, and only four things you can actually do: run, jump, double jump,
dash. I wanted to get a feel for how 3D space, physics and cameras actually
behave before trying to build something with more parts to it. All of the art
and sound is generated in code from Unity primitives, so there's nothing
downloaded anywhere in the project.

It started out as the Unity Essentials obstacle course tutorial and got rebuilt
from there.

---

## Requirements

| | |
|---|---|
| Unity | `6000.5.6f1` (Unity 6) |
| Render pipeline | Universal RP `17.5.0` |
| Camera | Cinemachine `3.1.7` |
| Input | Input System `1.20.0` (project is set to **Both**) |
| UI | TextMeshPro (via `com.unity.ugui`) |

TextMeshPro Essential Resources are already imported into `Assets/TextMesh Pro`,
so there's nothing to set up on first open.

---

## Getting started

Open the project in Unity 6, then either:

- open `Assets/Scenes/MainMenu.unity` and press Play for the full flow, or
- open `Assets/Scenes/SampleScene.unity` to go straight into the level.

Both scenes are already in Build Settings, with the menu at index 0 and the
level at index 1.

---

## Controls

| Action | Keyboard | Gamepad |
|---|---|---|
| Move | `WASD` or arrow keys | Left stick |
| Jump | `Space` | A / South |
| Double jump | `Space` again in mid-air | A / South again |
| Higher jump | Hold `Space` | Hold A / South |
| Dash | `Shift` | X / West, or RB |
| Pause | `Esc` | Start |
| Restart | `R` | Select |

Movement is camera relative, so the controls stay the same even when the camera
angle changes between zones.

---

## How to play

Get to the glowing gate at the far end.

If you fall past the kill height, touch anything magenta, or get clipped by a
projectile, you go back to your last checkpoint rather than the start.
Checkpoints are the wider pads with two pylons on them, and they light up cyan
once you've banked one.

The shards are optional. Seven of them are on the main route and seven are off
it, either on side platforms or floating over a gap, so getting those costs you
some risk. The HUD keeps track of your time, how many times you've reset, and
how many shards you've picked up. Finishing saves a best time per level into
`PlayerPrefs`.

Dying doesn't really cost you anything. The whole course is built around
retrying quickly.

---

## The level

It's one horizontal run, roughly 215 units long and only about 8 tall. Six
zones, each ending in a checkpoint:

| Zone | What it's for |
|---|---|
| **A, Arrival** | Plain jumps over gradually widening gaps |
| **B, Lifts** | Moving platforms (amber trim means it moves) |
| **C, Beams** | Timing your jumps over rotating laser bars |
| **D, Crushers** | Reading the warning flash and moving between drops |
| **E, Depth** | The route jogs sideways while a homing volley crosses it |
| **F, Gauntlet** | Long gaps that need the double jump and the dash |

All in: 28 platforms, 2 moving platforms, 2 spinner beams, 3 crushers, 4 homing
projectiles, 14 shards, 6 checkpoints, 6 hint triggers and 3 camera zones.

### Colour language

Colour does most of the work of telling you what's what, so you can read a
hazard before you're close enough to think about it.

| Colour | Meaning |
|---|---|
| Cyan | Safe. Platforms, checkpoints, and you |
| Amber trim | This platform moves |
| Magenta | This will kill you |
| Gold | A shard |
| Warm white | The goal |

---

## How it's put together

### The event hub

Gameplay never talks to the UI, audio or effects directly. Everything gets
announced through one static class, `GameEvents`:

```
Jumped, DoubleJumped, Landed, Dashed, Died, Respawned,
CheckpointReached, Collected, Hint, Finished
```

`HUD`, `AudioDirector`, `FxKit` and `CameraRig` all subscribe to it. The nice
part is that adding a new reaction to something never means going back and
editing whatever caused it.

One thing worth knowing: the static events get cleared in a
`[RuntimeInitializeOnLoadMethod]`. Without that, listeners from a previous run
can survive into the next one if you have domain reload turned off.

### Scripts

**Player**

| Script | What it does |
|---|---|
| `PlatformerController` | Movement, jump, double jump, dash, ground checks, respawn |
| `PlayerVisuals` | Squash and stretch, lean, the orbiting ring, floating pods, visor pulse |
| `LandingIndicator` | Projects a soft disc below you so you can judge depth |

**Level**

| Script | What it does |
|---|---|
| `MovingPlatform` | Kinematic lift or ferry. Exposes `Velocity` so the player gets carried along |
| `Crusher` | Repeating dropper. Hangs, flashes a warning, falls, resets |
| `Spinner` | Constant rotation, in degrees per second |
| `Hazard` | Anything that sends you back to your checkpoint on contact |
| `Checkpoint` | Moves your respawn point and lights its pylons |
| `Collectible` | A shard. Spins, bobs, counts itself |
| `GoalTrigger` | The end of the course |
| `Hint` | One shot tip on screen |
| `VolleyTrigger` | The projectile ambush. Clones its templates so it still works after a respawn |

**Systems**

| Script | What it does |
|---|---|
| `GameManager` | Run state, timer, death count, pause, restart, best time |
| `HUD` | Timer, resets, shards, toasts, the finish and pause panels, screen fade |
| `AudioDirector` | Synthesises every sound at startup and plays it off events |
| `FxKit` | Builds its own particle systems in code and fires them off events |
| `CameraRig` | Owns the Cinemachine offset. Blends between angles and shakes on impact |
| `CameraSection` | Trigger volume that hands the rig a new angle |
| `MainMenu` | Title screen |
| `GameEvents` | The event hub |
| `ProceduralMeshes` | Torus, octahedron, disc and spherical band generators |

The original tutorial scripts (`Mover`, `Dropper`, `TriggerProjectile`,
`ObjectHit`, `Scorer`, `FlyAtPlayer` and `Spinner`) are all still in the
project. `FlyAtPlayer` and `Spinner` are still in use. The rest got replaced but
I kept them around for reference.

---

## Everything is generated

There is no downloaded art or audio in this project at all.

**Meshes** live in `Assets/Art/Meshes` and come out of `ProceduralMeshes`:

- `M_Ring`, a torus, used for the droid's hover ring and its waist line
- `M_Shard`, a flat shaded octahedron for the collectibles
- `M_Disc`, the landing indicator
- `M_VisorSlit`, a curved band cut out of a unit sphere so the visor wraps the
  head instead of sitting on top of it. It's generated at radius 1 and scaled
  per instance, which is what lets it hug a head that isn't actually spherical.
- `M_Visor`, `M_Brow` and `M_Jaw` are wider face plate variants I ended up not
  using. They still work if you want a more banded, helmet like look.

**Textures.** `T_Grid` and `T_Panel` are generated panel textures with brighter
seams and a bit of noise, written out as PNGs. Platforms set `_BaseMap_ST` per
instance so the grid stays the same world size no matter how big the platform
is.

**Audio.** `AudioDirector` builds nine clips as raw sample buffers when the game
starts: jump, double jump, land, dash, death, checkpoint, collect, goal, and a
16 second ambient pad. The pad's frequencies are rounded so each one completes a
whole number of cycles inside the loop, which is the trick that makes the seam
inaudible.

If you want to swap in real audio later, drop a `.wav` into the override fields
on `AudioDirector` and it'll skip the generator for that sound.

---

## Tuning

Pretty much all of the feel lives in serialized fields on
`PlatformerController`:

| Field | Value | Notes |
|---|---|---|
| `moveSpeed` | 9 | |
| `jumpVelocity` | 11 | Apex is about 2.57m, reach about 7.6m |
| `airJumpVelocity` | 9.5 | Double jump apex about 4.49m, reach about 12.2m |
| `riseGravity` | 2.4 | Multiplier while you're rising with jump held |
| `fallGravity` | 3.6 | Falling faster than rising, which is a standard platformer trick |
| `lowJumpGravity` | 5.5 | Kicks in when you let go of jump early, for variable height |
| `coyoteTime` | 0.12 | Grace period to still jump after walking off a ledge |
| `jumpBufferTime` | 0.12 | Grace period if you press jump slightly before landing |
| `dashSpeed` / `dashDuration` | 24 / 0.16 | Works out to about 3.8m of travel |
| `killHeight` | -12 | Below this you respawn |

If you change the jump numbers, go back and check the level. The two long gaps
in Zone F (6m and 9m) were sized specifically against the double jump.

The look is split between `Assets/Settings/SampleSceneProfile.asset`, which
holds bloom, tonemapping, grading, vignette and grain, and the fog and lights in
the scene itself.

---

## Making another level

There are eight prefabs in `Assets/Prefabs` you can just drag in:
`PRE_Platform`, `PRE_MovingPlatform`, `PRE_Crusher`, `PRE_Beam`,
`PRE_Checkpoint`, `PRE_Shard`, `PRE_CameraSection` and `PRE_Hint`.

A few things the existing level does that are worth copying:

- Platforms are placed by their walkable surface. The slab is 0.6 thick and sits
  0.3 below the transform.
- Keep gaps under about 6m for a single jump, or about 10m once the double jump
  is available.
- Drop a `PRE_CameraSection` anywhere the route changes direction. The camera
  must never end up sitting between the player and where they're heading. That
  was easily the worst problem with the first version of this level.
- Put a `PRE_Hint` somewhere before the first place a new mechanic is actually
  needed.

Two things that cost me a lot of time, in case they save you some:

**Emissive materials.** If you make one in a script, you have to call
`EnableKeyword("_EMISSION")` *after* `AssetDatabase.CreateAsset`. URP's material
validation strips it otherwise, and the material will just quietly render with
no glow at all, with the emission colour still sitting there looking correct in
the inspector.

**Mesh assets.** `EditorUtility.CopySerialized` works fine for overwriting
materials but it won't swap mesh geometry. Write a new asset instead, or you'll
spend a while wondering why your changes aren't showing up.

---
