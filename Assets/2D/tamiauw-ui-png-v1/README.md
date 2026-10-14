# TAMIAUW UI · PNG assets (v1)

Generated from the same shapes as the Figma components. `1x/` is the 1080p set, `2x/` is the optional double set (double the 9-slice borders for 2x).
Tintable sprites are white with a baked ink outline: Unity's Image colour multiplies the white body and leaves the outline dark.

| File | Size 1x (px) | Tint in Unity | 9-slice L / R / T / B (1x) | Unity Image type / notes |
|---|---|---|---|---|
| `ui_panel_hud.png` | 320×166 | no (fixed cream) | 36 / 36 / 36 / 42 | Sliced |
| `ui_panel_modal.png` | 480×332 | no (fixed cream) | 56 / 56 / 56 / 68 | Sliced |
| `ui_button.png` | 200×97 | yes | 32 / 32 / 32 / 39 | Sliced; Button transition = Color Tint |
| `ui_bar_frame.png` | 420×44 | no (ink) | 24 / 24 / 22 / 22 | Sliced |
| `ui_bar_fill.png` | 408×32 | yes (meter state / loading) | — | Filled · Horizontal · Origin Left; place 6px inside frame |
| `ui_badge.png` | 120×48 | yes (status) | 24 / 24 / 20 / 24 | Sliced |
| `ui_banner.png` | 1100×152 | yes (punishment) | 56 / 56 / 48 / 60 | Sliced |
| `ui_keycap.png` | 56×61 | optional | 18 / 18 / 18 / 23 | Sliced; label = TMP or ui_icon_arrow_* |
| `ui_input.png` | 420×72 | optional (focus) | 24 / 24 / 24 / 24 | Sliced |
| `ui_slider_track.png` | 380×18 | no (ink) | 10 / 10 / 0 / 0 | Sliced |
| `ui_slider_fill.png` | 372×10 | yes (player colour) | 6 / 6 / 0 / 0 | Sliced (Slider fill rect) |
| `ui_slider_handle.png` | 44×48 | optional | — | Simple |
| `ui_toggle_track.png` | 96×52 | yes (off grey / on mint) | 26 / 26 / 0 / 0 | Sliced |
| `ui_toggle_knob.png` | 40×40 | no | — | Simple |
| `ui_skill_frame.png` | 104×110 | yes (role colour / grey) | — | Simple |
| `ui_skill_cooldown.png` | 94×94 | yes (ink @ 60% alpha) | — | Filled · Radial 360 · Origin Top · clockwise off |
| `ui_card_level.png` | 380×428 | no (fixed cream) | 40 / 40 / 40 / 48 | Sliced |
| `ui_mask_thumb.png` | 344×200 | n/a (Mask) | 20 / 20 / 20 / 20 | Sliced, used by Mask component |
| `ui_heart.png` | 64×64 | yes (red #FF3B3B) | — | Simple; hide when life lost |
| `ui_heart_slot.png` | 64×64 | no | — | Simple; always visible behind each heart |
| `ui_icon_heart.png` | 64×64 | yes | — | Simple |
| `ui_icon_lock.png` | 64×64 | yes | — | Simple |
| `ui_icon_reverse.png` | 64×64 | yes | — | Simple |
| `ui_icon_warning.png` | 64×64 | yes | — | Simple |
| `ui_icon_trap.png` | 64×64 | yes | — | Simple |
| `ui_icon_boost.png` | 64×64 | yes | — | Simple |
| `ui_icon_timer.png` | 64×64 | yes | — | Simple |
| `ui_icon_flag.png` | 64×64 | yes | — | Simple |
| `ui_icon_trophy.png` | 64×64 | yes | — | Simple |
| `ui_icon_arrow_up.png` | 64×64 | yes | — | Simple |
| `ui_icon_arrow_right.png` | 64×64 | yes | — | Simple |
| `ui_icon_arrow_down.png` | 64×64 | yes | — | Simple |
| `ui_icon_arrow_left.png` | 64×64 | yes | — | Simple |
| `ui_icon_gyro.png` | 64×64 | yes | — | Simple |
| `ui_icon_joystick.png` | 64×64 | yes | — | Simple |
| `ui_icon_skill_button.png` | 64×64 | yes | — | Simple |
| `ui_icon_controller.png` | 64×64 | yes | — | Simple |
| `ui_icon_paw.png` | 64×64 | yes | — | Simple |
| `ui_icon_table.png` | 64×64 | yes | — | Simple · role icon (TABLE) |
| `ui_icon_ball.png` | 64×64 | yes | — | Simple · role icon (BALL) |
| `ui_bg_menu.png` | 1920×1080 | no (full colour) | — | Simple; menu, level select, loading, settings |

Bottom borders include the hard shadow, so they are larger than the top.

## Reused, no new sprite
- Dropdown = `ui_button` + `ui_icon_arrow_down`.
- Segmented control = `ui_badge` (tinted cream inset) + `ui_badge` tinted with the player colour for the selected segment.
- Score chip = `ui_button` tinted with the player colour.
- Portrait disc behind characters = `ui_skill_frame` scaled up, tinted with the role colour.
- Dim overlay = plain Image, colour #1E1633 at 35–80% alpha.

## Cats (player identity; roles swap, the cat stays)
| Cat | Fur | UI accent (tint) |
|---|---|---|
| Jahe | orange tabby | `#FF8A1F` |
| Kopi | charcoal black | `#FF5A8A` |
| Susu | cream white with grey patches | `#2EC5E8` |
| Awan | blue-grey | `#8BCB3A` |

Accent colour = nickname plate, score chip, portrait disc, skill frame, slider fill, selection outline. Roles are labelled TABLE / BALL with `ui_icon_table` / `ui_icon_ball`. Hold meter "normal" is now off-white `#F4F0FA`, so it does not clash with Jahe's accent.

## Portraits (placeholders, to be generated)
12 files: `ui_portrait_<jahe|kopi|susu|awan>_<normal|happy|panic>.png`. 512×512, transparent background, bust only, eyes at ~42% from the top, head width ~60% of the canvas, so every cat swaps in the same slot.

Shared prompt start: *Cute chubby cartoon cat bust portrait, front three-quarter view, thick dark plum outline (#2B1E3F), flat cel shading with one soft shadow tone, rounded simple shapes like a mobile party game mascot, transparent background, centered, head and shoulders only, no text.*

- **Jahe:** bright orange tabby, darker orange stripes, cream muzzle, pink nose and inner ears.
- **Kopi:** charcoal black, slightly lighter grey muzzle, bright green eyes, pink nose.
- **Susu:** cream white with a few light grey patches, soft blue eyes, pink nose.
- **Awan:** blue-grey (Russian blue style), amber eyes, slightly darker ears.
- **normal:** calm confident smile. **happy:** eyes closed in a ^ ^ grin, mouth open, tiny sparkles. **panic:** wide eyes, small pupils, sweat drop, ears flattened, mouth in a wobbly O.
