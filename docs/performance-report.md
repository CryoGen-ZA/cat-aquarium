# Performance report: nature reserve and town streets

## PC frame rate review · 2026-12-20

**Start with an optional 85 m detail distance and two shadow cascades out to 35 m.** This gained 20.4 FPS
on average across four fixed views. An 80 m version gained 26.5 FPS, but the shorter grass range was noticeable
in earlier playtests. Keep the current 110 m option for players who prefer the longer view. This review left
the game settings unchanged.

| View | Current FPS | 90 m FPS | 85 m FPS | 80 m FPS | Gain at 85 m |
|---|---:|---:|---:|---:|---:|
| Reserve overlook (S1) | 123.0 | 138.2 | 149.2 | 159.9 | +26.3 |
| Reserve trail (S2) | 104.9 | 121.9 | 130.1 | 138.1 | +25.3 |
| Town street (S4) | 101.0 | 112.9 | 112.0 | 114.0 | +11.0 |
| Shop approach | 82.0 | 99.0 | 101.1 | 105.0 | +19.1 |
| **Equal time per view** | **102.7** | **118.0** | **123.1** | **129.3** | **+20.4** |

Current settings use 110 m for terrain details and four cascades at 50 m. All three alternatives use two
cascades at 35 m. The last row averages the four view rates with equal weight. With equal **frame counts**
instead, average frame time fell from 9.94 ms to 8.30 ms at 85 m and 7.95 ms at 80 m, equivalent to
100.6, 120.5 and 125.8 FPS. Actual gains depend on where players spend time. In particular, the street
still falls short of a 20 FPS gain.

### Visual trade-offs and rollout

1. Test the Terrain's **Detail Distance** in `FishingReserve` alongside **Shadow Distance** and **Cascade Count**
   in `Assets/Settings/PC_RPAsset.asset`. Shorter shadows mainly affect the town. Check building edges and
   parked cars while moving along the street.
2. The eight materials in `World/Reserve/DetailMaterials` still fade from 60 to 100 m. At the shorter cutoffs,
   partially visible patches may disappear. For an 85 m preset, try ending the fade around 80 m and check
   the transition in motion. The measurements used the original fade. Keep the original fade for 110 m.
3. Validate the gain on a moving route in a standalone player, including night lighting and a stocked shop.
   For the street, measure occlusion culling behind buildings before reducing resolution or vegetation further.

With time frozen, the mean absolute pixel difference at 85 m on a 0–255 scale was 0.48 at the overlook,
0.14 on the trail, 0.43 on the street and 1.16 near the shop. The 80 m results were within 0.02 of those
values. Repeated stock captures matched exactly. Stills cannot show popping or shadow shimmer.

### Where the time goes

- **Reserve foliage.** In a separate 150-frame sweep at stock shadow settings, switching from 110 m to 90 m alone
  took the overlook from 119 to 142 FPS and the trail from 103 to 118. It only took the street from 97 to 102. The
  tree distance, material fades and grass density were unchanged.
- **Town shadows.** At 110 m detail distance, two cascades at 35 m took the street from about 99 to 107 FPS. The
  shadow caster count fell from 1,686 to 626 and draw calls from 6,511 to 5,444. Reducing just the URP render scale
  to 0.8 returned about 98 FPS, within the baseline spread. Keep native resolution here.
- **Density.** All 25 terrain prototypes have `useDensityScaling` off. On a temporary TerrainData copy with scaling
  enabled, 50% density cut the overlook from 33.1M to 17.4M triangles, but only moved it from about 121 to 125 FPS.
  Reducing density alone loses nearby vegetation for little benefit.
- **Other options.** Reducing PC LOD bias from 2 to 1 produced little benefit. Unity rejected GPU Resident Drawer
  on the test pipeline because BatchRendererGroup Variants must be set to Keep All. That option is unmeasured.
  Test it in a separate build with that setting enabled and check build size as well as frame time.

### Test setup

Unity CLI 1.4.0, Unity 6000.7.0f1, Linux/Vulkan, Radeon RX 7900 XTX, PC_RPAsset, Game view 2560×1440, VSync off and
target frame rate −1. The working tree included the current scene and imported mesh changes. These are elapsed
Editor frame times, so the GPU marker times in the older report below are a different metric.

