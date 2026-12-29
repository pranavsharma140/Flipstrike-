# Flip Strike — Final Submission Package

## 1. Submission Details Table (Copy into `FlipStrike_YourName.pdf`)

| Field | Your answer |
| :--- | :--- |
| Full name | *(Enter your full name)* |
| Phone / email | *(Enter your phone / email)* |
| GitHub project link | *(Paste public GitHub repo link)* |
| Live hosted link (WebGL) | *(Paste Unity Play / itch.io / GitHub Pages link)* |
| Unity version used | `6000.3.9f1` |

- **Upload PDF here:** `https://forms.gle/HyQDRBe5dju48YFp7`
- **File name format:** `FlipStrike_YourName.pdf`
- **Check before submitting:** Open every link in an **Incognito / Private Chrome window** (no login or access request allowed!).

---

## 2. Updated Half-Page Design Notes (Copy to the end of your PDF)

### Design Idea & Sporty Theme
Flip Strike is designed as a **physical, high-energy sports arcade tabletop** experience played on a flat 1920×1080 screen viewed from ~1 metre away. Both screens share a single cohesive **athletic broadcast visual language** (inspired by modern stadium scoreboards — bright, energetic, competitive, appealing to both kids and adults, never childish):
- **Arena Water:** Electric aqua-to-deep-navy pool surface (`#053D7A` → `#24C2F5`) with dual-layer animated caustics and faint lane lines.
- **Unified Panels (Screen 1 & Screen 2):** Chamfered carbon-navy broadcast plates with subtle diagonal stadium stripes and luminous cyan rims ensure razor-sharp readability over animated water from 1 metre away.
- **Athletic Accents:** Electric orange (`#FF5414`) for action/target, championship gold (`#FFD42E`) for score/trophy, and turbo emerald (`#1AD66E`) for completed flips and the replay CTA.

### Clarity First & Tabletop Layout
- **Unobstructed Landing Zone:** The center playfield stays completely open so a real bottle landing never covers HUD information. All 5 required elements sit cleanly in the four corners with crisp top accent bars: `LEVEL 1 / 5` (top-left), `30s` countdown timer (top-right), 2 upright bottle flip slots + count (bottom-left), and running score (bottom-right).
- **High-Contrast Target:** A bold 310px concentric bullseye with a dark navy outer rim, drop shadow, and rotating gloss ring guarantees instant figure-ground separation from the animated water.
- **Visual Progress:** Large upright water-bottle slot icons fill emerald green on each hit — reused consistently on both Screen 1 and Screen 2.

### Animation, Juice & Feedback (All Built in Unity)
- **Water & Living Arena:** Custom HLSL shader (`Assets/Shaders/FlipStrikeWater.shader`) renders dual-layer animated Voronoi caustics, faint arena lane lines, a sunlit sweep, subtle edge vignette, and up to **8 real-time expanding circular click/target ripples** (plus gentle floating wake ripples around the moving target).
- **Anticipation, Overshoot & Follow-Through:** Target hits trigger a squash-to-overshoot (`EaseOutBack`) punch, expanding gold impact ring, double shockwave rings, radial splash droplet burst, bright `+100` floating popup with white border & soft navy shadow, bottle-slot pop, and smooth score roll-up. Consecutive hits trigger a **Streak visual popup** (`STREAK x2!`).
- **Miss Feedback:** A lighter aqua splash ripple, small droplet burst, `"MISS"` popup (deep navy outline), and brief micro-shake (0.16s) give immediate clarity without slowing down play.
- **Timer Warning:** Below 10 seconds, the timer shifts to alert crimson (`#FF3B4E`), turns its accent bar red, pulses each second, and plays a crisp tick.
- **Level Complete (Both Endings):** Shares the exact same broadcast panel system as Screen 1, featuring a metallic golden champion trophy (`UI_TrophyCup.png`) + rotating stadium rays, slanted orange banner, emerald/amber status strip, consistent bottle flip slots, animated time bonus roll-up (`+10 pts/sec`, `0` on timeout), glowing **Levels 1–5 progress path**, next-level info bar, single-pass `GET READY! → 3 → 2 → 1` cue, and a chamfered 3D emerald CTA button.

### Bonus Features Included
- Real-time multi-ripple custom water shader with caustics
- Streak / combo visual popup feedback (`STREAK x2!`)
- Procedural WebGL-safe SFX synthesized via `AudioClip.Create` (`ProceduralAudio.cs`)

### Fonts Used (Free / SIL Open Font License)
- **Russo One** (Google Fonts, SIL OFL) — sporty display numbers, popups, and headers.
- **Barlow Condensed ExtraBold & Bold** (Google Fonts, SIL OFL) — athletic labels, stats, and level progress pills.
- **Liberation Sans SDF** (Unity TextMeshPro Essential Resources, SIL OFL) — fallback font.

### AI Tools Disclosure
AI assistance was used for project scaffolding, writing/refining C# gameplay and UI scripts, drafting the custom HLSL water shader and procedural sprite generator (`FlipStrikeBuilder.cs`), generating the golden champion trophy cup icon (`Assets/Art/UI_TrophyCup.png`), downloading open-license Google Fonts, and preparing documentation. All runtime animations, easing curves, shader motion, sunburst rotation, confetti/ripple bursts, prefabs, and UI layouts are executed natively inside Unity `6000.3.9f1` (zero paid Asset Store packs, UI kits, GIFs, Lottie, or pre-animated videos).

---

## 3. Last 4 Quick Actions Before Submitting (~15 min)
1. **Rebuild WebGL:** In Unity, click **`FlipStrike → 2. Build WebGL (1920x1080)`** *(note: tick `Level 1 Only Mode` on `GameManager` Inspector first if you want the live link locked strictly to Level 1 per the task brief; keep it off to show all 5 playable levels)*.
2. **Push to Public GitHub:** Push `C:\Users\prana\.gemini\antigravity\scratch\FlipStrike` (`.gitignore` already excludes `Library/`, `Temp/`, `Obj/`, `Logs/`, and `Builds/`).
3. **Host Live Link (free):** Zip `Builds/WebGL/` and upload to **Unity Play** (recommended) or **itch.io** (HTML, `1920×1080`, Fullscreen ON). Test in **Incognito Chrome**!
4. **Record 1080p Video (1–2 min):** Press **`Win + Alt + R`** (Xbox Game Bar) or use **OBS Studio**:
   - `0–10s`: Moving target on animated water (`1920×1080`)
   - `10–25s`: 1 **Miss** + 2 **Correct Flips** (`+100`, `STREAK x2!`, white border, bottle slots filling)
   - `25–45s`: **Win Ending (`2 / 2`)** with time bonus roll-up, Trophy, roadmap, `GET READY! → 3 → 2 → 1`
   - `45–90s`: **`Space`** to play again → wait 30s → **Time Up Ending (`0 / 2`, bonus `0`)**
   - Upload to **Google Drive** (*Anyone with the link can view*) or **YouTube (Unlisted)**.
