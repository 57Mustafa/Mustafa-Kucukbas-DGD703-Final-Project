# Scroll Matching

> A fast portrait puzzle where you chain matching items while the columns keep scrolling down.

Name: Mustafa Küçükbaş · Student No: 240404046 · GitHub: 57Mustafa  
Unity version: 6000.3.22f1  
Figma board: https://www.figma.com/design/jKE6NdS78TqXTqLp3REHep/ScrollMatching---DGD703-UI-Board?node-id=0-1  
Gameplay video: `Video/Mustafa-Kucukbas-Gameplay.mp4`  
Trailer: `Video/Mustafa-Kucukbas-Trailer.mp4`  

## 1. Concept

Scroll Matching is a hyper-casual mobile match game for portrait phones. Items fall in six columns that never stop
scrolling. The player holds a finger on an item and drags across three or more matching neighbours to clear them.
Longer chains create power-ups (rocket, bomb, propeller, light ball). Every level has a goal (for example "collect 12
strawberries") and a limited number of moves.

## 2. Core Mechanic

- The player: holds and drags across 3+ matching items to chain and clear them, and taps boosters.
- Win when: all goals of the level are complete before the moves (or the seconds, on timed levels) run out.
- Lose when: the moves or the time reach 0 and the goals are not complete. The player can pay coins for 5 more moves, or lose a life.

## 3. Controls

| Key / Input | Action |
|---------------|----------|
| Touch: hold + drag | Chain matching items |
| Tap a booster on the level card | Start the level with +5 moves, a rocket, a bomb or a light ball |
| Tap a booster under the board | Hammer, cannon, freeze, slot spin or rewind (hammer and cannon: then tap the board) |
| Tap a power-up on the board | Set it off |
| Tap the gear or press ESC (back on a phone) | Pause the game; ESC also closes the open card, goes back to Home, and on Home asks before quitting |
| Tap outside a card | Close it (cards with a reward or a decision stay open) |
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
  the top, boosters always at the bottom, one big primary button per screen. Main buttons are 640 × 180 on a
  1080 wide canvas, placed in the lower half so the thumb reaches them.

## 5. Style Guide

| | |
|---|---|
| Font(s) | Lilita One (titles, buttons, numbers) · Nunito (body text, Figma board) |
| Colours | #6A45D5 (purple, panels) · #1C0B36 (ink, outlines) · #62D75B (green, Play) · #559EF6 (blue, Settings) · #F6804E (coral, Quit/Back) · #F3C255 (gold rims) |
| Button style | rounded (56 px), 9-sliced, vertical gradient, white shine strip, 8 px dark outline, hard drop shadow. States: Default / Pressed (darker, 90-92 % size) / Disabled (faded) |
| Button roles | green = go: Play, Next, Claim, Got it (one per screen) · blue = secondary: Settings, Restart, Try Again · coral = leave or close: Back, Close, Home, Main Menu, Quit |
| Button sizes | main 640 × 180 · secondary 580 × 150 · close 440 × 150 |
| Titles | every panel and card title is gold with a dark outline |
| Reference resolution | 1080 × 1920 (portrait), Scale With Screen Size, Expand: nothing is cut off on taller phones (9:19.5, 9:21) or wider screens |

Comfort options: BIG TEXT enlarges the labels by up to 25 % inside their boxes, LESS SHAKE & FLASH and CALM SCROLL
reduce motion, and every text is available in English and Turkish.

The full style guide, tokens, components and contrast audit are in the Figma board.

## 6. Project Structure

```
Assets/
  Scenes/    Splash, MainMenu, Game
  Scripts/   Shared UI scripts (ButtonPunch, PanelPop, ToggleKnob, BackgroundFitter, PortraitViewport, SettingsController, MusicPlayer, SplashLoader), one class per script
             Core/ (effects, sounds, texts), Data/ (levels, save file), Meta/ (coins, lives, quests, season, awards, gifts, boosters)
             Gameplay/ (board, items, rewind), Game/ (GameController, WorldView, LevelRequest)
             UI/ (LevelHud, ToolBar, TopBar, BottomNav, Popup), UI/Popups/ (one script per card), UI/Screens/ (MenuHub and the five menu pages)
  Art/UI/    UI_Button_*, UI_Panel_Popup, UI_Logo_Crown, UI_Background_*, UI_Bar_*, UI_Icon_*, UI_Mascot_* (Sevo: Happy, Cheer, Sad), UI_Nav_*, UI_Avatar_*, UI_Booster_*, UI_Region_*, UI_Shape_*
  Art/Game/  Board art: Item*, Power*, crates, ice, ink, BoardBackground*
  Art/Fx/    Frames of the particle effects
  Fonts/     ScrollDisplay.ttf, ScrollDisplaySDF (TMP font asset), ScrollDisplayOutline (material)
  Prefabs/   MenuButtonGreen, MenuButtonBlue, MenuButtonRed, SettingsPanel
  Resources/ Levels (LevelData.json) and the DOTween settings
  Audio/     SFX_* (game and menu sounds), Music_MenuLoop, Music_GameLoop, Licences_Audio.txt (where every sound comes from)
  Plugins/   Demigiant/DOTween (installed by DOTween, not moved)
Video/       Mustafa-Kucukbas-Gameplay.mp4 (gameplay video) and Mustafa-Kucukbas-Trailer.mp4 (one-minute trailer), outside Assets
```

- Scenes in Build order: 0 Splash · 1 MainMenu · 2 Game (Main Menu has the five pages and their cards, Game has the board, the HUD and the pause, win and lose screens)
- Pictures and sounds that code loads by name are in a `Resources` folder inside Art and Audio (Unity finds every folder with this name)
- Naming: PascalCase, no spaces, no Turkish characters (e.g. `UI_Button_Green.png`, `ButtonPunch.cs`)

## 7. Screen List

| # | Screen | What's on it | Goes to | Status |
|---|------------------|------------|----------|----------|
| 1 | Splash | Logo, title, loading bar | Main Menu (auto) | Done |
| 2 | Main Menu: Home | Level map with ten regions, stars, coins and lives, Play, Settings, Quit, Daily, Lucky, bottom menu | Level Card, Daily Gift, Lucky Slot, Lives, Settings, other tabs | Done |
| 3 | Main Menu: Shop | Start boosters, in-game boosters, packs and lives with a short explanation; prices that are too high turn red | Other tabs | Done |
| 4 | Main Menu: Events | Daily quests and the season track | Other tabs | Done |
| 5 | Main Menu: Profile | Picture, name, statistics | Other tabs | Done |
| 6 | Main Menu: Awards | Achievements with coin rewards | Other tabs | Done |
| 7 | Level Card | Goals, moves, best stars, start boosters, Play | Game, Main Menu | Done |
| 8 | Daily Gift | Seven day calendar, chest | Main Menu | Done |
| 9 | Lucky Slot | One free spin a day, with a prize table that shows what every match pays | Main Menu | Done |
| 10 | Lives | Lives left, time to the next life, refill with coins | Main Menu | Done |
| 11 | Settings | Volume slider, music toggle, quality dropdown, More Options, Back, Quit (only when opened from the Main Menu) | Main Menu / Pause, Options, closes the game | Done |
| 12 | Options | Vibration, calm scroll, less shake and flash, low power, big text, language, credits | Settings, Credits | Done |
| 13 | Game HUD | Level, moves or seconds, goal chips, score, five boosters, pause gear | Pause, Win, Lose | Done |
| 14 | Pause | Resume, Restart, How to Play, Settings, Main Menu | Game, How to Play, Settings, Main Menu | Done |
| 15 | Win | Stars, score, coins, bonus chest, Next, Restart, Home | Level Card, Game, Main Menu | Done |
| 16 | Lose | Score, what is still needed, +5 moves for coins, Try Again, Home | Game, Main Menu | Done |
| 17 | How to Play | Basic rule and the four power-ups, Got it | Game / Pause | Done |
| 18 | Explanation Cards | Shown once, before the level starts, for every new booster, obstacle, goal and level type, with a picture of what to do; the board waits until they are closed. A power-up tip opens the first time each power-up is made | Game | Done |
| 19 | Confirm | Asks before a life or coins are spent and before quitting | The card or screen behind it | Done |
| 20 | Credits | Game, sound, font, art and engine credits | Options | Done |

Status: Planned / Wireframed / In Unity / Done

## 8. Juice List

| # | Where | Effect | Trigger | DOTween | Status |
|---|----------|---------|-----------|---------------|----------|
| 1 | All buttons (menu, cards, boosters, level map) | Sink + punch scale + click sound | Click | DOScale, DOPunchScale | Done |
| 2 | Bottom menu | The chosen icon grows, its glow fades in, pages slide in | Tab changes | DOScale, DOFade, DOAnchorPos | Done |
| 3 | PLAY button | Light streak sweeps over it | Always (every few seconds) | - (script) | Done |
| 4 | Settings popup (open) | Scale in + fade + open sound | Panel opens | DOScale (OutBack), DOFade | Done |
| 5 | Splash name card | My name on black, fast fade away | Scene start | DOFade, DOScale, DOSizeDelta | Done |
| 5b | Splash logo | Flies in from the right, stretched, hits an invisible wall: squash, rebound, wobble, settle (squash and stretch) | After the name card | DOAnchorPos (InQuad), DOScale, DOLocalRotate | Done |
| 5c | Splash hit | Shock rings, dust, sparkles, glow and rays, screen shake, white flash, thud | Logo hits the wall | DOShakeAnchorPos, DOSizeDelta, DOFade, DOScale | Done |
| 5d | Splash logo and title | Logo grows, dips (anticipation), slides up; title pops in with squash and stretch | After the hit | DOScale (OutBack), DOAnchorPosY (InOutCubic) | Done |
| 6 | Splash bar | Slides in, fills with Loading text, then bar and logo punch | After the title | DOFillAmount, DOPunchScale | Done |
| 7 | Splash screen | Fade out, then Main Menu opens | Bar is full | DOFade (CanvasGroup) | Done |
| 8 | Settings popup (close) | Shrink + fade, faster than opening | Back pressed or a tap outside | DOScale (InBack), DOFade | Done |
| 9 | Goal chips | Collected items fly to the chip on a curve, the chip punches, a tick pops in | Items collected | DOTween.To, DOScale (OutElastic) | Done |
| 10 | Win card | Stars land one by one, score counts up, coins fly to the wallet | Level complete | - (coroutine) | Done |
| 11 | All cards | Pop in + fade, faster close | Card opens / closes | DOScale, DOAnchorPosY, DOFade | Done |
| 11b | Pause panel | Scale in + fade, faster close | Panel opens / closes | DOScale (OutBack / InBack), DOFade | Done |
| 12 | Board frame and lanes | Fade in + grow | Level starts | DOColor, DOScale (OutBack) | Done |
| 13 | Level hint banner | Pops in, shrinks away after the first chain | First level, choosing a target for a booster | DOScale (OutBack / InBack) | Done |
| 14 | Power-up tip icon | Pulses while the tip is open | Tip opens | DOScale + Yoyo | Done |
| 15 | Combo text | Swings in, grows with the combo | Quick chains in a row | DOScale (OutBack), DOLocalRotate | Done |
| 16 | Praise and points text | Pops in, floats up, fades | Long chain, power-up, bonus move | DOScale, DOAnchorPosY, DOFade | Done |
| 17 | Rewind booster | Blue tint, clock spins backwards | Rewind used | DOFade, DOLocalRotate, DOScale | Done |
| 18 | Level banner | Slides in with the goals and slides out | Level starts | DOAnchorPosX | Done |
| 19 | Refused button | Shakes from side to side | Not enough coins | DOShakeAnchorPos | Done |
| 20 | Scene change | Short dark fade out and in, the music fades with it | Level opens / back to the menu | DOFade (CanvasGroup, AudioSource) | Done |
| 21 | Music | Steps back while the win or lose melody plays | Level won / lost | DOFade (AudioSource) | Done |
| 22 | Volume number | Follows the slider, a soft tick at every 10 % | Slider moves | - | Done |
| 23 | Daily and Lucky buttons | Rock from side to side | A free gift is waiting | - (script) | Done |
| 24 | Settings switch | The knob slides over with a small overshoot | Music on / off | DOAnchorPosX (OutBack) | Done |
| 25 | Message pill | Pops in, floats up, fades | Bought, not enough coins | DOScale (OutBack), DOAnchorPosY, DOFade | Done |
| 26 | Win bonus | Power-ups left on the board go off for free, then the leftover moves blast faster and faster | Level won | DOTween (points text), script | Done |
| 27 | Explanation card | The picture row pops in piece by piece; afterwards the new booster glows and rocks in the bar | Something new on a level | DOScale (OutBack) | Done |

## 9. Playtest

**Tester: Doruk**
- What confused them: did not like the start menu of last week, and missed a shop.
- What I changed after the test: the start menu was replaced by a level map with a bottom menu (Shop, Events, Home, Profile, Awards). The Shop sells boosters, packs and lives for coins and explains every item in one line.

**Tester: Cemal**
- What confused them: did not like the music.
- What I changed after the test: the music and the sounds that were generated with code are gone. The menu and the game now have their own music and all effects come from free recordings (see Credits). The music fades in and out and steps back while the win melody plays.

**Feedback from the instructor: Zeynep**
- What did not look right: the green part of the volume slider and the music switch in Settings had a grey strip on it.
- What I changed: the strip was see-through, so the dark bar behind it showed. I drew the green fill again without it. The volume is now also shown as a number, and the slider ticks while it moves.

## 10. AI Use

Claude Code was used for help with the general project, and ComfyUI was used to generate the visuals.
The character Sevo (the candy magician) and the app icon were generated with ChatGPT.

## 11. Credits & Licences

| Asset | Source | Licence |
|---|---|---|
| Lilita One (font) | Juan Montoreano, https://fonts.google.com/specimen/Lilita+One | SIL Open Font License 1.1 (`Assets/Fonts/OFL_LilitaOne.txt`) |
| Nunito (font, Figma board only) | Vernon Adams, https://fonts.google.com/specimen/Nunito | SIL Open Font License 1.1 |
| DOTween | Demigiant, https://dotween.demigiant.com | Free to use (DOTween licence) |
| Match engine, gem and booster art, effect frames | Own game ScrollMatching (my own code and ComfyUI generated art) | Own work |
| UI art, background, logo, icons | Generated with ComfyUI + SDXL (Stability AI) | Own work, generated |
| Sevo (three poses), app icon | Generated with ChatGPT (OpenAI) | Own work, generated |
| Menu and game music | "Cozy Puzzle Title" and "Cozy Puzzle In-Game 1" by MintoDog, [link 1](https://opengameart.org/content/cozy-puzzle-title), [link 2](https://opengameart.org/content/cozy-puzzle-in-game-1) | CC0 1.0 |
| Win and lose melodies, coins, chip sounds | Kenney, https://www.kenney.nl | CC0 1.0 |
| Click, switch, pop, ice, crate, bomb, rocket and air sounds | rubberduck, https://opengameart.org/content/100-cc0-sfx, [part 2](https://opengameart.org/content/100-cc0-sfx-2), [fireworks](https://opengameart.org/content/25-cc0-bang-firework-sfx) | CC0 1.0 |
| Swish when a chain is released | artisticdude, https://opengameart.org/content/swishes-sound-pack | CC0 1.0 |
| Marimba and glockenspiel notes (chain notes, menu open and close, confirm) | Versilian Community Sample Library, https://github.com/sgossner/VCSL | CC0 1.0 |
| Moodboard screenshots (Figma only, not in the game) | Official Google Play store screenshots of Royal Match, Candy Crush Saga, Candy Crush Soda Saga, Homescapes, Toon Blast, Two Dots | Property of their owners, used only as design references |
