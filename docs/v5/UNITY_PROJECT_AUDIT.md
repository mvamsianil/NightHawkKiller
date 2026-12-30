# Unity project audit for version 5.0.0

Written 2026-12-30, on `main` at 4.2.0 (`5445f99`). Nothing in the game was changed.
Request: [Requirements2027.md](../Requirements2027.md). Next: [asset inventory](EXISTING_ASSET_INVENTORY.md), [redesign plan](VISUAL_REDESIGN_PLAN.md), [missing assets](MISSING_ASSETS_LIST.md), [roadmap](IMPLEMENTATION_ROADMAP.md).

## 1. What matters most

1. **The game is made by code, not by hand.** `ArenaBuilder` (Editor) generates the scenes, materials, characters, toys and menus. `BuiltMaze` builds each maze while the game runs. There are no prefabs. A change made by hand in `Maze.unity` is lost at the next `ArenaBuilder.BuildAll`, so the redesign has to be made in the generators.
2. **The five places in the request are not in this game.** Villa, Mall, Fortress and Factory belong to NightHawkKiller 3.2.1. Decided 2026-12-30: version 5.0.0 covers the six places of 4.2.0.
3. **Looks and rules are already well separated.** Walls and cover collide as simple boxes, and ninjas walk on the maze grid. The scenery can change a lot without touching gameplay.
4. **Two styles are mixed.** Walls and floors are photographs; doors, awnings, shelves and props are plain flat colours. This is the main reason the places look unfinished.
5. **Speed on a phone has not been measured for 4.2.0.** This is needed before adding any detail.

## 2. Facts

