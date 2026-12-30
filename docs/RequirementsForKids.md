# Requirements: kid-friendly version

Status: **approved 2026-12-25, step 1 in progress** · Written 2026-12-25 · Branch `release/4.0.0` · Based on NightHawkKiller 3.2.1

**How to review:** every point has a number. Reply with the numbers you want changed, for example "K25: longer missions". Section 12 lists the decisions only you can make.

## 1. The game in short

**Agreed**

| No. | Point |
|---|---|
| A1 | A kid-friendly version of this game |
| A2 | For ages 6 to 12 |
| A3 | A separate app with its own name and app ID. NightHawkKiller stays as it is, also on your phone |
| A4 | The first test version is one sunny garden maze with a toy gun, cartoon ninjas and new sounds |
| A5 | No real guns and no violence. The game is **paintball**: colourful toy guns that shoot **colour pop balls** instead of bullets |
| A6 | The ninjas look like cartoon characters, not real people |
| A7 | The backgrounds are much brighter than today. After the first try they were too much like a cartoon, so since 2026-12-25 they look natural: only the ninjas and toys are cartoons |

Everything below this point is **suggested**, until you approve it.

**The idea:** ten cheeky cartoon ninjas are playing hide and seek in a maze. The player tags all ten with a colourful toy gun, then runs to the finish. Its colour pop balls burst with a "pop" and leave a bright splat of paint. The ninjas throw colour balls back. Nobody is ever hurt.

## 2. What stays

- Maze engine, map, and the rule that every maze can be finished. **Decided 2026-12-30 (5.0.0):** the map turns with the player, so up is always straight ahead.
- A fixed number of ninjas in each mission, from 10 to 20 (4.2.0). A tagged ninja leaves for good, and the exit opens after the last one.
- Ninjas that patrol, hide, listen and search. They never see through walls.
- Joystick on the left, looking around on the right.
- Resume, saved progress, missions without an end (4.1.0), Settings with two panes, vibration.
- Fully offline, with no accounts and no data collected.

## 3. No violence

| No. | Today | Kid-friendly version |
|---|---|---|
| K1 | The name NightHawkKiller | A new, friendly name (section 12) |
| K2 | Ninjas are killed | A tagged ninja is covered in bright paint, giggles, waves and vanishes in a puff of coloured smoke |
| K3 | Real guns: Beretta M9, Uzi, AK-47, shotgun, sniper rifle | Two colourful toys (section 4) |
| K4 | Bearded men with knives | Cartoon ninjas (section 7). No knives or swords |
| K5 | Ninjas attack with knives | They throw colour pop balls that are slow enough to dodge |
| K6 | Health | **Decided 2026-12-25:** an "All clean" bar. It starts full and goes down with every colour ball that hits the player. It never fills up again by itself; only a towel cleans the player |
| K7 | Three lives, then Game Over | **Decided 2026-12-25:** one life for the whole maze. A player covered in paint starts the mission again from the beginning, with all its ninjas. There is no limit on how often |
| K8 | "Eliminated", "Silent kill", "Lives left" | "Ninjas tagged 4/10", "Sneaky pop!", no lives |
| K9 | Gunshots | Soft "poof" shots, pops, splats and giggles |
| K10 | Red flash when hurt | A splat of colour at the edge of the screen, which fades quickly |

No blood, no bodies, no screams, no skulls and no real weapons, anywhere in the game or its store pictures.

## 4. Colourful toy guns and colour pop balls

| No. | Toy | Replaces | What it does |
|---|---|---|---|
| K11 | Pop pistol | Beretta M9 | The starting toy. One ball at a time, steady and easy |
| K12 | Bubble popper | Uzi | Removed in 4.1.0 |
| K13 | Rainbow burst | Shotgun | Removed in 4.1.0 |
| K14 | Color blaster | AK-47 | Pops balls quickly and reaches further. One lies in every maze |
| K15 | Mega pop launcher | Sniper rifle | Removed in 4.1.0 |

- **K16:** **Decided 2026-12-25:** every toy has one count of colour balls, for example 60. There is nothing to refill and no Refill button. Buckets in the maze add more.
- **K17:** a player can never run out of colour balls completely: when every toy is empty, the pop pistol gets a few more. 24 in the first missions, 8 in the hardest.
- **K18:** medical kits become towels that wipe the paint off at once. **Decided 2026-12-25 (4.1.0):** two in missions 1 to 5, one in missions 6 to 24, and none after that.
- **K47:** **Decided 2026-12-25 (4.1.0):** only two toys, a pistol and one shaped like an AK-47, both in strong colours and with a more grown-up cartoon look. They are blue, orange and turquoise with an orange mouth and a window that shows the next ball. No black or grey metal, and no name of a real gun.
- **K48:** colour balls are round and easy to see in flight. They burst on walls, floors and ninjas and leave a spatter in the ball's colour that looks like real, wet paint.
- **K49:** splats on walls stay for a while, so the maze gets more colourful during play. The oldest fade first, which keeps the game fast on small phones.
- **K50:** every shot uses the next colour of the rainbow.

