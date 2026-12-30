# Release 5.0.0: a painted garden and a map that turns with the player

| | |
|---|---|
| Version | 5.0.0 (version code 50000) |
| Date | 2026-12-30 |
| Branch | `release/5.0.0`, from `main` after 4.2.0 |
| Commit | `72bbed2`, merged into `main` together with 5.1.0 by pull request #2 (`a947f63`) |

## Summary

The first step of the visual redesign asked for in [Requirements2027.md](Requirements2027.md). The garden gets a painted cartoon look, and the map turns with the player.

## What changed for the player

- **Garden:** warm light, thick yellow-green hedges, stone slabs, pillars and walls, lanterns, wall fountains and crystals.
- **Landmarks:** a golden key, a stone gate and a friendly stone ninja show above the hedges, with cliffs and waterfalls behind them.
- **Map:** the player is always in the middle, and up is always straight ahead. It shows about five squares in each direction. Whatever is further away waits at the edge, in the right direction.
- **Home page:** new leaves, grass and stone path.

## What did not change

- Missions, rules, ninjas, toys, sounds and touch controls.
- The size of everything to bump into or hide behind.
- The look of the other five places.

## Technical changes

- `MiniMap.cs`: centred on the player and turned by the player's direction, behind a window that cuts off the rest.
- `BuiltMaze.Garden.cs`, `ArenaBuilder.Garden.cs`: the new garden and its props.
- `Toon.shader`: colour of the sun, light from above and glow. Their defaults leave the other places as they were.
- `Glow.shader`: new, for the light of lamps.
- `tools/build_v5_art.py`: paints all new pictures, so no licences are needed.
- `docs/v5/`: audit, asset lists, plan and roadmap of the redesign.
- No package was added, and `Core/` was not touched.

## Tests

| Check | Result |
|---|---|
| Edit mode tests | 41 of 41 passed |
| Play mode tests | 40 passed, 0 failed, 3 skipped (they only take pictures) |
| Android build | Succeeded, 94.8 MB (development build) |
| Phone | Installed on a Galaxy S24 FE. The garden sample built just before this version ran at a steady 60 FPS for one minute, mission not noted |

New or changed tests: `GardenLandmarks_NeverStandOnAPath`, and `Map_TurnsWithThePlayer_AndShowsNinjasAndExitWhereTheyAre`, which checks four directions.

## Known limits

- The new map was not measured on a phone separately.
- The largest gardens were not measured on a phone.

🤖 Generated with [Claude Code](https://claude.com/claude-code)
