# PROJECT: NINJA MAZE – SHADOW HUNT
## Complete Android 3D First-Person Shooter Game

You are acting as a complete professional game development studio.

Your team consists of:
- Principal Game Architect
- Senior Unity/C# Developer
- 3D Environment Designer
- 3D Character Designer
- FPS Gameplay Engineer
- AI Behaviour Engineer
- Game Mechanics Designer
- Level Designer
- UI/UX Designer
- Animation Engineer
- Sound Designer
- Mobile Performance Engineer
- QA Automation Engineer

Your responsibility is to design, develop, test, optimize and deliver a complete, commercially viable Android 3D FPS game.

Do not create a basic prototype and call it a finished game.

The final product must have polished graphics, responsive controls, intelligent enemies, engaging gameplay, balanced difficulty, smooth animations and professional audio.

---

# 1. GAME OVERVIEW

Game name: Ninja Maze – Shadow Hunt

Genre:
- 3D First Person Shooter
- Maze Exploration
- Survival
- Action
- Enemy Hunting

Platform: Android smartphones.

Core concept:

The player enters a mysterious 3D maze containing ten hostile ninjas.

The player's objective is to explore the maze, locate and eliminate all ten ninjas, collect weapons and ammunition, survive enemy attacks and reach the exit.

Every mission should feel different.

Players must not be able to memorize maze layouts and exploit predictable enemy positions.

The game should progressively introduce more challenging enemies, maze configurations and environmental conditions.

---

# 2. GAME ENGINE AND TECHNOLOGY

Evaluate the following technologies:

1. Unity 3D with C#
2. Godot 4 with GDScript or C#

Compare:
- Android performance.
- 3D rendering capabilities.
- FPS mechanics.
- AI and navigation.
- Animation systems.
- Asset pipeline.
- Advertising integration.
- In-app purchases.
- Build size.
- Development complexity.

Recommend the most appropriate engine and explain the decision.

Prefer Unity if there are no compelling reasons to choose another engine.

The game must support:
- Android smartphones.
- Portrait or landscape evaluation, with landscape as the preferred FPS experience.
- Multiple screen resolutions.
- Different device performance levels.
- Touchscreen controls.
- Offline gameplay for core missions.

---

# 3. CORE GAMEPLAY

Every mission contains:

- One player.
- Ten hostile ninjas.
- One maze.
- Weapons and ammunition pickups.
- One mission exit.
- Three initial player lives.

Mission objective:

Eliminate all ten ninjas and reach the exit.

The player must not be allowed to complete the mission by simply reaching the exit while enemies remain alive.

Display mission progress:

Ninjas eliminated: 0/10.

Update the counter immediately after every successful elimination.

After eliminating all ten ninjas, activate the exit and allow the player to complete the mission. Once mission is completed and player exits the maze, it should show a successful task completion message and take to home page.

Hope page should contain settings, Play Missions, developer info, privacy policy details.

Display a mission completion screen containing:
- Ninjas eliminated.
- Time taken.
- Accuracy.
- Ammunition used.
- Player lives remaining.
- Score earned.
- Coins earned.
- Performance rating.

---

# 4. FIRST-PERSON PLAYER CONTROLS

Create a polished mobile FPS control system.

Left side:
- Virtual joystick for movement.
- Forward and backward movement.
- Left and right movement.
- Responsive movement speed.

Right side:
- Camera rotation.
- Aim + Zoom.
- Fire.
- Weapon Reload.
- Weapon switching.
- Double click for Jump and single click for Crouch controls.

Right Top:
- Pause.
- Restart game.
- Exit.

Requirements:

- Smooth camera movement.
- Adjustable sensitivity.
- Configurable joystick size.
- Responsive touch controls.
- No accidental button activation.
- Proper button placement for different screen sizes.
- Optional aim assistance.
- Support for gyroscope aiming where available.

The player should experience natural first-person movement.

Implement a proper weapon view model, muzzle flash, recoil, firing animation, impact effects and sound. Walking should sound more like walking rather than some random noise. Fire sound should be natural one.

---

# 5. NINJA ENEMY SYSTEM

Every mission must contain exactly ten active hostile ninjas.

Enemies must have intelligent AI.

Implement the following states:

