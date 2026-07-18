# Playrix Art Pipeline — Research Notes

**Research date:** 2026-07-18
**Status:** INCOMPLETE — research was stopped early. See "Open Leads" for exactly where to resume.
**Scope:** How Playrix (Gardenscapes, Homescapes, Township, Fishdom) produces 2D/3D art,
especially ENVIRONMENT PROPS (rocks, boulders, stone walls, fountains, statues, garden decor).

> **Read this first:** very little was *directly* confirmed. Most of what follows is
> either (a) a source list for future work, or (b) clearly-labelled inference.
> Do not cite this document as if the core questions were answered — they were not.

---

## 1. What was DIRECTLY SOURCED (verbatim / near-verbatim)

### 1.1 Playrix uses 3D as a tool inside a 2D art pipeline (weak but real)

Interview with **Yegor Borodin, 2D artist at Playrix**, on CerebroHQ:
- URL: https://cerebrohq.com/ru/2019/10/10/interview-borodin/

Quote (RU): *"На уровне концепт-арта ты тоже можешь использовать 3D — в первую очередь,
для прямых целей. Например, уменьшения сроков разработки."*

Translation: *"At the concept-art stage you can also use 3D — primarily for direct
purposes. For example, to reduce development timelines."*

Also surfaced from this interview (via search snippet, not fully verified in page body):
- An artist described moving to **overpainting 3D renders** (*"обрисовки 3D-рендеров"*) and
  then to **photobashing**.
- Playrix **did not have clearly formulated art pipelines in its early days**.

**What this establishes:** 3D is used as an underlay/time-saver feeding a 2D output.
**What this does NOT establish:** whether shipped props are 3D-rendered sprite atlases,
what the render resolution is, or anything about baked lighting. The interview is about
career and team management, not production specs.

### 1.2 The "Art of Playrix" video exists but its content was NOT retrieved

- YouTube: https://www.youtube.com/watch?v=ZOVHAAIkGQA
- Facebook mirror: https://www.facebook.com/PlayrixGames/videos/art-of-playrix-creating-gardenscapes-and-homescapes/523064288326381/
- Facebook watch alt: https://www.facebook.com/watch/?v=523064288326381

Confirmed via YouTube oEmbed API (this endpoint works and is not blocked):
`https://www.youtube.com/oembed?url=https://www.youtube.com/watch?v=ZOVHAAIkGQA&format=json`
```json
{ "title": "Art of Playrix: Creating Gardenscapes and Homescapes", "author": "Playrix" }
```

Facebook description (RU, from search result snippet):
*"Как создаётся арт Gardenscapes и Homescapes? В нашем новом видео художники и аниматоры
Playrix делятся секретами работы"* — "How is the art of Gardenscapes and Homescapes made?
In our new video, Playrix artists and animators share their working secrets."

Posted approximately **February 2020**.

**Transcript was NOT obtained.** Direct WebFetch of the YouTube watch page returns only
footer navigation (JS-rendered page, body truncated). This is the single highest-value
unopened source.

### 1.3 Playrix Habr engineering blog — located, NOT yet read

Playrix maintains a substantial Russian-language engineering blog on Habr. This is the most
promising source for **numeric specs** (question 2), because it is written by their engine
team rather than by marketing.

Index: https://habr.com/ru/companies/playrix/articles/

Directly relevant, in priority order:
- **Оптимизация рендера под Mobile** (part 1) — https://habr.com/ru/companies/playrix/articles/492874/
- **Оптимизация рендера под Mobile, часть 2** — https://habr.com/ru/companies/playrix/articles/498564/
- **Оптимизация рендера под Mobile. Часть 3. Шейдеры** — https://habr.com/ru/companies/playrix/articles/506232/
- **Отложенный Alpha blending** — https://habr.com/ru/companies/playrix/articles/487250/
- **Как мы делали нашу маленькую Unity с нуля** (they wrote their own engine) — https://habr.com/ru/companies/playrix/articles/467827/
- **Анимационный граф состояний** — https://habr.com/ru/companies/playrix/articles/471956/
- **Как однажды была чуть не сорвана разработка Gardenscapes** — https://habr.com/ru/companies/playrix/articles/516602/
- Font/atlas size work (relevant to atlas strategy generally):
  - https://habr.com/ru/companies/playrix/articles/648359/ ("как из 191 Мб сделать 12 Мб")
  - https://habr.com/ru/companies/playrix/articles/652031/

**Notable fact established:** Playrix does **not** ship on Unity for these titles — they
built their own engine (article 467827, "How we made our own little Unity from scratch").
This matters: their published numbers are engine-specific and may not transfer directly to
a Unity/URP project like Rootbound.

---

## 2. Blocked / failed sources (coverage gaps — document so nobody re-burns time)

