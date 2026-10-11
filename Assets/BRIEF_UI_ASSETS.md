# UI Asset Brief: Maze Rivals (TAMIAUW)

This brief covers the 2D UI for the game: Figma mockups for every screen, plus the exported image assets the Unity build needs. Visual style (palette, shapes, illustration style, fonts) is **open to the designer**. This document describes the game, the screens and what each one must show, and the technical rules the assets must follow so they can be reused in Unity.

---

## 1. The game in short

- **Genre:** local 2-player, competitive, asymmetric party game. Both players share one screen (couch play).
- **Core loop:** a ball travels through a maze built on a tabletop. One player **tilts the table**; the other player **controls the ball**. The ball player tries to reach the finish; the table player tries to make the ball fall into holes or run out the clock.
- **Roles (they swap every round):**
  - **Miauw** is the **table** role. Tilts the board. Has a **Trap** skill (temporarily opens/closes gates).
  - **Tamy** is the **ball** role. Pushes the ball. Has a **Boost** skill (a burst of speed). Has **lives**.
  - Miauw and Tamy are two cat characters. Their final look is up to the designer and the team (the project's existing 3D models can be used as loose reference).
- **Match structure:** a match is 4 rounds; players swap roles every round. A round lasts 75–90 seconds depending on the level. The ball has 3 lives per round.
  - The ball player wins the round by reaching the finish.
  - The table player wins the round if the ball runs out of lives or the timer runs out.
- **Fairness mechanic (table player):** a **hold meter** fills while the table is tilted near its maximum angle and drains when it isn't.
  - When the meter is nearly full, a **warning** state shows.
  - When it is full, the table player gets a random **punishment** for a few seconds: **Locked** (table can't move) or **Reversed** (controls are inverted).
  - During a punishment the meter acts as a **countdown** of the remaining punishment time.
- **Levels** are everyday household surfaces with obstacles (sticky spills, slippery patches, boost pads, fans, bumpers, holes). The UI must not be themed to any one level; it has to work for all of them.
- **Controls:** each player uses a keyboard **or** a custom handheld controller with a **gyro (tilt)**, an **analog joystick**, and a **skill button**.
- **Tone:** light-hearted, family-friendly, competitive. The game is read from a couch, so legibility at a distance matters more than detail.

---

## 2. Technical rules for the assets (must follow)

The game uses **Unity uGUI** with **TextMesh Pro** for all text.

1. **Canvas:** 1920×1080 reference resolution, 16:9 landscape only. Design every screen at 1920×1080.
2. **No text baked into images.** All words, numbers, and key letters are live TextMesh Pro text. Images contain only shapes, frames, icons, and illustration.
3. **Reuse over one-offs.** If two elements differ only by text or color, they are **one** asset. Examples:
   - All buttons share one button sprite; labels are TMP text.
   - One **keycap** sprite is reused for every keyboard key (W, A, S, D, Q, Space, Esc, arrows, Right Shift); the letter or symbol is TMP text or a separate small icon.
   - One **progress bar** (frame + fill) is reused for the table hold meter and the loading bar.
   - One **badge** shape is reused for every status label.
4. **Color is applied in code for anything that changes state.** These sprites must be delivered **white or light greyscale** so Unity can tint them:
   - progress bar **fill** (it turns yellow on warning, blue on lock, purple on reverse)
   - status **badge** background
   - player **accent** elements (Player A and Player B have different identity colors)
   - button background (hover/pressed/disabled are color tints, not separate sprites)
   
   Fixed-color art (illustrations, portraits, icons that never change color) can be full color.
5. **9-slice.** Panels, buttons, badges, banners, bar frames, keycaps, and input fields must be 9-sliceable. Mark the slice borders in pixels for each asset (left, right, top, bottom).
6. **Bars are split.** Every bar is two assets: **frame** (background/border) and **fill** (a plain shape that Unity crops horizontally with a fill amount from 0 to 1). The fill must still look right when cropped at any width.
7. **Hearts:** a single heart sprite. A lost heart is simply hidden, and its slot stays in place, so the layout must still look intentional with 0–3 hearts showing.
8. **Animation is handled in Unity.** Pulses, fades, punches, shakes, and blinks are done in code, so no sprite sheets are needed.
9. **Export:** PNG with transparency, sized for 1080p (1×). Optional 2× set. Trim to content, no extra padding.
10. **Naming:** `ui_<category>_<name>[_<variant>].png`, lowercase with underscores. Examples: `ui_panel_hud.png`, `ui_bar_frame.png`, `ui_bar_fill.png`, `ui_icon_lock.png`, `ui_portrait_tamy_happy.png`.

---

## 3. Screens

Each screen lists what it must show. **(dynamic)** means the content is filled in by code at runtime. Strings in quotes are the English UI text, provided for layout sizing; the final wording can change.

### 3.1 In-game HUD (Phase 1)

The HUD overlays the 3D table view. The table and ball sit in the center of the screen, so keep the center clear. Use the top edge and the two sides.

**Top bar**
- Round indicator: "Round 2/4" (dynamic)
- Timer: seconds remaining, e.g. "54" (dynamic). Turns red at 10 seconds or less.
- Score: Player A score and Player B score (dynamic)

**Player panels: Player A on the left, Player B on the right.** Both panels have the same layout, mirrored. Each panel shows:
- **Nickname:** default "Player A" / "Player B", editable later (dynamic, up to about 12 characters)
- **Player identity accent:** Player A and Player B each have an identity color, applied as a tint
- **Role label:** "Miauw" or "Tamy" (dynamic, swaps each round)
- **Role portrait:** the current role's character (see section 5)
- **Role widget.** Only one is visible at a time, depending on the player's current role:
  - **Tamy (ball):** 3 hearts (lives)
  - **Miauw (table):** the **hold meter**, a progress bar (frame + fill). States are applied by tint: normal, warning (blinking), locked, reversed.
- **Status badge** (Miauw only, during a punishment): "LOCKED" or "REVERSED". Shown above or next to the meter.
- **Skill indicator:** the role's skill icon (Trap for Miauw, Boost for Tamy) with a **radial cooldown overlay** (a white shape filled radially from 0 to 1 by code) and a ready state
- **Controls hint:** small glyphs showing this player's controls (keyboard or controller, see section 4)

**Punishment banner (center, short-lived)**
- A wide banner that appears for about one second when a punishment starts: "TABLE LOCKED!" or "CONTROLS REVERSED!"
- One banner shape, with the text and color varying per punishment
- The game goes into slow motion behind it, so it must read instantly

**Lives text:** the current build also shows "Tamy Lives: 3" in the top bar. The designer may drop it in favor of the hearts.

### 3.2 Round intro / role swap overlay (Phase 1)

A full-screen overlay between rounds. The game is paused while it is shown.
- Title: "Maze Rivals" on the first round, "Swap Roles!" on later rounds (dynamic)
- Two **role cards**, one per player. Each card shows:
  - nickname
  - role name and the role's goal in one line, e.g. "Tilt the table: make the ball fall" or "Guide the ball to the finish"
  - role portrait
  - controls hint
- Continue prompt: "Press [Space] to continue" (keycap glyph)

### 3.3 Match results (Phase 1)

A full-screen overlay at the end of a match.
- Title: "Match Over"
- Winner callout: "Player A Wins!" or "Draw" (dynamic)
- Score per player (dynamic). Optionally the best finish time per player (dynamic; the data already exists).
- A winner portrait with the "happy" expression, and an optional loser portrait with the "panic" expression
- Prompts: "[R] Play again" and "[Esc] Main menu" (keycap glyphs)

### 3.4 Main menu (Phase 1)

- Game logo / title: "Maze Rivals" (the TAMIAUW name may also appear, e.g. as a subtitle or wordmark)
- Subtitle: "Choose a level"
- **Level list** (dynamic, one entry per level). Phase 1 entries are buttons with the level name, e.g. "Kitchen Table", "Sink". Design for 1–6 levels.
- Background: a full-screen background that is not tied to one level

### 3.5 Loading screen (Phase 1)

- Full-screen background (may reuse the menu background)
- Loading text: "Loading Kitchen Table..." (dynamic)
- Progress bar: reuse the shared bar (frame + fill)
- Optional: a small area for a gameplay tip

### 3.6 Phase 2 screens

These are not built yet. Design them now so they match the rest of the UI, but they can be delivered after Phase 1.

- **Level select cards:** a richer version of the level list. Each card has a thumbnail image, level name, round duration, and a short description.
- **Main menu buttons:** "Play", "Settings", "Quit"
- **Settings:**
  - per-player section (Player A, Player B):
    - nickname **input field**
    - control source for each role: **Default / Custom** (segmented toggle or dropdown)
    - input device: **Keyboard / Controller**
    - tuning **sliders**: sensitivity, deadzone, smoothing
    - **toggles**: invert X, invert Y
  - "Back" and "Reset to default" buttons
- **Pause menu:** "Resume", "Restart Match", "Main Menu". Modal over the game.

---

## 4. Controls hint glyphs

Reusable building blocks for showing controls:
- **Keycap:** one 9-slice sprite. The key label is TMP text: W, A, S, D, Q, Space, Esc, R, Right Shift. Arrow keys can use the arrow icons below inside a keycap.
- **Arrow icons:** up, down, left, right
- **Controller icons:**
  - **gyro / tilt** (a controller being tilted)
  - **joystick**
  - **skill button**
  - a small **controller body** icon for "controller connected"
- Current default keyboard layout:
  - **Player A:** WASD + Q (skill)
  - **Player B:** arrow keys + Right Shift (skill)
  - **Shared:** Space (continue), R (rematch), Esc (menu)

---

## 5. Character portraits (new illustrations)

- **Characters:** Miauw (table role) and Tamy (ball role), two cats
- **Expressions:** three per character, matching expressions the game already uses: **normal**, **happy**, **panic**
- **Format:** bust portrait, transparent background, a square canvas (for example 512×512), and a consistent framing so the two characters can swap in the same slot
- **Used in:** HUD player panels (small), role cards on the swap screen (large), match results (large)

---

## 6. Component library (deliver as a Figma component page + PNGs)

| Component | Notes |
|---|---|
| Panel: HUD | 9-slice, used for player panels and top bar sections |
| Panel: modal | 9-slice, used for overlays (swap, results, pause, settings) |
| Full-screen dim overlay | Can be a plain color in Unity; no asset needed unless stylized |
| Button | 9-slice, white or greyscale for tinting. Primary and secondary variants only if they differ in shape. |
| Progress bar | frame + fill (fill white). Used by the hold meter and loading bar. |
| Radial cooldown | white disc or ring for radial fill, plus a skill icon frame |
| Badge | 9-slice, white for tinting (LOCKED, REVERSED, future statuses) |
| Banner | 9-slice wide banner for punishment callouts |
| Keycap | 9-slice keyboard key |
| Input field | 9-slice (Phase 2) |
| Slider | track, fill, handle (Phase 2) |
| Toggle / checkbox | off and on (Phase 2) |
| Dropdown / segmented control | (Phase 2) |
| Level card | frame + thumbnail mask (Phase 2) |
| Divider | optional |

**Icons** (single color where possible so they can be tinted):
- heart (life)
- lock (punishment: locked)
- reverse arrows (punishment: reversed)
- warning
- trap skill
- boost skill
- timer / clock
- round / flag
- trophy (winner)
- arrow up / down / left / right
- gyro
- joystick
- skill button
- controller

---

## 7. Color tokens to define

Define named colors in the Figma file. Unity will apply them as tints.
- Player A identity
- Player B identity
- Role Miauw (table) accent
- Role Tamy (ball) accent
- Hold meter: normal, warning, locked, reversed
- Danger (low timer, last life)
- Success / ready (skill ready)
- Text: primary, secondary, on-dark, on-light

---

## 8. Typography

- Pick free-license fonts (for example from Google Fonts or another open-license source). Note the font name, license, and weights used.
- Typical needs: a display font for titles and banners, and a highly legible font for numbers (timer, score) and body text.
- All text is rendered by TextMesh Pro in Unity, so only the font files are needed. No text images.

---

## 9. Deliverables

1. **Figma file:**
   - one frame per screen at 1920×1080: HUD (one frame per role combination, plus a punishment-active state), swap overlay, results, main menu, loading, and the Phase 2 screens
   - a component page and the color tokens
2. **PNG assets** following the naming and export rules in section 2, with **9-slice borders** listed per asset (a simple table is enough)
3. **Portraits:** 2 characters × 3 expressions
4. **Font list** with license links

## 10. Out of scope

- In-game 3D art: table, props, characters, and obstacles
- Developer debug panels
- Sprite-sheet animations (handled in Unity)
- Audio
