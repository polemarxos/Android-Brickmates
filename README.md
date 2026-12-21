# Brickmates

*Co-op brick breaker for two.*

An Android game made in Unity 6. You and your mate each control a paddle, one at the bottom and one at the top, with the bricks in the middle. You share 3 lives, pass power-ups to each other and build combos by hitting the ball in turns. Play online on two phones, or with Buddy, a computer partner.

Get it from **Agora** (Games tab) or from the [latest release](https://github.com/polemarxos/Android-Brickmates/releases/latest). The game updates itself: when a new version is out it offers to download and install it.

## How it plays
- **Two paddles, shared lives.** Drag to move, tap to serve. The team always has 3 lives; a ball past either paddle costs one. Nothing can raise the number of lives.
- **Combo.** Hitting in turns (you, mate, you…) raises the multiplier up to x5; 8 turns in a row fire a **super ball** that smashes through bricks for a few seconds.
- **Bricks.** Normal; **tough** bricks that take 2, 3 or 4 hits (one light per hit left, cracks grow as you hit them); **steel** bricks with rivets that never break and don't count for clearing a level.
- **50 levels** in 5 worlds, mirror-symmetric so both players get the same chances. Every 10th level is a **boss**. Later levels have more and harder tough bricks.
- **Power-ups.** Broken bricks sometimes drop a power-up capsule (a symbol, no words) that flies to your *mate*: wide paddle, sticky paddle, slow ball, multi ball, laser paddle, fireball, bomb, shield, x2 points, aim guide, magnet (the ball bends toward your paddle and power-ups come to you), and a red-striped bad one, shrink. The ones you have show above your bar with a time bar.
- **Online co-op.** One player makes a room (public or private) and gets a 4-digit code; the other joins with the code, from the room list or with Quick Join. Each player sees their own paddle at the bottom, and each half of the field shows its owner's theme, with a glowing seam in the middle.
- **Play with Buddy.** A computer partner plays the top paddle.

## Look and feel
- Solid 3D-looking bricks with sides and long shadows, thick paddles, glossy balls, animated scenery per theme.
- Animations with sound: 3D shards when bricks break, wobble and flash on hits, impact sparks, steel clangs, paddle squash, bricks dropping in at the start of a level, a light wave when you clear it, bomb shockwaves, slow motion when the last ball is lost, laser muzzle flashes and scorch marks.
- No messages over the field while the ball is in play.

## Themes and rewards
- **19 themes** (Neon glow, Cute pastel, Pixel retro, Notebook doodle, Deep ocean, Candy shop, Lava cave, Sakura garden, Deep space, Jungle temple, Ice cave, Autumn forest, Toy blocks, and 6 seasonal ones) plus **5 slots for your own themes** (colours, brick and paddle styles, scenery, font).
- **Seasonal events**: Christmas (15 Dec – 8 Jan), Valentine's (7–15 Feb), Chinese New Year, Orthodox Easter (± 7 days), Summer (21 Jun – 31 Aug), Halloween (24 Oct – 1 Nov). While an event is on, its theme is free to use. Points scored during it fill a 15-step reward track: the theme to keep at 20,000 points, and 14 seasonal cosmetics.
- **Style shop**: trails, break effects, paddle skins, ball skins, titles and emotes, bought with gold or earned with awards and points milestones. Tap an item to try it on, tap again to buy.
- **28 awards**.

## Code
All in `Assets/Brickmates`:
- `Scripts/Sim.cs`: the game rules (paddles, balls, bricks, power-ups, combo, boss, computer partner). Paddle 0 bottom, paddle 1 top.
- `Scripts/Level.cs`: level patterns and brick toughness. `Theme.cs`: themes and the theme editor format. `Festival.cs`: event dates and the reward track. `Cosmetics.cs` + `Achievements`: shop items and awards.
- `Scripts/Game*.cs`: screens, input, drawing (`Game.Render.cs`), power-up icons (`Game.Icons.cs`), effects (`Game.Fx.cs`), online glue, in-game updates (`Game.Update.cs`), store screenshots (`Game.Shots.cs`).
- `Scripts/Draw.cs` + `Resources/Shape.shader`: every shape is one quad drawn with a signed-distance shader (rounded boxes, ellipses, hearts, eggs, stars, triangles; borders, glow, patterns, gloss), all in one mesh per frame.
- `Scripts/Sfx.cs`: all sounds are made in code.
- `Scripts/Net.cs` + `Mqtt.cs`: online rooms on the Agora MQTT server (`boardgamesagk.duckdns.org:1884`), topics `bg/brickmates/r/<code>/info|c|h`. The host runs the game and sends 20 snapshots a second; the joined phone sends its paddle and taps and blends corrections smoothly. Messages are sent from a background thread, and only the newest snapshot is kept if the network is slow.
- `Editor/BrickBuild.cs`: project setup and the CI build entry points. `Editor/BrickManifest.cs`: adds the install permission the updater needs.

## In-game updates
At start (and on the title screen, at most every 10 minutes) the game reads `hub/feed.json` on `main`. If its `versionCode` is higher than the installed one, it offers **Update now** / **Later**. Update now downloads the APK with Android's download manager (progress shown) and opens the installer; the first time, Android asks to allow installs from Brickmates. Online play stays closed until the update, so both phones always run the same rules. Without internet the game simply plays offline.

## Builds and releases
GitHub Actions (GameCI) builds everything:
- Branch **`preview`**: builds the APK and takes store screenshots (a Linux build that plays itself), both as artifacts only. Nothing is released.
- Branch **`main`**: also publishes a GitHub Release (`v<version>-build<run>`), writes `hub/feed.json` (used by the updater and by Agora) and commits the screenshots to `hub/shots/`.
- The version comes from `version.txt`; the version code is the run number. `changelog.json` holds the changes.

Repo secrets: `UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD`, and `ANDROID_KEYSTORE_BASE64` / `ANDROID_KEYSTORE_PASS` (alias `brickmates`) for the permanent signing key, so every update installs over the last one.

## Credits
Fonts: Orbitron, Baloo 2, Press Start 2P, Patrick Hand, Fredoka, Lilita One, Bungee, Nunito, Pacifico, Creepster (SIL Open Font License); Chewy, Mountains of Christmas (Apache License 2.0).
