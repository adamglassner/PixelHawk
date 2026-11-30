<p align="center"><img src="assets/pixelhawk-256.png" width="128" alt="PixelHawk icon"></p>

# PixelHawk

A free photo editor for Windows from **Bytehawk Studio**, part of the Hawk suite. It does the job of Adobe Photoshop and GIMP: layers, masks, adjustments, retouching, selections, text and filters. It uses Bytehawk's Hawkline look (the same left sidebar as GuardHawk, LedgerHawk, NoteHawk, GridHawk and the other Hawk apps).

> **Preview (0.1.0):** this is the shell. Four sample images open in a Photoshop-style Editor where you can zoom, scroll, pick colors, hide layers, change layer opacity and adjust brightness, contrast, saturation and warmth with a live histogram. Painting, the other tools, filters, saving and opening your own photos are marked **coming soon**.

## What works in the preview

- **Editor:** laid out like Photoshop. Open images as tabs, a tool options bar, the toolbox on the left with foreground and background colors, the image in a grey workspace, and Histogram, Quick adjust and Layers panels on the right.
- **Toolbox:** 20 tools (Move, Rectangle select, Lasso, Magic wand, Crop, Eyedropper, Healing brush, Clone stamp, Brush, Pencil, Eraser, Paint bucket, Gradient, Blur, Dodge and burn, Text, Pen, Shapes, Hand, Zoom) with Photoshop's single-letter shortcuts (V, M, L, W, C, I, J, S, B, N, E, G, O, T, P, U, H, Z). Each shows its options in the options bar.
- **Hand and Zoom:** drag to scroll (or hold Space with any tool), click to zoom in and Alt+click to zoom out, Ctrl+mouse wheel, Ctrl+plus/minus, Ctrl+1 for actual pixels and Ctrl+0 to fit on screen. 5% to 1600%, with crisp pixels from 200% up.
- **Eyedropper:** click to set the foreground color (Alt+click for the background). X swaps the colors and D resets them to black and white.
- **Pixel readout:** the status bar shows the position and RGB/hex color of the pixel under the pointer, plus the image size, color mode, resolution and zoom.
- **Layers:** every sample is built from real layers (pixel, text, shape and adjustment layers). Show and hide them with the eye, select one and change its opacity, and see blend modes, masks and locks. Adjustment layers change everything below them.
- **Quick adjust:** brightness, contrast, saturation and warmth sliders change the picture live, with **Show original** to compare and **Reset**.
- **Histogram:** the luminosity histogram, mean and median update as you adjust or hide layers.
- **Transparency:** images with a transparent background show the checkerboard, like Photoshop and GIMP.
- **Projects:** every sample image with filters (starred, shared, photo, wallpaper, flyer, logo) and preset sizes for new images.
- **Home:** recent images, new-image sizes, what to try in the Editor and what's coming.
- Light and dark mode.

## Sample images

| Image | Size | Layers |
|---|---|---|
| Lakeside Sunset | 1,800 × 1,200 | Sky, Sun, Far mountains, Near mountains, Lake, Pines, Warm evening (adjustment), Vignette |
| Night City | 1,920 × 1,080 | Night sky, Stars, Moon, Far and near skylines, Street glow, Cool grade (adjustment), After Dark (text) |
| Bakery Flyer | 1,200 × 1,600 | Paper, Confetti, Cupcake, three text layers |
| Riverside Hawks Badge | 1,024 × 1,024, transparent | Shield, Hawk, Team name, Punchy (adjustment, hidden) |

Every sample is drawn by PixelHawk itself (no photos are bundled). The places and businesses are made up.

## Planned

- Paint, erase, fill and draw gradients with a full brush engine and pen-tablet pressure; undo history
- Open and save Photoshop `.psd` (with layers), GIMP `.xcf`, camera RAW, JPEG, PNG, WebP, AVIF, HEIC, TIFF and GIF
- Adjustment layers: Levels, Curves, Hue/Saturation, Color Balance, Black & White, Gradient Map, LUTs
- Selections and masks: marquee, lasso, magic wand, select subject, refine hair, layer and clipping masks
- Retouching: healing brushes, clone stamp, content-aware fill, red eye, dodge and burn
- Filters: blur, sharpen, noise, liquify, lens correction, Smart Filters and layer styles
- Text and vector shapes with the pen tool
- Smart tools: background removal, upscaling and photo restoration, running on your own PC
- Export for web, batch actions, brushes, plugins and workspaces

## Run it

- **Installer:** `PixelHawk-<version>-Setup.exe` from Releases (or through the Bytehawk Studio Launcher).
- **From source:** install the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0), then double-click `run.bat`.
- **Build the exe, zip and installer:** `.\build.ps1` (needs Inno Setup 6: `winget install JRSoftware.InnoSetup`).

## Project layout

| Path | What |
|---|---|
| `src/PixelHawk.Desktop` | WPF (.NET 8) app |
| `src/PixelHawk.Desktop/Models/Project.cs` | images, layers and adjustments |
| `src/PixelHawk.Desktop/Models/Imaging.cs` | the image engine: flattening layers, adjustments, histograms, reading pixels |
| `src/PixelHawk.Desktop/Models/SampleProjects.cs` | the four sample images, drawn in code |
| `src/PixelHawk.Desktop/Models/Tools.cs` | the toolbox |
| `src/PixelHawk.Desktop/Views/EditorView.cs` | the Editor |
| `tools/` | scripts that make the icon, the icon fonts and the installer pictures |

Icons: [Fluent UI System Icons](https://github.com/microsoft/fluentui-system-icons) (MIT).

© 2026 Bytehawk Studio. MIT License.
