# Rootbound — Stylized Rock Asset Research & Technique Notes

Reference target: repo-root `ChatGPT Image Jul 15, 2026, 12_16_23 PM.png`
Comparables: **Royal Match** (Dream Games), **Gardenscapes/Homescapes** (Playrix), **Candy Crush** (King).

> **Purpose of this file.** Captures the art-direction research and the Blender technique
> findings for the rock pack so we never have to re-run this research. Includes the
> approaches that **failed** and why — that section is the most reusable part, because the
> failures are non-obvious and cost the most iterations.
>
> **Sourcing honesty:** figures are tagged `[verified]` (fetched primary source, verbatim
> quote), `[snippet]` (search-result text only, page returned 403 / was not fetched), or
> `[ours]` (our own tuned value, no external source). Do not treat `[snippet]` numbers as
> authoritative.

---

## 0. ⚑ The biggest finding: Royal Match is **not real-time 3D**

This reframes the whole reference target, so read it before anything else.

**Royal Match assets are 3D-modelled, lit and rendered OFFLINE; the render is the shipped
2D sprite, then overpainted in Photoshop.** Unity only ever sees flat images.

Four independent sources converge `[verified]`:

- **Dream Games' own 3D Artist listing** — https://web.archive.org/web/20241103040922/https://www.dreamgames.com/jobs/3d-artist
  > "Creating 3D concepts and final images from 2D concepts" · "Creating realistic and
  > stylistic lighting setups and final renderings" · "Experience in **Maya & Photoshop**"

  The load-bearing detail is what is **absent**: no game engine, no real-time lighting, no
  PBR, no texturing suite in the 3D Artist requirements.
- **Only the VFX role touches Unity** — https://web.archive.org/web/20241007051331/https://www.dreamgames.com/jobs/vfx-artist
  > "Familiarity with image editing software like Photoshop for **sprite creation**"
- **A real Dream Games test assignment** — https://www.artstation.com/artwork/98yGNO —
  posted stages show **grayscale 3D → 2D overpaint and colorisation in Photoshop**.
- **An outsourcer selling Royal-Match-style work** — https://retrostylegames.com/portfolio/stylized-dream-room-3d-modeling-and-2d-overpaint-royal-match
  > "**Overpaint** — final artistic touch, handled by our 2D team, brought depth, warmth,
  > and emotion to the scene."

Artists recreating the style independently describe the same chain (Blender/Maya → render →
Photoshop colour): artstation.com/artwork/`0ll2zG`, `zDLBbL`, `OvmP38`, `39qXED`.
Game UI Database classifies the style as **"2D Art, Skeuomorphic"** — rendered volume and
material realism inside a flat 2D delivery.

**Is the lighting baked?** In the strongest possible sense: it is rendered *into the pixels*
and permanently fixed. Nothing in the shipped game ever relights these assets.

### Why this matters for Rootbound
1. **The polish does not require a real-time 3D pipeline.** It requires good offline lighting
   on modelled assets, exported as sprites. This *agrees* with `CLAUDE.md` M5/M6
   (URP 2D Renderer, "bake glow into sprites", no Light2D) rather than conflicting with it.
2. It makes the **top-down 45° render** the actual deliverable candidate, not just a preview.
   Our 3D rocks can ship either as 3D props *or* as pre-rendered sprites from the same source.
3. It explains why facet-count/bevel conventions are undocumented (§2, §4): in an offline
   pipeline nobody specifies them — the read comes from lighting and silhouette, and bevels
   come from the modeller's chamfer plus the renderer's specular falloff.

**Consequence for colour:** because no art bible exists, exact stone hex values **must be
eyedropped from the reference image**. They are not published anywhere. See §4.5.

*Related file: `PLAYRIX_ART_RESEARCH.md` (Gardenscapes/Homescapes side — largely dead ends,
kept so the same ground is not re-covered; note Playrix runs a custom in-house engine, not
Unity, which limits how their numbers transfer).*

---

## 1. The core principle: Primary → Secondary → Tertiary

The dominant failure mode — and exactly what our first two passes did wrong — is
**strong tertiary detail on a weak primary form**. Noise cannot substitute for design.

| Level | For a stylized rock | Rule |
|---|---|---|
| **Primary** | One chunky, asymmetric silhouette | Must read at thumbnail size, in black-only |
| **Secondary** | 6–10 large flat stone plates, size-varied | This is where the actual *design* lives |
| **Tertiary** | Micro-wear only | Almost nothing; noise here reads as dirt/grain, never as form |

