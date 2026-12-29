# Flip Strike — Design Notes (Level 1)

## Design Idea & Sporty Theme
Flip Strike is designed as a **physical, high-energy sports arcade tabletop** experience played on a flat 1920×1080 screen viewed from ~1 metre away. Both screens share a single cohesive **athletic broadcast visual language** (inspired by modern stadium scoreboards — bright, energetic, competitive, appealing to both kids and adults, never childish):
- **Arena Water:** Electric aqua-to-deep-navy pool surface (`#053D7A` → `#24C2F5`) with dual-layer animated caustics and faint lane lines.
- **Unified Panels (Screen 1 & Screen 2):** Chamfered carbon-navy broadcast plates with subtle diagonal stadium stripes and luminous cyan rims ensure razor-sharp readability over animated water from 1 metre away.
- **Athletic Accents:** Electric orange (`#FF5414`) for action/target, championship gold (`#FFD42E`) for score/trophy, and turbo emerald (`#1AD66E`) for completed flips and the replay CTA.

## Clarity First & Tabletop Layout
- **Unobstructed Landing Zone:** The center playfield stays completely open so a real bottle landing never covers HUD information. All 5 required elements sit cleanly in the four corners with crisp top accent bars: `LEVEL 1 / 5` (top-left), `30s` countdown timer (top-right), 2 upright bottle flip slots + count (bottom-left), and running score (bottom-right).
- **High-Contrast Target:** A bold 310px concentric bullseye with a dark navy outer rim, drop shadow, and rotating gloss ring guarantees instant figure-ground separation from the animated water.
- **Visual Progress:** Two large upright water-bottle slot icons fill emerald green on each hit — reused consistently on both Screen 1 and Screen 2.

## Animation, Juice & Feedback (All Built in Unity)
- **Water & Living Arena:** Custom HLSL shader (`Assets/Shaders/FlipStrikeWater.shader`) renders dual-layer animated Voronoi caustics, faint arena lane lines, a sunlit sweep, subtle edge vignette, and up to **8 real-time expanding circular click/target ripples** (plus gentle floating wake ripples around the moving target).
- **Anticipation, Overshoot & Follow-Through:** Target hits trigger a squash-to-overshoot (`EaseOutBack`) punch, expanding gold impact ring, double shockwave rings, radial splash droplet burst, bright `+100` floating popup, bottle-slot pop, and smooth score roll-up (continuing smoothly through the winning celebration delay). Consecutive hits trigger a **Streak bonus popup** (`STREAK x2!`).
- **Miss Feedback:** A lighter aqua splash ripple, small droplet burst, `"MISS"` popup, and brief micro-shake (0.16s) give immediate clarity without slowing down play.
- **Timer Warning:** Below 10 seconds, the timer shifts to alert crimson (`#FF3B4E`), pulses each second, turns its accent bar red, and plays a crisp tick.
- **Level Complete (Both Endings & Full 5-Level Progression):** Designed with the exact same broadcast panel system as Screen 1, featuring a metallic golden champion trophy (`UI_TrophyCup.png`) + rotating stadium rays, slanted orange banner, emerald/amber status strip, consistent dynamic bottle flip slots (`2`–`6`), animated time bonus roll-up (`+10 pts/sec`, `0` on timeout), glowing **Levels 1–5 progress path**, next-level info bar, a **single-pass** `GET READY! → 3 → 2 → 1` cue, and a chamfered 3D emerald CTA button (`LEVEL 2 [ SPACE ]` / `RETRY LEVEL` / `PLAY AGAIN`). Includes exact PDF difficulty scaling for Levels 1–5 (with an Inspector toggle `level1OnlyMode` if locking strictly to Level 1 review).

## Bonus Features Included
- Real-time multi-ripple custom water shader with caustics
- Streak / combo popup feedback (`STREAK x2!`)
- Procedural WebGL-safe SFX synthesized via `AudioClip.Create` (`ProceduralAudio.cs`)

## Fonts Used (Free / SIL Open Font License)
- **Russo One** (Google Fonts, SIL OFL) — heroic sporty display numbers, popups, and headers.
- **Barlow Condensed ExtraBold & Bold** (Google Fonts, SIL OFL) — crisp high-contrast athletic labels, stats, and level progress pills.
- **Liberation Sans SDF** (Unity TextMeshPro Essential Resources, SIL OFL) — fallback font.

## AI Tools Disclosure
In line with the assignment guidelines, AI assistance was used for project scaffolding, writing/refining C# gameplay and UI scripts, drafting the custom HLSL water shader and procedural sprite generator (`FlipStrikeBuilder.cs`), generating the golden champion trophy cup icon (`Assets/Art/UI_TrophyCup.png`), downloading open-license Google Fonts, and preparing documentation. All runtime animations, easing curves, shader motion, sunburst rotation, confetti/ripple bursts, prefabs, and UI layouts are executed natively inside Unity `6000.3.9f1` (zero paid Asset Store packs, UI kits, GIFs, Lottie, or pre-animated videos).
