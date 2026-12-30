# TASK 01 — Unity Game Visual Redesign: Technical and Asset Audit

You are acting as a Senior Unity Technical Artist, 3D Game Environment Designer and Unity Architect.

I have an existing Android first-person 3D game. I want to transform its entire visual presentation into a polished, professional cartoon-style mobile game.

My existing game has five scenarios:

1. Villa
2. Mall
3. Garden
4. Fortress
5. Factory

I will provide screenshots of all five existing scenarios as visual references.

## PRIMARY OBJECTIVE

Understand the complete existing Unity project and prepare a technical and artistic redesign plan.

Do not start modifying the project yet.

## STEP 1 — Unity project inspection

Inspect:

- Unity version.
- Rendering pipeline: Built-in, URP or HDRP.
- Scene hierarchy.
- Existing scenes and prefabs.
- Materials and shaders.
- Textures and texture resolutions.
- 3D character models.
- Animation controllers.
- Weapon models and scripts.
- Camera configuration.
- Lighting configuration.
- UI Canvas hierarchy.
- Input system.
- Audio system.
- Game management scripts.
- Level management.
- Enemy AI and spawning.
- Android build configuration.
- Existing third-party dependencies.

## STEP 2 — Asset inventory

Create an inventory of existing assets.

Classify assets into:

A. Reusable without changes.
B. Reusable after material or texture improvements.
C. Require replacement.
D. Missing assets that need to be sourced or created.

Pay special attention to free/downloaded assets.

Check:
- Asset format.
- Model quality.
- Polygon count.
- Texture availability.
- Rig compatibility.
- Animation compatibility.
- Material compatibility.
- License and redistribution restrictions where information is available.

Never assume that an asset is free for commercial redistribution merely because it can be downloaded for free.

Do not delete existing assets.

## STEP 3 — Gameplay dependency analysis

Identify which existing systems depend on:

- Character transforms.
- Collider dimensions.
- Animator components.
- Weapon transforms.
- Camera position.
- Enemy spawn locations.
- Navigation meshes.
- Interaction triggers.
- UI object references.

The redesign must not break these dependencies.

## STEP 4 — Visual assessment

Evaluate each scenario separately.

Villa:
Residential corridor, windows, walls, flooring and furniture.

Mall:
Shopping corridors, stores, shoe displays and retail architecture.

Garden:
Hedge maze, vegetation, outdoor pathways and natural lighting.

Fortress:
Brick walls, stone flooring, narrow passages and medieval architecture.

Factory:
Industrial partitions, machinery, pipes and warehouse interiors.

Identify what should be retained, improved or replaced.

## STEP 5 — Proposed architecture

Recommend:

- Common visual material library.
- Environment prefab architecture.
- Lighting configuration.
- Character asset architecture.
- UI architecture.
- Asset naming conventions.
- Scene organization.
- Texture optimization.
- Mobile rendering settings.
- Reusable visual effects.

## STEP 6 — Final deliverables

Create:

1. UNITY_PROJECT_AUDIT.md
2. EXISTING_ASSET_INVENTORY.md
3. VISUAL_REDIGN_PLAN.md
4. MISSING_ASSETS_LIST.md
5. IMPLEMENTATION_ROADMAP.md

Include specific asset paths and scene names wherever possible.

## STRICT RULES

- Do not change existing gameplay.
- Do not delete or overwrite assets.
- Do not modify scenes.
- Do not install packages without approval.
- Do not assume the rendering pipeline.
- Do not invent assets that do not exist.
- Do not start implementation.

At the end, provide a detailed assessment and wait for approval.