I ran an isolated Play Mode camera test in FishingReserve with the connection overlay hidden. The menu camera used
the player prefab's 60° vertical field of view, 0.1–1500 m clipping and a 1.30 m offset above terrain, plus the 12
m lift for S1. The first three views use the coordinates in `AgentScripts/Perf/Perf.cs`. The fourth looks from
(485, 239) toward (475, 262) in XZ, 3 m above the target ground. Lighting stayed at the scene defaults. This omits
the hosted day cycle, player, NPC simulation, stocked tanks and multiplayer. A Play Mode startup exception in
`UpgradeGate.OnEnable` at line 75 also limits conclusions about shop state.

For each view I measured the stock settings, the three alternatives in decreasing distance order and the stock
settings again. Each block had 80 warm-up frames and 300 timed frames. I counted rendered camera frames against
elapsed real time. The two baseline runs are pooled per view. For the comparison table, the only experimental
settings were Terrain detail distance and shadow distance and cascades on a temporary URP asset. Tree distance
stayed at 220 m, render scale at 1 and the two-cascade split at 0.25. I restored the original settings after
testing. For a repeat run, read the starting values from the scene. The older `Perf.Exp("reset")` helper still
sets the detail distance to 157 m, which would invalidate the 110 m baseline.

## Script costs · 2026-12-20

The strongest lead for a **periodic hitch** is sky reflection capture. For **ongoing CPU work in a full shop**,
start with fish animation. Neither isolated test suggests a 20–30 FPS average gain from script changes alone.
These Unity CLI tests ran in Editor Play Mode without a host or save slot. No gameplay code was changed.

### Sky reflections

`DayCycle.Update` advances lighting through `DayTimeline.ProgressAt`. Each phase covers a third of the lighting
curve, and `SkyRenderer.CaptureReflections` refreshes the sky cubemap every 0.005 of that curve. With the configured
300/300/120 second phases, this happens about every 4.5 seconds by day and 1.8 seconds at night until the clock stops.

With the project sky and its 128 px cubemap, ordinary `SkyRenderer.Apply` calls took a median 0.011 ms. Calls
that included capture took 7.87 ms over 30 warmed samples. That elapsed call time includes waits. In a separate
test alternating full capture, single face and no capture ten frames apart, the median Editor frame intervals
were 18.0, 15.6 and 14.1 ms respectively (30 samples each). The tests triggered captures more often than gameplay
to isolate the cost. Rendering one face on each of six frames took about 38 ms total inside the calls versus
7.9 ms for all six at once. Avoid that split. If hitches follow the same cadence in a player build, test a
longer interval during slow lighting changes while preserving frequent updates around sunrise and sunset.

### Fish animation and refreshes

I used the large tank's fish template, actual species assets and `TankFishView` components off camera. Each
active view held 30 fish. The tank data was local with no server, tank simulation or visible fish rendering.
Unity's `Update.ScriptRunBehaviourUpdate` marker measured the whole Update phase for scripts. Each block used
40 warm-up and 140 measured frames. Reversing species order gave similar results.

| Active fish | Median script Update time |
|---|---:|
| None | 0.009 ms |
| 30 neon tetras | 0.064 ms |
| 150 neon tetras | 0.224–0.241 ms |
| 300 neon tetras | 0.438–0.439 ms |
| 300 guppies | 0.232–0.298 ms |

- Cache the model and renderer when dressing a fish. `TankFishView.Beat` searches the transform hierarchy
  every frame and reads and writes a material property block for each active model. Skip invisible tanks'
  visual work while keeping care, feeding and net interactions accurate.
- A direct call to refresh all ten full tetra views took about 0.55 ms combined. Dirt, feeding and record
  changes all raise `FishTank.Changed`. Avoid dressing every fish again when only care values changed.
  The care tick is every five seconds. Actual tank updates can be staggered.
- A separate unmeasured risk is customer arrivals. `Customer.ChooseWants` calls `ShopWares.List`, which
  searches the scene and checks paths to shelves and sale tanks before testing their contents. Check for
  empty stock first. Measure this during busy hosted gameplay before adding more complex caching.