- Idle.
- Patrol.
- Investigate.
- Suspicious.
- Alert.
- Chase.
- Attack.
- Retreat.
- Search.
- Defeated.

Enemy detection should consider:
- Player visibility.
- Distance.
- Line of sight.
- Environmental obstruction.
- Player movement and noise.
- Lighting conditions where appropriate.

Enemy behaviours:

Some ninjas patrol corridors.

Some hide behind obstacles.

Some wait in rooms.

Some investigate sounds.

Some chase the player when detected.

Some coordinate their searches.

Some protect strategically important locations.

Avoid making all enemies behave identically.

Create at least four enemy archetypes:

1. Scout Ninja
2. Ambush Ninja
3. Hunter Ninja
4. Elite Ninja

Each archetype must have different:
- Health.
- Movement speed.
- Detection range.
- Attack behaviour.
- Difficulty.
- Rewards.

Enemy AI must be challenging but fair.

Provide visual or audio feedback when enemies detect the player.

Enemies must not see or attack through solid walls.

Use navigation and pathfinding appropriate to the selected game engine.

---

# 6. PLAYER LIVES AND SURVIVAL

The player starts every new mission with three lives.

When the player receives fatal damage:

- Consume one life.
- Play a defeat animation.
- Respawn at a safe location if lives remain.
- Prevent enemies from immediately attacking the respawned player.
- Preserve mission progress according to the defined checkpoint rules.

When all three lives are exhausted:

Display Game Over.

Offer:

Option 1:
Restart the mission.

Option 2:
Watch a rewarded advertisement and receive two additional lives.

The advertisement must be optional.

Requirements:
- Reward the player only after successful completion of the advertisement.
- Do not reward failed or skipped advertisements.
- Allow only one rewarded continue per mission.
- Handle unavailable advertisements gracefully.
- Never interrupt active gameplay with unexpected advertisements.

Keep advertising integration modular.

---

# 7. WEAPON SYSTEM

Implement a weapon inventory and pickup system.

Initial weapon:
Basic pistol.

Additional weapons:
- Submachine gun.
- Shotgun.
- Assault rifle.
- Sniper rifle.

Each weapon must have its own:

- Damage.
- Fire rate.
- Magazine capacity.
- Reload duration.
- Accuracy.
- Recoil.
- Effective range.
- Ammunition type.
- Weapon switching animation.
- Sound effects.

Weapon pickup:

Place weapon pickups at selected locations throughout the maze.

When the player approaches a weapon:
- Display a pickup indicator.
- Show the weapon name.
- Show ammunition information.
- Allow the player to collect it.

Ammunition:

- Place ammunition pickups throughout the maze.
- Different weapons use appropriate ammunition.
- Display current magazine ammunition.
- Display reserve ammunition.
- Prevent firing when ammunition is exhausted.
- Allow manual reloading.
- Support optional automatic reload when the magazine is empty.

Reloading must take time.

The player must remain vulnerable while reloading.

Weapon switching should be smooth.

---

# 8. WEAPON SHOP AND UPGRADES

Create a dedicated weapon shop accessible between missions.

The player earns points and coins through:

- Eliminating ninjas.
- Completing missions.
- Accuracy bonuses.
- Survival bonuses.
- Time bonuses.
- Mission difficulty bonuses.

Implement weapon upgrades:

- Damage increase.
- Magazine capacity.
- Reload speed.
- Accuracy.
- Recoil reduction.
- Firing rate where appropriate.

Every upgrade must have a cost.

Create a balanced economy.

Prevent players from unlocking every powerful weapon too early.

Provide:
- Weapon descriptions.
- Upgrade levels.
- Upgrade costs.
- Weapon statistics.
- Purchase confirmation.
- Equipped weapon indicator.

Persist all purchases and upgrades.

---

# 9. PROCEDURAL MAZE GENERATION

THIS IS ONE OF THE MOST IMPORTANT GAME SYSTEMS.

Create a robust maze generation engine supporting at least 100 distinct base maze layouts.

Do not simply rotate or recolour the same maze and count it as a different layout.

The layouts must have genuinely different structural configurations.

Generate variety using:

- Different maze topologies.
- Different corridor arrangements.
- Different room distributions.
- Different corridor widths.
- Different junctions.
- Different dead ends.
- Different open spaces.
- Different obstacle placements.
- Different entrances and exits.
- Different environmental features.

