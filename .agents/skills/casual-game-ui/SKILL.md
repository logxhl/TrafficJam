---
name: casual-game-ui
description: Mobile casual game UI/UX design and Unity uGUI polish guidelines distilled from top shipped casual titles and public GitHub game UI skills (anchor-first visual hierarchy, 3D glossy 9-slice buttons, high-contrast typography, safe areas, and DOTween tactile juice). Use when creating or upgrading any menu, HUD, button, bar, or popup in TrafficJam.
---

# Mobile Casual Game UI & Polish Guidelines (TrafficJam)

## 0. Mandatory Preview-Before-Apply Gate
- **Always render an overview mockup/preview image first** (showing the full target screen or popup layout, proportions, colors, icons, and typography) and present it to the user for approval **before** modifying any Unity scene, prefab, sprite, or UI script in the game.
- Only apply the changes into Unity scenes/prefabs/scripts **after** the user explicitly approves the preview (or requests adjustments and approves the revised preview).

## 1. Visual Hierarchy & Color System (60 / 30 / 10)
- **60% Environment / Canvas:** Let the coastal artwork or gameplay board breathe. Avoid dark opaque boxes covering bright backgrounds.
- **30% Structural Chrome:** Harmonious, bright coastal palette (vivid sky-blue/cyan pills, coastal teal bottom dock, crisp white/pastel lavender popup cards).
- **10% High-Saturation CTA Accents:**
  - **Primary CTA (`PLAY`, `CLAIM`, `CONTINUE`):** Vibrant glossy lime-emerald green (`#2EE64B` → `#0EB838`) with crisp white outer rim, top specular sheen, and 3D bottom bevel.
  - **Secondary / Reward CTA (`DAILY GIFT`, `REWARD`):** Vibrant sunny amber-gold / warm coral-orange (`#FFC928` → `#FF8A00`) that pops cleanly against teal/blue backgrounds.
  - **Top HUD Pills (`Profile`, `Wallet`):** Bright glossy ocean-sky blue (`#29B6F6` → `#0288D1`) with subtle inner white gloss and dark navy outer outline.

## 2. 3D Glossy Button Anatomy (No Flat Rectangles)
Every casual button or pill must have **4 depth layers** baked into its 9-slice sprite:
1. **Drop shadow / outer rim:** Clean dark colored border (never pure muddy gray) plus optional crisp white outer ring for primary CTAs.
2. **Vibrant vertical gradient fill:** Brighter saturated top, slightly richer deeper tone toward bottom.
3. **Top specular gloss:** Soft curved white sheen across the upper 35% to give a candy/toy-like 3D surface.
4. **3D bottom lip (bevel):** Darker saturated lip along the bottom 12–16% so the button looks physically pressable.

## 3. Distortion-Free 9-Slice Rules
- Never reuse an ultra-wide sprite with huge borders on a narrow button — it pinches corners into diamond shapes.
- Keep 9-slice sprites compact (`256x128` for buttons/pills, `256x256` for panels/tabs) with tight borders (`<= 45%` of sprite width/height).
- Tune `Pixels Per Unit Multiplier` so `(leftBorder + rightBorder) / ppuMult` is always `< 65%` of the smallest target button width across `1536x2048` (3:4) and `1080x1920` (9:16).

## 4. Casual Typography & Legibility
- **Bold display weights** (`FontStyle.Bold`) for all buttons, counters, and titles.
- **High-contrast white text** on saturated buttons with a **clean dark-tinted `Outline`** matched to the button hue (dark forest green on green, dark warm brown on gold, deep navy on blue).
- **Avoid muddy outlines on small text:** Keep `Outline` distance proportional to font size (`~1.5px` for 22–28pt, `~2.2px` for 32–44pt, `~3.0px` for 60pt+ titles). Never use a thick brown outline on a pastel background.
- **Clear CTA hierarchy:** On two-line CTAs (e.g. `PLAY` + `LEVEL 1`), use crisp contrast in size and weight (`PLAY` smaller uppercase caption above large bold `LEVEL 1`).

## 5. Tactile Button Juice (DOTween)
- Attach `UIButtonJuice` to primary interactive buttons:
  - **PointerDown:** Quick squish (`scale 0.94`, `0.08s`, `Ease.OutQuad`).
  - **PointerUp / Click:** Spring back (`scale 1.0`, `0.22s`, `Ease.OutBack`).
- Always kill owned tweens in `OnDisable` / `OnDestroy` and respect `Button.interactable`.

## 6. Mobile Ergonomics & Performance
- Keep primary CTAs inside the lower thumb zone, cleanly spaced above the bottom navigation bar.
- Disable `Raycast Target` on all decorative icons, shadows, badges, and text labels.
- Preserve `Safe Area` anchoring and test both `3:4` (`1536x2048`) and `9:16` (`1080x1920`).
