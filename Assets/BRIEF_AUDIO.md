# Audio Brief: Maze Rivals (TAMIAUW)

This brief covers the sound effects (SFX) and the two music loops for the first playable version of the game. It lists every sound, when it plays, how long it is, what it should feel like, and the technical rules the files must follow so they can be dropped into Unity.

Companion documents in the same folder: `BRIEF_UI_ASSETS.md` (2D UI), `BRIEF_LEVEL_WASTAFEL.md` (3D level assets). The visual mood described there (chunky, rounded, warm, cartoon) is the mood the sound should match.

---

## 1. The game in short

- Local 2-player, competitive, asymmetric party game on one screen (couch play, shared speakers).
- A **ball** rolls through a maze on a tabletop. One player **tilts the table** (role TABLE); the other **pushes the ball** (role BALL). Roles swap every round; a match is 4 rounds of about 90 seconds.
- The ball falls into holes or off the edge (the ball player has 3 lives per round) and must reach the **finish**. Hazards on the board change how the ball moves: sticky foam, slippery puddles, boost pads, a fan/stream, and bumpers.
- The table player has a **hold meter**: tilting near the maximum for too long fills it, shows a **warning**, then triggers a **punishment** (**Locked**: the table cannot move; **Reversed**: the controls are inverted).
- Each player has one **skill** on a button: the ball player has **Boost**, the table player has **Trap** (opens or closes gates in the maze).
- Menus: Main Menu, Cat Select (each player picks one of four cats, no duplicates), Level Select, a role-swap screen before each round, a match-results screen, and a pause menu.
- Tone: light-hearted, family-friendly, competitive. Everything must stay **friendly and funny**, never harsh, scary, or realistic.

---

## 2. Sound direction

- **Style:** cartoon, toy-like, tactile. Think wooden and plastic toys, rubber, soft pops, small bells and marimba, a little water and soap-bubble flavor. Short, clear, satisfying. No realism, no grime, no horror, no aggressive synths.
- **Musical key:** all **tonal** sounds (jingles, chimes, stingers, music) are in **C major (pentatonic is safest)** so any two of them played together never clash.
- **Legibility over richness:** the player is watching the screen and listening to a shared speaker with a second player. Every sound must be recognizable in about 100 ms and must not need detail to be understood.
- **Frequency roles** (so simultaneous sounds do not mask each other):
  - **Ball sounds:** mid to high range, light and "bouncy".
  - **Table sounds:** low to mid range, wooden / creaky / mechanical.
  - **UI sounds:** high, soft, short, always quieter than gameplay.
  - **Jingles and stingers (win, lose, finish):** full range but short.
- **Frequently repeated sounds must not fatigue:** the ball hits walls and bumpers dozens of times a minute, and the rolling loop plays almost continuously. Keep these soft, rounded, and free of harsh high frequencies.
- **Sounds must be distinguishable without relying on pitch alone.** The two punishments (Lock and Reverse) and the three zone types must differ in **character** (texture and shape), not only in pitch.

---

## 3. Technical rules (must follow)

The engine is **Unity 2022.3 LTS**. All files are played as 2D (non-positional) sounds.

### 3.1 Format
1. **WAV, PCM, 16-bit, 44.1 kHz** (48 kHz also fine if consistent). Unity does its own compression.
2. **Mono** for all SFX. **Stereo** only for the music loops and ambience.
3. No metadata or embedded loop markers required; loop points are described below.

### 3.2 Levels
1. **Peak level between -3 dBFS and -1 dBFS** for every one-shot, **no clipping, no limiter pumping**.
2. Keep **perceived loudness consistent** inside a category, and use these relative levels between categories (Unity sets the final mix, these keep the starting point sane):

| Category | Perceived level (relative) |
|---|---|
| Jingles and stingers (finish, round and match results) | 0 dB (reference) |
| Gameplay hits (wall, bumper, boost, fall, punishments) | -3 dB |
| Zone cues, table sounds, respawn | -6 dB |
| UI | -9 dB |
| Looping beds (ball roll, tilt, fan) | -12 dB (they play continuously) |
| Music | -14 dB (it must sit under every SFX) |

