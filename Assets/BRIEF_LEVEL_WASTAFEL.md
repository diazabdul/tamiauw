# Level Asset Brief: "Wastafel" (Sink) Level, Maze Rivals (TAMIAUW)

This brief covers the 2D and 3D assets for the **Wastafel** level (a sink / washbasin themed arena). It lists what must be made, how big, how it must be exported, and in what order. Visual direction inside the rules below is **open to the designer**, except for one decision (the concept in section 3) that the team makes first.

Companion documents in the same folder: `BRIEF_UI_ASSETS.md` (the 2D UI brief, same game), `Mesh/Penempatan_Aset_Arena_Meja_Dapur.md` (how the first level's 3D assets were placed in Unity), `BRIEF_NEW_PHYSICS.md` (how ball physics works).

---

## 1. The game in short

- Local 2-player, competitive, asymmetric party game on one screen.
- A **ball** rolls through a maze built on a tabletop. One player **tilts the table** (role TABLE); the other **pushes the ball** (role BALL). Roles swap every round; a match is 4 rounds.
- The ball player wins a round by reaching the **finish**. The table player wins if the ball runs out of lives (3 per round) or the timer (~90 s) runs out.
- The ball falls into **holes** or off the edge; hazards on the board change how it moves (sticky, slippery, boost, fan, bumpers).
- The ball is a glass sphere with a cat inside. The cat model is chosen by each player (4 cats) and is **not part of this brief**. Reuse the project's existing `Bola_Miauw.fbx` ball.
- Tone: light-hearted, family-friendly. Read from a couch, so **legibility at a distance matters more than detail.**

---

## 2. How the game is seen (camera)

- **One fixed camera**, looking down at about **53°** from the near side, 45° vertical field of view. It does **not** tilt with the table.
- The playfield is **24 × 16 units** (3:2). It fills most of the screen; the left and right HUD panels overlap the outer edges of the screen, so keep the surroundings calm there.
- Visible beyond the playfield: the far side (behind the table) and the near side (in front). Whatever environment is built must look right from this angle and **must not hide the ball**.

**Readability rules**
1. The ball (white/glass, about 1 unit wide) must read clearly against the board everywhere. Keep the board surface **mid-value and low-contrast**; save saturated color for hazards, bumpers, and the finish.
2. Walls and tall props between the camera and the board can hide the ball. Keep lane dividers **at most about 1 unit tall**. A taller visual (like a faucet) is allowed only where it does not sit on the near side of a lane.
3. Hazard zones must be recognizable by **shape and pattern**, not only by color.

---

## 3. Step 0: concept comparison (do this first, then stop and wait)

The team has not decided what "Wastafel" means physically. Produce **concept images** for two options and wait for the team's choice before building any 3D asset.

- **Option A: board over the basin.** The playfield is a flat tray / cutting board / counter slab resting over a washbasin. The basin, faucet, and pipes are the backdrop. The board is what tilts. "Basin" is only a visual theme for lane 2.
- **Option B: the basin floor itself.** The playfield is the bottom of the basin, with ceramic walls around it. More on-theme, but tall walls risk hiding the ball from the camera.

For each option deliver:
1. **Game-camera view** (about 53° down, 45° FOV, 16:9, 1920×1080). This is the main image and the one that decides.
2. **Top view** (straight down, 3:2 crop of the playfield) showing the S-shaped route and where each hazard sits (section 5 has the layout).
3. One short note: what tilts, what stays still, what the faucet and the drain do in the picture.

Do not draw UI. Draw a plain white sphere (diameter about 1 unit) on the board for scale. Style for all images: **low-poly, textured** (visible facets, painted or flat-shaded textures, no outlines, no photorealism).

---

## 4. Technical rules for 3D assets (must follow)

The engine is **Unity 2022.3 LTS, Built-in Render Pipeline**, standard shader (no custom shaders yet). The team will add a toon or water shader later; do not depend on one.

### 4.1 Scale and orientation
1. **1 Unity unit = the diameter of the ball.** The ball is 1 unit wide. The playfield is **24 × 16** units.
2. **Y up.** The playfield lies in the X–Z plane; the camera looks from the +Z side.
3. Export with **all transforms applied** (location 0, rotation 0, **scale 1**). No parenting tricks, no negative scale.
4. **Pivot placement** (important, the level is assembled by code):
   - **Board:** pivot at the **center of the top surface** (surface at y = 0, body extends downward).
   - **Bumpers, props, hole discs, zones:** pivot at the **center of the base footprint**, on the surface (y = 0), object extends upward.
5. **Direction of arrows and flow:** a boost pad or stream points along local **+Z** (forward) at rotation 0. Unity rotates them.

### 4.2 Mesh
1. Format: **FBX** (binary), one asset per file, plus textures as PNG. GLB is acceptable for concept review only.
2. **Low-poly:** props 300 to 1500 triangles, the board and backdrop up to about 5000. No subdivision-level detail.
3. **Clean UV0** with no overlap on anything that is lit (the team bakes lighting). Do not bake lighting into textures.
4. **No collision meshes needed.** Colliders and the 2D physics mirror are generated in Unity from simple markers (footprint and radius). The visual shape does not affect physics, only the footprint numbers in section 5 do.
5. No armatures, no animation, unless explicitly listed. Animated things (bumper pulse, water flow) are done in Unity.

### 4.3 Textures and materials
1. PNG, **power-of-two** sizes (256, 512, 1024; the board and backdrop may use 2048). Prefer **one shared palette / atlas texture for small props** to keep material count low.
2. **Tileable** where the surface repeats (ceramic, counter, floor).
3. Hazard zone textures need **alpha** and are delivered as flat quads (see 5.3). Foam and flow textures should be seamless so Unity can scroll them.
4. Standard-shader friendly: albedo only is enough. Provide a normal map only if it clearly pays off.

### 4.4 Naming
`wst_<category>_<name>[_<variant>].fbx` / `.png`, lowercase with underscores. Categories: `board`, `wall`, `bumper`, `hole`, `zone`, `finish`, `env`, `prop`, `fx`.
Examples: `wst_board_counter.fbx`, `wst_bumper_cup.fbx`, `wst_zone_foam.png`, `wst_env_backsplash.fbx`.

### 4.5 Style
- **Low-poly, textured.** Chunky, rounded-looking silhouettes made of few facets; readable shapes over fine detail.
- Colors follow the UI kit mood: warm, friendly, cream and ink tones with bright accents. Water in clean blues, ceramic in off-white, metal in soft grey. Avoid dark, grimy, or realistic sink looks.
- The existing kitchen-level assets (`Mesh/*.fbx`) are the reference for proportion and level of detail. New assets must look like they belong in the same world.

---

## 5. Asset list

Sizes are in units (1 = ball diameter). "Greybox" means the placeholder level the team already plays; positions come from it so the final assets drop into the same layout.

### 5.1 Layout reference (top view, playfield 24 × 16)

```
  Map view: +X to the right, +Z toward the camera (bottom of the map).
              far side (behind the table)
  x = -12                                          x = +12
   ┌────────────────────────────────────────────────┐ z = -8
   │ lane 3 (far lane, z -8 .. -2.9)                 │
   │ FINISH(left)  foam   hole  hole   stream        │
   │ ═════════ divider 2 (z -2.7) ═══════════════    │
   │ lane 2 (middle lane, z -2.5 .. 2.5)             │
   │ puddle  hole  bumper bumper bumper hole         │
   │ ═════════ divider 1 (z +2.7) ═══════════════    │
   │ lane 1 (near lane, z 2.9 .. 8)                  │
   │ bumper faucet  boost-pad          foam  START   │
   └────────────────────────────────────────────────┘ z = +8
              near side (camera side)
```
The route is an **S**: start at the right of lane 1 on the map, run left, drop to lane 2 through the gap at the left end of divider 1, run right, drop to lane 3 through the gap at the right end of divider 2, run left to the finish. Dividers are 20 long, leaving 4 units of gap at one end each.

**Note:** the game camera looks from the +Z side with its right-hand side pointing toward -X, so on screen the map appears **mirrored left-to-right**: the start is at the **bottom-left** of the screen and the finish at the **top-right**. Draw the game-camera concept images that way; the top view may use the map orientation above.

### 5.2 Priority 1: gameplay assets (needed to replace the greybox)

| Asset | Count | Footprint / size | Notes |
|---|---|---|---|
| **Board** `wst_board_counter` | 1 | Playfield **24 × 16**, flat top. Slab thickness about 0.3. May extend 0.5 to 1 beyond the playfield as a rim/frame | **Top surface perfectly flat.** The edge walls (all four sides) are generated separately; do not bake tall walls into the board |
| **Lane divider** `wst_wall_divider` | 2 | Footprint **20 × 0.4**, height up to **1.0** | May be modular (tile 4 units) or one long piece. Only **rotation around Y** is ever applied. Look: e.g. a dish rack, a row of bottles, a soap-bar wall; your choice |
| **Faucet blocker** `wst_wall_faucet` | 1 | Base footprint **1.6 × 2.4**; height 1.6 | A faucet body with spout. The footprint is what the ball bumps into. The spout may overhang but must not hide the ball. Reads as a narrowing in lane 1 |
| **Bumper** `wst_bumper_cup` | 4 | **Diameter 1.4** (radius 0.7), height 0.6 to 0.9 | Round, ball bounces off any side. Suggestion: an upside-down cup/glass. Compare with the existing `Cangkir.fbx` and reuse if it fits |
| **Hole disc + rim** `wst_hole_drain` | 4 (reused at radius 0.8 / 0.9 / 1.0 / 1.0) | Deliver at **diameter 2.0** (radius 1); Unity scales it uniformly | Dark inner disc and a thin decorative rim as **two separate meshes / materials** so they can be adjusted independently. Rim height at most 0.05. The ball falls when its center is over the disc. Must read as a hole from the camera |
| **Finish marker** `wst_finish_goal` | 1 | Area **2.4 × 4.8**, flat to low (height at most 0.3) | Must read instantly as "the goal". Theme depends on the concept chosen in step 0 (e.g. a big drain, a bath mat, a rubber duck pad) |

### 5.3 Priority 1: hazard zones (flat textured quads)

Deliver each as a **PNG with alpha**, designed to be applied to a flat quad lying on the board (about 0.02 above the surface). They are **not** tilted or lit specially.

| Zone | Shape in game | Size at 1x | Look and pattern |
|---|---|---|---|
| `wst_zone_foam` (sticky, slows the ball) | Circle, radius 1.5 to 1.6 (x2 in level) | 512×512 | White soap-suds: clustered bubbles. Soft edge |
| `wst_zone_puddle` (slippery, low friction) | Circle, radius 2.0 | 512×512 | Glossy blue water with a highlight. Must be distinct from foam |
| `wst_zone_boost` (speed boost, directional) | Rectangle 2.6 × 2.2 | 512×512 | Chevrons / arrows pointing **up the image** (+Z). Bright, high contrast |
| `wst_zone_stream` (fan: pushes the ball along a direction) | Rectangle 4 × 4 | 512×512, **seamless vertically** | Flowing water lines pointing **up the image** (+Z). Seamless so it can scroll |

### 5.4 Priority 2: environment (backdrop)

Final list depends on the concept chosen in step 0. Expect roughly:

- **Surroundings** that fill the camera view beyond the playfield: wall / backsplash behind, front face or cabinet in front, floor if visible. Deliver as a **modular kit with a 4 × 4 unit tile** plus one or two hero pieces (e.g. the basin, the faucet body), not one huge mesh.
- **Pipes / plumbing** visible under or behind the board (low priority detail).
- Everything here is static (does not tilt with the table), except what the chosen concept says is part of the board.
- Keep the area behind the left and right HUD panels (outer ~4 units each side) quiet and low-contrast.

### 5.5 Priority 3: decoration, effects, audio

**Props** (static, placed outside the playfield, around the edges): soap bar, sponge, toothbrush and cup, shampoo bottle, rubber duck, folded towel. Sizes relative to the ball: soap 3 × 1.5 × 1, sponge 2 × 1.4 × 0.7, bottle 1.2 wide × 3 tall, duck about 1.5. Reuse `Piring.fbx` and `Sendok.fbx` where it fits (e.g. a dish rack).

**Effects textures** (for Unity particle systems; PNG with alpha, 256 or 512):
- `wst_fx_bubble` (single soap bubble, soft edge)
- `wst_fx_droplet` (single water drop)
- `wst_fx_splash` (4×4 flipbook, 16 frames, used when the ball falls into a hole)
- `wst_fx_ripple` (expanding ring, used on water zones)

**Audio** (optional, WAV or OGG, short, no music): water drip, bubble pop, soft bumper "boing", drain gulp (ball falls), boost whoosh. Each 0.2 to 1.0 s.

---

## 6. Reuse existing assets

These already exist in `Assets/Mesh/`. Ask the team to attach them if you need to inspect them.

| Existing | Use here | Check |
|---|---|---|
| `Cangkir.fbx` | Bumper (cup) | Scale to diameter 1.4; pivot at base center |
| `Pagar_Modul.fbx` | Lane divider | Can it be tiled to 20 long and stay at or below 1.0 tall? |
| `Piring.fbx`, `Sendok.fbx` | Edge decoration / dish rack | Free reuse |
| `Mangkuk_Ikan.fbx` + `Ikan.fbx` | Finish marker | Only if the concept's goal fits a bowl |
| `Bola_Miauw.fbx` | The ball | Do **not** remake |
| `Meja_Kayu.fbx`, `Taplak.fbx` | None | Too specific to the kitchen table |

Maximize reuse where proportion and style match; make new assets only for what is missing.

---

## 7. Deliverables and acceptance

**Order of work**
1. Step 0: concept images, then stop for the team's decision.
2. Priority 1 (section 5.2 and 5.3), delivered as one batch, since the level is rebuilt from them together.
3. Priority 2 (environment).
4. Priority 3 (props, effects, audio).

**Per batch, deliver**
- All files named per section 4.4, FBX + PNG, in one folder.
- A **manifest table**: file name, size in units (X × Y × Z), triangle count, texture file and size, pivot position.
- A **contact sheet** image (one picture showing all assets in the batch at the same scale next to a 1-unit ball).

**Acceptance checklist (each asset)**
- [ ] Size matches the table within 5%.
- [ ] Pivot, scale 1, rotation 0, Y up.
- [ ] Footprint matches (physics uses the footprint numbers, not the mesh).
- [ ] Low-poly, within the triangle budget; UV0 not overlapping.
- [ ] Readable at game-camera distance next to a 1-unit ball.
- [ ] Naming and manifest correct.
- [ ] Style matches the existing assets and this brief.

---

## 8. What the team does in Unity (so you know what you do not need to do)

- Builds the level from your assets with a script: places each asset at the greybox position, adds the invisible physics markers (walls, holes, bumpers, zones, finish), and applies materials.
- Generates lighting and the 2D physics mirror.
- Scrolls the foam / stream textures, pulses bumpers, and plays particles and sounds.
- Adds the cat models, HUD, and menus (not part of this brief).
