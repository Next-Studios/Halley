# Third-party art

Every file here, in `Assets/Resources/Halley/Fx` and the two level tracks listed below, is released under **CC0 1.0 Universal** (public domain): free for commercial use, modification and redistribution, and no credit is required. They're credited here anyway.

| Files | Source | Author | License |
|---|---|---|---|
| `ambientCG/Lava001_Color.jpg`, `Lava004_Color.jpg`, `Snow010A_Color.jpg`, `Ice003_Color.jpg`, `Tiles072_Color.jpg` (the 1K-JPG colour maps) | https://ambientcg.com (assets Lava001, Lava004, Snow010A, Ice003, Tiles072) | ambientCG (Lennart Demes) | CC0 1.0, https://docs.ambientcg.com/license/ |
| `ScreamingBrain/Abstract_26.png`, `Abstract_08.png` | Seamless Abstract Pack (512x512): https://opengameart.org/content/seamless-abstract-pack and https://screamingbrainstudios.itch.io/seamless-abstract-pack | Screaming Brain Studios | CC0 / Public Domain |
| `ScreamingBrain/PurpleNebula_6.png`, `BlueNebula_8.png`, `Starfield_8.png` | Seamless Space Backgrounds (512x512): https://opengameart.org/content/seamless-space-backgrounds and https://screamingbrainstudios.itch.io/seamless-space-backgrounds | Screaming Brain Studios | CC0 / Public Domain |
| `Resources/Halley/Fx/*` (circle, flare, light, magic, star, spark, twirl, flame, fire, smoke and trace sprites) | Particle Pack 1.1: https://kenney.nl/assets/particle-pack | Kenney (www.kenney.nl) | CC0 1.0 |
| `Resources/Halley/Fx/blackSmoke05.png`, `whitePuff05.png` | Smoke Particles: https://kenney.nl/assets/smoke-particles | Kenney (www.kenney.nl) | CC0 1.0 |
| `Resources/Halley/Fx/trail_bolt_a.png`, `trail_bolt_b.png`, `trail_bolt_c.png` (from `lightning.png`, `lightning3.png`, `lightning_2.png`: recoloured white with the arc in alpha, 1024x256) | lightning: https://opengameart.org/content/lightning | wreaderror | CC0 1.0 |
| `Resources/Halley/Fx/trail_flames.png` (from `FlamesTexture.png`: cropped, flipped, white with the flames in alpha, 1024x256) | Fire Texture, Laser Texture for Unity: https://opengameart.org/node/115119 | Alexander123 | CC0 1.0 |
| `Resources/Halley/Fx/noise_streak.png`, `noise_perlin.png`, `noise_turbulence.png`, `noise_flow.png` (Streak 4, Perlin 3, Turbulence 3, Super Perlin 4; 256x256 greyscale) | Noise Texture Pack (700+ Noise Textures): https://opengameart.org/content/noise-texture-pack | Screaming Brain Studios | CC0 1.0 |
| `Resources/Halley/Fx/circle_01.png`, `circle_02.png`, `flame_05.png`, `flame_06.png`, `smoke_05.png`, `smoke_08.png`, `star_06.png`, `star_08.png`, `trace_01.png`, `fire_02.png`, `flame_02.png`, `flame_03.png`, `spark_02.png`, `spark_03.png` (level and trail particles; white with the shape in alpha, 256x256) | Particle Pack (80+ sprites): https://opengameart.org/node/85611 (same pack as https://kenney.nl/assets/particle-pack) | Kenney (www.kenney.nl) | CC0 1.0 |
| `Resources/Halley/Fx/snowflake_a.png` (from `snowflake.png`) | Snow flake: https://opengameart.org/node/21412 | mkwong98 | CC0 1.0 |
| `Resources/Halley/Fx/snowflake_b.png` (from `snowflake_0.png`) | Snow Flake: https://opengameart.org/content/snow-flake-0 | LML Studio | CC0 1.0 |
| `Resources/Halley/Fx/flame_flipbook.png` (`flame.png`, unchanged: 12 x 6 frames of a dancing flame) | Animated flame texture: https://opengameart.org/node/16791 | Taurán | CC0 1.0 |
| `Resources/Halley/Fx/fire_flipbook.png` (the 40 `fire_1b_40` frames packed into an 8 x 5 sheet of 96 x 144 cells) | Fire FX - Burning Fire Animation: https://opengameart.org/node/16403 | Mikodrak | CC0 1.0 |
| `Audio/Musics/Deep Space - Cosmic Navigation.ogg` (the loop version, loudness raised and limited, Vorbis) | Cosmic Navigation: https://opengameart.org/content/cosmic-navigation | Synth-thetic | CC0 1.0 |
| `Audio/Musics/Neon Hive - Space City.ogg` (limited, Vorbis) | Space City: https://opengameart.org/content/space-city | MintoDog | CC0 1.0 |

The full packs were downloaded on 2026-11-29. Only the files listed above are in the project.

The trail ribbons scroll the noise textures along their length (shader `Resources/Halley/Shaders/HalleyFx.shader`) so they read as flowing energy.

`Resources/Halley/Fx/hex_cell.png` (the Neon Hive hex) was drawn for Halley, not downloaded. `meteor_a.png`, `meteor_b.png` and `meteor_c.png` (the Deep Space meteors) were rendered for Halley from the Screaming Brain Craters and Perlin noise textures listed above.

The level backgrounds and bars in `Assets/Levels/Generated` are made from these by **Halley > Build Levels**, which grades them, masks them and adds rims and glow.
