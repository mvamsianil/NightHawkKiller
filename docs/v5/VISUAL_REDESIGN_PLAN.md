# Visual redesign plan for version 5.0.0

Written 2026-12-30. **The garden is built: version 5.0.0 brought the first new look and a map that turns with the player, and 5.1.0 the flower park (all decided 2026-12-30). The other five places still have the look of 4.2.0.**

## 1. Decided and open

| | |
|---|---|
| Places | Decided 2026-12-30: the six of 4.2.0 |
| Look | Decided 2026-12-30: polished cartoon, as in your picture `Garden.jpg` |
| Sample | Decided 2026-12-30: the garden, on its own branch |
| Garden, second picture | Decided 2026-12-30, after 5.0.0: a tidy flower park as in `Newlook garden.png`, with the current ninjas and toys. Built as version 5.1.0: leafy hedges with large flowers, arches, benches, water pots, fountains, street lamps, pink and orange trees, birds, light paving and a painted sky. The key, the stone ninja, the gate, the stone walls and the floor pictures of 5.0.0 are gone from the garden. Largest garden measured: 391,371 triangles. Not measured on a phone yet |
| Ninjas and toys | Stay cartoons, as approved on 2026-12-25 |
| Rules, controls, missions | Do not change. The map turns with the player since 5.0.0 |

## 2. The look

Painted surfaces, warm light, stone and landmarks, as in your picture. Ninjas and toys keep their dark outline and nothing else has one, so they stand out.

![Before on the left, the sample on the right](garden-before-after.jpg)

**From the picture to the garden**

| In the picture | In the sample |
|---|---|
| Thick yellow-green hedges | The same width to walk between, with a round leafy top above head height |
| Stone slabs with moss, pillars, walls | Painted slabs; pillars at hedge ends and corners; some hedges replaced by stone walls |
| Golden key in a light beam | On a monument, near the middle where the maze allows it. The beam shows above the hedges |
| Violet portal | In a stone gate above the hedges. Never at eye level, so nobody takes it for the exit |
| Skull with fire | A friendly stone ninja with a waterfall. Smaller ones are wall fountains |
| Torches and fires | Glowing lanterns |
| Spikes | Blue crystals |
| Floor panels | Mosaics of a sun, flower, leaf and fish. They do nothing |
| Barrels, logs, crates | Things to hide behind, in the same size as before |
| Cliffs, waterfall, blue hills | Painted on the horizon |

All of it is only for looking at. The size of walls and things to hide behind is unchanged. All new pictures are drawn by `tools/build_v5_art.py`, so they need no licence. The sky with its clouds is still the photograph (CC0) of 4.2.0.

The home page shows the garden, so it has the new leaves, grass and stone path as well.

## 3. Assessment of each place

| Place | Keep | Improve | Replace |
|---|---|---|---|
| **Garden** | Hedge maze, roses, sky, butterflies | Done in the sample | Done in the sample |
| **Chinese courtyard** | Roofs, red columns, lattice windows, lanterns. The strongest place | White walls are empty at eye level. Add round moon gates, wall paintings, more bamboo | Surfaces |
| **Indian market** | Awnings, goods, flags, colour | Shops are dark boxes with plain blocks on the shelves; shaded plaster looks grey; signs have only pale rectangles | Shop interiors, signs and surfaces |
| **American street** | House fronts, fences, road marks | Windows and doors are flat; shaded areas look dull. Add porches, mailboxes, trees on the pavement | Surfaces |
| **Jungle** | Dense leaves, hanging creepers, flowers | Leaves have the same size and brightness everywhere, so ninjas are harder to spot. Add ruins, a stream, light between the trees | Leaves |
| **Mountains** | View of the peaks | The emptiest place: grey walls on a grey path. Add wooden bridges, prayer-flag style bunting, snow, pines, a warmer rock | Rock surface |

**Home page:** keep the composition. It takes the look of the garden.

## 4. Architecture

**Materials.** One library for all places, made in `ArenaBuilder.Scenery.cs`. New materials get new names with the prefix `V5`, so nothing existing is overwritten. All use `Toon`, so one change to light or shade works everywhere.

**Places.** Keep `SceneryDefinition`. Add a set of parts for house fronts: door, window, awning, shelf, sign. Today they are fixed in `BuiltMaze.Houses.cs`. Unity prefabs are not recommended for the maze: merged meshes keep the number of draw calls low, which matters on phones.

**Light.** Today all places have the same white sun at the same angle. Give each place its own sun colour, angle, shade colour and haze in `SceneryDefinition`. No baked light, because every maze is new.

| Place | Mood |
|---|---|
| Garden | Late morning, fresh |
| Courtyard | Soft morning, slightly golden |
| Market | Warm afternoon |
| Street | Clear midday |
| Jungle | Green shade with bright patches |
| Mountains | Cool, clear air with a warm sun |

**Characters.** Keep the joints and the code that moves them. Make three meshes for each ninja from the same generator: about 9,000 triangles near, 3,500 at medium distance, 1,200 far away.

**Interface.** Keep the layout you approved on 2026-12-24. Add pictures to the four action buttons (K22). The FPS number needs no work: it already shows in test builds only.

**Effects.** Keep the paint, puff and butterflies. Reuse one particle material for dust, petals and leaves in the air.

**Names**

| Kind | Pattern | Example |
|---|---|---|
| Surface | `V5<Place><Surface>.png` | `V5MarketPlaster.png` |
| Relief | `...Relief` (the importer looks for this) | `V5MarketPlasterRelief.png` |
| Prop | `Prop<Name>.asset` | `PropMoonGate.asset` |
| Place | `Scenery<Place>.asset` | unchanged |

**Scenes.** Still one game scene, always generated. No editing by hand.

## 5. Limits for phones

These are proposals. They become fixed after the first measurement on your phone.

| | Today | Limit |
|---|---|---|
| Frame rate | 5.0.0 garden sample: steady 60 on a Galaxy S24 FE for one minute, mission not noted. 4.2.0 was not measured | 60 on your phone at Medium |
| Whole maze | up to 324,946 triangles measured in missions 7 to 12 | 200,000 up to mission 12. The largest gardens of the sample have up to 376,776, of which only a part is drawn at a time |
| One ninja, near | 17,772 | 9,000 |
| Twenty ninjas at mixed distances | 355,440 | 90,000 |
| One prop to hide behind | up to 6,112 | 2,500 |
| Surface picture | 1024×1024 | 1024×1024, relief at 512×512 |
| Textures in total | 66.5 MB | 55 MB |

**Rendering:** stay with forward rendering, one sun and hard shadows. Test a gentle colour correction, but only keep it if the frame rate allows. No ambient occlusion, depth of field or motion blur. `Mobile_RPAsset` has HDR switched on; test whether switching it off saves time without a visible difference.

## 6. Risks

| Risk | Answer |
|---|---|
| The cartoon look disappoints again | One place first, and your verdict on it before any other work |
| Detail makes ninjas harder to see | Walls stay calmer and lighter than ninjas (K60). Compare pictures with ninjas in them |
| Phones get slow or hot | Measure first, lighten the ninjas first, then add detail |
| Looks change the rules by accident | The box sizes stay, and all tests run after every step |
| Painted surfaces made by code look artificial | If the sample is not good enough, the choice is CC0 painted textures or an artist |
| Too much for one release | Each place is finished on its own. Unfinished places keep their present look, but then the styles are mixed |