### 3.3 Editing
1. **One-shots:** the sound starts within **5 ms** of the file start (no leading silence). It ends with a **natural decay to silence**, never an abrupt cut; trim trailing silence to **at most 20 ms**.
2. **Loops:** seamless at the loop point (the end connects to the start with no click, no volume dip, no audible repeat of a single transient). Cut at zero crossings and crossfade the tail into the head. Deliver the loop as one file with exactly the loop length.
3. **No baked reverb or echo** beyond a very short natural room tone (under 100 ms). Unity can add effects; baked tails cause problems when sounds overlap.
4. **No clicks or DC offset.** Apply a 1 to 2 ms fade at the very start of one-shots that do not begin from silence.
5. **Pitch-shift tolerance:** the sounds marked **pitch-varied** in section 4 are randomized by about **±10 %** in Unity, and the rolling loop is pitch-shifted continuously between about **0.7× and 1.6×**. They must sound good at those speeds (no artifacts, no obvious formants). Tonal jingles are **not** pitch-varied.

### 3.4 Variants
Sounds that play very often have **3 variants** (`_01`, `_02`, `_03`) that are clearly the same sound but not identical (different attack, small timbre change), so repeats do not sound machine-gunned. Everything else is a single file.

### 3.5 Naming
`<type>_<category>_<name>[_<NN>][_loop].wav`, lowercase with underscores.
- Types: `sfx` (effects), `mus` (music).
- Categories: `ball`, `zone`, `table`, `round`, `match`, `ui`, `cat`, `amb`.
- Examples: `sfx_ball_wall_01.wav`, `sfx_table_punish_lock.wav`, `sfx_ball_roll_loop.wav`, `mus_menu_loop.wav`.

---

## 4. Sound list

**Dur.** is the target length of the file. **Var.** is the number of variants. **PV** = pitch-varied in Unity (so it must tolerate ±10 %). **Loop** = delivered as a seamless loop.

### 4.1 Priority 1: needed first (16 sounds, 22 files)

| File | Plays when | Dur. | Var. | Notes |
|---|---|---|---|---|
| `sfx_ball_roll_loop` | The ball moves on the board. Volume and pitch follow the ball's speed | 3 s, **Loop** | 1 | A small hard sphere rolling on wood/ceramic. Soft, low-mid rumble. **No distinct repeating transients** (so the loop point is not audible). Plays almost constantly, so keep it quiet and unobtrusive |
| `sfx_ball_wall` | The ball hits a wall. Louder when the ball is faster | 0.1 to 0.25 s | 3, **PV** | A light, rounded "tock" (wooden toy knock). Soft attack, no harsh click |
| `sfx_ball_bumper` | The ball hits a bumper | 0.25 to 0.4 s | 3, **PV** | A springy pinball "boing": a quick pop with a short upward pitch bend. Clearly happier and bouncier than the wall hit |
| `sfx_ball_boost` | The ball player uses Boost | 0.5 to 0.7 s | 1 | An energetic whoosh with a small upward sparkle at the end. Feels like a burst of speed |
| `sfx_ball_fall` | The ball falls into a hole or off the edge | 0.8 to 1.2 s | 1 | A descending whistle then a soft "gulp/plop" into the drain. Funny, not sad. Ends in silence |
| `sfx_life_lost` | A life is lost and the ball returns to the start | 0.5 to 0.8 s | 1 | Two descending notes, "boop-bwoop". Cute and slightly comic, not harsh |
| `sfx_ball_finish` | The ball reaches the finish | 1.0 to 1.5 s | 1 | A happy ascending chime/arpeggio with a sparkle on top. Tonal, **not** pitch-varied |
| `sfx_table_trap` | The table player uses Trap (gates open or close) | 0.4 to 0.6 s | 1 | A wooden latch: "clack" then a short slide. Low-mid, mechanical but toy-like |
| `sfx_table_warning` | The hold meter enters the warning state. Unity repeats it about every 0.6 s while the warning lasts | 0.25 s | 1 | A short, clear "ping" or pulsing tick. Urgent but **not annoying** when repeated. Must cut through the music |
| `sfx_table_punish_lock` | Punishment **Locked** starts | 0.6 to 0.9 s | 1 | A heavy low "clunk" plus a padlock click. The character is **mechanical and final** |
| `sfx_table_punish_reverse` | Punishment **Reversed** starts | 0.6 to 0.9 s | 1 | A wobbly "rewind" swirl (like tape reversing), pitch rising then falling. The character is **fluid and dizzy**. Must be clearly different from Lock |
| `sfx_round_win` | A round ends (the local result for the round winner) | 1.2 to 1.8 s | 1 | An upbeat short jingle, 4 to 6 notes, C major. Tonal, not pitch-varied |
| `sfx_round_lose` | A round ends (the round loser) | 1.0 to 1.5 s | 1 | A gentle comic descending "wah-wah". Funny, never mean |
| `sfx_ui_move` | The menu highlight moves | 0.05 to 0.1 s | 3, **PV** | A soft, very short tick or pop. High and quiet. Played a lot |
| `sfx_ui_confirm` | A menu item is confirmed | 0.15 to 0.25 s | 1 | A bright, friendly pop. Slightly rising |
| `sfx_ui_back` | Going back, or cancelling | 0.12 to 0.2 s | 1 | Like confirm but lower and softer, slightly falling |

