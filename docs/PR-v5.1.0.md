# Release 5.1.0: the garden becomes a flower park

| | |
|---|---|
| Version | 5.1.0 (version code 50100) |
| Date | 2026-12-30 |
| Branch | `release/5.1.0`, from `release/5.0.0`. It brought in 5.0.0 as well |
| Commit | `38cffd1`, merged into `main` with pull request #2 (`a947f63`) |

## Summary

The garden follows the second reference picture: a tidy, green flower park, with the ninjas and toys the game already had.

![The flower park](v5/garden-park.jpg)

## What changed for the player

- **Hedges:** bright, with larger leaves and large pink, orange and purple flowers.
- **Arches** of leaves and flowers over some paths, high enough to walk under.
- **To hide behind:** benches in front of a clipped hedge, water pots with a water lily, fountains and flower planters.
- **Along the paths:** street lamps, flower pots, small water pots and more flowers. Birds sit on some hedges.
- **Around the maze:** pink and orange trees, light paving, and a blue sky with small clouds.
- **Landmarks:** a great fountain, a pavilion with a red roof and a bird house.
- **Home page:** the same look.

## What was removed

The golden key, the stone gate, the stone ninja, the stone walls, the crystals and the floor pictures of 5.0.0. They remain in `release/5.0.0`.

## What did not change

- Missions, rules, ninjas, toys, sounds, touch controls and the turning map.
- The size of everything to bump into or hide behind.
- The other five places, which have exactly as many triangles as before.

## Technical changes

- `BuiltMaze.Garden.cs`: arches, park covers, lamps and birds. Stone walls and floor pictures are gone.
- `ArenaBuilder.Garden.cs`: new props and materials.
- `Greenery.cs`: a tree can be given its colour.
- `SceneryDefinition.cs`: fields for coloured tree crowns and for what stands at a wall. The field for floor pictures is gone.
- `tools/build_v5_art.py`: paints the new leaves, flowers, tree crowns, paving, edging and sky.
- `ScreenPictures.cs`: also takes pictures of arches and covers.
- No package was added, and `Core/` was not touched.

## Tests

| Check | Result |
|---|---|
| Edit mode tests | 41 of 41 passed |
| Play mode tests | 40 passed, 0 failed, 3 skipped (they only take pictures) |
| Android build | Succeeded, 96.3 MB (development build) |
| Phone | Installed on a Galaxy S24 FE. **Speed not measured yet** |
| Largest garden | 391,371 triangles (mission 31) |

## Known limits

- The speed of the flower park has not been measured on a phone yet, neither in a small garden nor in a large one.
- Some pictures and props that only 5.0.0 used are still in the project.

🤖 Generated with [Claude Code](https://claude.com/claude-code)
