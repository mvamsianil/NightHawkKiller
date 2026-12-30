# Existing assets

Written 2026-12-30 for 4.2.0. Paths start at `NightHawkKiller/Assets/NightHawkKiller/` unless stated otherwise.
"Used" means reachable from `Maze.unity` or the mobile graphics settings.

**Classes:** A = keep as it is. B = keep, improve material or picture. C = replace. D = missing, see [the list](MISSING_ASSETS_LIST.md).
Where the class depends on the look, both are given: **N** natural, **T** cartoon. T was chosen on 2026-12-30, so the column T counts.

## 1. Characters, toys and effects

All are made in code. There are no imported 3D files, no animation clips and nothing from a model shop.

| Asset | Files | Triangles | Class | Note |
|---|---|---|---|---|
| Four ninjas | `Generated/Ninja{Scout,Ambush,Hunter,Elite}Body.asset` | 17,772 each | **B** | The look is approved. Needs lighter versions for distance |
| Faces | `Art/Kids/Faces.png`, 2048×1280 | | **B** | Uncompressed, 13.3 MB. Same pictures on a 2048×2048 sheet |
| Ninja movement | `World/NinjaRig.cs` | | **A** | 20 joints, moved by code |
| Pop pistol | `Generated/ToyPistol*.asset` | 3,088 | **A** | |
| Color blaster | `Generated/ToyBlaster*.asset` | 4,681 | **A** | |
| Color ball | `Generated/ColorBall.asset` | 380 | **A** | |
| Bucket, towel | `Generated/PropBucket.asset`, `PropTowel.asset` | 1,728 and 1,168 | **A** | |
| Rainbow exit | `Generated/ExitBeam.asset`, `ExitSeal.asset` | 11,256 and 8,952 | **B** | Heavy for one object |
| Paint | `Art/Kids/Splat1-4.png`, `Art/Shaders/Splat.shader` | | **A** | |
| Heart bubble | `Art/Kids/Heart.png` | | **A** | |

## 2. Surfaces

All are 1024×1024 with a relief picture of the same size, except where noted.

| Place | Surfaces in `Art/Kids/` | N | T |
|---|---|---|---|
| Garden | `Hedge`, `Path`, `Grass` (512×512, no relief), `Edging` (1024×256, no relief) | A | C |
| Courtyard | `CourtyardWall`, `GreyBrick`, `GreyTiles`, `Pavers` | B | C |
| Market | `Plaster` (six tints), `Sandstone` | B | C |
| Street | `Boards`, `RedBrick`, `Siding` (four tints), `Asphalt`, `Sidewalk`, `Shingles` | B | C |
| Jungle | `Jungle`, `JungleFloor`, `Moss` | B | C |
| Mountains | `Rock`, `Trail` | B | C |
| Plants | `Flowers.png`, `Wild.png` (2048×2048 each) | A | C |
| Sky | `Sky.jpg` (4096×1024) | A | C |
| Horizons | `Horizon*.png`, six of 4096×409 | A | B |

## 3. Props

Flat colours without any texture, in `Generated/Prop*.asset`, made in `Editor/ArenaBuilder.Props.cs` and `ArenaBuilder.Scenery.cs`.

| Place | Props (triangles) | N | T |
|---|---|---|---|
| Garden | Planters A, B, C (2,144 each), Stones (354), Toppers (720 each) | B | A |
| Courtyard | Chest (180), StoneTable (402), PlanterStone, PlanterGlazed (2,144 each), PotBlue, PotBrown (742 each), PaperLantern (558) | B | A |
| Market | Sacks (**6,112**), Cart (2,734), FruitCrates (1,938), ClothTable (132), Garland (1,015), four Baskets (404 to 649), Bowls (572), three Trays (292 each), WaterTank (216) | B | B |
| Street | PlanterStreet (2,144), WaterTower (984), Bin (504), PotStreet (372), Hydrant (370), StreetLamp (344), Dumpster (180), NewsBoxes (144), Parcels (108) | B | A |
| Jungle | Logs (**4,804**), Mushrooms (474), StonesMossy (354) | B | A |
| Mountains | StonesGrey, StonesBrown (354 each) | B | A |
| Trees | Tree (328), SmallTree (268), with leaves from the plant sheets | A | B |

House fronts, doors, windows, awnings, shelves and signs are not files. `World/BuiltMaze.Houses.cs` draws them while the maze is built. Class **B** in both looks, and the most important thing to improve.

## 4. Interface, lettering and sound

| Asset | Class | Note |
|---|---|---|
| Icons and panels in use, `Art/Menu/` | **A** | |
| Icons made by code: `Arc`, `Arrow`, `Cross`, `Diamond`, `Disc`, `Icon*`, `Ring`, `SplashEdge` in `Generated/` | **B** | The POP!, SWAP TOY, HIDE and TOWEL buttons have words only. Pictures were agreed as K22 |
| Colours, `UI/Palette.cs` | **A** | |
| Lilita One, Balsamiq Sans, `Art/Fonts/` | **A** | |
| Sounds in use, `Art/Sounds/` | **A** | Not part of a visual redesign |

## 5. Not used by the game

Nothing should be deleted without your approval. Unity leaves unused files out of the APK, so they cost project space only.

| Group | Files |
|---|---|
| Old places of 3.2.1 | All 35 files in `Art/Textures/` |
| Old ninjas | All 6 files in `Art/Ninjas/` |
| Old guns | `Generated/Gun*.asset`, and materials such as `Gunmetal`, `MuzzleFlash` |
| Old menu art | `Brush`, `FadeRight`, `FadeUp`, `Halo`, `Hawk`, `HillsFar`, `HillsNear`, `Mist`, `Moon` in `Art/Menu/` |
| Old sounds | 27 files: `Shot*`, `Reload*`, `StepWood*`, `AmbientFactory`, `AmbientHall`, `AmbientNight`, `Dry`, `Heal`, `Pickup`, `Silenced`, `Switch` |
| Old lettering | Three `BarlowCondensed` fonts |
| Other | `Art/Kids/Bark.jpg`, `BarkRelief.jpg`, `Generated/PropMushroomRed.asset`, `PropMushroomAqua.asset`, and Unity's template files: `Assets/Scenes/SampleScene.unity`, `Assets/TutorialInfo/`, `Assets/Readme.asset` |

**Looks unused, but is needed:** `Art/Kids/AppIcon.png` (app icon), the font licence files, and the PC and global files in `Assets/Settings/` (project settings refer to them).

**Before the store release:** the old gun sounds and models do not belong in a children's game. They are not in the APK, but moving them out of `Assets` keeps them from slipping in.

## 6. Licences

Taken from [third-party-assets.md](../third-party-assets.md). This audit did not check the licence pages again.

| Source | Licence recorded | Commercial use |
|---|---|---|
| Poly Haven, ambientCG, the OpenGameArt sounds listed there | CC0 | Yes, no credit needed |
| Lilita One, Balsamiq Sans | SIL Open Font License 1.1 | Yes. Keep the licence files, do not sell the fonts alone |
| Everything else | Made for this game | Yes |

**Open points**
- The names "Color Pop Ninjas" and `com.colorpopninjas.game` have not been checked for prior use.
- The ninja follows a reference picture from Vecteezy. It was rebuilt in code, not copied, but how close it is to the original should be judged before publishing.