### 4.2 Priority 2: next batch (16 files)

| File | Plays when | Dur. | Var. | Notes |
|---|---|---|---|---|
| `sfx_zone_boostpad` | The ball enters a boost pad | 0.3 to 0.5 s | 1 | A short zippy whoosh with a rising pitch, clearly related to but **shorter and lighter** than `sfx_ball_boost` |
| `sfx_zone_sticky` | The ball enters foam | 0.3 to 0.5 s | 1, **PV** | A soft wet "squish". Slow and gooey |
| `sfx_zone_slippery` | The ball enters a puddle | 0.3 to 0.5 s | 1, **PV** | A short "slide" or squeak with a slight glissando. Light and slick |
| `sfx_zone_fan_loop` | The ball is inside a stream (fan) zone | 2 s, **Loop** | 1 | Soft airy water-flow, **stereo-free (mono)**, quiet. Meant to fade in and out under the ball |
| `sfx_ball_respawn` | The ball reappears at the start | 0.3 to 0.5 s | 1 | A small "bloop" or pop-in. Light |
| `sfx_table_tilt_loop` | The table is tilted. Volume and pitch follow the tilt amount | 3 s, **Loop** | 1 | A gentle wooden creak/groan, very soft, low-mid. Must not sound like the ball roll |
| `sfx_round_tick` | The last 10 seconds of a round, once per second | 0.1 s | 1 | A short soft "tick" |
| `sfx_round_tick_urgent` | The last 3 seconds, once per second | 0.12 s | 1 | A slightly higher, more insistent tick (same family as `sfx_round_tick`) |
| `sfx_round_start` | The round begins | 0.5 to 0.8 s | 1 | A short "go!" stinger: a bright ascending two- or three-note sting. Tonal |
| `sfx_round_swap` | The role-swap screen appears | 0.6 to 1.0 s | 1 | A playful "swap" swoosh with two quick whooshes crossing. Light |
| `sfx_match_win` | Match results with a winner | 2.0 to 3.0 s | 1 | A fanfare-style jingle, bigger than `sfx_round_win`. Tonal, C major |
| `sfx_match_draw` | Match results that are a draw | 1.2 to 1.8 s | 1 | A neutral, slightly puzzled "hm" stinger: not happy, not sad |
| `sfx_ui_denied` | An invalid action (e.g. choosing a cat the other player already picked) | 0.15 to 0.25 s | 1 | A soft low "bonk" or buzz. Clearly "no", but gentle |
| `sfx_cat_lockin` | A cat is locked in at Cat Select | 0.4 to 0.6 s | 1 | A cheerful "ta-da" pop with a small sparkle. More festive than `sfx_ui_confirm` |
| `sfx_ui_pause_open` | The pause menu opens | 0.2 to 0.3 s | 1 | A soft descending "whump" |
| `sfx_ui_pause_close` | The pause menu closes | 0.2 to 0.3 s | 1 | A soft ascending "pop", the mirror of `pause_open` |