## Earlier measurements · 2026-12-16 and 2026-12-17

Measured 2026-12-16 with Unity 6000.7.0f1, URP 17.7 (Forward+), Editor Play Mode on Linux/Vulkan.
Report only: nothing under `Assets/`, `ProjectSettings/` or `Packages/` was changed. Every experiment was a runtime
toggle on a scene object or a throw-away Volume, and all of it vanished when Play Mode stopped.

## Summary

Target (from the request): **60 FPS on a mid-range PC and about 30 FPS on Steam Deck, at full graphical settings.**

| View | Game GPU cost here | Budget here (assumed, see below) | Verdict |
|---|---|---|---|
| Reserve, ground level in the grass (S2) | **8.8-9.3 ms** | 3-4 ms mid-range, 1.5-2.5 ms Deck | 2-3x over |
| Reserve overlook (S1) | **8.0-8.3 ms** | same | 2-3x over |
| Town street, day (S4) | **4.4-4.5 ms** | same | at or slightly over mid-range, over on Deck |
| Town street, night (S5) | **4.8 ms** | same | same |
| Beach and ocean (S3) | 0.7 ms | same | fine |

The reserve is the problem, and almost all of it is **terrain detail meshes** (the grass and flower instances), plus the
**extra depth/normals pass that SSAO forces**. Game scripts, NPCs, water, day lighting and UI are not a problem.

Ranked levers (savings are measured at the same viewpoint, "ms" is game GPU time on the test card):

| # | Change | Saves (reserve ground / overlook / town) | Visible change | Effort |
|---|---|---|---|---|
| 1 | Terrain **Detail Distance 157 -> 80** | 4.2 / 2.9 / 1.7 ms (main-thread detail batching, 1.5-1.8 ms today, should drop too, not measured) | None in any still I compared | One field |
| 2 | **SSAO: Depth source + After Opaque** (no prepass) | 3.8 / 2.1 / 1.3 ms | None to moderate (see quality check) | Volume override settings |
| 3 | Simpler **detail meshes** (avg 457 tris each) | Up to 2-3 ms of what is left after #1 (estimate) | None if done well | Art work, 20 prototypes |
| 4 | **LODs on trees** (none exist today) | Part of 1.4-1.7 ms (estimate) | Subtle | Art work, 34 prototypes |
| 5 | **LODs on parked cars** (63-87k tris each) | Up to 0.4 ms in town (5.4M tris) | None if LODs are good | Art work, 33 cars |
| 6 | Town shadows: fewer casters / cascades | Up to 0.9-1.0 ms in town, about 0 in the reserve | Subtle | Tuning |

Not worth doing: forced depth priming (it adds a 3 ms pass when SSAO is off), and the `detailObjectDensity` and
`basemapDistance` settings (measured no effect).

Changes #1 and #2 overlap, because the SSAO prepass cost shrinks as the detail count shrinks. They were measured
separately, not together. My rough projection for the reserve ground view with both is about 3 ms on the test card
(an estimate, not a measurement). Re-measure after applying them.

## After applying fixes 1 and 2 (measured 2026-12-17)

Detail Distance 157 -> 80 (Terrain in `FishingReserve`) and SSAO Depth + After Opaque (`SampleSceneProfile.asset`),
same views, same method, game GPU ms:

| View | Before | After | Change |
|---|---|---|---|
| S2 reserve, ground | 8.8-9.3 | **2.94** | -68% |
| S1 reserve, overlook | 8.0-8.3 | **4.48** | -45% |
| S4 town, day | 4.4-4.5 | **2.35** | -48% |
| S5 town, night | 4.8 | **2.67** | -44% |

The depth/normals prepass is gone from the GPU markers. Editor CPU frame medians also dropped (S2 12.2 -> 6.7 ms,
S1 11.0 -> 7.0, S4 12.2 -> 7.2, S5 13.2 -> 8.9). The overlook is now the heaviest view (opaque pass 3.96 ms, mostly
remaining detail meshes and trees). Whether these meet the mid-range and Deck budgets still has to be checked on real
hardware.

