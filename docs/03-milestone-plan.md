# NightHawkKiller: Milestone Plan and Assets

Version 3.1.0 · Approved 2026-12-24, updated 2026-12-25

## 1. Decisions needed

| # | Decision | Recommendation |
|---|---|---|
| 1 | Engine | Unity 6.7 LTS, with 6.3 LTS as fallback |
| 2 | Launch themes | **Decided 2026-12-25:** hedge garden, villa, steel factory, shopping mall, night fortress |
| 3 | In-app purchases at launch | No; rewarded ads only |
| 4 | Jump | **Decided 2026-12-25:** yes, a low jump on a double tap of Crouch |
| 5 | Violence level | No blood or gore; 13+ audience |
| 6 | Asset source | Licensed packs, plus custom work for ninjas and key art |
| 7 | Asset budget | **Your input needed** |
| 8 | Test phones | **Your input needed**: ideally one low, one mid, one high |
| 9 | App name and package ID | **Name decided:** NightHawkKiller. Provisional package ID: `com.nighthawkkiller.game`, permanent once published. Check the name for trademark conflicts |

## 2. Order changes

The brief's 13 milestones stay, with three adjustments:

- **Basic saving moves to Milestone 7.** The shop in Milestone 8 cannot work without it.
- **Phone testing starts in Milestone 3**, not Milestone 12.
- **A vertical slice gate follows Milestone 6:** one playable mission, with one theme near final quality. If it is not fun, fix it before building more content.

## 3. Milestones

Complexity is relative: S, M, L, XL.

| # | Milestone | Size | Deliverables | Accepted when |
|---|---|---|---|---|
| 1 | Game design | S | Design document | You approve it |
| 2 | Architecture | S | Architecture document | You approve it |
| 3 | FPS controller and combat | L | Unity project, touch controls, pistol, test arena, lighting test, automated Android build | Runs at 60 FPS on the mid phone; testers rate controls 4/5 or better; no stuck or crossed touches |
| 4 | Ninja AI | XL | Four archetypes, all ten states, squads, debug view | No sight or attacks through walls; every state reached in tests; 10 ninjas within the 2 ms budget |
| 5 | Maze engine | XL | Eight families, 100+ layouts, validator, report, debug map | Report shows 100+ distinct layouts; 10,000 missions pass; same seed gives the same result |
| 6 | Weapons and ammo | M | Five weapons, pickups, switching, reload, ammo budget | Weapon tests pass; bots never reach an unwinnable ammo state |
| – | **Vertical slice gate** | L | One polished mission with near-final Temple art and sound | Playtesters finish it and most choose to play again |
| 7 | Lives, score, saving | M | Lives, respawn, results, wallet, save system | Progress survives a forced close at any point; exit lock cannot be bypassed |
| 8 | Shop and upgrades | M | Shop, upgrades, loadout | No negative or duplicated coins; purchases persist |
| 9 | Environments | XL | Four themes, hazards, quality tiers | Performance budgets met in each theme; no collision gaps |
| 10 | Interface and audio | L | All 14 screens, HUD, tutorial, full audio | Works from 16:9 to 21:9; no placeholders remain |
| 11 | Ads and full persistence | M | AdMob, consent, mission resume, achievements | Skip, failure, offline and duplicate cases pass |
| 12 | Balance and optimization | L | Bot reports, human playtests, tuning, device tests | Balancing targets met within 10 points; 30-minute session without crash or severe throttling |
| 13 | Release | M | Signed bundle, store page, policies, testing tracks | Play pre-launch report clean; no critical defects |

Each milestone also ends with test results, updated documents and a build you can install. No milestone starts while a critical defect is open.

**Critical path:** 3 → 4 and 5 → 6 → vertical slice → 9 → 12. Milestones 4 and 5 can overlap.

### Progress

