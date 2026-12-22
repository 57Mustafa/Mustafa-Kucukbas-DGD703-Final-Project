# Scroll Matching

> A fast portrait puzzle where you chain matching items while the columns keep scrolling down.

Name: Mustafa Küçükbaş · Student No: 240404046 · GitHub: 57Mustafa  
Unity version: 6000.3.22f1  
Figma board: https://www.figma.com/design/jKE6NdS78TqXTqLp3REHep/ScrollMatching---DGD703-UI-Board?node-id=0-1  

## 1. Concept

Scroll Matching is a hyper-casual mobile match game for portrait phones. Items fall in six columns that never stop
scrolling. The player holds a finger on an item and drags across three or more matching neighbours to clear them.
Longer chains create power-ups (rocket, bomb, propeller, light ball). Every level has a goal (for example "collect 12
strawberries") and a limited number of moves.

## 2. Core Mechanic

- The player: holds and drags across 3+ matching items to chain and clear them, and taps boosters.
- Win when: all goals of the level are collected before the moves run out.
- Lose when: the moves reach 0 and the goals are not complete.

## 3. Controls

| Key / Input | Action |
|---------------|----------|
| Touch: hold + drag | Chain matching items |
| Tap booster slot | Use a booster (extra moves, rocket, bomb, light ball) |
| Tap pause button or press ESC | Pause the game |
| Mouse (editor) | Same as touch |

## 4. UI Vision

- **Feel:** playful, bouncy and candy-coloured. Every tap answers back (punch, sound), popups pop in like prizes.
- **Inspiration:**
  - Royal Match: gold-rimmed panels and big readable goals.
  - Candy Crush Saga: moves and goals in the top bar, pastel backgrounds.
  - Toon Blast: thick outlines and the hand pointer that shows the gesture.
  - Two Dots: drag a line through matching dots to chain them.
  - Candy Crush Soda Saga: round booster buttons along the bottom.
- **How the UI helps:** colour means role (green = go, blue = secondary, coral = leave). Moves and goals are always at
  the top, boosters always at the bottom, one big primary button per screen. Buttons are 640 × 180 on a 1080 wide
  canvas, placed in the lower half so the thumb reaches them.

## 5. Style Guide

| | |
|---|---|
| Font(s) | Lilita One (titles, buttons, numbers) · Nunito (body text, Figma board) |
| Colours | #6A45D5 (purple, panels) · #1C0B36 (ink, outlines) · #62D75B (green, Play) · #559EF6 (blue, Settings) · #F6804E (coral, Quit/Back) · #F3C255 (gold rims) |
| Button style | rounded (56 px), 9-sliced, vertical gradient, white shine strip, 8 px dark outline, hard drop shadow. States: Default / Pressed / Disabled |
| Reference resolution | 1080 × 1920 (portrait), Match = 1 (height) in Splash and Main Menu, 0.5 in Game |

The full style guide, tokens, components and contrast audit are in the Figma board.

## 6. Project Structure

```
Assets/
  Scenes/    Splash, MainMenu, Game
  Scripts/   UI scripts (ButtonPunch, TitleBreathe, PanelPop, BackgroundFitter, MainMenuController, SettingsController, MusicPlayer, SplashLoader)
             Core/ (helpers), Gameplay/ (board, items), Data/ (levels), Game/ (GameController, WorldView), UI/ (HudView, GameOverPanel)
  Art/UI/    UI_Button_*, UI_Panel_Popup, UI_Logo_Crown, UI_Background_*, UI_Bar_*, UI_Frame_*, UI_Pattern_Side
  Fonts/     ScrollDisplay.ttf, ScrollDisplaySDF (TMP font asset), ScrollDisplayOutline (material)
  Prefabs/   MenuButtonGreen, MenuButtonBlue, MenuButtonRed, SettingsPanel
  Resources/ Levels, Sprites (gems, boosters), Audio (game sounds), Fx (effect frames) - loaded by name from code
  Audio/     SFX_Click, SFX_Open, Music_MenuLoop
  Plugins/   Demigiant/DOTween (installed by DOTween, not moved)
```

- Scenes in Build order: 0 Splash · 1 MainMenu · 2 Game (Game runs the real match game with the HUD, Pause and Game Over screens)
- Naming: PascalCase, no spaces, no Turkish characters (e.g. `UI_Button_Green.png`, `ButtonPunch.cs`)

## 7. Screen List

| # | Screen | What's on it | Goes to | Status |
|---|------------------|------------|----------|----------|
| 1 | Splash | Logo, title, loading bar | Main Menu (auto) | Done |
| 2 | Main Menu | Title, progress line (level, stars, coins), Play, Levels, Settings, Quit | Game, Level Map, Settings | Done |
| 3 | Settings | Volume slider, music toggle, quality dropdown, Back | Main Menu / Pause | Done |
| 4 | Game HUD | Moves, goals, score, progress bar, Pause button | Pause, Game Over | Done |
| 5 | Pause | Resume, How to Play, Settings, Main Menu | Game, How to Play, Settings, Main Menu | Done |
| 6 | Game Over / Win | Result, stars, score, NEW BEST, coins, Next, Retry, Main Menu | Game, Main Menu | Done |
| 7 | Level Map | Every level with stars and best score, locked levels, Back | Game, Main Menu | Done |
| 8 | How to Play | Basic rule and the four power-ups, Got it | Game / Pause | Done |
| 9 | Power-up Tip | Shown once when a power-up is made for the first time | Game | Done |

Status: Planned / Wireframed / In Unity / Done

## 8. Juice List

| # | Where | Effect | Trigger | DOTween | Status |
|---|----------|---------|-----------|---------------|----------|
| 1 | All menu buttons | Sink + punch scale + click sound | Click | DOScale, DOPunchScale | Done |
| 2 | Title | Breathing | Always (loop) | DOScale + Yoyo | Done |
| 3 | PLAY button | Idle pulse | Always (loop) | DOScale + Yoyo | Done |
| 4 | Settings popup (open) | Scale in + fade + open sound | Panel opens | DOScale (OutBack), DOFade | Done |
| 5 | Splash name card | My name on black, fast fade away | Scene start | DOFade, DOScale, DOSizeDelta | Done |
| 5b | Splash logo | Flies in from the right, stretched, hits an invisible wall: squash, rebound, wobble, settle (squash and stretch) | After the name card | DOAnchorPos (InQuad), DOScale, DOLocalRotate | Done |
| 5c | Splash hit | Shock rings, dust, sparkles, glow and rays, screen shake, white flash, thud | Logo hits the wall | DOShakeAnchorPos, DOSizeDelta, DOFade, DOScale | Done |
| 5d | Splash logo and title | Logo grows, dips (anticipation), slides up; title pops in with squash and stretch | After the hit | DOScale (OutBack), DOAnchorPosY (InOutCubic) | Done |
| 6 | Splash bar | Slides in, fills with Loading text, then bar and logo punch | After the title | DOFillAmount, DOPunchScale | Done |
| 7 | Splash screen | Fade out, then Main Menu opens | Bar is full | DOFade (CanvasGroup) | Done |
| 8 | Settings popup (close) | Shrink + fade, faster than opening | Back pressed | DOScale (InBack), DOFade | Done |
| 9 | HUD numbers (moves, score, goal) | Punch, score counts up, bar fills | Items collected | DOPunchScale, DOTween.To, DOFillAmount | Done |
| 10 | Result stars | Pop in one by one, score counts up | Level complete | DOScale (OutBack), DOTween.To | Done |
| 11 | Pause / Game Over panels | Scale in + fade, faster close | Panel opens / closes | DOScale (OutBack / InBack), DOFade | Done |
| 12 | Board frame and lanes | Fade in + grow | Level starts | DOColor, DOScale (OutBack) | Done |
| 13 | Level hint banner | Pops in, shrinks away after the first chain | Level starts / first chain | DOScale (OutBack / InBack) | Done |
| 14 | Power-up tip icon | Pulses while the tip is open | Tip opens | DOScale + Yoyo | Done |

## 9. Playtest

(Filled in class on 17 December.)
- Tester:
- What confused them:
- What they liked:
- What I changed after the test:

## 10. AI Use

Claude Code was used for help with the general project, and ComfyUI was used to generate the visuals.

## 11. Credits & Licences

| Asset | Source | Licence |
|---|---|---|
| Lilita One (font) | Juan Montoreano, https://fonts.google.com/specimen/Lilita+One | SIL Open Font License 1.1 (`Assets/Fonts/OFL_LilitaOne.txt`) |
| Nunito (font, Figma board only) | Vernon Adams, https://fonts.google.com/specimen/Nunito | SIL Open Font License 1.1 |
| DOTween | Demigiant, https://dotween.demigiant.com | Free to use (DOTween licence) |
| Match engine, gem and booster art, game sounds and effect frames | Own game ScrollMatching (my own code and ComfyUI generated art) | Own work |
| UI art, background, logo, icons | Generated with ComfyUI + SDXL (Stability AI) | Own work, generated |
| Click / open sounds, menu music loop | Generated with a small Python script written for this project | Own work |
| Moodboard screenshots (Figma only, not in the game) | Official Google Play store screenshots of Royal Match, Candy Crush Saga, Candy Crush Soda Saga, Homescapes, Toon Blast, Two Dots | Property of their owners, used only as design references |