**Fix 3, tree LODs (applied 2026-12-17):** the 19 tree prefabs (not bushes or rocks) now have a LODGroup: LOD0 original,
LOD1 at 40% triangles (below 12% screen height, about 50 m for a 7 m tree), LOD2 at 20% (below 4%), culled below 0.5%.
The LOD meshes were made by headless Blender collapse decimation (per material, normals transferred from the original)
and live in `Assets/CatQuarium/Content/Environment/World/Reserve/TreeLODs/`. Measured: overlook 4.48 -> 3.94 ms (-0.54),
grass view 2.94 -> 3.00 (no change), town 2.35 -> 2.6 (within noise). Expected, since all trees together cost only
0.64-0.85 ms after fixes 1 and 2.

**Tried and reverted: lower-poly detail meshes.** I halved the triangles of the 9 heaviest grass and flower prototypes
(wheat, flower groups, wispy/tall/wide grass) with Blender decimation. Triangles at the overlook fell to 7.4 M per frame
but game GPU time did not change measurably (S2 2.96, S1 4.04, S4 2.60 ms, within noise of the numbers before). The
detail cost left at 80 m is pixel/overdraw-bound (alpha-cut grass), not triangle-bound, so the change was reverted.
Lowering the Detail Distance or the number of overlapping blades would be the levers, not mesh triangle counts.

**Measurement pitfall:** `profiler_session` can return a cached session when the capture path is reused, so use a
unique output path for every recording.

**Detail fade (added after fix 1):** instanced mesh details have no fade, so grass popped at 80 m. The grass, foliage and
flower shader graphs (`M_Grass`, `M_BaseFoliage`, `M_BaseFlowers` in the MegaKit) now shrink each instance towards its
base between `_Fade_Start` and `_Fade_End`. The defaults are far away, so other users of those materials are unchanged.
The detail prefabs use copies in `Reserve/DetailMaterials/` with 60 and 100 m (`M_Rocks` has it too, for the mushrooms and pebbles). If the Terrain's Detail Distance changes,
set `_Fade_End` on those materials a little below it. The fade ends below the Detail Distance because Unity culls details per patch, so instances can show up to about 13 m past it. Measured game GPU
with the fade: S2 3.0, S1 4.8, S4 2.7 ms, within the run-to-run spread of the earlier numbers.

**Detail Distance raised to 110 m** (fade 60-100 m) at the user's request, because 80 m looked too close. Game GPU:
S2 3.4, S1 4.5, S4 2.7 ms (about +0.4 ms in the grass view over 80 m).

**Flowers split into single-material prototypes:** `RD_Flower_1/2/3/4/7_Group` had two materials (bloom and leaves), which a
terrain detail prototype rejects ("must have exactly one material"), so they were not being drawn. Each is now two
prototypes (`..._Part1`, `..._Part2`, meshes in `Reserve/DetailMeshes/`) sharing the same placement map. The flowers now
render, which costs more: game GPU at the overlook is about 5.7 ms (was 4.5 without flowers).

**Editor pitfall:** this project disables domain reload on entering Play Mode, so edits to Volume profile assets can
leave the Volume Manager holding the old values until a script reload or Editor restart. Check the live values
(`VolumeManager.instance.stack`) before trusting a test.

## Setup and caveats

Read the numbers with these in mind:

- **Hardware:** Ryzen 7 5800X (16 threads), 62 GB, Radeon RX 7900 XTX (RADV, Vulkan). That GPU is far faster than the
  targets. I assumed a mid-range card is 4-6x slower and a Steam Deck far slower still. This is an assumption, not a
  measurement. The budgets in the table are derived from it: 16.6 ms at 1080p on mid-range is about 3-4 ms of game GPU
  time here, and 33 ms at 800p on Deck is about 1.5-2.5 ms here. **Verify on a real mid-range machine and a Deck.**
- **Resolution:** the Game view was 1689x835 (1.41 MP), not 1080p (2.07 MP) and not Deck's 1280x800 (1.02 MP).
  Pixel-bound costs (opaque shading, SSAO, water) scale with resolution, triangle-bound costs (details, trees, cars,
  prepass) do not.