## 5. Simple controls

| No. | Point |
|---|---|
| K19 | Four action buttons: **Pop**, **Swap toy**, **Hide** (tap twice to jump) and **Towel** |
| K20 | **Decided 2026-12-25:** Aim and Refill are removed, and so is the zoom. The toys are more accurate instead. The Towel button stays, because the bar no longer fills by itself and the player should choose the moment |
| K21 | Aim help is on and stronger. It still never fires by itself. **Decided 2026-12-25 (4.2.0):** from mission 21 on there is no aim help, whatever is chosen in Settings |
| K22 | Pictures on the buttons, so children who cannot read English can play |
| K23 | The first mission teaches one thing at a time: walk, look, pop, find the exit |

## 6. Easier missions

| No. | Today | Kid-friendly version |
|---|---|---|
| K24 | Mazes from 10×10 to 16×16 | **Decided 2026-12-25 (4.2.0):** from 10×10 to 18×18. Mazes grow with the difficulty, and there is always a next one |
| K25 | 5 to 9 minutes for a mission | 3 to 5 minutes |
| K26 | Up to three ninjas attack together | **Decided 2026-12-25 (4.2.0):** one at a time in missions 1 to 3, two up to mission 9, three up to 19, four up to 34, then five |
| K27 | The last ninjas are hard to find | An arrow points to the nearest ninja when three or fewer are left, or after 45 seconds without finding one |
| K28 | Easy, Normal, Hard, Expert | **Decided 2026-12-25 (4.2.0):** Easy to mission 5, Normal to 12, Hard to 20, Expert to 30, then Extreme. Every mission is at least as hard as the one before, up to mission 50 (table below) |
| K29 | Accuracy and damage on the results screen | One to three stars. A player covered in paint sees a friendly "Splat!" with "Try again", never the word "failed" |

How the missions get harder (4.2.0):

| Mission | 1 | 5 | 10 | 20 | 30 | 50 and later |
|---|---|---|---|---|---|---|
| Difficulty | Easy | Easy | Normal | Hard | Expert | Extreme |
| Ninjas | 10 | 11 | 13 | 16 | 20 | 20 |
| Buckets of balls | 8 | 7 | 6 | 3 | 2 | 2 |
| Towels | 2 | 2 | 1 | 1 | 0 | 0 |
| Ninjas that attack together | 1 | 2 | 3 | 4 | 4 | 5 |
| Aim help | Yes | Yes | Yes | Yes | No | No |

**K62, decided 2026-12-25 (4.2.0):** a player can skip a mission, but only one at a time. It has to be finished before another one can be skipped.

Ninjas also notice the player sooner, throw faster and call more friends. The Missions page shows only the newest missions and the next one, never the whole list.

## 7. Cartoon look

**The ninjas**
Changed on 2026-12-25 to follow the reference picture you sent.

- **K51:** a cute, small ninja: the head with its wide soft cap is about half the height, on a short body with baggy trousers.
- **K52:** dark navy clothes: a crossed jacket, a knotted belt, wrapped wrists and shins, bare hands and sandals. A wrapped headband with a metal plate is knotted at the side. The mask rises over the nose, and simple dark eyes do the acting: happy, surprised, sneaky, dizzy. The plate shows a splat of paint, not the swirl from the picture, which looks like the symbol of a well-known anime.
- **K53:** all wear the same clothes. The colour of the headband and belt tells the kinds apart:

| Kind | Headband and belt | Habit |
|---|---|---|
| Scout | Turquoise | Quick on its feet |
| Ambusher | Green | Hides and waits |
| Hunter | Orange | Follows sounds |
| Elite | Purple, with a gold plate | Bigger, and leaves in a puff of smoke |

- **K54:** bouncy cartoon movement: they squash and stretch, jump when surprised, and spin when tagged, then make a peace sign while a heart pops up.

**The backgrounds**
- **K55:** daylight in every place except the castle, with a blue sky, soft white clouds and a warm sun.
- **K56:** natural surfaces in bright daylight: real leaves, gravel and grass, with strong but not flat colours.
- **K57:** hedges, pots, flowers and stones have natural shapes and sizes.
- **K58:** soft shadows in blue or purple, never black. No fog and no dark corners.
- **K59:** dark outlines only around ninjas, toys and things to pick up, so they stand out from the bright background.
- **K60:** walls stay lighter and calmer than ninjas, colour balls and pickups, so the important things are always easy to spot.

**The places**

