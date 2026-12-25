# NightHawkKiller: Technical Architecture

Milestone 2 · Approved · 2026-12-24

## 1. Engine decision

**Recommendation: Unity 6.7 LTS, C#, Universal Render Pipeline (URP).**

| Criterion | Unity 6 | Godot 4 |
|---|---|---|
| Android performance | Mature; IL2CPP, URP mobile path | Good for light scenes; fewer large mobile 3D references |
| 3D rendering | URP Forward+, strong batching tools | Capable, fewer mobile optimization tools |
| FPS mechanics | Extensive examples and packages | Achievable, more custom work |
| AI and navigation | AI Navigation, runtime NavMesh building | Built-in navigation, runtime baking supported |
| Animation | Mecanim, humanoid retargeting | Good, smaller humanoid asset ecosystem |
| Asset pipeline | Large asset store | Smaller library |
| Ads | Google-maintained AdMob plugin | Community plugins |
| In-app purchases | Unity-maintained package | Plugin-based |
| Build size | Larger baseline | Smaller |
| Complexity | Heavier editor | Simpler editor |
| Cost | Free below $200K annual revenue and funding | Free, open source |
| C# on Android | Fully supported | Described as experimental when introduced in 4.2 |

Godot wins on licence and build size. Unity wins where this project carries the most risk: humanoid animation, purchasable art, and a first-party ad SDK. These ratings are engineering judgement except where section 13 cites a source; we have not benchmarked both engines.

**Version:** 6.7 LTS was released around 9 December 2026 with two years of support. 6.3 LTS is supported only to December 2027. Because 6.7 is new, Milestone 3 begins with a compatibility check of every package; if a blocker appears, fall back to 6.3 LTS. Do not adopt Unity 7 during this project.

## 2. Platform requirements

| Item | Decision | Reason |
|---|---|---|
| Orientation | Landscape, both directions | Two-thumb FPS controls |
| Target API | 36 or higher | Google Play rule since 31 August 2026 |
| Minimum API | 26, to confirm against Unity 6.7 | AdMob needs 23, or 24 for its Next-Gen SDK |
| Architecture | ARM64 only | Simplest build; confirm device reach in Play Console |
| 16 KB memory pages | Required, checked on every build | Play blocks non-compliant updates from 1 February 2027; third-party libraries can also fail |
| Graphics API | Vulkan, OpenGL ES 3 fallback | Performance with device reach |
| Package | Android App Bundle, theme packs via asset delivery | Keeps the initial download small |

## 3. Structure

The rules of the game live in plain C# with no Unity dependency, so mazes, economy and scoring can be tested in bulk without launching the engine.

```
Assets/NightHawkKiller/
  Core/          Plain C#: random numbers, maze, validation, economy, scoring, save models
  Gameplay/      Player, weapons, damage, pickups, lives, mission flow
  AI/            Perception, states, squads, navigation
  World/         Maze building, themes, visibility
  UI/            Screens, HUD, touch controls
  Services/      Save, ads, audio, settings, analytics
  Data/          ScriptableObjects: weapons, archetypes, difficulty, themes
  Editor/        Layout library builder, validators, build scripts
  Tests/         EditMode, PlayMode
```

Each folder is an assembly. `Core` references nothing; `Gameplay`, `AI` and `World` reference `Core`; `UI` listens to events and never owns game state.

- A single composition root creates services and passes them in. No scattered singletons.
- Systems communicate through typed events such as `EnemyDefeated` and `MissionStateChanged`.
- Scenes: `Boot`, `Menu`, `Mission`. Mazes are built at runtime.

### Mission state machine

`Loading → Intro → Hunting → ExitActive → Victory`
`Hunting or ExitActive → Respawning → previous state`
`Hunting or ExitActive → GameOver → Continue (once) or Restart`

Pause is an overlay, not a state. Illegal transitions are rejected and logged. The kill counter is derived from a set of defeated enemy IDs, so one enemy can never count twice.

## 4. Maze generation

### Pipeline

