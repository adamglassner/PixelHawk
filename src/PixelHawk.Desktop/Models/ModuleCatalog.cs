namespace PixelHawk.Models;

/// <summary>
/// Every section of PixelHawk. Home, Editor and Projects have their own preview pages; everything else uses the
/// generic ComingSoonView built from this data. Add a module here and it appears in the sidebar automatically.
/// </summary>
public static class ModuleCatalog
{
    public static readonly ModuleInfo Home = new()
    {
        Key = "home", Title = "Home", Glyph = Ic.Home, IsComingSoon = false,
        Tagline = "Recent images, quick-start sizes and what's in this preview.",
    };

    public static readonly ModuleInfo Editor = new()
    {
        Key = "editor", Title = "Editor", Glyph = Ic.ImageEdit, IsComingSoon = false,
        Tagline = "The workspace: toolbox, canvas, layers, adjustments and the histogram.",
    };

    public static readonly ModuleInfo Projects = new()
    {
        Key = "projects", Title = "Projects", Glyph = Ic.Images, IsComingSoon = false,
        Tagline = "Every image you've worked on, plus preset sizes for new ones.",
    };

    public static readonly IReadOnlyList<ModuleInfo> Sidebar =
    [
        Home,
        Editor,
        Projects,
        new()
        {
            Key = "adjustments", Title = "Adjustments", Glyph = Ic.Contrast,
            Tagline = "Levels, curves, hue and saturation, color balance and more.",
            Description = "Fix and grade color with the adjustments photographers use every day: Levels, Curves, Exposure, Vibrance, Hue/Saturation, Color Balance, Black & White, Photo Filter, Channel Mixer, Gradient Map and Selective Color. Every one can be an adjustment layer, so you can change or remove it later without touching the pixels. The Editor's Quick adjust panel and the sample adjustment layers already work.",
            PrimaryAction = "New adjustment layer",
            Kpis = ["Adjustment layers", "Presets", "LUTs"],
            Columns = ["Adjustment", "Layer", "Image", "Changed"],
            Features =
            [
                "Levels and Curves with per-channel control",
                "Exposure, Vibrance and Hue/Saturation",
                "Color Balance and Selective Color",
                "Black & White and Photo Filter",
                "Channel Mixer and Gradient Map",
                "Shadows/Highlights",
                "Adjustment layers you can change later",
                "Presets and 3D LUT color grades (.cube)",
                "Auto tone, auto color and auto contrast",
                "Match Color between images",
            ],
        },
        new()
        {
            Key = "filters", Title = "Filters & effects", Glyph = Ic.Filter,
            Tagline = "Blur, sharpen, noise, distort, stylize and layer effects.",
            Description = "Run filters on a layer or selection with a live preview: Gaussian, motion, lens and tilt-shift blur, Unsharp Mask and Smart Sharpen, noise reduction, liquify, perspective warp, lens correction and artistic effects. Smart Filters stay editable. Layer styles add drop shadows, glows, strokes, bevels and color overlays to text and shapes.",
            PrimaryAction = "Filter gallery",
            Kpis = ["Filters", "Smart filters", "Layer styles"],
            Columns = ["Filter", "Category", "Layer", "Applied"],
            Features =
            [
                "Gaussian, motion, lens and tilt-shift blur",
                "Unsharp Mask and Smart Sharpen",
                "Reduce noise and add grain",
                "Liquify and perspective warp",
                "Lens correction and vignette",
                "Smart Filters you can re-edit",
                "Layer styles: shadow, glow, stroke, bevel",
                "Artistic and stylize effects",
                "GIMP-style filters (G'MIC compatible)",
            ],
        },
        new()
        {
            Key = "retouch", Title = "Retouch", Glyph = Ic.Heal,
            Tagline = "Heal, clone, remove objects and fix red eye.",
            Description = "Clean up photos: paint over spots and blemishes with the Spot Healing and Healing brushes, copy one area over another with the Clone Stamp, patch larger areas, fix red eye, and remove whole objects or people with content-aware fill. Dodge, burn and sponge for local light and color, plus frequency separation for skin.",
            PrimaryAction = "Open retouch tools",
            Kpis = ["Edits", "Objects removed", "Images"],
            Columns = ["Tool", "Layer", "Image", "When"],
            Features =
            [
                "Spot Healing and Healing brushes",
                "Clone Stamp with aligned sampling",
                "Patch and content-aware move",
                "Content-aware fill and object removal",
                "Red-eye fix",
                "Dodge, burn and sponge",
                "Frequency separation",
                "Liquify for portraits",
            ],
        },
        new()
        {
            Key = "selections", Title = "Selections & masks", Glyph = Ic.Lasso,
            Tagline = "Select subjects, skies and colors, and mask without erasing.",
            Description = "Make selections with the marquee, lasso, magic wand and quick selection tools, or let PixelHawk select the subject or the sky for you. Refine edges around hair and fur, save selections as channels, and turn any selection into a layer mask so you can hide parts of a layer without deleting them.",
            PrimaryAction = "Select subject",
            Kpis = ["Masks", "Saved selections", "Channels"],
            Columns = ["Selection", "Type", "Layer", "Saved"],
            Features =
            [
                "Marquee, lasso and polygonal lasso",
                "Magic wand and quick selection",
                "Select subject and select sky",
                "Color range and focus area",
                "Select and mask: refine hair and edges",
                "Layer masks and clipping masks",
                "Quick mask mode",
                "Save selections as channels",
            ],
        },
        new()
        {
            Key = "type", Title = "Text & shapes", Glyph = Ic.Text,
            Tagline = "Type, vector shapes, paths and layer styles.",
            Description = "Add point and paragraph text with any installed font, character and paragraph styles, text on a path and warped text. Draw rectangles, ellipses, polygons, lines and custom shapes that stay sharp at any size, edit them with the pen tool, and style them with fills, strokes and effects. The sample flyer and badge already use text and shape layers.",
            PrimaryAction = "Add text",
            Kpis = ["Text layers", "Shapes", "Fonts in use"],
            Columns = ["Layer", "Font or shape", "Image", "Changed"],
            Features =
            [
                "Point and paragraph text",
                "Character and paragraph styles",
                "Text on a path and warped text",
                "Rectangle, ellipse, polygon and line",
                "Custom shape library",
                "Pen and curvature pen",
                "Editable fills and strokes",
                "Variable fonts and OpenType features",
            ],
        },
        new()
        {
            Key = "smart", Title = "Smart tools", Glyph = Ic.Sparkle,
            Tagline = "Remove backgrounds, upscale, restore old photos and more.",
            Description = "Tools that do the fiddly work for you, running on your own PC: remove a background in one click, enlarge an image without it going blurry, sharpen faces, colorize and repair old scanned photos, extend a photo past its edges, and straighten horizons automatically.",
            PrimaryAction = "Remove background",
            Kpis = ["Backgrounds removed", "Upscaled", "Restored"],
            Columns = ["Tool", "Image", "Result", "When"],
            Features =
            [
                "One-click background removal",
                "Super resolution: 2x and 4x upscaling",
                "Restore and colorize old photos",
                "Sharpen faces and reduce blur",
                "Extend the canvas (generative fill)",
                "Auto straighten and auto crop",
                "Sky replacement",
                "Runs on your own PC, no upload",
            ],
        },
        new()
        {
            Key = "export", Title = "Open, export & batch", Glyph = Ic.Export,
            Tagline = "Photoshop, GIMP, RAW and every common format, plus batch jobs.",
            Description = "Open and save Photoshop .psd files with their layers, GIMP .xcf files, camera RAW photos, JPEG, PNG, WebP, AVIF, HEIC, TIFF, GIF, BMP and SVG. Export for the web with a size and quality preview, export each layer or artboard as its own file, and run recorded actions over a whole folder of images at once.",
            PrimaryAction = "Export as",
            Kpis = ["Exports", "Batch jobs", "Actions"],
            Columns = ["File", "Format", "Size", "Exported"],
            Features =
            [
                "Open and save Photoshop .psd with layers",
                "Open GIMP .xcf files",
                "Camera RAW (CR3, NEF, ARW, DNG…)",
                "JPEG, PNG, WebP, AVIF, HEIC, TIFF, GIF",
                "Export for web with a quality preview",
                "Export layers and artboards as files",
                "Record actions and batch a whole folder",
                "Print and save as PDF (opens in PaperHawk)",
            ],
        },
        new()
        {
            Key = "brushes", Title = "Brushes & plugins", Glyph = Ic.Puzzle,
            Tagline = "Brush libraries, patterns, swatches and plugins.",
            Description = "Paint with a library of brushes and make your own, import Photoshop .abr brushes, GIMP brushes, patterns and swatch files, and extend PixelHawk with plugins and scripts. Workspaces let you save how your panels are laid out for painting, photo editing or design.",
            PrimaryAction = "Import brushes",
            Kpis = ["Brushes", "Patterns", "Plugins"],
            Columns = ["Name", "Type", "Source", "Added"],
            Features =
            [
                "Brush library and brush settings",
                "Import Photoshop .abr brushes",
                "GIMP brushes and patterns",
                "Swatches (.aco, .ase, .gpl)",
                "Plugins and scripts",
                "Custom keyboard shortcuts",
                "Saved workspaces",
                "Pressure-sensitive pen tablets",
            ],
        },
    ];

    public static readonly ModuleInfo Settings = new()
    {
        Key = "settings", Title = "Settings", Glyph = Ic.Settings,
        Tagline = "Appearance, performance, color management, units and more.",
        Description = "Choose light or dark mode and the workspace color around your image, how much memory and graphics card power PixelHawk may use, how many undo steps to keep, scratch disks, rulers in pixels, inches or centimeters, color profiles, the default file folder, and make PixelHawk the default app for images in Windows.",
        PrimaryAction = "Save",
        Columns = ["Setting", "Value"],
        Features =
        [
            "Light, dark or match Windows",
            "Workspace color around the image",
            "Memory and graphics acceleration",
            "Undo history steps",
            "Units: pixels, inches, centimeters",
            "Color management and profiles",
            "Default file folder",
            "Make PixelHawk the default image app",
        ],
    };

    public static IEnumerable<ModuleInfo> All => Sidebar.Append(Settings);

    public static ModuleInfo? Find(string key) => All.FirstOrDefault(m => m.Key == key);
}