| No. | Today | Kid-friendly version |
|---|---|---|
| K30 | Hedge garden | **Decided 2026-12-25 (4.2.0):** a more realistic garden in bright sunshine, with leaves, flowers and a sky from photographs, and butterflies |
| K61 | | **Decided 2026-12-25 (4.2.0):** five new places: Chinese courtyard, Indian market, American street, jungle and mountains. Each has its own maze layouts, look and sounds. The place changes with every mission |
| K31 | Grand villa | Giant playroom with toys and building blocks |
| K32 | Steel factory | Toy factory with moving belts and gift boxes |
| K33 | Shopping mall | Candy shop street |
| K34 | Night fortress | Friendly castle with lanterns and stars. Night, but with a bright blue sky, and never scary |
| K35 | Home page with a red moon | Sunny morning, and the ninjas peep out from behind the gate |
| K36 | Dark menus | Light, colourful menus with rounded shapes. Cheerful music, which can be turned off |

## 8. Rewards

- **K37:** stars open new places, outfits and toy colours.
- **K38:** a sticker book: each kind of ninja and each place gives a sticker.
- **K39:** no real money, no lucky boxes, no "come back or lose it" rewards and no countdowns that push a child to play.
- **K40:** a gentle "time for a break?" message after 30 minutes. Parents can change or switch it off.

## 9. For parents

- **K41:** a "For parents" page behind a simple check, for example a multiplication question.
- **K42:** Feedback, Privacy and Developer Info move there. A child who writes an email sends you a name and address, so only an adult should reach that button.
- **K43:** the privacy page is rewritten in plain words.
- **K44:** no links out of the game anywhere else.

## 10. Rules to follow

These come from a short search on 2026-12-25. Check them again before release, and ask a lawyer about the privacy rules.

| Topic | What it means here | Source |
|---|---|---|
| Age rating | PEGI 3 allows only very mild, comical violence. PEGI 7 allows unrealistic violence. Realistic-looking violence is rated 16 or 18. The aim is PEGI 3 or 7; the final rating comes from a questionnaire in Google Play | [PEGI](https://www.pegi.info/what-do-the-labels-mean) |
| Google Play for children | State the right age group. Only approved ad providers and no personalised ads. The privacy page must match what the game does | [Google Play Families](https://support.google.com/googleplay/android-developer/answer/9893335?hl=en) |
| India, privacy | A parent's consent is needed before using personal data of anyone under 18 | [Taxmann](https://www.taxmann.com/post/blog/childrens-data-verifiable-parental-consent-dpdp) |
| India, start date | The main rules start around May 2027 | [Legal 500](https://www.legal500.com/firms/237811-saga-legal/c-india/news-and-developments/the-privacy-timer-starts-now-analysing-the-dpdp-rules-and-its-18-month-countdown) |

- **K45:** the first release has no ads, no purchases and collects no data. This is the simplest way to follow all of these rules.
- **K46:** other countries have their own rules for children, such as COPPA in the United States. Check these before releasing there.

## 11. Order of work

| Step | What you get | Ready when |
|---|---|---|
| 1. Look and feel | One sunny garden maze with the pop pistol, colour pop balls and splats, cartoon ninjas, a bright, natural garden and sky, and new sounds, as a separate app on your phone | You like how the ninjas, the garden and the paint look and feel |
| 2. Easy to play | Fewer buttons, "All clean" bar and one life (done 2026-12-25), hint arrow, smaller mazes, first mission that teaches | A child can finish the first mission without help |
| 3. The whole game | Five places (done in 4.2.0), stars and stickers, new menus, music | The missions can be finished, checked by automated tests |
| 4. Ready for the store | For parents page, privacy page, icon, store pictures, age rating | The Google Play checks are passed |

**Main risks**
- The cartoon ninjas decide whether the game feels right, so they come first. I can make them with code, as I did the present ones. If they are not charming enough, the choice is a bought character pack or an artist.
- Real children should try it after step 2, with their parents' permission. Tests cannot show whether it is fun.

**Not now:** multiplayer, chat, a shop with real money, ads.

## 12. Your decisions

| No. | Question | My suggestion |
|---|---|---|
| D1 | What is the game called? The app ID is made from the name and cannot be changed once it is on Google Play | Ideas: "Color Pop Ninjas", "Ninja Pop Maze", "Hide and Pop". I have not checked whether these are free to use. Step 1 can use a working name and a temporary app ID |
| D2 | Water, paint or both? | **Decided 2026-12-25:** paintball with colour pop balls |
| D3 | Do ninjas throw colour balls back, or only hide and run? | Throw back, softly. Without it there is little challenge |
| D4 | Unlimited tries, or three lives as today? | **Decided 2026-12-25:** one life for each maze |
| D5 | Seen through the player's eyes as today, or from behind a cartoon child? | Through the player's eyes. The controls you approved stay the same |
| D6 | English only, or Hindi and Telugu too? | English first. Pictures on the buttons help everyone, and other languages can follow in step 3 |
| D7 | Is the shop planned for 4.0.0 in NightHawkKiller postponed? | Yes, until this version is finished |

## 13. After your review

I will change this document with your answers. Then I start step 1 on `release/4.0.0`.