1. **Topology:** generate a cell graph from a family, size and seed.
2. **Shape:** add loops, rooms, wide corridors and open spaces.
3. **Validate and compare:** reject invalid or duplicate structures.
4. **Library:** store at least 100 accepted layouts.
5. **Mission variation:** from the mission seed, choose entrance, exit, obstacles, pickups, enemies, patrols and mood.
6. **Validate the mission.** On failure, retry with the next derived seed, up to 20 times, then use a pre-validated mission.
7. **Build:** place modules, build the NavMesh, compute visibility.

Cells are 4 m. Normal corridors have about 3.6 m clear width, wide ones about 7.6 m, and obstacles never reduce a route below 1.6 m.

### Topology families

| Family | Character |
|---|---|
| Backtracker | Long winding corridors |
| Prim-style | Many short branches |
| Braided | Loops, almost no dead ends |
| Room partition | Rooms joined by corridors |
| Ring | Concentric loops with gates |
| Cavern | Organic open spaces |
| Hub and spoke | Central arena with wings |
| Hybrid | Different families joined by chokepoints |

Every layout must include loops: at least 10% more connections than a pure tree, so players and ninjas have flanking routes.

### Proving layouts are distinct

A layout is accepted only if it passes all three tests against every stored layout:

1. **Shape:** its cell map differs under all rotations and mirror images.
2. **Structure:** its junction graph, with plain corridors collapsed, has a different Weisfeiler–Lehman hash. Equivalent graphs always share a hash, so duplicates cannot slip through; an occasional false match only rejects a usable layout.
3. **Feel:** it is at least a minimum distance away on measured features: dead-end ratio, loop count, junction mix, room area, corridor length, longest path.

The builder writes a report listing the count, seeds and hashes. We claim 100 layouts only when that report shows it.

### Determinism

- Custom integer random number generator; never `UnityEngine.Random` in generation.
- Separate random streams for layout, enemies, pickups and decoration, so changing one does not disturb the others.
- Mission ID: `NM{generatorVersion}-{theme}-{layout}-{difficulty}-{seed}`, for example `NM1-T11-L042-D3-9F3A71C2`. Themes: 03 fortress, 11 garden, 12 villa, 13 factory, 14 mall.
- The last 30 layouts are avoided when choosing the next mission.

### Validation

| Brief requirement | Automated check |
|---|---|
| 1–3. Entrance, exit and areas reachable | Flood fill from the entrance reaches every required cell |
| 4. Enemy navigation | A path exists from every spawn to its patrol points and the player start |
| 5–7. Pickups accessible | Each is on a reachable cell with clear space around it |
| 8. Player cannot be stuck | All reachable cells connect both ways; no gap between 0.3 m and 1.0 m |
| 9. Combat space | At least three areas of 30 m² or more; every spawn has a retreat route |
| 10. Ten enemies defeatable | Exactly ten spawns, all reachable, none within 15 m path of the entrance |

A second check in Unity repeats reachability on the real NavMesh, because grid correctness does not prove the built geometry is correct.

## 5. Enemy AI

A **hierarchical state machine** decides what a ninja is doing; **utility scoring** picks how, such as which cover point or attack. This stays easy to debug and cheap on mobile.

| State | Enters when | Leaves to |
|---|---|---|
| Idle / Patrol | Default | Investigate, Suspicious |
| Investigate | Noise heard | Suspicious, Search |
| Suspicious | Awareness above 30% | Alert, Patrol |
| Alert | Awareness reaches 100% | Chase, Attack |
| Chase | Player known, out of range | Attack, Search |
| Attack | In range, with an attack token | Chase, Retreat |
| Retreat | Low health or after a strike, by archetype | Attack, Search |
| Search | Player lost | Chase, Patrol |
| Defeated | Health reaches zero | None |

**Perception:** awareness fills according to distance, angle, player stance, movement and light level. Light comes from per-cell values set at generation. Line of sight uses three rays: head, chest and hip. Sound travels by path distance through the maze, not straight through walls.