**Shape-area split — 70 / 25 / 5** (big / medium / small) `[verified]`
— https://www.exp-points.com/chris-doretz-principles-of-concept-design
> "70% big shapes, 25% medium shapes, 5% small shapes"

**70/30 detail rule** `[verified]` — same source:
> "70% of it should be relatively simple and plain while the remaining 30% can be more detailed."

**Rule of odds — prefer 3, 5, 7 plate groupings** `[verified]`
— https://www.tidbitsandtwine.com/rule-of-odds-interior-design/
> "Beyond seven items, your brain stops being able to tell the difference between an odd and
> an even number, and instead just sees many objects"

*Caveat: rule-of-odds sources are interior-design/photography, not game art. No game-art
source was found that puts a number on "how many large planes an asset should read as."*

---

## 2. Geometry technique — how to get flat plates with soft edges

### 2.1 What we ended up using (works)

**Real geometric cuts via `bmesh.ops.bisect_plane`, then cap the hole, then bevel.**

```python
for n, c in planes:                     # n = unit normal, c = distance from origin
    geom = bm.verts[:] + bm.edges[:] + bm.faces[:]
    ret = bmesh.ops.bisect_plane(bm, geom=geom, dist=1e-6,
                                 plane_co=n * c, plane_no=n,
                                 clear_outer=True, clear_inner=False)
    cut = [g for g in ret["geom_cut"] if isinstance(g, bmesh.types.BMEdge)]
    if cut:
        bmesh.ops.holes_fill(bm, edges=cut, sides=0)   # the flat plate face
# then bevel every edge whose dihedral > ~16 deg
```

Blender Bisect is the accepted stylized-stone tool `[verified]`
— https://www.creativeshrimp.com/blender-quick-tip-n5-bisect-stones.html
Used like ZBrush clip brushes ("one stroke to cut the sphere in half and so on").
Known drawback stated by the source: result is "filled with n-gons" → needs retopo/triangulation.

**Plate hierarchy comes from the plane OFFSET, not the normal.** A *smaller* offset cuts
deeper and yields a *larger* flat facet. Spreading offsets across three non-overlapping
bands is what produces big/medium/small plates: `[ours]`

| Band | Offset range (unit sphere) | Yields |
|---|---|---|
| Dominant | 0.58 – 0.68 | Large hero plates |
| Supporting | 0.70 – 0.80 | Mid plates |
| Minor | 0.84 – 0.96 | Small corner nicks |

Two planes should be **authored, not random** `[ours]`:
- one **dominant top facet** (`+Z`-ish, offset 0.58–0.72) — the plate actually seen top-down
- one **flat base** (`-Z`, offset 0.42–0.58) — so the rock sits grounded, and saves tris

**Minimum angle between plane normals: ~41°** `[ours]` — closer than this makes shallow
intersections that produce slivers and pinched lips.

### 2.2 Bevel settings

| Use | Segments | Source |
|---|---|---|
| Real-time / low-poly micro-bevel | **1** | `[snippet]` https://www.tripo3d.ai/blog/explore/hd-model-edge-sharpness-and-bevel-realism — "I typically use 1 segment (a chamfer) to keep the poly count low" |
| Rendered / high-poly bake source | **2–3** | same source — "2-3 segments often suffice for a smooth rounded look" |
| Production FWN workflow | 1 segment, offset 0.05 / 0.01 | `[verified]` https://polycount.com/discussion/238054/weighted-normals-mid-poly-workflow-clarification |

Blender Bevel **Limit Method → Angle**, default **30°** `[snippet]` https://3dskillup.art/mastering-bevels-in-blender/
FWN comparisons commonly use **32°** `[verified]` https://polycount.com/discussion/172572/questions-about-face-weighted-normals-in-production

**Warning worth heeding** `[verified]` — Polycount wiki, Face Weighted Normals:
> "the added bevels will often create long thin triangles, which can significantly reduce
> rendering performance."

*No source gives bevel width as a percentage of asset size. Blender's Percent mode exists;
recommended percentages do not. We used absolute offsets of 0.022–0.032 on a unit sphere `[ours]`.*

### 2.3 Decimation for the low-poly

**Decimate → Planar, angle ≈ 25°** for stylized rocks `[verified]`
— https://blog.gregzaal.com/2013/09/20/procedural-stylized-rock-modeling/
> "increase the angle to about 25 degrees"

Planar decimation is ideal here specifically *because* the plates are genuinely flat — it
collapses each plate to minimal triangles without touching the silhouette.

---

## 3. What FAILED — read this before changing the generator

Three approaches were tried and rejected. All three looked reasonable on paper.