| Topic | Found |
|---|---|
| Unity | 6000.7.1f1 |
| Rendering | URP 17.7.0, linear colour. Android uses the quality level "Mobile" with `Assets/Settings/Mobile_RPAsset.asset` and `Mobile_Renderer.asset` (forward, no renderer features) |
| Shaders | Three of our own in `Art/Shaders`: `Toon` (46 of the game's 61 materials), `Sky` (6), `Splat` (4). The other five are standard URP materials |
| Scenes | `NightHawkKiller/Scenes/Maze.unity` (the game) and `TestArena.unity` (automated tests only). The APK contains only `Maze`. `Assets/Scenes/SampleScene.unity` is an unused Unity template |
| Prefabs, LOD groups, Animator, NavMesh, baked light | None |
| Post-processing | No volume in the game scene and none set up by our code |
| Input | Input System 6.7.0, with our own touch controls (`UI/TouchControls.cs`, `Core/TouchRouter.cs`) |
| Interface | uGUI, two canvases: `HUD` and `Menus` |
| Audio | WAV files played by `PlayerAudio`, `NinjaSounds` and `PaintSplats`. One ambience for each place. No music |
| Android | IL2CPP, ARM64, API 26 to 36, Vulkan then OpenGL ES 3, landscape |
| Test build | 83 MB development APK |
| Tests | 41 EditMode and 39 PlayMode tests pass. Three more only save pictures |

**Packages:** URP, Input System, uGUI, Test Framework, Cinemachine 3.1.8, Pipeline 1.2.0, Collab Proxy, and support for Rider and Visual Studio. No game code uses Cinemachine. No asset-store packages, advertising or analytics SDKs.

## 3. How the pieces fit together

| Part | Where |
|---|---|
| Rules, mazes, ninja decisions (no graphics) | `Core/` |
| Mission flow, saving, choosing the place | `World/MazeGame.cs` |
| Building a maze | `World/BuiltMaze*.cs`, `MeshBatch.cs`, `Greenery.cs` |
| What makes a place different | `World/SceneryDefinition.cs`, data in `Data/Scenery*.asset` |
| Creating places, props, ninjas, toys, home page | `Editor/ArenaBuilder.*.cs`, `ToyMesh.cs` |
| Ninjas | `World/Ninja.cs`, `NinjaRig.cs`, `NinjaSquad.cs` |
| Toys and paint | `Gameplay/WeaponController.cs`, `WeaponView.cs`, `PopBalls.cs`, `PaintSplats.cs` |
| Menus and display | `UI/`, `Editor/ArenaBuilder.Menus.cs` |

**Scene roots:** `MazeGame`, `Player` (with the camera and toys under `View`), 20 `Ninja`, `NinjaSquad`, `Pickups`, `PopBalls`, `PaintSplats`, `Puff`, `Butterflies`, `Exit`, `MenuStage`, `HUD`, `Menus`, `Moonlight` (the sun, despite its name), `EventSystem`, `Arena`.

**Camera:** 65 degrees, near 0.03 m, far 90 m, eyes at 1.65 m. The home page has its own camera at 38 degrees.

**Light:** one sun with hard shadows, 1024 shadow map, 50 m, one cascade. `Toon` adds the shade colour and the distance haze itself, so Unity's ambient light and fog settings do not affect the materials that use it.

**Graphics setting** (`Gameplay/PictureQuality.cs`), during play:

| | Low | Medium | High |
|---|---|---|---|
| Sharpness | 60 % | 80 % | 100 % |
| Smooth edges | Off | Off | 2x |
| Shadows | Off | Hard | Hard |

## 4. Measurements

**Whole maze, before anything out of view is left out**

| Place | Mission | Triangles | Mesh parts |
|---|---|---|---|
| Garden | 7 | 155,280 | 54 |
| Chinese courtyard | 8 | 152,484 | 74 |
| Indian market | 9 | **324,946** | 54 |
| American street | 10 | 110,126 | 96 |
| Jungle | 11 | 198,436 | 51 |
| Mountains | 12 | 86,752 | 54 |

These are single mazes of different sizes. Later missions have larger ones.

**Ninjas:** 17,772 triangles and 11,680 vertices each, at any distance. Twenty ninjas are 355,440 triangles, before the extra passes for outlines and shadows. That is more than any maze in the table.

**Size of the game's own files, uncompressed: 81.4 MB**

| | MB |
|---|---|
| Textures | 66.5 |
| Meshes | 10.6 |
| Everything else | 4.3 |

`Art/Kids/Faces.png` alone takes **13.3 MB**, because it is stored uncompressed. The likely cause is its size of 2048×1280: with mipmaps, it needs sides that are powers of two. As 2048×2048 in the format of `Flowers.png` it would take about 5.3 MB.

## 5. What the redesign must not break

| System | Depends on | Rule |
|---|---|---|
| Movement and shots | Box colliders made in `BuiltMaze`: cells 4 m, walls 0.4 m thick and 3.2 m high | Keep the sizes. New detail gets no collider |
| Cover | 1.2 m high, 1.2 or 1.4 m wide | New props must fill that box, or balls appear to hit air |
| Paint on walls | Splats lie on the collider, not on the picture | Nothing large may stick out of a wall where it is shot at |
| Player | Capsule, radius 0.35 m, height 1.8 m, 1.1 m when hiding | Keep |
| Tagging ninjas | Capsule on `Hips` (radius 0.29 m), ball on `Head` (radius 0.43 m) | A new body must keep these proportions |
| Ninja movement | 20 named joints, most of them set by `NinjaRig` in code | Same joint names and resting pose, or `NinjaRig` must be rewritten |
| Faces | Four columns (kinds) by five rows (moods) in `Faces.png`, second material of the body | Keep the grid |
| Paint on ninjas | Resting position stored in the mesh (TEXCOORD1) | Any new mesh needs it |
| Aim help | `AimPoint` under `Chest` | Keep |
| Toys | `WeaponModel`: muzzle, hip position, next ball; order as in `WeaponKind` | Keep |
| Pickups | The first child is the part that floats | Keep |
| Paths and spawning | The maze grid (`Ninja`, `MissionPlanner`). There is no navigation mesh | Not affected by art |
| Exit | Distance from its centre (`MazeExit`) | Keep the position |
| Places | Numbers in `Theme`, one `SceneryDefinition` for each | Never renumber |
| Interface | Private fields connected by name in `ArenaBuilder` | Rename in both places. The generator stops with an error if one is missing |

**Tests that guard this:** `BuiltWalls_MatchTheGrid_InManyMazes`, `Balls_LeavePaintOnTheHedge_InTheirOwnColour_AndANewMazeIsClean`, `PlayerBehindAWall_IsNeverSeen`, `Ninjas_NeverWalkThroughWalls_WhileHunting`, `EveryPlace_IsComplete_AndSunny`, `Buttons_AreOnScreen_AndDoNotOverlap`, `Graphics_ChangeThePicture_AndLeaveTheProjectAsItWas`.

**Not guarded today:** triangle counts, texture sizes, frame rate, and whether a picture still looks right.

## 6. Not checked

- Frame rate, heat and memory on a phone. None was connected. The 46 to 49 FPS in the test pictures come from the editor on a PC.
- The screenshots mentioned in the request were not received. The assessment uses pictures made by the game's own `ScreenPictures` test.
