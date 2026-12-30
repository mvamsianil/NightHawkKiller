# Roadmap for version 5.0.0

Written 2026-12-30. Step 1 is built, on the branch `sample/5.0.0-garden`. **Everything after it starts only after your approval**, on a new branch, `release/5.0.0`.

## Steps

| Step | Work | Size | Done when |
|---|---|---|---|
| **0. Measure** | Frame rate of 4.2.0 on your phone in all six places, and in a mission with 20 ninjas | Small | The numbers are in the audit and the limits are fixed |
| **1. Sample** | The garden in the look of your picture | Medium | **Built 2026-12-30.** You have it on your phone, and pictures side by side |
| **You decide** | Whether the other places follow this look | | Written into the plan |
| **2. Foundation** | Lighter ninjas, smaller `Faces.png`, light for each place, shared materials, parts for house fronts | Medium | Faster than step 0 with the same or a better picture |
| **3. Market** | Shops, signs, surfaces, and what you want changed in the garden | Medium | You approve it |
| **4. Courtyard and street** | Surfaces, house fronts, new props | Medium | You approve both |
| **5. Jungle and mountains** | Surfaces, plants, new props | Large. Mountains need the most new things | You approve both |
| **6. Interface and effects** | Pictures on buttons, petals and dust | Small | The button tests pass on phone and tablet sizes |
| **7. Release** | All tests, build, pictures, phone test, README, licences | Small | You approve the build |

Steps 3 to 5 are separate, so you can stop or change direction after each.

## After every step

1. All EditMode and PlayMode tests pass.
2. `ScreenPictures` runs, and the pictures are compared with those of the step before.
3. Triangles and texture sizes are within the limits in the [plan](VISUAL_REDESIGN_PLAN.md#5-limits-for-phones).
4. A build runs on your phone, with the frame rate noted.
5. One commit for each finished part, so any part can be undone.

**New tests to add in step 2:** triangles for each place and ninja, and that everything to hide behind fills its box.

## Files that will change

| Step | Files |
|---|---|
| 1 | New `V5*` pictures and materials; `ArenaBuilder.Scenery.cs`, `BuiltMaze.Houses.cs`, `tools/build_place_art.py` |
| 2 | `ArenaBuilder.Ninja.cs`, `Ninja.cs` or `NinjaRig.cs` (choosing the mesh by distance), `SceneryDefinition.cs`, `Toon.shader`, `tools/build_kids_art.py` |
| 3 to 5 | `ArenaBuilder.Scenery.cs`, `ArenaBuilder.Props.cs`, `ArenaBuilder.Stage.cs`, `BuiltMaze.*.cs` |
| 6 | `ArenaBuilder.cs`, `ArenaBuilder.Maze.cs` |

`Maze.unity` changes in every step, because it is generated again. `Core/` should not change at all.

## Not included

New places, new rules, new missions, music, stars and stickers, adverts, shop. No new packages are needed. Deleting unused files is a separate decision.

## Your approval

1. Do you agree with the plan and the order of steps?
2. Do you like the garden sample, and what should change?
3. Can you connect your phone for step 0?