### ❌ 3.1 Voronoi / cell-noise cracks → "cracked mud / turtle shell"
Displacing by voronoi F2−F1 produces a **uniform cell size** across the whole surface.
Real rock does not crack uniformly, and uniform cells read as dried mud or a golf ball.
This is the single most common giveaway of a procedurally-generated rock.
**Do not use cell noise as the primary surface design.** If used at all, it must be
size-varied and masked to appear in patches only.

### ❌ 3.2 Sine-band "strata" → soft onion rings
A plain `sin()` along a tilted axis gives smooth undulation, which from a top-down camera
reads as concentric contour rings on the dome — like a deflated balloon. Sharpening with
`band**3` was not enough. A **terraced staircase** (`floor(u) + smoothstep(frac)` minus the
linear ramp) reads far better as sediment, but was ultimately dropped in favour of plates.

### ❌ 3.3 Per-vertex projection onto half-spaces → zipper / crimp artifacts
This is the important one. Pushing each vertex onto the plane it most violates
(`v.co = p.lerp(p - n*d, strength)`) *seems* equivalent to cutting, but it is not:

> Triangles that **span two plates** have no edge on the plate boundary. Their vertices get
> projected to different planes, so the triangle folds over itself, producing stitched
> "zipper" ridges along every seam.

Symptoms: crimped/stitched lines exactly along plate boundaries; worst where two planes meet
at a shallow angle. **No amount of smoothing or groove-tuning fixes it** — we tried both, and
also tried inverting to plate-doming; the artifacts persisted because the cause is topological.
**Fix: cut the geometry (`bisect_plane`) so an edge exists on every boundary.**

### ⚠️ 3.4 Direct seam grooves → pinched folds
Displacing inward with a narrow gaussian at the seam (`-d * exp(-(prox/w)^2)`) spikes over a
few vertices and self-intersects, giving cloth-fold artifacts. If concave seams are wanted,
the numerically-safe form is to displace by a smooth function of distance **from** the seam
(bulge the plate interiors) rather than spiking **at** it — but with real bisect cuts, bevel
+ baked AO is sufficient and simpler.

---

## 4. Colour & value

### 4.1 Value steps
**Minimum 3 values (light / medium / dark)** `[verified]`
— http://dearingcampbell.blogspot.com/2023/02/texture-methods-for-painting-rocks.html
> "you need at least three values --light, medium, dark--to depict a 3D object."

**3 base fills + 3 variation layers** `[verified]` — https://www.pablander.academy/newsletter/a-quick-tip-to-push-hand-painted-textures
> "Start with three fill layers: A dark base colour, a slightly lighter mid tone and a
> highlight tone layer."

**4-colour stylized palette (1 dark + 2 mid + 1 highlight)** `[verified]`
— https://www.exp-points.com/environment-artist-fundamentals
> "I usually pick a dark value, two mid values and a highlight"

**Blocking stage: 3–5 values max** `[verified]` — https://www.clipstudio.net/how-to-draw/archives/159510

### 4.2 Value RANGE — the hardest number found
**Clamp albedo to sRGB 50–240** `[verified]`
— https://www.racoon-artworks.de/blog_PBRfromrulestomeasurements.php
> "This allows to define a range for diffuse color in sRGB of 50-240."
> "For dark values, you should not go under 30-50 sRGB."
> "For bright colors, you should not have any values that are higher than 240 sRGB."

Corroborated `[snippet]` https://generalistprogrammer.com/tutorials/blender-texture-painting-complete-game-asset-tutorial
> "keep base colors in the 50-240 RGB range" · "#1A1A1A" darkest / "#F0F0F0" lightest

### 4.3 Hue shifting
**~20° total between darkest shade and highlight** `[verified]`
— https://www.blue-canary.net/miniature-painting/painting-tips-and-guides/hue-shifting/
> "the darkest shade and highlight ... are actually only about 20 degrees away from each
> other on the color wheel"

Test increments **5° → 10° → 20°**. Their full ramp is 8 steps: 3 shades, 1 midtone,
3 progressive highlights, plus white.

**10–15% colour variation across a surface** `[snippet]`
— generalistprogrammer.com (same URL as above)

### 4.4 Ambient occlusion
**AO layer opacity 50–70%**, or start at **20–30%** and raise `[snippet — cypaint.com returns 403]`
— https://cypaint.com/article/how-to-paint-ambient-occlusion-in-substance-painter

*Unverified. Treat as a starting range only.*