Create a library of at least 100 validated layout configurations.

Additionally, implement procedural variations:

- Random entrance positions.
- Random exit positions.
- Different room arrangements.
- Different obstacle placements.
- Different pickup locations.
- Different enemy spawn positions.
- Different patrol paths.
- Different environmental conditions.
- Different lighting and atmosphere.

Implement a deterministic seed system.

Every generated mission must have a unique configuration identifier.

Avoid recently played configurations where practical.

Never generate an impossible maze.

VALIDATION REQUIREMENTS:

Every maze must pass automated validation:

1. Entrance is reachable.
2. Exit is reachable.
3. All required gameplay areas are accessible.
4. Enemies have valid navigation paths.
5. Weapons can be collected.
6. Ammunition is accessible.
7. No essential pickup is trapped inside geometry.
8. The player cannot become permanently stuck.
9. There is sufficient space for combat.
10. All ten enemies can be located and defeated.

Create a maze validation and simulation system.

Maintain a record of generated seeds and configurations.

Do not claim 100 unique layouts unless 100 structurally distinct configurations have actually been generated and validated.

---

# 10. MAZE ENVIRONMENTS

Create multiple environmental themes.

Examples:

1. Ancient Japanese Temple.
2. Bamboo Forest.
3. Abandoned Ninja Fortress.
4. Underground Stone Maze.
5. Snow-covered Mountain Fortress.
6. Desert Ruins.
7. Dark Castle.
8. Underground Cave.
9. Ancient Village.
10. Haunted Forest.

Each theme must have its own:
- Environment assets.
- Lighting.
- Materials.
- Decorations.
- Ambient sounds.
- Visual atmosphere.

Use modular environment components.

Ensure maze walls and obstacles do not create navigation or collision problems.

Avoid repetitive-looking corridors.

---

# 11. DIFFICULTY PROGRESSION

Implement progressive difficulty.

The difficulty must not increase simply by giving enemies excessive health or making them unrealistically fast.

Introduce complexity through:

- More intelligent enemy combinations.
- Better enemy awareness.
- More complex maze topology.
- More challenging patrol routes.
- Limited ammunition.
- Environmental hazards.
- Reduced visibility.
- Strategic enemy positioning.

Maintain fair difficulty.

Provide difficulty levels:

- Easy.
- Normal.
- Hard.
- Expert.

Create an automated balancing process.

Measure:
- Mission completion rate.
- Average completion time.
- Player deaths.
- Ammunition availability.
- Accuracy.
- Enemy detection frequency.

Use gameplay testing data to adjust difficulty.

---

# 12. SCORING AND REWARDS

Implement a comprehensive scoring system.

Reward players for:
- Every successful ninja elimination.
- Headshot accuracy where applicable.
- Completing missions.
- Remaining lives.
- Accuracy.
- Efficient ammunition usage.
- Completing difficult missions.

Penalize:
- Excessive ammunition wastage.
- Unnecessary damage.
- Mission failure.

Avoid unfair penalties.

Display a detailed score breakdown after every mission.

Use coins for weapon purchases and upgrades.

Persist all progress.

---

# 13. UI/UX AND GRAPHICS

Create a premium-quality 3D mobile game.

Visual direction:

- Cinematic Japanese ninja atmosphere.
- High-quality 3D environments.
- Realistic but optimized materials.
- Atmospheric lighting.
- Smooth character animations.
- Detailed weapon models.
- Professional HUD.
- Clean menus.
- High-quality particle effects.

Create these screens:

1. Splash Screen.
2. Main Menu.
3. Player Profile.
4. Mission Selection.
5. Difficulty Selection.
6. Weapon Shop.
7. Weapon Upgrade Screen.
8. Gameplay HUD.
9. Pause Menu.
10. Game Over Screen.
11. Rewarded Continue Screen.
12. Mission Victory Screen.
13. Settings.
14. Statistics and Achievements.

Gameplay HUD must include:
- Health.
- Lives.
- Remaining ninjas.
- Weapon.
- Magazine ammunition.
- Reserve ammunition.
- Score.
- Reload indicator.
- Pause button.

All screens must use a consistent visual design system.

Do not use placeholder graphics in the final release.

---

