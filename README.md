# Brickmates

*Co-op brick breaker for two.*

An Android game in Unity 6. You and your mate each control a paddle, one at the bottom and one at the top, with the bricks in the middle. You share the lives, pass gifts to each other and build combos by hitting the ball in turns.

## Game (0.1.0)
- **Two paddles, shared lives**: drag to move, tap to serve. The team has 3 lives; a ball past either paddle costs one.
- **Gifts go to your mate**: broken bricks sometimes drop a gift that flies to the *other* player: wide paddle, sticky paddle, slow ball, multi ball, +1 life.
- **Combo**: hitting in turns (you, mate, you...) raises the multiplier up to x5; every 8 turns in a row gives a **super ball** that smashes through bricks for a few seconds.
- **Bricks**: normal, tough (2 hits, inner ring), steel (never breaks), twin pairs (linked by a line; hit both within 1.5 s).
- **50 levels** in 5 worlds (Starter Yard, Twin Town, Steel Works, Rush Hour, Grand Finale), built from patterns, mirror-symmetric so both players get the same chances. Every 10th level is a **boss** that moves sideways.
- **Online co-op** (two phones): one player creates a room and gets a 4-digit code, the other joins with it. The host runs the game and sends snapshots (20 per second); the joined phone sends its paddle position and taps and sees the field upside down, so its own paddle is at the bottom. Each player uses their own theme.
- **Play with Buddy**: a computer partner plays the top paddle.
- **13 themes**: Neon glow, Cute pastel, Pixel retro, Notebook doodle, Deep ocean, Candy shop, Lava cave, plus 6 **seasonal event themes** (Christmas, Orthodox Easter, Valentine's, Halloween, Chinese New Year, Summer) on the same dates as Highway Dodge's festivals. While an event is on, its theme is open to everyone; scoring 20,000 points during the event keeps it for good.

## Code
- `Scripts/Sim.cs` – the game (paddles, balls, bricks, gifts, combo, boss, computer partner). Paddle 0 bottom, paddle 1 top.
- `Scripts/Level.cs` – level patterns. `Scripts/Theme.cs` – the 13 themes. `Scripts/Festival.cs` – event dates and points.
- `Scripts/Game*.cs` – screens, input, drawing, online glue, screenshots. `Scripts/Draw.cs` + `Resources/Shape.shader` – every shape is one quad with a signed-distance shader (rounded boxes, hearts, eggs, stars, borders, glow, stripes).
- `Scripts/Net.cs` + `Mqtt.cs` – rooms on the Agora MQTT server (`boardgamesagk.duckdns.org:1884`), topics `bg/brickmates/r/<code>/info|c|h`.
- `Editor/BrickBuild.cs` – project setup and the CI build entry points.

## Builds
GitHub Actions (GameCI) builds the APK. Branch `preview` builds the APK and the screenshots as artifacts only (no release). A push to `main` publishes a GitHub Release and `hub/feed.json`.

Needs the repo secrets `UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD` (same as the other games), and optionally `ANDROID_KEYSTORE_BASE64` / `ANDROID_KEYSTORE_PASS` (alias `brickmates`) for a permanent signing key.

Fonts: Orbitron, Baloo 2, Press Start 2P, Patrick Hand, Fredoka, Lilita One, Bungee, Nunito, Pacifico, Creepster (SIL OFL); Chewy, Mountains of Christmas (Apache 2.0).