- **Editor, not a Player build:** CPU numbers are inflated by the Editor (UI Toolkit/OnGUI about 6 ms). The GPU frame
  time also includes about 3-4 ms of Editor window rendering even when looking at the sky. So the metric used for the
  game's own GPU cost is the marker `UniversalRenderPipeline.RenderSingleCameraInternal: Camera`. All "ms" in this
  report are that marker unless stated. Run-to-run noise is about +-0.3 ms.
- **Uncapped:** `Application.targetFrameRate = 500`, vSync off, so frames are GPU/submission bound, not paced.
- **Time of day and state:** midday (clock 240) except S5 (clock 700). Slot 3 as a new game, day 1, no stocked shop.
- **SSAO runs after the first batch were redone.** My first SSAO variants copied settings from a Volume that still held
  the previous experiment, so they were really "SSAO off". Those rows were discarded and re-measured from the
  project's default profile (confirmed with frozen-frame screenshots). All SSAO numbers below are the valid ones.

## Scenarios

Fixed viewpoints, defined in `AgentScripts/Perf/Perf.cs` (`Perf.Goto <id>`). 300 frames per baseline after a 6 s settle.

| Id | Viewpoint |
|---|---|
| S0 | Spawn, looking at the sky (fixed per-frame cost) |
| S1 | Reserve overlook, 12 m up at (330, 330), looking SW over forest, lake and ocean |
| S1b | Same spot, looking N into dense forest canopy |
| S2 | Reserve ground level, grass and forest trail (385, 233) looking W. This is the typical cat-eye view |
| S3 | Beach and ocean (225, 120) |
| S4 | Town street with a car, houses, a lamp (468, 180), day |
| S5 | S4 at night (clock 700) |

| Id | CPU frame (median) | Game GPU | Triangles / frame | Main costs (GPU, ms) |
|---|---|---|---|---|
| S0 | 4.7 ms | 0.3 ms | 0.05 M | Editor only |
| S1 | 11.0 ms (render thread 8.5) | 8.0-8.3 | 44.4 M | opaque 4.29, depth-normals prepass 3.62, shadows 0.11, SSAO 0.10 |
| S1b | 12.9 ms | n/r | 32.8 M | opaque 4.70, prepass 2.86, shadows 0.30, SSAO 0.13 |
| S2 | 12.2 ms (main 10.4, render 9.7) | 8.8-9.3 | **58.6 M** | opaque 4.4-4.6, prepass 4.1-4.2, shadows 0.09, SSAO 0.2 |
| S3 | 4.9 ms | 0.7 | 0.6 M | water transparent 0.07, CopyColor 0.008 |
| S4 | 12.2 ms (main 9.3, render 10.0) | 4.4-4.5 | 22.8 M | opaque 2.33-2.38, prepass 1.24-1.28, shadows 0.49, SSAO 0.18 |
| S5 | 13.2 ms (one 25.8 ms hitch) | 4.77 | 24.4 M | shadows 0.68, 2,890 shadow casters (1,514 by day) |

`n/r` = not recorded for that view. S4 also had 5,183 SRP Batcher draws.

Frame rates in the Editor are not representative (they are CPU-inflated), so no FPS numbers are given. The useful
facts are the relative costs.

## Ranked findings

### 1. Terrain detail meshes: the dominant cost in the reserve (confidence: high)

- About **894k placed instances** across 20 prototypes (avg ~457 tris each), `detailObjectDistance` 157 m.
- In S1, 43 M of the 44 M triangles are details. Turning them off drops game GPU from 8.0 to 2.1 ms (-5.9) and triangles
  to 1.3 M. In S2 it drops from about 9 to 1.5 ms (-7.4). Even in the town, details add 13.7 M triangles per frame (the
  streets look over hills and down roads to grass beyond 80 m): off = 2.82 ms vs 4.48 ms.
- They also feed the SSAO prepass (finding 2), so their real cost is higher than the main pass alone.
- CPU side (main thread): `DetailInstances.BatchingWithCB` 1.5-1.8 ms, `Terrain.Details.Render` 0.6 ms,
  `Batch.DrawInstanced` 0.5-0.64 ms in the reserve.

