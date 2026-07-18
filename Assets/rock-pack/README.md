# Rootbound — Stylized Rock Asset Pack

15 stylized rocks (5 Small / 5 Medium / 5 Large) authored in Blender 5.2 for **Rootbound**.
Art direction derived from the approved board mockup
(`ChatGPT Image Jul 15, 2026, 12_16_23 PM.png`); technique notes and sourcing live in
[`ROOTBOUND_ROCK_ART_RESEARCH.md`](../../ROOTBOUND_ROCK_ART_RESEARCH.md).

> **Rootbound is a 2D game — use `Sprites/`.** `Models/` + `Textures/` are the optional 3D
> path from the original brief. You do not need to import them, and skipping them saves
> ~6.7 MB of texture. This mirrors how Royal Match actually ships: assets are modelled and
> lit in 3D, rendered offline, and shipped as 2D sprites.

---

## Contents

```
rock-pack/
  Sprites/                 <- USE THIS for the 2D game (15 PNGs, RGBA, ~1.6 MB total)
    Rock_Small_01..05.png    256x256
    Rock_Medium_01..05.png   384x384
    Rock_Large_01..05.png    512x512
  Textures/                <- 3D path only (~6.7 MB as PNG)
    Rock_Atlas_BaseColor.png   2048  sRGB
    Rock_Atlas_Normal.png      2048  Non-Color (tangent space)
    Rock_Atlas_AO.png          2048  Non-Color
  Models/
    RootboundRockPack.fbx    15 meshes, 5,991 tris total, one shared material
  RootboundRockPack.blend  <- full source: high-poly, low-poly, procedural material
  rock-pack.json           <- per-rock metadata (tier, tris, world size, sprite name)
```

---

## Unity import — 2D sprites (the path you want)

Select all 15 files in `Sprites/` and set:

| Setting | Value | Why |
|---|---|---|
| Texture Type | **Sprite (2D and UI)** | |
| Sprite Mode | Single | one rock per file |
| Pixels Per Unit | **see below** | keeps tiers proportional |
| Mesh Type | **Tight** | fewer transparent pixels drawn |
| Generate Physics Shape | Off | the puzzle grid handles collision |
| Filter Mode | **Bilinear** | |
| Compression | **High Quality** | ASTC on Android |
| Format (Android) | **ASTC 6x6** | per `CLAUDE.md` app-size policy |
| Generate Mip Maps | **Off** | UI/board sprites are never minified |
| Max Size | 512 | matches the largest source |

### Pixels Per Unit — keeping the tiers proportional
All three tiers were rendered with the **same orthographic camera**, so relative size is
already correct — but each tier uses a different canvas, so PPU must scale with it or a
Small rock will render as large as a Large one:

| Tier | Canvas | PPU | Result |
|---|---|---|---|
| Small | 256 | **512** | ~0.35 m rock |
| Medium | 384 | **384** | ~0.90 m rock |
| Large | 512 | **256** | ~1.75 m rock |

If you would rather every rock fill one board cell regardless of tier, set **PPU = canvas
size** for all of them (256 / 384 / 512) and they will each occupy 1×1 unit. Exact world
sizes per rock are in `rock-pack.json` → `size_m`.

**Sorting:** the sprites are rendered top-down 45°, so their visual base is near the bottom
of the canvas. Use a `SpriteRenderer` with `Sprite Sort Point = Pivot` and set the pivot to
**Bottom** if you want rocks to sort correctly against tiles in front of them.

---

## Unity import — 3D meshes (optional)

`RootboundRockPack.fbx`, on import:

- **Scale Factor 1**, **Convert Units on** — authored in metres, Y-up, −Z forward.
- **Read/Write Disabled**, **Optimize Mesh on**, **Generate Colliders off**.
- **Normals: Import**, **Tangents: Calculate Mitchell** (a tangent-space normal map is baked).
- Materials → **Use External Materials**, then point one material at the three atlas maps.

Texture settings: BaseColor **sRGB on**; Normal → Texture Type **Normal map**;
AO **sRGB off**. All three: mipmaps **on** for 3D, Max Size 2048, ASTC 6×6.

All 15 meshes share **one material** → one draw call, and they GPU-instance cleanly.

---

## Specs

| | Small | Medium | Large |
|---|---|---|---|
| Count | 5 | 5 | 5 |
| Triangles each | 200 | ~380 | ~620 |
| World size | ~0.35 m | ~0.90 m | ~1.75 m |
| Sprite | 256² | 384² | 512² |

Total **5,991 tris** across all 15 — inside the 100–2,000 tri band for background props, and
under the 1,200-per-asset target.

---

## How these were built

Not procedural noise — **hand-carved planes**. Each rock is an icosphere given an asymmetric
primary form, then cut by 8–11 half-space planes (`bmesh.ops.bisect_plane` + hole fill),
producing genuinely flat stone plates, then bevelled (3 segments) so no edge is sharp.
Plate size hierarchy comes from spreading the plane *offsets* across three bands, and one
plane each is authored for the dominant top facet and the flat grounded base.

Colours were **eyedropped from the game board** and then lifted into the sRGB 50–240 working
range, because the sampled pixels include the board's baked shadow and albedo must not:

| | shadow | mid | highlight |
|---|---|---|---|
| Stone | `#34383B` | `#565A5C` | `#A8ADAD` |
| Moss | `#2B3A18` | `#3F5424` | `#557032` |
| Dirt | `#4A3018` | `#6E4D2C` | — |

Moss uses the top-facing mask `pow(remap(dot(N, up), -0.3, 1.0), 4)`, broken up by noise and
tuned to **~8% surface coverage** — the reference board's rocks are mostly clean stone, with
moss as its own tile type, so heavier coverage reads as camouflage.

### Regenerating / editing
Open `RootboundRockPack.blend`. It contains:
- `Rootbound_HighPoly` — the 15 sculpts (~28k tris each) with the procedural
  `Rootbound_Rock` material (stone/moss/dirt driven by normals, curvature and noise).
- `Rootbound_LowPoly` — the 15 game meshes with the baked `Rootbound_Rock_Atlas` material.

To change the look, edit the `Rootbound_Rock` node graph on the high-poly, then re-bake
high→low. **Bake before applying transforms** — the exporter zeroes low-poly positions, and
baking after that leaves the high-poly misaligned and produces an empty atlas.

---

## Known limitations

- **AO map is nearly white** (mean 0.985). These rocks are convex with shallow seams, so
  there is little genuine self-occlusion. It is included for completeness but contributes
  little; you can skip importing it.
- **Moss placement is noise-driven, not art-directed.** It reads as clumps on upward faces
  but does not preferentially settle into crevices or the base, which is where real moss
  grows. Hand-painting or a crevice/cavity mask would improve it.
- **Undersides carry large dirt-brown areas** in the atlas. Correct for a grounded rock and
  invisible from a top-down camera, but it looks odd if you inspect the atlas directly.
- Sprites are rendered at a **fixed 45° angle with fixed lighting**. Rotating them in-engine
  will fight the baked light direction; rotate only in small amounts, or re-render.
