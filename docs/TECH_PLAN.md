# DEVOUR: technical plan

## Target
- **Engine:** Unity 6.3 LTS (6000.3.31f1), URP, Forward path.
- **Minimum hardware:** integrated GPU (Intel Iris Xe / UHD 620, AMD Vega 8), 8 GB RAM.
  Goal: 60 fps at 1080p on "Low", 30+ fps on "Potato".

## How the ASCII look works (why it is cheap)

The reference video is **not** a screen-space ASCII filter. Every surface carries its own
grid of glyphs that follows the model (the hat's glyphs radiate from rim to apex, grass glyphs run
up the blades). We reproduce that:

1. **Glyph atlas** (`Resources/GlyphAtlas.png`, made by `tools/make_glyph_atlas.py`): 4 sets
   × 16 glyphs (classic, strokes, digits, foliage), each sorted from emptiest to densest.
2. **`Devour/AsciiSurface` shader:** for every pixel it
   - computes light (main moonlight + a few point lights + ambient + rim),
   - finds which glyph cell it is in (mesh UVs in metres, or world-space triplanar for terrain),
   - **extrapolates the light to the cell centre** using screen derivatives, so one glyph never
     changes halfway through itself (this is what makes it read as printed text),
   - picks a denser glyph for brighter light, with per-cell random variety,
   - tints the glyph with the surface colour over a near-black fill.
   One texture fetch per pixel, no normal maps, no PBR. That costs less than URP's Simple Lit.
3. **Distance:** the atlas has mipmaps, so a glyph smaller than about 3 px automatically averages
   to its ink coverage. There's no shimmer and no extra cost.
4. **Water and waterfalls** (`Devour/AsciiWater`): digit glyphs scroll along the flow, each column
   at its own speed, with foam at the banks. Unlit and emissive.
5. **Particles** (`Devour/AsciiParticle`): every spark, raindrop, ember, devour stream and
   firefly is a character from the same atlas (texture-sheet animation). Additive.
6. **Post:** quarter-resolution bloom (glyphs glow), ACES tonemapping, vignette, grade.
   No SSAO, no MSAA, no depth or opaque textures.

## Performance architecture
| Technique | Why |
|---|---|
| Procedural meshes, shared per variant | Tiny build size; SRP Batcher batches them |
| Instanced grass via `Graphics.RenderMeshInstanced` | No GameObjects; ~1 draw per 1,023 tufts; only chunks near the camera |
| Kinematic enemies snapped to the height function | No physics bodies per enemy |
| Procedural animation (no Animator) | Near-zero CPU per character; instant re-skin in the creator |
| Quality tiers (Potato/Low/Medium/High), auto-detected | Grass density, shadows, view distance, lights, particle budget |
| Hard shadows, 1 cascade, 1024 map | Shadows read well as glyph density; soft shadows are wasted |
| IMGUI ASCII HUD with a monospace font | Matches the art; no Canvas rebuild cost |

## Code map (`Game/Assets/Devour`)
- `Resources/Shaders/`: AsciiCommon.hlsl, AsciiSurface, AsciiWater, AsciiParticle, AsciiSky
- `Scripts/Rendering/`: MeshBuilder (metre-UV primitives), AsciiMaterials (palette, material
  cache), GlyphParticles, AsciiPostFX, QualityTiers
- `Scripts/World/`: TerrainBuilder (height function: valley, cliff, river, pond, village),
  WorldBuilder, Props (trees, bamboo, rocks, huts, lanterns, family charms), GrassField,
  WeatherSystem
- `Scripts/Characters/`: CharacterAppearance (creator data), ProceduralHumanoid, CreatureBody
- `Scripts/Gameplay/`: PlayerController, DevourSystem (+Codex), RankSystem, Abilities, Health,
  CameraRig (+HitStop)
- `Scripts/Enemies/`: EnemyDef (stats and lore), EnemyAI, EnemySpawner
- `Scripts/UI/`: AsciiUI, Hud (+DamageNumbers, InnerVoice), CharacterCreator, TitleScreen
  (+StoryEvents)
- `Editor/DevourSetup.cs`: one-click project setup and Windows/Linux build menu
- `Scripts/Core/GameBootstrap.cs`: the only object in the scene; builds everything

## Characters and animation (reused from the Godot prototype "Starswallow")
All assets are CC0 (public domain) from Quaternius:
- **Universal Animation Library 1 + 2** (`Assets/Devour/Art/Animations/`): 84 clips on one Humanoid
  rig, including sword combos, heavy combo, dash, block, roll, hits, death, Consume (used for Devour),
  spell cast, overhand throw (Acid Spit), jump, sprint, zombie gait (Troll), LayToIdle (respawn),
  and farming clips for the prologue.
- **Universal Base Characters + Modular Outfits** (Peasant, Ranger, male and female, hairstyles), combined by
  `tools/blender/build_characters.py` into `Resources/Characters/Devour_Character_{M,F}.fbx` on one skeleton.
- Import rules (`Editor/CharacterImport.cs`): Humanoid avatars, clips renamed and looped, and
  **bind-pose positions baked into UV2/UV3** so the ASCII glyphs stay fixed to the cloth while animating.
- `Editor/AnimatorBuilder.cs` builds `HeroAnimator.controller`: one state per clip plus locomotion blend
  trees at the clips' measured gait speeds (walk 1.25, jog 5.2, sprint 8.2 m/s, so no foot sliding).
- `Scripts/Gameplay/SwordMoves.cs` is the Godot move table: hit windows, chain windows, lunges and hit-stop
  measured from the clips.
- `AnimatedHumanoid` is the default body. `ProceduralHumanoid` remains as a fallback.

## Controls
WASD move · Mouse look · Shift run / tap to dash · Space jump · LMB slash combo · RMB heavy ·
E (hold) devour · Q R F C devoured powers · Tab character creator · J codex · T toggle rain ·
F1 quality tier · Esc pause.

## Roadmap
1. **Now:** graphics tech demo + combat/devour sandbox (Hollowmere Valley).
2. **Next:** playable prologue (village before the massacre, the stranger's bargain), audio
   (ambient, glyph "tick" SFX, voice whispers), save system.
3. **Content pipeline:** import rigged models (Blender/MPFB already on this machine) and draw
   them with AsciiSurface. Mocap from the CMU library for humans.
4. **Act I:** borderlands region, Captain Roderic Vane boss, Abyss Echo compass.
5. **Acts II–V:** one continent per milestone, two Crowns each (see STORY_BIBLE.md).