Measured distance sweep (game GPU, ms; base in brackets):

| Detail distance | S1 overlook (8.0) | S2 ground (about 9.0) | S4 town (4.48) |
|---|---|---|---|
| 157 (current) | 8.0 | 8.9-9.3 | 4.48 |
| **80** | **5.15** | **4.72** | **2.83** |
| 50 | 3.76 | 3.46 | n/m |
| off | 2.10 | 1.53 | 2.82 |

Triangles at S1: 44.4 M -> 17.5 M (80) -> 6.8 M (50) -> 1.3 M (off).

Setting: the **Terrain component** in `FishingReserve` (Terrain Settings, Detail Distance). The `QualitySettings` terrain
values are not used by the terrain. Note the scene is binary (LFS), so change it in the Inspector, not by text edit.

Knobs that did nothing: `detailObjectDensity` 0.75 -> 0.5 gave 8.78 vs about 8.9 (no effect on instanced mesh details;
density has to be cut in the painted data), and `basemapDistance` 1000 -> 150 gave 8.92 (no effect).

Next step after the distance cut: the remaining detail cost at 80 m is about 3.2 ms in S2 (4.72 - 1.53). Cheaper meshes
(for example 100-150 triangles) cut that directly and keep the draw distance. Estimate only, not measured.

### 2. SSAO forces a second full geometry pass (confidence: high)

- The only post effect in the default Volume is Alchemy SSAO (intensity 0.4, radius 0.3, full-res, DepthNormals source,
  High blur). The SSAO shader itself is cheap (**0.1-0.2 ms**), but with the DepthNormals source URP renders every
  opaque object a second time into a depth/normals buffer: **1.2 ms (town), 3.6 ms (overlook), 4.1 ms (ground)**.
- Proof it is a duplicate pass: with SSAO off, triangles per frame halve (S1 44.4 M -> 22.4 M, S4 22.8 M -> 12.8 M).
- SSAO in URP 17.7 is driven only by the Volume stack. The renderer feature's own settings are inert.

Measured (game GPU, ms):

| Variant | S1 (8.0) | S2 (about 9.0) | S4 (4.48) | Notes |
|---|---|---|---|---|
| SSAO off | 5.94 (-2.07) | 5.38 (-3.9) | 2.94 (-1.54) | Prepass gone, opaque +0.5 |
| **Depth source + After Opaque** | 5.91 (-2.1) | 5.54 (-3.8) | 3.14 (-1.34) | SSAO pass still ran (0.21 ms) |
| Depth source, half-res, Medium blur | n/m | 8.85 (-0.45) | n/m | Prepass stays |
| Depth source (full-res) | n/m | 9.06 (-0.24) | n/m | Prepass stays |
| Depth source + Forced depth priming | n/m | 8.50 (-0.8) | n/m | See below |

Recommendation: **Depth source + After Opaque** keeps the effect and removes the prepass. It is the only option
that recovers the big number. The look changes a little (AO is applied after lighting, so it also darkens direct light).
See the quality check.

Depth priming is a trap: with SSAO off, forced priming costs 8.37 ms vs 5.38 ms (+3.0), because it adds a full depth
pass for alpha-clipped foliage that the opaque pass then does not save back. Leave `Depth Priming Mode` on Disabled.

Settings: the SSAO override in **`Assets/Settings/SampleSceneProfile.asset`** (Depth source, After Opaque). This is the
profile `PC_RPAsset` uses as its quality default, and it overrides `DefaultVolumeProfile.asset`, which has its own
unused SSAO override. (An earlier version of this report named the wrong asset.)

### 3. Terrain trees have no LODs (confidence: medium-high)

- 2,571 tree instances, 34 prototypes, avg 3.6k triangles (some 15k), **0 LODGroups anywhere** in the project, tree
  distance 220 m. Per the static audit, the Billboard Start of 130 m has no effect without LODs.
- Trees off: -1.7 ms (S2), -1.36 ms (S1), -0.13 ms (S4). At S1 that removed only about 1 M triangles, so the cost is
  shading and overdraw of alpha-clipped foliage, not vertex count. This means LODs help only if the lower LODs use fewer
  or simpler leaf cards, and a billboard at distance is the big win.
