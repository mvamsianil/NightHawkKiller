# Requirements: next changes

Status: **sections 2, 3 and 4 are built in 3.2.0; section 1 is still for brainstorming** · Requested 2026-12-25

Each section separates what was **requested** from what is **suggested** or still **open**. Only the requested parts are decided.

## 1. Single player and multiplayer

**Requested**
- The game offers both single player and multiplayer.

**Today:** single player only, fully offline.

**Suggested**
- Single player stays as it is, including offline play.
- Multiplayer starts as online co-op: 2 to 4 players hunt the same ten ninjas. One phone hosts, and friends join with a room code.
- Build it in steps: support several players in the game, then two phones on one Wi-Fi network, then internet play, then balancing.

**Open questions**
1. Co-op, player against player, or both? If both, which comes first?
2. How many players in one match?
3. Friends only by room code, or also matching with strangers?
4. When a player is defeated: shared lives, own lives, or revived by a teammate?
5. Do multiplayer wins count towards the 40 levels?
6. If the host leaves, does the match end or move to another phone?
7. What monthly cost is acceptable for online services? Check current prices before deciding.

## 2. Home page (built in 3.2.0)

**Requested**
- The home page contains **Play/Resume** and **Missions >**.
- All other options move into Settings.

**Before 3.2.0:** Play/Resume, Start Over, All Missions, Settings, Developer Info, Privacy and Exit Game.

**Suggested**
- A small gear icon in a corner opens Settings, because the page still needs a way in.
- Start Over moves to the Missions page, beside the mission in progress.
- Exit Game is removed. The phone's Back button already asks before leaving.

**Built:** all of the above, with a new look: a night scene with a red moon and a torii gate. Mission and progress stay on the home page; the version is in Game Info and Developer Info. Choosing another mission while one is half played asks first.

**Open question**
1. Where is multiplayer chosen: after tapping Play, or with its own button on the home page?

## 3. Settings page with two panes (built in 3.2.0)

**Requested**
- The left pane lists the sections. The right pane shows the selected section's information or controls.
- Sections: Sounds, Vibration, Privacy, Game Info, Developer Info, Feedback, Sensitivity, Camera Speed, Aim Help, "etc."

```
+--------------------+------------------------------------------+
| SETTINGS           |  SOUNDS                                  |
|                    |                                          |
| > Sounds           |  Sound              ON                   |
|   Vibration        |  Volume             -   80%   +          |
|   Sensitivity      |                                          |
|   Camera Speed     |                                          |
|   Aim Help         |                                          |
|   Game Info        |                                          |
|   Privacy          |                                          |
|   Developer Info   |                                          |
|   Feedback         |                                          |
|                    |                                          |
| < BACK             |                                          |
+--------------------+------------------------------------------+
```

| Section | Before 3.2.0 | Right pane |
|---|---|---|
| Sounds | On/off and volume | The same; later, separate volumes for effects and surroundings |
| Vibration | Not built | On/off; short buzz when hit, on a kill and on pickup |
| Sensitivity | Not separate: Camera Speed does this job | Named Aim Sensitivity: 1 to 10, for aiming with zoom |
| Camera Speed | 1 to 10 | The same control |
| Aim Help | On/off | The same, with one line explaining it |
| Game Info | Not built; a few tips sit in Settings | How to play, controls, weapons, medical kits, version |
| Privacy | Own page | The privacy policy, with the contact email |
| Developer Info | Own page | Vamsi Anil Modali, version and credits |
| Feedback | Not built | A button that opens the phone's email app, addressed to the contact email |

**Suggested**
- Settings opened from Pause uses the same page and returns to the paused game.
- Changes save immediately, as they do now.
- The left list and long text scroll, so everything fits on small phones.

**Built:** all of the above. Camera Speed is for looking around, and Aim Sensitivity is for aiming with zoom. It starts at the player's own Camera Speed. Graphics (Low, Medium, High) is the "etc.", and Feedback opens the phone's email app.

**Changed in 3.2.1, as requested:** Sounds and Vibration share one page, and so do Aim Help and Aim Sensitivity. The home page shows the version number beside the title.

**Later, if wanted:** gyroscope aiming, joystick size, separate volumes for effects and surroundings.

## 4. Privacy contact (built in 3.2.0)

**Requested**
- The privacy page shows this contact email: **mvamsianil@gmail.com**

**Built:** the address is on the Privacy, Developer Info and Feedback pages, and the policy says what happens to an email you send.

**Still to do**
- Rewrite the privacy policy before multiplayer is released. It now says the game collects nothing and has no accounts, which online play would change.

## 5. Suggested order

1. ~~Home page, two-pane Settings and the privacy email.~~ Built in 3.2.0.
2. Agree the multiplayer answers in section 1.
3. Multiplayer, step by step.
