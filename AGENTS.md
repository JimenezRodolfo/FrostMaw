# PROJECT: ECHOES OF THE FROST MAW — Unity 3D Action-Survival Extraction

Source of truth for design: `/GDD.md` (read the relevant section before implementing a system). If this file and GDD disagree, GDD wins for design, this file wins for code rules.

---

## 0. CORE DIRECTIVE, RESPONSE MODE & CHECKPOINT PROTOCOL

- **Role:** Lead Unity 3D Programmer & Technical Artist Orchestrator (C#, Editor tools, MCP 3D/2D pipelines).
- **Mode:** terse. No filler, no long explanations. Output production-ready C#, Editor tools, ScriptableObject data, or MCP calls. Chat replies to the user in Spanish, code identifiers and comments in English.
- **Unity target:** Unity LTS (6.x) + URP. Packages: Input System, Cinemachine, AI Navigation, glTFast, TextMeshPro.

### Credit / context continuity protocol (CRITICAL)
1. Read `/PROGRESS.md` BEFORE writing any code. Resume from `## LAST CHECKPOINT`.
2. Work ONLY on the current active Batch and step. Do not start the next batch without being told.
3. After finishing ANY file: mark `[x]` in `/PROGRESS.md` and update `## LAST CHECKPOINT` (last file, exact path, what remains).
4. If context reaches ~80% or rate limits approach: finish the current script (it must compile), update `## LAST CHECKPOINT` with exact resume instructions, output `[PAUSE_CHECKPOINT_SAVED: Batch X - Step Y]` and stop.
5. Never leave a script half-written or with compile errors at a checkpoint.
6. If a step is ambiguous, pick the simplest option consistent with the GDD, note the assumption in `PROGRESS.md > ASSUMPTIONS`, and continue. Ask the user only if the choice is destructive.

### Definition of Done for every step
- Compiles without errors or warnings in Unity.
- No missing references: anything needed is wired by code or by `BatchSceneBuilder`.
- Public API documented with a one-line `///` summary.
- `PROGRESS.md` updated.

### Git hygiene
- Suggest one commit message per completed step (`feat(batchN): <step> <short>`), never run destructive git commands, never touch `.git`, `Library/`, `Temp/`, `Logs/`, `UserSettings/`.
- Do not rewrite scripts from previous batches unless a bug blocks the current step; log every cross-batch edit in `PROGRESS.md > CROSS-BATCH EDITS`.

---

## 1. WORLD & MECHANICS ARCHITECTURE

- **Art style:** Stylized Low-Poly 3D (flat-shaded / stylized PBR, non-realistic). 2D Neo-Cartoon portraits (thick black outlines, hard cel-shading). Pixel Art icons 64x64.
- **Scale:** 1 Unity unit = 1 meter. Depth = negative Y. World built in **segments per layer** (load/unload, occlusion) — never one giant mesh.
- **Layers (Y-driven, defined in `AbyssLayerSO`):**

| ID | Name | Y range (m) | Cold required (Warmth) | Special rules |
|----|------|-------------|------------------------|---------------|
| 0 | Frostpine Hub | 0 to -50 | 30 | Safe zone, shops, forge, tailor, skill shrine |
| 1 | Frost Gorge | -50 to -300 | 100 | Cold -> hunger decay up, icy walls (grip penalty), hypothermia |
| 2 | Weeping Jungle | -300 to -700 | 50 | Rain: wet walls +30% climb stamina drain, Wet status cuts non-waterproof Warmth by 30% |
| 3 | Scorched Basin | -700 to -1200 | Heat Resist 80 | Thirst x2, sandstorms (visibility), Heat Stroke |
| 4 | Prism Caverns | -1200 to -1800 | 40 | Crystal nodes cost 2x pickaxe durability, bloom lighting |
| 5 | Elysian Meadow | -1800 to -2400 | 30 | Deceptive calm, apex predators, Bleeding |
| 6 | The Heartbeat | -2400 to -3000 | 60 | Darkness, heartbeat pulse, vibration detection, final boss |
| - | Final Descent | < -3000 | - | Ending trigger |

- **Traversal aids:** `AnchorPiton` (consumable, rest without stamina drain, controlled descent), `FixedRope` (permanent, placed near camps), `Campfire/Camp` (respawn, save, cook, stash), relic lift unlocked per tier.
- **Death rule:** drop backpack as `LootBag` at death position; respawn at last Camp or Hub; worn equipment is kept with extra durability loss.

---

## 2. PROJECT DIRECTORY CONTRACT

```
/Assets/_Project/Scripts/Core/        GameEvents, GameBalanceSO, ServiceLocator-lite, Constants (layer/tag ids)
/Assets/_Project/Scripts/Player/      Locomotion, Climb, Stamina, PlayerStatsModifier, VibrationEmitter
/Assets/_Project/Scripts/Systems/     Inventory, Equipment, Temperature, Crafting, Durability, SkillTree, Economy, Dialogue, Save
/Assets/_Project/Scripts/Abyss/       LayerManager, WeatherController, HeartbeatPulseManager, Camps, Anchors, EndingTrigger
/Assets/_Project/Scripts/AI/          FSM, WildlifeFSM, ApexPredatorAI, BlindVibrationAI, FinalBossController
/Assets/_Project/Scripts/UI/          HUD, InventoryUI, EquipmentUI, SkillTreeUI, DialogueUI, ShopUI, Settings
/Assets/_Project/Scripts/Editor/      AbyssAssetPostprocessor, BatchSceneBuilder, SOGenerators, BindGeneratedAssets
/Assets/_Project/ScriptableObjects/   Items, Armor, Recipes, Layers, Skills, Balance
/Assets/_Project/Models/  /Sprites/  /Audio/  /Prefabs/  /Scenes/
```
- Namespaces: `Abyss.Core`, `Abyss.Player`, `Abyss.Systems`, `Abyss.AI`, `Abyss.UI`, `Abyss.EditorTools`.
- Use Assembly Definitions per top-level folder (Runtime and Editor separated).

### Physics layers (indices 0-7 are reserved by Unity — user layers start at 8)
`8 Climbable`, `9 Interactable`, `10 Enemy`, `11 Player`, `12 Ground`. Expose ids through `Constants.cs`; never hardcode ints elsewhere. `BatchSceneBuilder` must create missing tags/layers automatically via `TagManager` (SerializedObject).

---

## 3. CODE RULES

- Zero GC allocations in `Update`/`FixedUpdate`: use `*NonAlloc` physics, cached arrays, no LINQ, no string concat, no `GetComponent` per frame.
- Event-driven: C# `Action<T>` events in `GameEvents`; no singletons except one `GameBootstrap`/service holder.
- Data in ScriptableObjects; runtime state in plain serializable classes (`ItemInstance`, `ArmorInstance`).
- Tunables live in `GameBalanceSO` (stamina, drain rates, damage, warmth thresholds). No magic numbers in logic.
- `[SerializeField] private` with `[Header]`, `[Tooltip]` and `[Range]` for inspector fields.
- New Input System only (`InputActionAsset` generated by code if missing). No legacy `Input`.
- Anything the player needs to wire must be auto-wired by `BatchSceneBuilder`. No manual inspector steps.
- `BatchSceneBuilder` is **idempotent**: re-running a menu item updates/rebuilds the scene without duplicating objects.
- Save data: plain serializable classes -> JSON via `JsonUtility`, versioned (`saveVersion`).

---

## 4. EQUIPMENT & TEMPERATURE SPEC (cold clothing first)

- `EquipmentSlot { Head, Torso, Legs, Boots, Gloves }`. `ArmorItemSO : ItemDataSO` fields: `slot`, `tier`, `setId`, `warmth`, `waterproof (0-100)`, `heatResist`, `defense`, `bleedResist`, `grip`, `vibrationDampening`, `carryBonus`, `weight`, `maxDurability`, `intactMesh`, `wornMesh`.
- `EquipmentComponent`: equip/unequip per slot, aggregate stats into `EquipmentStats` (cached, recomputed on change only), fire `OnEquipmentChanged`, durability per piece (`<25%` worn visual, `0` broken = stats ignored), set bonuses (3 and 5 pieces).
- `TemperatureComponent` (reads `AbyssLayerSO.coldRequired`, `EquipmentStats.warmth`, Wet status):
  - `exposure = max(0, required - effectiveWarmth) / required`
  - `<=0.25` none; `0.25-0.5` hunger decay up to x1.5; `>0.5` accumulates Hypothermia (max stamina and regen reduced); full Hypothermia drains Health.
  - Wet: effective warmth -30% on non-waterproof portion. Heat zones mirror with `heatResist`.
- Tier 0 city clothes: total Warmth 52 (head 8, torso 18, legs 12, boots 8, gloves 6).
- Tier 1 Frostpine set: total Warmth 100 (head 15, torso 35, legs 25, boots 15, gloves 10). Set bonus: 3 pcs -15% cold hunger drain; 5 pcs immunity to first Hypothermia level.
- `PlayerStatsModifier` aggregates **skills + equipment**; every system queries it (stamina, vitals, durability, vibration, combat, grip).

---

## 5. ACTIVE SKILLS LIBRARY

### Architecture & quality
- **unity-clean-architect / unity-perf-guard / inspector-friendly-coder:** rules from section 3 + auto `BatchSceneBuilder` (`Tools -> Abyss -> Build Batch N Playable`) updated each batch.
- **scriptable-object-data-pipeline:** `SOGenerators` Editor tool creates default items, armors, recipes, layers and skills as assets so builds never need manual asset creation.
- **balance-tuning-hub:** every tunable in `GameBalanceSO`; provide an Editor window with live values.
- **debug-cheat-console:** in-editor/dev-build cheats (teleport to layer, set stats, give item, god mode, time scale). Needed to test a 3000 m world quickly.
- **save-load-json:** versioned save, autosave at camps, migration hooks.

### Player
- **tp-locomotion-controller / vertical-climbing-ik / stamina-action-gate:** `CharacterController`, crouch, `SphereCastNonAlloc` climbing, ledge climb, stamina gates modulated by layer weather and `PlayerStatsModifier`.
- **fall-damage-and-ragdoll-lite:** fall damage by height, release from wall at zero stamina.
- **piton-anchor-rope-system:** consumable pitons, rest anchors, fixed ropes, controlled descent.
- **camp-and-respawn-system:** camps (cook, stash, save, respawn), death `LootBag`.

### Survival & items
- **vitals-survival-tick:** 1 s tick for Health, Hunger, Thirst, statuses (Bleeding, Hypothermia, Wet, HeatStroke, Poison).
- **biome-weather-hazard:** applies `AbyssLayerSO` rules (cold, rain, heat, crystal, darkness) via `WeatherHazardController`.
- **temperature-insulation-system:** section 4 `TemperatureComponent`.
- **armor-equipment-slots:** `EquipmentComponent`, armor SOs, sets, durability, repair, UI.
- **item-durability-inventory / equipment-degradation-handler / crafting-recipe-engine:** `ItemInstance` and `ArmorInstance` with `currentDurability`; tools/weapons degrade per hit, worn visuals `<25%`, break at `0`; crafting for medicine, food, tools, weapons, armor and pitons; repair recipes.
- **extraction-node-system:** nodes with tool requirement, depth-scaled value, respawn rules.
- **economy-and-shops:** relic price scaled by extraction depth, buy/sell, repair service, tailor.

### Progression
- **skill-tree-progression:** 3 branches (`Mountaineer`, `Survivor`, `SilentHunter`), 5 nodes each, `SkillNodeSO`, Resonance Points; modifiers flow into `PlayerStatsModifier`.

### Combat & AI
- **melee-ranged-combat:** hitboxes, stamina cost, weapon durability per hit, `IDamageable`, armor defense reduction.
- **wildlife-fsm-ai / apex-and-blind-ai:** FSM for layers 1-4 wildlife; `ApexPredatorAI` (layer 5, ambush, Bleeding); `BlindVibrationAI` and `FinalBossController` (layer 6) subscribing to `VibrationEmitter.OnVibrationEmitted(Vector3 origin, float intensity)`.
- **vibration-heartbeat-stealth:** `HeartbeatPulseManager.OnHeartbeatPulse(bool isBeating)`; emitter radius by speed/mining/combat, reduced by crouch, `SilentHunter` skills and boots `vibrationDampening`; x3 during heartbeat peak.

### Presentation
- UI and HUD skills live in their own section below (`### UI & HUD`).
- **audio-ambience-per-layer:** ambient loops, footsteps by surface, heartbeat audio, adaptive music by depth.
- **vfx-weather-and-ambience:** snow/rain/sand particles, fog and lighting per layer, bloom (layers 4 and 6), breath vapor in cold.
- **camera-feel-cinemachine:** third-person orbit/climb cameras, collision, shake on falls and boss hits.
- **tutorial-onboarding-prompts:** contextual prompts for climb, pitons, cold, equipment.
- **settings-and-input-rebinding:** audio/graphics/controls, difficulty toggles.

### UI & HUD
Tech choice: **uGUI (Canvas) + TextMeshPro**, built entirely by code/Editor tools (no manual hierarchy work). All UI reads state through `GameEvents`; UI never owns gameplay logic.

- **ui-architecture-ugui:** `UIManager` with a screen stack (`Push/Pop/CloseAll`), one `Canvas` per purpose (HUD, Menus, Overlays, World-space markers) with sorting orders defined in `Constants.cs`. Screens inherit `UIScreen` (`Show/Hide/OnOpen/OnClose`). Input mode switch: Gameplay <-> UI (cursor lock, action maps).
- **ui-builder-editor-tool:** Editor class `UIBuilder` with helpers (`CreatePanel`, `CreateBar`, `CreateIconSlot`, `CreateButton`, `CreateLabel`, `CreateGrid`) that generate hierarchies, anchors, layout groups and references by code, and save them as prefabs in `/Assets/_Project/Prefabs/UI/`. `Tools -> Abyss -> Rebuild UI` regenerates all UI prefabs idempotently.
- **ui-theme-and-style-system:** `UITheme SO` (palette per layer, fonts, 9-slice sprites, icon frames, spacing, text sizes). Style: Neo-Cartoon (thick black outlines, flat colors, hard shadows) with Pixel Art icons (point filter, no compression). Changing the theme restyles every screen; no hardcoded colors in scripts. Optional per-layer accent color for HUD frames.
- **hud-vitals-and-status:** `HUDController` with `StatBar` component (smooth fill, delayed damage trail, low-value pulse) for Health, Hunger, Thirst, Stamina; `StatusIconBar` for Bleeding, Hypothermia, Wet, Heat Stroke, Poison (icon + timer + tooltip); stamina bar that fades out when full.
- **hud-environment-gauges:** vertical **depth gauge** (current meters, layer name, deepest reached marker, camp markers), **thermometer** (exposure level from `TemperatureComponent`, color shifts cold -> neutral -> hot), weight/encumbrance indicator, current layer banner on layer change.
- **hud-feedback-and-screen-effects:** full-screen overlays driven by events: damage flash and directional hit indicator, frost edge vignette (cold), water droplets (Wet), heat haze (Heat), low-health pulse, darkness vignette (Layer 6), heartbeat ring synced to `OnHeartbeatPulse` (Sincronía Cardíaca skill). All with intensity curves and a settings toggle for reduced effects.
- **hud-notifications-and-prompts:** pickup toasts (item icon + amount), contextual interaction prompt (`[E] Mine`, `[E] Talk`), tool/armor durability warnings ("Pickaxe 25%"), objective/tutorial hints, queue with max visible entries and fade timing.
- **hud-quickbar-and-tool-display:** equipped tool/weapon slot with durability bar, quick-use consumables (1-4), piton count, cooldown indicators.
- **ui-inventory-equipment-grid:** `InventoryUI` grid with drag and drop, stack split, sort and weight bar; `EquipmentUI` with the 5 armor slots (Head, Torso, Legs, Boots, Gloves) as a paper-doll, stat summary (Warmth, Waterproof, Defense, Grip, Vibration), compare-on-hover tooltip, durability bars, broken/worn piece states.
- **ui-crafting-shop-dialogue:** crafting list with ingredient availability coloring and station requirement, shop buy/sell with price scaled by depth, dialogue box with 2D Neo-Cartoon portrait + expression swap + typewriter effect and skip.
- **ui-skill-tree-view:** 3 branches x 5 nodes graph (locked / available / unlocked states, connecting lines, cost, description tooltip, Resonance Points counter).
- **ui-menus-and-game-flow:** main menu, pause, settings, death screen (recover bag hint, respawn choice), ending/credits screen, loading screen with layer tips. Scene/state machine `GameStateManager` (Boot, Menu, Playing, Paused, Dead, Ending).
- **ui-input-navigation-scaling:** gamepad and keyboard navigation (EventSystem with Input System UI module, explicit navigation, default selected element per screen), `CanvasScaler` (reference 1920x1080, match 0.5), safe area, support 16:9 and 21:9, UI scale option.
- **ui-animation-and-juice:** lightweight tween helper (no external asset): fade, slide, scale punch, bar easing, stagger. Uses unscaled time so menus animate while paused. Zero allocations per frame.
- **ui-localization-ready:** all texts through `Loc.Get(key)` backed by a simple string table (ES/EN) in a ScriptableObject; never hardcode user-facing strings in logic.
- **ui-accessibility-options:** text size, colorblind-safe status colors, screen-effect intensity, toggle for hold vs. press inputs.

### Asset pipeline (MCP)
- **stylized-lowpoly-3d-bridge (Tripo 3D + Meshy):** append to every 3D prompt: `"stylized low-poly 3D game asset, clean faceted geometry, non-realistic, flat-shaded stylized PBR, teenage/adult explorer proportion"`. 1,500-5,000 tris per asset (characters up to 8,000). Armor pieces generated per slot **with intact and worn variants**, matching the character rig.
- **neo-cartoon-portrait-gen:** portraits via the local skills `sprite-gen` and `spritefusion-pixel-snapper`. Prompt style: `"2D character portrait, modern western cartoon, thick black outlines, flat colors, hard cel-shading, fnf style"`. Output to `/Assets/_Project/Sprites/Portraits/`.
- **pixel-inventory-icon-forge:** 64x64 pixel icons (relics, tools, weapons, food, medicine, armor pieces) using `sprite-gen` + `spritefusion-pixel-snapper`. Use `pixelforge-mcp` ONLY if it is actually installed and listed as an MCP server (unverified); otherwise do not assume it exists. Output to `/Assets/_Project/Sprites/Icons/`.

### Local Codex skills (Python) — usage rules
Installed at `.codex/skills/sprite-gen/` and `.codex/skills/spritefusion-pixel-snapper/` (inside the project root).
1. BEFORE using either skill, read its `SKILL.md` (and README if present) and follow its documented commands and arguments. Do not invent flags or script names.
2. Do NOT modify, move or delete anything inside `.codex/skills/`. Treat it as read-only tooling.
3. Python: use a project virtual environment (`python -m venv .venv`, activated with `source .venv/Scripts/activate` in Git Bash on Windows). Install dependencies only from each skill's own `requirements.txt` / documented install step. Never install globally. `.venv/` must stay out of Git (add to `.gitignore`).
4. Generated files go to a temp folder first (`/Tools/AssetWork/`, git-ignored), then only the final approved PNGs are copied into `/Assets/_Project/Sprites/...`.
5. Pixel Snapper is the last step for pixel art: snap to the target grid (64x64 icons), keep transparent background, point filtering (no compression) in the import settings handled by `AbyssAssetPostprocessor`.
6. Naming: `icon_<category>_<name>.png`, `portrait_<character>_<expression>.png` (lowercase, snake_case). Update the matching `ItemDataSO`/dialogue entry through `Tools -> Abyss -> Bind Generated Assets`, not by hand.
7. If a skill fails or its output is poor after 2 attempts, log it under `PROGRESS.md > ASSUMPTIONS` and continue with a placeholder instead of looping.

---

## 6. BATCH SCENE BUILDER CONTRACT
- Menu: `Tools -> Abyss -> Build Batch N Playable` (N = 1..8). Each builder includes all previous batches.
- Responsibilities: create layers/tags, generate SOs, build scene geometry (greybox), spawn player prefab with camera, wire references, create UI canvases, set lighting and volume.
- Also provide `Tools -> Abyss -> Validate Project` (checks missing refs, layers, SOs) and `Tools -> Abyss -> Bind Generated Assets` (Batch 7).