- Tree distance alone does little: 220 -> 150 saved about 0.15-0.5 ms and 220 -> 120 about 0.25-0.7 ms (S1 and S2),
  and 120 m already shows a small difference at the overlook (0.84 mean difference, 0.38% of pixels above 64).

Fix: add LODGroups (LOD0 full, LOD1 about 25-30% tris, LOD2 billboard) to the 34 tree prefabs. Expected saving is part of
the 1.4-1.7 ms above (estimate, not measured).

### 4. Parked cars (confidence: medium)

About 33 cars at 63-87k triangles (47 meshes over 20k, 2.58 M triangles total), no LODs, all shadow-casting.
Cars off in town: -0.44 ms (4.48 -> 4.04), 5.4 M fewer triangles per frame and 380 fewer shadow casters.
Shadows off just for cars: -0.24 ms. Night: -0.39 ms.

Fix: LODGroups (or a polygon budget of about 15-20k for parked cars). Cheap in town but not a big win.

### 5. Shadows (confidence: medium)

- Reserve: negligible. The shadow pass is 0.09-0.34 ms, and turning shadows off gives -0.16 to -0.34 ms.
- Town: **0.49 ms by day, 0.68 ms at night**, with 1,514 (day) and 2,890 (night) shadow casters. Shadows off:
  -0.88 ms (day), -1.0 ms (night) including the sampling cost in the opaque pass. That is an upper bound.
- Hard vs soft sun shadows: no measurable change.
- Not tested (skipped to avoid cloning the URP asset): cascade count and distance, GPU Resident Drawer.

Candidates if more is needed: stop small props and cars from casting, drop to 3 cascades. Needs an art decision.

## Hypotheses from the static audit that did not hold up

| Suspect | Result |
|---|---|
| Water | S3 game GPU is only 0.7 ms (transparent 0.07 ms, CopyColor 0.008 ms). Cheap here, **but it is pixel-bound, so it scales with a weaker GPU and with resolution**. Re-check on Deck. |
| Terrain layers / basemap | `basemapDistance` and heightmap draw: no effect (heightmap off saves 0.6 ms at S2, which is the terrain mesh itself). |
| Per-frame day lighting | `DayCycle.Update` 0.03 ms/frame, `APVScenarioBlendingUpdate` 0.014 ms GPU. Negligible. |
| NavMesh crowd (16 NPCs) | `NavMeshManager` about 0.16 ms, `TownNpc.Update` 0.012 ms. Negligible. |
| Surface Cache GI | **Inactive.** The volume override is enabled but the renderer feature is `m_Active: 0`, and there is no SurfaceCache GPU pass. `docs/development.md` says it is "currently on", which is stale. |
| World-space UI (16 UIDocuments) | About 0.4 ms total in the Editor. |
| Game scripts / GC | `Update.ScriptRunBehaviourUpdate` 0.29 ms, `LateUpdate` 0.14 ms. GC about 10 KB/frame, mostly Editor/UI. FishNet and physics are tiny. |
| SRP-Batcher breakers (houses, fish) | Not isolated. The town has 5.2 k SRP Batcher draws and a render thread near 10 ms, but the Editor overhead blurs this. Needs a Player build to say whether the town is CPU-bound on mid-range CPUs. |

## Quality check (stills)

For each trade-off I rendered the same frame with time frozen (`Time.timeScale = 0`, restored to 1 afterwards, verified)
and compared pixels against the baseline. Identical settings give a difference of exactly 0.000, so the numbers are
real. Mean absolute difference (0-255), then share of pixels above 24 and above 64:

| Variant | S1 overlook | S2 ground | S4 town |
|---|---|---|---|
| Detail distance 80 | 0.37 / 0.56% / 0.06% | 0.00 | 0.01 |
| Detail distance 50 | 1.53 / 2.25% / 0.19% | 0.09 / 0.14% | 0.01 |
| Tree distance 120 | 0.84 / 1.25% / 0.38% | 0.00 | 0.18 / 0.30% / 0.06% |
| SSAO off | 0.39 / 0 / 0 | 4.98 / 1.29% / 0 | 1.72 / 0.60% |
| SSAO Depth + After Opaque | 0.33 | 3.92 / 3.11% / 0 | 0.77 / 0.08% |
| SSAO Depth, half-res, Medium blur | 0.18 | 2.51 / 0.16% | 0.59 / 0.02% |