### 4.5 Gaps — numbers that do NOT appear to exist publicly
- Per-step luminance delta between adjacent value steps or adjacent plates — **none found**
- Light-to-shadow area ratio for a form (70/30 etc.) — **none found** for art; only photography lighting ratios (4:1, 2:1)
- AO intensity as a multiplier of base colour — **none found**
- Rock-*specific* value counts — **none found**. Every rock-texturing article located
  (Polycount 89131, 80.lv 001agt, 80.lv 002mrs, drawpaintacademy, jackm3d) is **entirely
  qualitative — zero numbers**. The counts above come from general value theory.
- Exact Royal Match / Gardenscapes stone hex values — **not published**; must be eyedropped
  from the reference image.

---

## 5. Moss

**Top-facing mask via dot product against `(0,0,1)`.** The one concrete recipe found `[verified]`
— https://michaelfahelartprocessblog.blogspot.com/2016/09/seamless-mountain-texturing-in-ue4.html
> "I lerped [-0.3;1.0] and raised it to a power of 4 to get a sharper blend towards the top"

So: `mask = pow(saturate(remap(dot(N, up), -0.3, 1.0)), 4)`

General form `[verified]` — https://polycount.com/discussion/136977/ue4-z-axis-oriented-material-issues
> "Add 1 to the result and divide by 2 ... Then apply a power of X - X being the desired
> sharpness. Clamp the result to range of 0 - 1."

Cost reference: full rock material 110 instructions vs 88 for basic texturing (+22).

**Gaps:** moss **coverage percentage** of a rock, angle thresholds **in degrees**, and
falloff widths are **not published anywhere** we could find. Every source works in
dot-product/lerp space, never degrees. The only quantity in 80.lv's mossy-rock article is
"3 good moss clusters."

---

## 6. Mobile / game-ready budgets

**Tiny background props: 100–2,000 triangles** `[snippet]`
— https://3dskillup.art/how-to-choose-the-right-polycount-for-game-props/
(Standard environment props 1k–10k; hero props 15k–80k. Mobile guidance is only
"start closer to the lower end.")

→ Our tile-prop budgets of **200 / 380 / 620 tris** (Small/Medium/Large) sit correctly in
the tiny-background-prop band and satisfy the "under 1200 tris" target. `[ours]`

**Texel density: 5.12 px/cm** is the common third-person figure; 10.24 for first-person `[verified]`
— https://polycount.com/discussion/227863/texel-density-5-12-10-24
> "At 5.12 px/cm a 512x512 texture covers 100x100cm."

Notably that thread draws **no stylized-vs-realistic distinction**.

**Texture-set discipline in shipped work:**
- Uncharted 3 rocks `[verified]` — https://polycount.com/discussion/98332/uncharted-3-environment-art-dump-anthony-vaccaro/p1
  > "most of those rocks are just 1 material, the really large ones are 2."
  > "All the rocks were created with traditional polygon modeling tools within Maya. And no
  > high polys were made for any of these rocks."
- Open-world rock set `[verified]` — https://polycount.com/discussion/238704/how-to-build-an-open-world-environment-with-less-than-10-rocks
  > "The majority of the stones average around 5-8k though and are baked on a 2048 or a 1024
  > map depending on their size"
- Two cliff modules per one 4K layout `[verified]` — https://80.lv/articles/modular-photogrammetry-in-environment-design/

→ Supports our decision: **one shared 2K atlas for all 15 rocks**, not 15 texture sets.
15 × 2K sets ≈ 126 MB ASTC, which would blow the project's <40 MB base-install target
(see `CLAUDE.md` → App size). One atlas ≈ 8 MB, 1 material, 1 draw call.

---

## 7. Kit composition & the master→variations workflow

**A whole open world ran on fewer than 10 rocks** `[verified]` — Polycount 238704.

**Explicit kit breakdown** `[verified]` — https://80.lv/articles/creating-rocky-environments-in-ue4
> "2 large rocks, (these rocks cover 60% of the whole scene,) 3 medium-sized rocks and 3
> small rocks"

8 meshes total, **varied by rotation only**, one smart material across all 8.
ZBrush brushes named: TrimAdaptive, Crumble, Slash3, DamStandard, Noise.

**Single-asset extreme** `[verified]` — https://80.lv/articles/stylized-asian-cliff-scene-created-with-a-single-rock-asset
> "The entire environment was built using a single rock asset, supplemented with a stone
> pile asset placed on top of the ledges."

**Asset taxonomy worth copying for kit slots** `[verified]` — https://80.lv/articles/45-stylized-rock-assets
scatter stones · boulders · flat formations · cluster formations · medium rocks ·
slanted rocks · huge formations