| # | Status (2026-12-25) | Evidence |
|---|---|---|
| 3 | Controls accepted by the project owner on their phone, at about 60 FPS | Wider tester ratings still to come |
| 5 | Generator, library, validator and 3D building work | [128 distinct layouts](reports/layout-library.md); 10,000 missions valid; 32 built mazes checked physically |
| 4 | Four archetypes, ten states, squads, attacks and hunt pressure work | 64 simulated hunts across all difficulties; every state reached; no sight or attacks through walls |
| 6 | Five weapons, pickups, switching, silencer, scope, medical kits | Scene tests fire every weapon, collect, switch, heal and resume after a restart |
| 9 | Five themes with their own light and sound | Scene tests build every theme; graphics quality has three levels; hazards still to come |
| 7 | Started early: health, three lives, protected respawn, exit rule, result screen, 40 levels, saved progress, stop and play later | Scene tests for death, respawn, retry, victory, skipping, resuming after a restart, and a damaged save file |
| 10 | Started early: home page with its own scene, missions page, two-pane settings with vibration, aim sensitivity and graphics quality, privacy and feedback, map, pause, results and leaving the game | Scene tests press every flow through the real screens |

Still open in Milestone 4: the debug view, measuring the 2 ms AI budget on a mid-range phone, and flanking on Expert.
Still open in Milestone 5: the debug map.
Still open in Milestone 6: melee, and bots that check the ammunition budget.

Each mission has exactly ten ninjas, and a defeated ninja is removed for good. Ninjas are bearded men in a cap, T-shirt, jeans and boots, with a knife; they never carry guns. Their bodies come from MakeHuman's public-domain model; see [third-party assets](third-party-assets.md). Animation is generated from code.

## 4. Who does what

| I can produce | Needs you or a specialist |
|---|---|
| Code, tests, editor tools, build scripts | Installing Unity; store and AdMob accounts |
| Maze generation, validation, simulation | Playing on real phones and judging feel |
| Interface layouts, shaders, simple effects | Buying and licensing art, animation and audio |
| Balance analysis, documentation | Human playtesters, privacy and legal review |

Character models, animation and recorded audio at commercial quality are the main work I cannot create reliably from code.

## 5. Asset requirements

| Category | Launch quantity | Suggested source |
|---|---|---|
| Ninja characters | 4 variants on one skeleton, 3 detail levels, 8–12K triangles nearest | Commission or adapt a licensed pack |
| Ninja animations | About 45: movement, search, attacks, hits, defeats, ambush | Licensed library plus custom attacks |
| First-person arms | 1 set | Licensed |
| Weapons | 5 models | Licensed, consistent style |
| Weapon animations | About 6 each: idle, fire, reload, draw, holster, sprint | Often included with models |
| Environment kits | 4 themes, about 30 modules and 25 props each | Licensed, restyled |
| Effects | About 20: muzzle, impacts by surface, smoke, dissolve, pickups, weather | Built in-house |
| Sound effects | About 200 files including variations | Licensed library |
| Ambience | 4 loops plus details | Licensed |
| Music | 4 layered tracks | Licensed or commissioned |
| Interface art | Icons, frames, logo, app icon | Commission logo and key art |
| Store art | Feature graphic, screenshots, trailer | Milestone 13 |

Keep a licence register from the first asset: source, licence, proof of purchase, and where it is used. Confirm every licence allows mobile game distribution.

## 6. Project risks

| Risk | Response |
|---|---|
| Scope too large for one release | Vertical slice gate; themes and modifiers are cut first |
| Mismatched art from different packs | One style guide; shared shaders and colour grading |
| Weak retention | Test the core loop at the slice, before content production |
| Policy changes before launch | Recheck Play and AdMob requirements at Milestones 11 and 13 |
| Play testing requirement for new personal accounts | Check your account type early; a closed test with a minimum number of testers may be mandatory before release |

## 7. Ready to start Milestone 3

- [ ] Documents 01, 02 and 03 approved
- [ ] Decisions 7–9 answered (budget can follow, but is needed before the vertical slice)
- [ ] Unity Hub and Unity 6.7 LTS installed with Android Build Support, including SDK, NDK and OpenJDK
- [ ] At least one Android phone with USB debugging enabled
- [ ] Git repository initialized, with Git LFS for art and audio
