# Ghost Express

A portrait puzzle game for mobile. Tap a house to send its front row of four ghosts around a clockwise railway. They get off at the first house that can take them. Bring all eight of a color together to light that house.

Built with **Unity 6000.0.68f1**, URP 2D, uGUI and the Input System.

## Play

1. Open the project in Unity 6000.0.68f1.
2. Open `Assets/GhostExpress/Scenes/GhostExpress.unity` and press Play. Level 1 starts straight away.
3. Use a portrait Game view, such as 1080 x 1920.

If anything generated is missing, run **Tools > Ghost Express > Setup Project**. It is safe to repeat and only fills gaps.

**Controls:** tap or click anywhere on a house. The buttons at the top pause and restart. There is no dragging, timer or move limit.

## Rules in brief

- A house holds two rows. Only the row nearest its doorway can leave.
- The railway holds 16 ghosts, or four groups. A group moves one of 16 steps every 300 ms.
- An empty house takes any group. A house with one row takes only that color. The first house that can take a group gets it, even if a better match is farther on.
- Two matching rows complete a house for good.
- **Resonance Lock (level 3):** the middle house is sealed. Red and blue must each ride past it once, in either order, before all of that color settles.
- You lose if a needed color settles before lighting its crystal, or if nothing can move or settle for a full lap.

## Change a level

Levels are JSON files in `Assets/GhostExpress/Resources/GhostExpress/Levels`. Edit and save one. No code changes are needed, and if the game is running it restarts that level at once. Add a file with a new `id` to add a level.

| Field | Meaning |
|---|---|
| `houses[].rows` | Back to front. `R` `Y` `B` `G`, each letter is four ghosts |
| `houses[].port` | Stop on the railway, 0 to 15 clockwise |
| `houses[].at`, `door` | Tray center and doorway, as fractions of the board from the top left |
| `path` | `roundedRect` or `circle`, with bounds and corner radius |
| `tickMs`, `railCapacity`, `difficulty` | Speed, capacity and label |
| `lock` | Optional sealed house and the colors it needs |
| `tutorial`, `decor` | Optional hint text, suggested taps and scenery |
| `solution` | One winning route, replayed on every save to prove the level can be won |

Mistakes such as a duplicate port or a missing row are reported in the Console with the reason.

## Replace the art

Copy finished PNGs into `Assets/GhostExpress/Art/Final`, using the names in `Assets/GhostExpress/Art/ArtContract.md`. They import and appear automatically, and missing files keep their placeholders. **Tools > Ghost Express > Refresh Art** does the same on demand.

## Tests

Open **Window > General > Test Runner**.

- **EditMode:** the rules, the design document's routes, level data and the art contract.
- **PlayMode:** opens the real scene and plays all three levels through pointer raycasts. Also covers pause, restart, the loss screen and both screen shapes.

## Build for Android

The scene is already first in the build list and the game is locked to portrait. Choose Android in **File > Build Profiles**, then Build. The application identifier is still Unity's default, so set your own before sharing a build.

## Code layout

| Folder in `Assets/GhostExpress` | Contents |
|---|---|
| `Domain` | All rules in plain C#, with no Unity references. `Simulation.cs` is the core |
| `Runtime` | Level loading, input, drawing, effects and generated sound |
| `Editor` | Setup, art import, level checks, placeholders and screenshots |
| `Tests` | EditMode and PlayMode tests |

## Differences from the design document

- The level tables win over the mid-play images, as the document says. The images show different starting positions.
- Houses sit slightly off the listed anchors (for example 0.198 instead of 0.18 down) so that nothing overlaps.
- Doorways are offset from the middle of some houses. This lines each one up with its stop. Port zero is the closest point to house A's doorway, not to the middle of the house.
- The concept images put a roof between the lower houses and the rail. Here smaller upright gables stand beside the doorway, which keeps it clear.
- The level 3 hint sits below the board, because there is no free space above the middle house.

## Known limitations

- All art is placeholder, and text uses TextMesh Pro's default font.
- The Android development build compiles, but it has not been run on a device. Touch feel, performance and notch handling on real phones are untested.
- Sounds are generated tones. Nobody has judged them by ear yet.
- Level difficulty and completion times have not been measured with new players.
- On tall screens the board keeps its shape, so there is extra space above and below it.
- Progress is not saved. Every launch starts at level 1.