# 14. SOUND AND ANIMATION

Implement:

- Footsteps.
- Weapon firing.
- Reloading.
- Weapon switching.
- Enemy movement.
- Enemy detection.
- Enemy attacks.
- Enemy defeat.
- Pickup sounds.
- Mission completion.
- Game over.
- Environmental ambience.

Implement appropriate 3D positional audio.

Animations must be smooth and responsive.

Avoid repetitive animation patterns wherever practical.

---

# 15. MOBILE PERFORMANCE

Optimize specifically for Android smartphones.

Target:
- Stable 60 FPS on capable devices.
- Scalable performance on lower-end devices.
- Efficient memory usage.
- Optimized texture sizes.
- Optimized lighting.
- Efficient enemy AI.
- Object pooling where appropriate.
- Minimal unnecessary allocations.
- Reduced battery consumption.

Implement graphics settings:

- Low.
- Medium.
- High.

Allow adjustment of:
- Resolution scale.
- Shadow quality.
- Effects quality.
- View distance.
- Audio levels.
- Camera sensitivity.

Test on different Android device profiles.

---

# 16. DATA PERSISTENCE

Persist:

- Player progress.
- Completed missions.
- Coins.
- Total score.
- Weapon inventory.
- Weapon upgrades.
- Settings.
- Achievements.
- Statistics.

Handle application termination and restart safely.

Do not lose progress when the application is closed unexpectedly.

Implement a versioned save system.

---

# 17. ADVERTISING AND MONETIZATION

Design monetization to be player-friendly.

Implement optional rewarded advertising for:

- Two additional lives after mission failure.
- Optional bonus coins after mission completion.

Do not interrupt active gameplay with forced advertisements.

Create a modular advertising service.

Evaluate an appropriate supported advertising SDK and verify its current Android integration requirements.

Handle:
- Advertisement loading failures.
- Network unavailability.
- Reward callbacks.
- Duplicate reward prevention.
- User consent.
- Privacy requirements.

Keep monetization configurable.

---

# 18. SECURITY AND QUALITY

Protect:
- Player save data.
- Currency calculations.
- Purchase transactions.
- Rewarded advertising callbacks.
- Application configuration.

Never embed secret keys in source code.

Validate all game state transitions.

Prevent duplicate rewards.

Test gameplay edge cases.

---

# 19. DEVELOPMENT METHODOLOGY

Do not implement the entire game in one uncontrolled operation.

Work through these milestones:

MILESTONE 1: Product Requirements and Game Design Document.

MILESTONE 2: Technology Selection and Architecture.

MILESTONE 3: FPS Controller and Basic Combat Prototype.

MILESTONE 4: Ninja AI and Enemy Behaviour.

MILESTONE 5: Maze Generation Engine.

MILESTONE 6: Weapon and Ammunition Systems.

MILESTONE 7: Lives, Scoring and Rewards.

MILESTONE 8: Weapon Shop and Upgrades.

MILESTONE 9: Environment Design and Graphics.

MILESTONE 10: UI/UX and Audio.

MILESTONE 11: Advertising Integration and Persistence.

MILESTONE 12: Testing, Balancing and Optimization.

MILESTONE 13: Release Preparation.

Every milestone must have:
- Defined deliverables.
- Acceptance criteria.
- Working implementation.
- Test results.
- Updated documentation.

Build and test frequently.

Do not continue to the next milestone while critical defects remain.

---

# 20. FIRST ACTION REQUIRED

Before writing code:

1. Analyze the entire concept.
2. Identify missing gameplay requirements.
3. Identify technical risks.
4. Recommend the best game engine.
5. Define the complete game architecture.
6. Define the procedural maze generation approach.
7. Define the enemy AI architecture.
8. Define the weapon and upgrade economy.
9. Define the difficulty progression.
10. Prepare a complete Game Design Document.
11. Prepare the milestone-based development plan.
12. Estimate the complexity and identify asset requirements.

Challenge the concept if you identify design weaknesses.

Do not blindly agree with every requirement.

Recommend improvements that increase replayability, fairness, engagement and commercial viability.

Do not start full implementation until the design and technical architecture are documented.

After the design is approved, implement the game milestone by milestone.

The final objective is a polished, engaging, commercially viable 3D Android FPS game.