### 4.3 Priority 3: later (optional)

- **Cat voices** (4 cats: Jahe, Kopi, Susu, Awan), two short sounds each: a **happy** meow and a **panic** meow. 0.4 to 0.8 s, mono, `sfx_cat_<id>_happy.wav` and `sfx_cat_<id>_panic.wav`. Cute, cartoon-style, not realistic. Each cat should be recognizably different (pitch and character), for example a deeper warm Jahe, a lively Kopi, a soft Susu, a cheerful Awan.
- **Wastafel (sink) level ambience:** `sfx_amb_drip_01..03` (single water drips, mono, 0.2 to 0.4 s, PV), `sfx_amb_bubble_01..03` (single soap-bubble pops, mono, 0.1 to 0.2 s, PV), and `sfx_amb_water_loop` (a quiet water bed, stereo, 6 s, Loop).
- `sfx_table_punish_end` (0.3 to 0.5 s): a short relief "pop" when a punishment ends.

### 4.4 Music (2 loops)

| File | Used for | Length | Notes |
|---|---|---|---|
| `mus_menu_loop` | Main menu, cat select, level select | 60 to 90 s, **Loop**, stereo | Relaxed, welcoming, playful. About 100 to 110 BPM. Marimba/ukulele/soft pizzicato with a light bass and gentle percussion |
| `mus_game_loop` | During rounds | 60 to 90 s, **Loop**, stereo | More energetic but still light. About 120 to 130 BPM. Same instrument family as the menu loop so they feel related. Tension from rhythm, not from darkness |

Music rules:
- **No vocals.** C major (or A minor), consistent with the tonal SFX.
- **Leave room for SFX:** keep the midrange (about 1 to 4 kHz) sparse and avoid sustained loud high-frequency content. The ball and table sounds live there.
- **Must loop seamlessly** with the ending flowing into the start.
- Optional bonus: a second version of the gameplay loop with more intensity (for the last 10 seconds of a round), same tempo, same key, same length, so Unity can crossfade.

---

## 5. Deliverables and acceptance

**Order of work**
1. **Priority 1** as one batch (all in section 4.1).
2. **Priority 2**, then the **music**.
3. **Priority 3** if time allows.

**Per batch, deliver**
- All WAV files named per section 3.5, in one folder, with the category sub-folders `ball`, `zone`, `table`, `round`, `match`, `ui`, `cat`, `amb`, `music`.
- A **manifest table**: file name, length (s), sample rate, peak (dBFS), loop yes/no, and variants.
- A single **audition WAV** that plays every sound of the batch back to back with a short gap, for quick review.

**Acceptance checklist (each file)**
- [ ] Format (WAV, 16-bit PCM, 44.1 kHz, mono except music and `amb_water_loop`).
- [ ] Peak between -3 and -1 dBFS, no clipping.
- [ ] Starts within 5 ms and ends cleanly (one-shots), or loops seamlessly (loops).
- [ ] Length within the table's range.
- [ ] Variants are clearly related but not identical (where required).
- [ ] Pitch-varied sounds still sound natural at ±10 %.
- [ ] Tonal sounds are in C major.
- [ ] Naming is correct and the manifest matches.
- [ ] Friendly and funny in tone, never harsh or scary.

---

## 6. What the team does in Unity (so you do not have to)

- Plays every sound as a 2D sound through an audio manager, with separate volume groups for SFX, UI, and music.
- Randomizes pitch (±10 %) for the sounds marked PV, picks a random variant, and ducks the music under loud SFX.
- Follows the ball's speed and the table's tilt to drive the volume and pitch of the rolling and tilt loops.
- Lowers the pitch of all sounds slightly during the slow-motion moment when a punishment starts.
- Hooks each sound to its game event. You only need to deliver the files.