**Navigation:** ninjas follow the maze grid itself instead of a NavMesh. The scene tests prove that every centre lane is physically clear, so grid paths are always walkable, cost almost nothing to compute, and need no NavMesh build while loading. This replaces the NavMesh steps mentioned elsewhere in this document.

**Squads:** a shared blackboard stores the last known position and divides search areas. Attack tokens cap simultaneous attackers.

**Variety:** archetype data plus small per-ninja variations in patience, preferred range and patrol habits.

**Reliability:** a ninja that makes no progress for 5 s repaths; after 15 s it moves to a valid point out of sight. A ninja can never become unreachable.

**Cost control:** perception at 10 Hz near the player and 2 Hz far away, staggered across frames. Target: under 2 ms per frame on a mid-range phone.

## 6. Weapons

- `WeaponDefinition` (data) + upgrade levels → `WeaponStats` (calculated once at mission start).
- Weapon states: `Ready, Firing, Reloading, Switching, Empty`.
- Guns use raycasts; shuriken are pooled projectiles.
- Shots are aimed from the camera, then checked from the muzzle, so players cannot shoot through a corner.
- `WeaponController` carries one `Weapon` for each kind found. `WeaponView` shows the matching `WeaponModel`.
- Gun meshes are generated in the editor from side-view outlines (`GunMesh`).
- Accuracy counts trigger pulls that hit, so a shotgun blast is one shot.

## 7. Rendering and performance

Runtime-built mazes rule out standard baked lightmaps and baked occlusion culling. Instead:

- One `SceneryDefinition` per theme holds its materials, sun, fog, sky, lamps, wall pictures, footsteps and ambience. `BuiltMaze` builds any layout with any of them. Collision is the same in every theme.
- Ninjas are four skinned meshes (25,000 triangles, automatic levels of detail) on one skeleton, made by `tools/build_ninjas.py`.
- Ambient occlusion baked into each wall and prop module.
- One real-time directional light, a small cap on local lights, fog and light cookies for mood.
- A cell visibility table computed at load, so only cells visible from the player's cell are drawn.
- Shared material atlases and instancing.

| Budget | Low | Medium | High |
|---|---|---|---|
| Frame rate | 30 | 60 | 60 |
| Resolution scale | 0.6 | 0.8 | 1.0 |
| Visible triangles | 150K | 300K | 500K |
| Draw batches | 120 | 200 | 300 |
| Local lights | 1 | 3 | 5 |
| Shadows | Blob | Directional, low | Directional, medium |
| Memory | 700 MB | 1.0 GB | 1.4 GB |

- Built in 3.2.0: `PictureQuality` sets resolution, shadows (none on Low) and smooth edges (High only) from the Graphics setting. The home page is one small scene, so it runs at full resolution on Medium and High. The other rows are still targets.
- To come: the first launch picks a tier from a short benchmark, and users can override it. Until then everyone starts on Medium.
- Sustained heat lowers resolution before frame rate.
- No memory allocation per frame during combat. Projectiles, effects, decals and sounds are pooled.
- Target load: under 8 s on a mid-range phone.
- Target initial download: under 200 MB.

## 8. Save system

- Versioned JSON with a migration step for each version.
- Atomic writes: write a temporary file, flush, replace, and keep the previous copy as backup.
- Saved after every purchase, mission end and settings change, and when the app is backgrounded.
- Mission snapshot: mission ID, defeated enemies, lives, health, inventory, collected pickups, position and whether the continue was used. Written on kills, deaths and pause.
- File version 2 adds carried weapons, medical kits, collected pickups, camera speed and aim help. Version 1 files still load.
- Built so far: versioned file, atomic write with backup, range repair, level progress, sound settings and the mission snapshot. The integrity code is still to come, before coins exist.
- Integrity code using a key held in Android Keystore. It deters casual editing; a rooted device can still cheat, which is acceptable in an offline single-player game.
- The integrity key is device-bound. If cloud backup restores a save on another phone, validate its ranges and re-sign it instead of rejecting it.

## 9. Ads