| Source | URL | Result |
|---|---|---|
| Playrix ArtStation | https://playrix.artstation.com/ | **HTTP 403 Forbidden** — confirmed, as expected |
| Playrix ArtStation (Gardenscapes album) | https://playrix.artstation.com/albums/2190641 | Not fetched; same 403 domain |
| Playrix ArtStation (Homescapes album) | https://playrix.artstation.com/albums/2354638 | Not fetched; same 403 domain |
| render.ru Playrix blog | https://render.ru/ru/playrix | **ECONNREFUSED** (connection refused at 45.90.219.128:443) — geo/IP blocked |
| YouTube watch page | https://www.youtube.com/watch?v=ZOVHAAIkGQA | Fetches, but body truncated to footer nav only — no description, no transcript |
| WebSearch tool | — | **Budget exhausted (200/200 calls)** partway through. DuckDuckGo HTML endpoint used as a fallback search proxy and it works: `https://html.duckduckgo.com/html/?q=<urlencoded>` |

**Search-engine workaround that worked:** `https://html.duckduckgo.com/html/?q=...` via
WebFetch returns clean titles + snippets + URLs. Use this when WebSearch budget is gone.

### 2.1 Sources checked and found EMPTY
- **80.lv** has **no Playrix art-pipeline article.** A `site:80.lv playrix` search returns
  only business news (https://80.lv/articles/playrix-invests-in-appquantum), conference
  listings, and an outsourcing partner page. Do not keep digging here for Playrix specifically.

### 2.2 Not yet attempted at all
- gamedeveloper.com / gamasutra Playrix postmortems
- Medium
- gamedev.ru forums
- dtf.ru / vc.ru (one generic DDG query returned only homepages — needs `site:dtf.ru` form)
- app2top.ru
- GDC / White Nights / DevGAMM talk archives
- Individual Playrix artists' personal ArtStation/Behance breakdowns (likely the *best*
  route to prop-level specifics, since personal portfolios are not 403'd the way the
  company page is). Playrix Behance: https://www.behance.net/playrix

---

## 3. Adjacent 80.lv material on 3D→2D sprite workflows (NOT about Playrix)

These describe the general technique, not Playrix's implementation. Useful as method
reference only. Do not attribute any of this to Playrix.

- https://80.lv/articles/make-sprites-from-your-3d-models-to-create-old-school-look-for-your-game
- https://80.lv/articles/case-study-dead-cells-character-art-pipeline — Dead Cells renders
  3D models to 2D sprite sheets; the closest well-documented public analogue of the pipeline
  Playrix is *suspected* of using
- https://80.lv/articles/the-stages-of-environment-art-in-gamedev
- https://80.lv/articles/custom-unity-render-pipeline-transforms-3d-scenes-into-pixel-art

---

## 4. The three original questions — honest status

### (1) Are props 3D-modeled and rendered to 2D sprites, hand-painted, or real-time 3D? Is lighting baked?
**NOT ANSWERED.** The only direct evidence is the Borodin quote that 3D is used at the
concept stage to save time, plus a snippet about overpainting 3D renders. That is
suggestive of a 3D-underlay → 2D-overpaint workflow, but it does not confirm what ships.

*Inference (clearly flagged as such, low confidence):* Scapes-style match-3 environment
art is almost certainly delivered as **pre-rendered 2D sprites with lighting baked in**,
not real-time 3D — the scenes are static, camera-locked, and the games run on a custom 2D
engine. But I have **no Playrix source** stating this. Treat as a hypothesis to verify.

### (2) Numeric specs — atlas sizes, poly counts, render resolutions
**NOT ANSWERED. Zero numbers obtained.** The Habr render-optimization series (§1.3) is the
place these are most likely to exist. Nothing in this document should be quoted as a spec.

### (3) Colour palette, lighting direction, rim light, gradient light
**NOT ANSWERED. Nothing found.** No sourced statement on any of these. The "Art of Playrix"
video and individual artist breakdowns are the likely homes for this material.

---

## 5. Open leads — resume here, in this order

1. **Get the "Art of Playrix" video transcript.** Try Invidious/Piped instances, or a
   transcript service, or `youtube-transcript-api`. Highest value per unit effort.
2. **Read the three Habr "Оптимизация рендера под Mobile" articles** (492874 / 498564 /
   506232). Only realistic source of hard numbers.
3. **Find individual Playrix artists on ArtStation/Behance** and read their personal
   Gardenscapes/Homescapes/Township prop breakdowns — the company page is 403 but personal
   pages generally are not. Search via the DDG HTML proxy.
4. dtf.ru / app2top.ru with proper `site:` operators.
5. White Nights / DevGAMM talk archives.

---

## 6. Relevance to Rootbound (this repo)

Caveat before applying any of it: Playrix runs a **custom in-house engine**, not Unity, so
their optimisation numbers do not port directly to Rootbound's Unity 6.5 / URP setup.

The one transferable idea that *is* supported by what little was sourced: using 3D as a
**production accelerator feeding a 2D output** — model a prop once, render it, overpaint —
which is compatible with Rootbound's planned sprite-atlas + URP-2D-renderer direction
(see CLAUDE.md, M5/M6). Nothing here justifies changing the current plan; it is a technique
to consider at M6 (art + juice), not a mandate.
