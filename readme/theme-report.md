# Theme notes

How closely the themes follow what they are named after, and what was changed to get there.

**Method:** every theme was rendered and reviewed by eye. The comparison relies on general knowledge of the originals; it has not been checked side by side against reference screenshots.

**Constraint:** no logos and no proprietary fonts. Resemblance comes from color, layout and shape.

## Reworked themes

| # | Theme | Changes |
|---|-------|---------|
| 6 | Windows 10 | Square corners and avatar |
| 17 | CS2 | Blue and orange team stripe |
| 20 | Metin2 | Leather texture, bronze title bar and buttons, metal corner plates |
| 24 | Among Us | Thick white button frames, visor icon in place of the envelope |
| 25 | Roblox | Flat dark surface, white buttons |
| 26 | Zelda | Dark dialog box with a curled gold frame |
| 27 | Pokemon | Double-framed dialog box, system-style font |
| 30 | GTA | Black surface, white buttons, green stripe |
| 33 | macOS Aqua | Three window controls on the left, centered title |
| 34 | Classic Mac | Close box on the left, striped title bar, visible button outlines |
| 35 | Amiga | Close gadget on the left, depth gadget on the right, striped title bar |
| 36 | ICQ | Gray window, blue title bar, green used as accent only |
| 37 | Winamp | Black LCD panel, equalizer, gold title lines |

The Matrix rain and the Synthwave sun were also toned down to keep text readable.

## Known limitations

- Glass Aero and Windows Vista look nearly identical.
- The yellow and green controls in macOS Aqua and the Amiga depth gadget are decorative; only close responds.
- Saved settings keep their stored colors. Select the theme again to get the new palette (affects Metin2, Roblox, Zelda, Pokemon, GTA and ICQ).

## Window chrome

Themes with their own title bar set `ExtraStyle.Chrome`, implemented in `PopupRenderer.Chrome.cs`. Theme-specific decorations are in `PopupRenderer.Decor.cs`.
