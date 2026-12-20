# DEVOUR (working title)

An ASCII-rendered dark-fantasy action RPG in Unity. Every surface of the world is drawn in
tiny glowing characters. A farm boy who should have died eats the world to reach the throne.

- Story: [docs/STORY_BIBLE.md](docs/STORY_BIBLE.md)
- How the rendering works, performance architecture, roadmap: [docs/TECH_PLAN.md](docs/TECH_PLAN.md)
- Screenshots and an fps report from an Intel Iris Xe laptop: [docs/screenshots/](docs/screenshots/)

## Open the project
Unity **6000.3.31f1** (6.3 LTS) is installed at `/data/Unity/Editors/6000.3.31f1`.

```bash
~/.local/bin/unity open /home/manish/Onovo/Game
```
Open `Assets/Devour/Scenes/Main.unity` and press Play. The scene holds a single
`GameBootstrap` object. The whole world, the characters and the UI are generated from code.

`Game/Library` is a symlink to `/data/Onovo-Library/Library`, because the root disk is
nearly full.

## Build
Menu **Devour → Build Windows Player** or **Devour → Build Linux Player**, or from a shell:

```bash
U=/data/Unity/Editors/6000.3.31f1/Editor/Unity
$U -batchmode -nographics -projectPath Game -executeMethod Devour.EditorTools.DevourSetup.Run -quit
$U -batchmode -nographics -projectPath Game -executeMethod Devour.EditorTools.DevourSetup.BuildWindows -quit
```
Builds go to `Builds/`.

Automated visual and performance check (flies through 10 shots, writes PNGs plus `report.txt`):
```bash
Builds/Linux/Devour.x86_64 -screen-fullscreen 0 -screen-width 1280 -screen-height 720 \
  -devourCapture /tmp/devour-shots -devourUncapped [-devourQuality 0..3]
```

## Controls
WASD move · mouse look · Shift run / tap to dash · Space jump · LMB slash combo · RMB heavy ·
**E (hold) devour** · Q R F C devoured powers · Tab character creator · J codex ·
T toggle rain · F1 quality tier · Esc pause.

## Regenerating the glyph atlas
```bash
python3 tools/make_glyph_atlas.py Game/Assets/Devour/Resources
```