What I saw in the images (screenshots and amplified difference images are in `ProfilerCaptures/shots/q/`):

- **Detail distance 80:** the difference at the overlook is only a thin band of far grass on distant slopes. At ground
  level and in town it is zero. **50 m is visible at the overlook**: a much larger area of the far slopes changes
  (2.25% of pixels). I judged stills only: check the
  80 m edge **in motion** for pop-in, because instanced mesh details do not fade out.
- **SSAO off:** in the grass view the big foreground blades lose their contact darkening and look flat. In town the
  corner and contact shading on houses goes. At the overlook it is invisible.
- **SSAO After Opaque:** in town the difference is only thin lines along edges. At ground level the contact shading is
  kept, and the blades look a bit different from the baseline in shape and tone, which is why its number (3.92) is
  higher than the half-res option. This is an artistic call for the foreground grass.
- S2 is an extreme close-up inside the grass, which is the worst case for SSAO differences, but it is also the typical
  view for a cat.

## Not measured

- Shop interior, fish tanks and fish views, customers, co-op / multiplayer. The static audit points at per-fish
  `Update` in `TankFishView` and `FishTank` ticks, but nothing was profiled there.
- A real Player build, and real mid-range PC or Steam Deck hardware. Everything here is Editor on a fast GPU.
- Memory (no snapshot was taken). The audit estimated textures at 96 MB.
- Cascade count / shadow distance and GPU Resident Drawer (skipped: shadows cost at most 0.9 ms, and this needed a
  cloned URP asset).
- Other times of day (only midday and one night view), and native 1080p / 800p resolutions.
- The combined effect of the recommended changes.

## Other findings

- `docs/development.md` says Surface Cache GI is "currently on". It is not (see above). Fix the doc when convenient.
- Existing error, unrelated to profiling, on every Play start: `NullReferenceException` at
  `EndDayButton.Refresh()` (`EndDayButton.cs:37`), called from `OnEnable` (`EndDayButton.cs:20`). Eleven instances now
  sit in the console (ten were there before my runs).
- `ProfilerCaptures/` is **not git-ignored**. The seven baseline `.data` captures (about 500 MB) were deleted after
  analysis, so only the screenshots (about 34 MB) remain, untracked. Add the folder to `.gitignore` or delete it before
  committing. `AgentScripts/Perf/` is also untracked.

## How to reproduce

With a Pipeline-connected Editor in Play Mode on slot 3 (`AgentScripts/Host.cs`), from the project folder:

```bash
unity command script run --file AgentScripts/Perf/Perf.cs --entry Perf.Goto --args '["S2"]'
unity command script run --file AgentScripts/Perf/Perf.cs --entry Perf.Exp --args '["details_80"]'
unity command diagnostics profiler_record -- --frames 300 --areas CPU,GPU,Rendering --output-path ProfilerCaptures/S2_test.data
unity command diagnostics profiler_record_status
unity command script run --file AgentScripts/Perf/Perf.cs --entry Perf.Exp --args '["reset"]'
```

Experiment names in `Perf.cs`: `reset`, `ssao_off`, `ssao_depth`, `ssao_depth_half`, `ssao_after_opaque`,
`ssao_depth_prime`, `details_off`, `details_80`, `details_50`, `density_50`, `trees_off`, `trees_150`, `trees_120`,
`heightmap_off`, `basemap_150`, `terrain_vegetation_off`, `cars_off`, `cars_noshadow`, `shadows_off`, `sun_hard`.
`combo_safe` is stale (it was written before the SSAO fix), so do not use it.

The original baseline captures (`S{0,1,1b,2,3,4,5}_base.data`) were deleted, so re-record them with the commands above
to compare. Always run `Perf.Exp reset` afterwards, then stop Play Mode (the toggles are on scene objects and runtime
Volumes only, and do not persist).