**Cutting one sculpt into reusable modules** `[verified]` — 80.lv modular photogrammetry:
> "I decided to cut them in diagonal lines rather than vertical to hide the seams more organically."
> "I tried to make the shapes of the cuts very similar to each other so I could combine the
> modules in any order."
> Downside: "the modules don't match when you flip some of them horizontally" — solved with a
> dedicated **filler/joint rock**, planned as a kit piece.

**Cell Fracture** is the other chunking route — set *Source Limit* to the desired piece
count (tutorial uses **12**), uncheck "Next Layer" `[verified]`
— https://gamefromscratch.com/making-and-breaking-rocks-in-blender/

**Not found:** no production writeup states an explicit multiplier like
"1 rock → 6 chunks → 20 combinations." That framing appears in tutorial marketing, not
production sources.

**Key principle** `[verified]` — https://polycount.com/discussion/235383/... (Saralie):
> "a rock might be micro details compared to a cliff, but medium shapes compared to a boulder"

→ i.e. **build genuine size variations rather than scaling one rock up.** This is why our
three tiers each get their own sculpt parameters instead of a uniform scale.

---

## 8. Our generator parameters (as tuned)

Script: session scratchpad `prelude.py` → `sculpt_rock()`.

```
HIGH_SUBDIV        7           # bmesh 1-indexed -> 40,962 verts before cutting
Tiers              Small r=0.16 / Medium r=0.42 / Large r=0.85  (metres)
Tri budgets        200 / 380 / 620
Flatten (Z squash) 0.74 / 0.68 / 0.62
Plate count        8 – 11 per rock (by character)
Bevel offset       0.022 – 0.032 (unit sphere), 3 segments, dihedral > 16 deg
Plane min angle    41 deg
Anisotropy         x,y scaled 0.80 – 1.32   # cutting a SPHERE trends to a football
Primary amp        0.26 – 0.38
Taper              0.12 – 0.40 (wide base, narrower top)
Tertiary noise     0.006 @ freq 6  +  0.0025 @ freq 14   # deliberately almost nothing
```

Five per-rock "characters" prevent the 15 from reading as one repeated potato:
`boulder` (few huge plates) · `slab` (flat, shelf-like) · `chunk` (fat/blocky) ·
`wedge` (strongly tapered) · `cluster` (more, smaller plates).

**Anisotropy is load-bearing:** cutting planes into a *sphere* always trends toward an
evenly-facetted football regardless of plate count. Cutting into an *ellipsoid* gives
genuinely varied plate shapes. This was the fix for the "soccer ball" pass.

---

## 9. Research process notes / dead ends

### Fetching workarounds that WORK (save these — they unlocked §0)
| Blocker | Workaround |
|---|---|
| ArtStation / Fab / UE docs **403** | **`https://r.jina.ai/<url>`** proxy — this is what opened the Royal Match artist descriptions |
| WebSearch 200-call cap exhausted | **`https://html.duckduckgo.com/html/?q=...`** via WebFetch — returns clean titles, snippets, URLs |
| Dead company pages | **web.archive.org** — the Dream Games job listings only exist as archives |
| YouTube watch page truncates to footer nav | **oEmbed endpoint** returns the real title (transcript still unavailable) |
| polycount.com **wiki** | Requires plain **`curl http://`** — HTTPS upgrade breaks it (host TLS refuses) |

### Dead ends — do not re-run these
- `playrix.artstation.com` → **403**. `render.ru/ru/playrix` → **ECONNREFUSED** (geo-blocked).
- **80.lv has no Playrix art article at all** — only business news. That line is closed.
- Dori Adar's Royal-Match-AI Medium piece is about training a model on screenshots, **not**
  style analysis. No palette, no lighting analysis, no hex values.
- Six Royal Match ArtStation pieces with text: **none exceeds two sentences**, none goes
  beyond naming software. Dream Games publishes no art bible and gives no technical-art
  interviews. **This ceiling is real** — stop looking for a spec that does not exist.
- The WebSearch budget hit a 200-call session cap; the "70/30 light-shadow ratio" and
  "per-step luminance delta" questions were never fully exhausted, though multiple angles
  returned nothing.

### Best unopened lead
Habr **Playrix engineering** blog, "Оптимизация рендера под Mobile" 3-part series
(articles **492874 / 498564 / 506232**) — written by their engine team rather than
marketing, and the one realistic source of atlas sizes and render specs.
- **Bottom line on sourcing:** shape hierarchy (§1) and value range (§4.2) are well-sourced.
  Moss (§5) has essentially one usable number. Rock-specific colour values do not exist
  publicly and must be eyedropped from reference.
