# Halley

A portrait endless dodger for Android by NEXT Studios. Hold your finger on the screen and steer the comet through the gaps between scrolling bars.

- Unity **6000.6.11f1**, Built-in render pipeline, one scene: `Assets/Scenes/MainScene.unity`
- Ads: Tapsell (rewarded continue and menu video)
- Saves: PlayerPrefs (coins, best score, ownership), with a light checksum

## How a run works

1. The menu's Play button sets `UIManager.isplay`.
2. Your first touch starts the flight.
3. `BlockSpawner` keeps rows spawned ahead of the camera, following the current level's rules.
4. Passing a gap scores a point. Passing close to a bar is a **near miss** and scores bonus points.
5. Lifting your finger starts a **0.3 s grace window**. The game does not slow down during it.
6. A hit plays a burst, a shake, a sound and a vibration. Then you get one rewarded continue, or the results screen.
7. On the results screen, **Play again** reloads the scene and starts the next run straight away.
8. **Pickups** appear in some gaps after score 10:
   - **Shield** absorbs one hit while it lasts (8 s, up to 20 s with upgrades).
   - **Double coins** lasts 10 rows (up to 30 with upgrades).
   - Durations are upgraded with coins in the **Power-ups** tab (5 levels: 400, 800, 1,400, 2,200, 3,200). See `PowerUps.cs`.

## Levels

Levels are `LevelDefinition` assets, listed in `Assets/Resources/Halley/LevelCatalog.asset`. A level's position in that list is its saved index, so **only append, never reorder**. The `LevelCatalog` asset also holds game-wide feel settings: grace time, near-miss distance, pickups, shake, and swept collision.

| # | Level | Price | Coins | What's different |
|---|---|---|---|---|
| 0 | World of color | free | ×1 | Gentle. Sliders from 1, pulsing gaps from 40 |
| 1 | Hell | 1,000 | ×1.5 | Faster (12 → 18). Narrower gaps, zigzags from 30 |
| 2 | Iceland | 1,750 | ×1.5 | Fast sliders that skid at the edges, narrowing gaps from 25 |
| 3 | Deep Space | 2,500 | ×2 | Mostly pulsing gaps, wider spacing ("Space entity" music) |
| 4 | Neon Hive | 3,500 | ×2.5 | Fastest. Zigzags and narrowing gaps early ("Bizz" music) |

Each level's numbers can be tuned in the Inspector:

- speed curve
- gap width
- row spacing
- the score at which each pattern unlocks, and its weight
- slider, pulse and narrow strength
- coin multiplier

Patterns: Static, Slider, Pulse, Zigzag, Narrow.

## Editor menu: `Halley/…`

| Item | What it does |
|---|---|
| Build Levels | Creates or updates the catalog and the 5 level definitions. Paints the Deep Space and Neon Hive art into `Assets/Levels/Generated`. Existing definitions keep your tuning. Report: `Logs/HalleyLevels-build.txt` |
| Build New UI | Builds the menu and HUD in the open scene, including level cards from the catalog and the results screen. Report: `Logs/HalleyUI-build.txt` |
| Restore Old UI | Turns the original menu back on |
| Clean Up Legacy Objects | Removes leftover "missing script" components (old gifts, GameSparks, the old level shop) from the scene and prefabs. Report: `Logs/HalleyCleanup.txt` |
| Apply Release Settings | Android IL2CPP, ARMv7 + ARM64, version 2.2.0 (4) |

After pulling these changes, run them in this order with `MainScene` open:

1. **Clean Up Legacy Objects**
2. **Build Levels**
3. **Build New UI**
4. Save the scene.

## Trails

Trails live in `TrailCatalog.cs` (code, append only). Each one is a look layered on one of the five comet prefabs: a gradient ribbon, a core glow, optional sparkles, and recoloured particles (`TrailStyle`). The original five now have ribbons and glows. The new ones are Aurora (1,200), Plasma (2,000), Gold rush (2,600), Void (3,200) and Rainbow (4,000). The shop previews the selected trail live (`TrailShowcase`).

## Art sources (CC0)

The level backgrounds, bars, particles and trail sprites use free CC0 (public domain) art. Sources and authors are listed in `Assets/Art/External/LICENSES.md`:

- **ambientCG** (Lava001, Lava004, Ice003, Snow010A, Tiles072)
- **Screaming Brain Studios** (Seamless Abstract and Space packs)
- **Kenney** (Particle Pack and Smoke Particles)

Only the files actually used are in the project. Runtime sprites are in `Assets/Resources/Halley/Fx` and are loaded through `FxArt`. Source textures for the levels are in `Assets/Art/External`.

**Halley > Build Levels** paints every level's background and bars from these textures, so all five levels share one style (`HalleyLevelArt.cs`, applied once per level through `ArtVersion`):

