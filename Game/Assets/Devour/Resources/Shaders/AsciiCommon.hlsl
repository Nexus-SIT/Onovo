// Shared glyph sampling for every ASCII shader.
// The atlas is 16 glyphs wide (emptiest -> densest) and 4 glyph sets tall:
// 0 classic, 1 strokes, 2 digits, 3 foliage.
#ifndef DEVOUR_ASCII_COMMON_INCLUDED
#define DEVOUR_ASCII_COMMON_INCLUDED

TEXTURE2D(_GlyphAtlas);
SAMPLER(sampler_GlyphAtlas);

#define GLYPH_COLS 16.0
#define GLYPH_ROWS 4.0

float DevourHash21(float2 p)
{
    p = frac(p * float2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return frac(p.x * p.y);
}

float DevourValueNoise(float2 p)
{
    float2 i = floor(p);
    float2 f = frac(p);
    float2 u = f * f * (3.0 - 2.0 * f);
    float a = DevourHash21(i);
    float b = DevourHash21(i + float2(1, 0));
    float c = DevourHash21(i + float2(0, 1));
    float d = DevourHash21(i + float2(1, 1));
    return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
}

// Atlas lookup for glyph `index` (0..15) of `glyphSet` at in-cell position f (0..1).
float2 GlyphAtlasUV(float index, float glyphSet, float2 f)
{
    return float2((index + f.x) / GLYPH_COLS, (GLYPH_ROWS - 1.0 - glyphSet + f.y) / GLYPH_ROWS);
}

// cell:   continuous glyph-grid coordinates (1 unit == 1 glyph)
// lum:    0..1 brightness at this pixel (chooses glyph density)
// returns glyph ink 0..1 (already brightness-compensated in the distance)
float SampleGlyph(float2 cell, float lum, float glyphSet, float jitter, float seed)
{
    float2 id = floor(cell);
    float2 f = cell - id;

    // Screen-space derivatives of the glyph grid. Taken before any frac() so there are no seams.
    float2 dcx = ddx(cell);
    float2 dcy = ddy(cell);

    // Extrapolate brightness to the centre of the cell, so one glyph never changes half-way
    // through itself (that is what makes the characters read as "printed" on the surface).
    float det = dcx.x * dcy.y - dcx.y * dcy.x;
    det = abs(det) < 1e-7 ? 1e-7 : det;
    float2 toCentre = 0.5 - f;
    float2 s = float2(dcy.y * toCentre.x - dcy.x * toCentre.y,
                      -dcx.y * toCentre.x + dcx.x * toCentre.y) / det;
    s = clamp(s, -6.0, 6.0);
    float lumC = saturate(lum + ddx(lum) * s.x + ddy(lum) * s.y);

    float h = DevourHash21(id + seed);
    float idx = clamp(floor(lumC * 15.99 + (h - 0.5) * jitter), 0.0, 15.0);
    // dark cells sometimes keep a faint dot so shadow areas still read as text
    idx = (lumC > 0.02 && idx < 1.0 && h > 0.6) ? 1.0 : idx;

    float2 uv = GlyphAtlasUV(idx, glyphSet, f);
    float2 gx = dcx / float2(GLYPH_COLS, GLYPH_ROWS);
    float2 gy = dcy / float2(GLYPH_COLS, GLYPH_ROWS);
    float ink = SAMPLE_TEXTURE2D_GRAD(_GlyphAtlas, sampler_GlyphAtlas, uv, gx, gy).r;

    // When a glyph is smaller than ~3 pixels the mip chain averages it to its coverage (~25%).
    // Boost it so distant surfaces keep their brightness instead of turning to mud.
    float footprint = max(length(dcx), length(dcy));
    float comp = lerp(1.0, 2.6, saturate((footprint - 0.22) * 2.2));
    return ink * comp;
}

// Grid coordinates from world space, projected on the dominant axis of the normal.
float2 TriplanarCell(float3 positionWS, float3 normalWS, float cellsPerMeter)
{
    float3 a = abs(normalWS);
    float2 p = (a.y >= a.x && a.y >= a.z) ? positionWS.xz
             : (a.x >= a.z ? float2(positionWS.z * sign(normalWS.x), positionWS.y)
                           : float2(-positionWS.x * sign(normalWS.z), positionWS.y));
    return p * cellsPerMeter;
}

#endif
