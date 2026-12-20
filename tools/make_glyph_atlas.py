"""Builds the glyph atlas used by every ASCII shader.

4 rows (glyph sets) x 16 columns, each row sorted from emptiest to densest glyph.
Output: GlyphAtlas.png (grayscale) + GlyphAtlas.json (glyph order and coverage).
"""
import json, sys
from PIL import Image, ImageDraw, ImageFont

CELL = 64
SETS = {
    "classic": " .,:;-~=+*xoX#%@",
    "strokes": " .'`-_|/\\=+xX#HM",
    "digits":  " .:-=1742356890@",
    "foliage": " .,'`:;ilIYVvw%&",
}
FONT = "/usr/share/fonts/noto/NotoSansMono-Bold.ttf"

def render(ch, font):
    im = Image.new("L", (CELL, CELL), 0)
    d = ImageDraw.Draw(im)
    l, t, r, b = d.textbbox((0, 0), ch, font=font)
    d.text(((CELL - (r - l)) / 2 - l, (CELL - (b - t)) / 2 - t), ch, fill=255, font=font)
    return im

def coverage(im):
    return sum(im.get_flattened_data()) / (255.0 * CELL * CELL)

def main(out_dir):
    try:
        font = ImageFont.truetype(FONT, int(CELL * 1.08))
    except OSError:
        font = ImageFont.truetype("/usr/share/fonts/noto/NotoSansMono-Regular.ttf", int(CELL * 1.08))
    atlas = Image.new("L", (CELL * 16, CELL * len(SETS)), 0)
    meta = {"cell": CELL, "sets": []}
    for row, (name, chars) in enumerate(SETS.items()):
        assert len(chars) == 16, name
        glyphs = sorted(((coverage(render(c, font)), c) for c in chars), key=lambda g: g[0])
        for col, (cov, c) in enumerate(glyphs):
            atlas.paste(render(c, font), (col * CELL, row * CELL))
        meta["sets"].append({"name": name, "order": "".join(c for _, c in glyphs),
                             "coverage": [round(cv, 4) for cv, _ in glyphs]})
    atlas.save(f"{out_dir}/GlyphAtlas.png")
    with open(f"{out_dir}/GlyphAtlas.json", "w") as f:
        json.dump(meta, f, indent=1)
    for s in meta["sets"]:
        print(s["name"], repr(s["order"]), "max cov", s["coverage"][-1])

if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else ".")