```
IAdService
  Initialize(consent)
  IsRewardedReady(placement)
  ShowRewarded(placement, requestId) → Completed | Skipped | Failed | Unavailable
```

Implementations: `AdMobAdService`, `FakeAdService` (tests and editor), `NullAdService` (ads disabled).

- **SDK:** Google Mobile Ads Unity plugin, the first-party option for AdMob.
- **Consent:** Google's UMP SDK, or another Google-certified consent platform, is needed for normal ads in the EEA and UK. Ads are requested only after `canRequestAds` allows it. Settings includes a way to change consent.
- **Duplicate rewards:** each offer has a unique `requestId`, stored when granted. A repeated callback does nothing.
- **Verification:** AdMob supports server-side verification, but that requires a server. Rewards here have no cash value, so launch uses client callbacks. Revisit if leaderboards or purchases are added.
- **Failure:** retry loading with increasing delays. Offline play is never blocked.
- Test ad units are used in all non-release builds.

If in-app purchases are added, use Unity IAP 5.4 or later, whose upgrade guide lists Billing Library 9. Play already requires version 8 or higher.

## 10. Security and privacy

- No secret keys in the project. The signing key and passwords stay outside source control.
- All coin changes go through one `Wallet` with transaction IDs and range checks.
- Analytics are local-only during development. Any release analytics need consent and a Data safety declaration.
- A privacy policy is required before release because the ad SDK collects data.

## 11. Testing

| Level | Covers |
|---|---|
| Unit | Economy, score, weapon maths, save migration, state transitions |
| Bulk generation | 10,000 seeded missions; every one valid, and repeat runs identical |
| PlayMode | NavMesh reachability, doors, respawn, exit lock, reload edge cases |
| Bot simulation | Simple bots complete missions, reporting time, deaths and ammo |
| Device | Performance, heat, touch, interruption, on low, mid and high phones |
| Human playtest | Fun, fairness, difficulty |

Bots catch impossible or badly skewed missions. They do not show whether the game is fun or match human accuracy, so final balance uses human data.

**Edge cases always covered:** death while reloading, killing the last ninja while dying, reaching the exit on the same frame as death, app closed during an ad, duplicate reward callbacks, full inventory, storage full, corrupted save.

## 12. Technical risks

| Risk | Impact | Response |
|---|---|---|
| Art and animation quality | High | Choose assets early; prove one finished theme before making more |
| Heat and frame rate on mid-range phones | High | Device testing from Milestone 3; budgets enforced |
| Touch controls feel poor | High | Prototype first; no later work until testers approve |
| Lighting looks flat without baking | Medium | Early lighting test in Milestone 3 |
| Runtime NavMesh build stalls | Medium | Build in the background behind the loading screen |
| New Unity LTS issues | Medium | Package check, 6.3 LTS fallback |
| 16 KB page failure from a plugin | Medium | Automated check on every release build |

## 13. Sources

Checked 2026-12-24 from search results; recheck before release.

- [Unity 6 support](https://unity.com/releases/unity-6/support), [Unity 6.7 LTS release coverage](https://digitalproduction.com/2026/12/17/unity-6-7-lts-bounce-lighting-urp/), [Unity Personal](https://unity.com/products/unity-personal)
- [Google Play target API](https://support.google.com/googleplay/android-developer/answer/11926878?hl=en), [16 KB page sizes](https://developer.android.com/16kb-page-size)
- [AdMob Unity on Android](https://developers.google.com/admob/unity/android), [Next-Gen SDK](https://developers.google.com/admob/unity/android-next), [rewarded ads](https://developers.google.com/admob/unity/rewarded), [EEA consent](https://developers.google.com/admob/unity/privacy/gdpr), [server-side verification](https://developers.google.com/admob/android/ssv)
- [Play Billing deprecation](https://developer.android.com/google/play/billing/deprecation-faq), [Unity IAP 5 upgrade](https://docs.unity.com/en-us/iap/upgrade-to-iap-v5)
- [Godot C# platform state (4.2)](https://godotengine.org/article/platform-state-in-csharp-for-godot-4-2/)