- **Backgrounds** are graded to the level's palette and stay seamless for scrolling.
- **Bars** are textured and rounded, with bevel lighting, a bright rim and a glow:
  - World of Color: candy bars
  - Hell: molten lava
  - Iceland: ice with a snow cap
  - Deep Space: nebula crystal
  - Neon Hive: violet hex panels

The original prefabs are left untouched.

## Rendering (URP)

The project is moving off the deprecated Built-in Render Pipeline. URP 17.6 is in `Packages/manifest.json`. Run **Halley > Rendering > Switch to URP** once. It:

- creates `Assets/Settings/Rendering/HalleyURP` and assigns it in Graphics and every Quality level
- converts the 13 project materials to URP Unlit or URP Particles/Unlit, keeping texture, tint and offset
- swaps out the built-in default particle material
- sets up the camera for URP
- writes the additive and soft-alpha materials that trails and effects load from `Resources/Halley/Rendering`

Report: `Logs/HalleyURP.txt`.

On URP each level gets post-processing (`LevelPostFx`, tuned per level under **Post-processing**): bloom tinted by the level's accent colour, neutral tonemapping, colour grading, vignette, and optional chromatic aberration and film grain. The menu blur is a depth-of-field volume. The old `BlurOptimized` image effect does nothing on URP.

## Trail abilities

| Trail | Ability |
|---|---|
| Simple | 50% longer grace window |
| Color spark | +15% coins |
| Line spark | Bigger near-miss zone, +1 point each |
| Aurora | Power-ups fly to you |
| Stars | Power-ups appear twice as often |
| Fire | Survive one crash every run |
| Plasma | Power-ups last 50% longer |
| Gold rush | +40% coins |
| Void | Gaps are 10% wider |
| Rainbow | +25% coins, more power-ups, magnet |

Each trail is drawn as three additive soft-edged ribbons (glow, body, white-hot core), a head flare and sparkles. On top of that comes a signature effect: confetti, twinkle, speed streaks, embers, aurora strands, electric arcs, glints, void swirl, or prism. See `TrailStyle.cs`.

## Level looks

Every level gets three extras on top of its art (`LevelAmbience`). Each level also has a signature extra (`LevelExtras`): drifting colour lights (World of Color), rising embers (Hell), layered snowfall (Iceland), twinkling and shooting stars (Deep Space), and music-reactive glow (Neon Hive). Each is tuned per level under **Ambience** in its `LevelDefinition`:

- a tinted vignette
- out-of-focus lights that drift by in parallax
- glow on the bars and their gap edges

Deep Space and Neon Hive have their own painted bars (crystal slab and neon hex panel). Their art is regenerated by **Build Levels** each time it runs.

## Developer mode

It works only in the Editor and in Development builds. Release builds ignore it.

- **Halley > Developer > Infinite Coins**: every price is affordable and nothing is deducted. The real wallet is untouched.
- **Unlock All Levels and Trails**, **Max All Power-ups**, **Give 10,000 Coins**, **Reset Save Data**
- On a device (Development build): **Settings > Developer** has the infinite-coins switch and Unlock all.

## Sound and haptics

Sound effects are synthesized at runtime (`Halley.Core.SfxSynth`) and play through the mixer's **Effects** group, so the Settings switch mutes them. To replace one, drop a clip named `tick`, `near`, `hit`, `milestone`, `coin`, `shield` or `results` into `Assets/Resources/Halley/Sfx/`.

Vibration uses Android `VibrationEffect`. It can be turned off in Settings (stored as `halley.haptics`).

## Code layout

| Folder | Contents |
|---|---|
| `Assets/Scripts/Core` (`Halley.Core.asmdef`) | Pure logic: `LevelRules`, `DifficultyModel`, `PatternPicker`, `RunEconomy`, `LegacySave`, `SfxSynth` |
| `Assets/Scripts/Gameplay` | `GameEvents`, `Run`, `BlockSpawner`, `Pickup`, `LevelCatalog`/`LevelDefinition`, `GameFeedback`, `Haptics`, `RunBootstrap` (60 fps, play again), `LocalBests`, `SaveGuard` |
| `Assets/Scripts/Game Classes` | `Player`, `Blocks`, `ScreenAndCamera`, `GameController` |
| `Assets/Scripts/Referecne classes` | `UIHandler` (end of run), `AdService` (owns Tapsell), `AD`, `Advertising` |
| `Assets/Scripts/UI/Halley` | The new menu and HUD. `HalleyStore` owns coins and ownership; every coin change goes through it |

## Release notes

- The online backend (GameSparks) was shut down in 2022 and has been removed. `HalleyOnline` is the interface to plug a new backend into. Until then, the leaderboard screen shows your best 5 runs per level, kept on the device.
- The upload keystore was committed in `3934d38` and is still in the git history. Treat it as leaked and request an upload-key reset through Play App Signing.
- Telegram and Instagram rewards are granted when the link opens; nothing verifies the follow.
- The Tapsell SDK in `Assets/Tapsell` is old. Check that it still works with current Android targets before release.
