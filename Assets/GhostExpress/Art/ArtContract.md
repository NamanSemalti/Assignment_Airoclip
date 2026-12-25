# Shared art contract v1

Use 2D sprites with a soft, dimensional toy finish in a portrait orthographic composition. Design at 1080 × 1920 logical pixels. Preserve aspect ratios. Screen-space coordinates in this section start at the top left. Keep all source PNGs separate in Assets/GhostExpress/Art/Final/. The following are exact relative filenames. Dimensions are export targets in pixels. A semantically identical higher-resolution source is acceptable if the aspect ratio and padding match.

| Filename | Canvas | Content |
|---|---|---|
| village.png | 1080 × 1920 | Opaque twilight cobbles, decoration only at edges |
| ghost_red.png | 512 × 512 | Coral #FF5265, heart |
| ghost_blue.png | 512 × 512 | Sky #53B6FF, diamond |
| ghost_yellow.png | 512 × 512 | Sun #FFD338, star |
| ghost_green.png | 512 × 512 | Lime #8DDB35, leaf |
| roof.png | 1024 × 384 | Crooked violet gable, glowing attic, chimney, no tray |
| lantern.png | 256 × 512 | Freestanding warm village lamp |
| pumpkin.png | 512 × 512 | Tiny carved pumpkin with a friendly face |
| lock.png | 512 × 512 | Polished closed brass padlock, keyhole, no chains |
| gem_red.png | 512 × 512 | Ruby heart in gold bezel |
| gem_blue.png | 512 × 512 | Sapphire diamond in gold bezel |
| plaque.png | 1024 × 256 | Blank plum enamel title plate, fine gold rim |
| button.png | 512 × 512 | Blank round plum button with a gold rim |

All except village.png are isolated RGBA sprites with true transparency. Use centered pivots and 6–8% clear padding on each side. Align ghost eyes and feet across variants, with eyes around 45% and the lowest skirt point around 92% of canvas height. Place the roof’s horizontal baseline at 92% of its height. Preserve the whole canvas when importing. No baked text, numbers, checkmarks, shadows on the floor, chain, active glow or gameplay state. Text, rails, ties, chevrons, ramps, velvet trays, sockets, chain links, lit state, button icons, highlights, ground shadows, particles, counters, hints and result panels are rendered by Unity. The same ghost sprite scales up for a completed house. No additional art is required to play.

## Delivering files

1. Copy finished PNGs into `Assets/GhostExpress/Art/Final/` with the exact names above. Any number of them is fine.
2. Unity imports them with the right settings and switches the game over by itself. `Tools/Ghost Express/Refresh Art` does the same on demand and logs how many files are in use.
3. Remove a file to go back to its placeholder. Nothing in this project writes to `Art/Final`.

The files in `Art/Placeholder` use these same canvases and padding, so they can serve as alignment guides.
