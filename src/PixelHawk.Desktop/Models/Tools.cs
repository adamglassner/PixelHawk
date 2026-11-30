using System.Windows.Input;
using InputKey = System.Windows.Input.Key;

namespace PixelHawk.Models;

/// <summary>A tool in the Editor's toolbox.</summary>
public sealed class ToolInfo
{
    public required string Key { get; init; }
    public required string Name { get; init; }
    public required string Glyph { get; init; }
    /// <summary>Single-letter shortcut, like Photoshop's (B for Brush).</summary>
    public InputKey Shortcut { get; init; } = InputKey.None;
    /// <summary>What it will do (tooltip and the options bar).</summary>
    public string Hint { get; init; } = "";
    /// <summary>True for tools that already work in the preview (Hand, Zoom, Eyedropper).</summary>
    public bool Works { get; init; }
    /// <summary>Settings shown in the options bar ("Size", "24 px").</summary>
    public (string Label, string Value)[] Options { get; init; } = [];
    /// <summary>Tools with the same group number sit together in the toolbox, with a gap between groups.</summary>
    public int Group { get; init; }

    public string ShortcutText => Shortcut == InputKey.None ? "" : Shortcut.ToString();
    public string Tooltip => Shortcut == InputKey.None ? $"{Name}\n{Hint}" : $"{Name} ({ShortcutText})\n{Hint}";
}

public static class Tools
{
    public static readonly ToolInfo Move = new()
    {
        Key = "move", Name = "Move", Glyph = Ic.Move, Shortcut = Key.V, Group = 0,
        Hint = "Move the selected layer or selection.",
        Options = [("Auto-select", "Layer"), ("Show transform controls", "On")],
    };

    public static readonly ToolInfo Hand = new()
    {
        Key = "hand", Name = "Hand", Glyph = Ic.Hand, Shortcut = Key.H, Group = 0, Works = true,
        Hint = "Drag to scroll around the image. Hold Space with any tool to use it for a moment.",
    };

    public static readonly ToolInfo Zoom = new()
    {
        Key = "zoom", Name = "Zoom", Glyph = Ic.ZoomIn, Shortcut = Key.Z, Group = 0, Works = true,
        Hint = "Click to zoom in, Alt+click to zoom out.",
    };

    public static readonly ToolInfo Eyedropper = new()
    {
        Key = "eyedropper", Name = "Eyedropper", Glyph = Ic.Eyedropper, Shortcut = Key.I, Group = 3, Works = true,
        Hint = "Click the image to pick a color as the foreground color (Alt+click for the background color).",
        Options = [("Sample size", "Point sample"), ("Sample", "All layers")],
    };

    public static readonly IReadOnlyList<ToolInfo> All =
    [
        Move,
        new() { Key = "marquee", Name = "Rectangle select", Glyph = Ic.Select, Shortcut = Key.M, Group = 1, Hint = "Select a rectangle or ellipse.", Options = [("Feather", "0 px"), ("Style", "Normal"), ("Anti-alias", "On")] },
        new() { Key = "lasso", Name = "Lasso", Glyph = Ic.Lasso, Shortcut = Key.L, Group = 1, Hint = "Draw a freehand selection, or click point to point.", Options = [("Feather", "0 px"), ("Mode", "Freehand")] },
        new() { Key = "wand", Name = "Magic wand", Glyph = Ic.Wand, Shortcut = Key.W, Group = 1, Hint = "Select areas of similar color with one click.", Options = [("Tolerance", "32"), ("Contiguous", "On"), ("Sample all layers", "Off")] },
        new() { Key = "crop", Name = "Crop", Glyph = Ic.Crop, Shortcut = Key.C, Group = 2, Hint = "Trim, straighten and change the shape of the image.", Options = [("Ratio", "Original"), ("Overlay", "Rule of thirds"), ("Delete cropped pixels", "Off")] },
        Eyedropper,
        new() { Key = "heal", Name = "Healing brush", Glyph = Ic.Heal, Shortcut = Key.J, Group = 4, Hint = "Paint over spots and blemishes to blend them away.", Options = [("Size", "40 px"), ("Mode", "Content-aware")] },
        new() { Key = "stamp", Name = "Clone stamp", Glyph = Ic.Stamp, Shortcut = Key.S, Group = 4, Hint = "Alt+click a source, then paint a copy of it somewhere else.", Options = [("Size", "60 px"), ("Aligned", "On")] },
        new() { Key = "brush", Name = "Brush", Glyph = Ic.Brush, Shortcut = Key.B, Group = 5, Hint = "Paint with soft or hard brushes.", Options = [("Size", "24 px"), ("Hardness", "80%"), ("Opacity", "100%"), ("Flow", "100%")] },
        new() { Key = "pencil", Name = "Pencil", Glyph = Ic.Pencil, Shortcut = Key.N, Group = 5, Hint = "Hard-edged drawing, pixel by pixel.", Options = [("Size", "1 px")] },
        new() { Key = "eraser", Name = "Eraser", Glyph = Ic.Eraser, Shortcut = Key.E, Group = 5, Hint = "Erase to transparency on the selected layer.", Options = [("Size", "40 px"), ("Hardness", "50%"), ("Opacity", "100%")] },
        new() { Key = "bucket", Name = "Paint bucket", Glyph = Ic.Bucket, Shortcut = Key.G, Group = 5, Hint = "Fill an area with a color or a gradient.", Options = [("Fill", "Foreground"), ("Tolerance", "32")] },
        new() { Key = "gradient", Name = "Gradient", Glyph = Ic.Gradient, Group = 5, Hint = "Drag to fill with a smooth blend of colors.", Options = [("Type", "Linear"), ("Colors", "Foreground to background")] },
        new() { Key = "blur", Name = "Blur", Glyph = Ic.Blur, Group = 6, Hint = "Soften details where you paint.", Options = [("Size", "50 px"), ("Strength", "50%")] },
        new() { Key = "dodge", Name = "Dodge and burn", Glyph = Ic.Dodge, Shortcut = Key.O, Group = 6, Hint = "Lighten (dodge) or darken (burn) where you paint.", Options = [("Range", "Midtones"), ("Exposure", "20%")] },
        new() { Key = "text", Name = "Text", Glyph = Ic.Text, Shortcut = Key.T, Group = 7, Hint = "Click to add text, or drag to make a text box.", Options = [("Font", "Segoe UI"), ("Size", "48 pt"), ("Align", "Left")] },
        new() { Key = "pen", Name = "Pen", Glyph = Ic.Pen, Shortcut = Key.P, Group = 7, Hint = "Draw paths with curves for precise selections and shapes.", Options = [("Mode", "Path")] },
        new() { Key = "shape", Name = "Shapes", Glyph = Ic.Shapes, Shortcut = Key.U, Group = 7, Hint = "Rectangles, ellipses, polygons, lines and custom shapes.", Options = [("Shape", "Rectangle"), ("Fill", "Foreground"), ("Stroke", "None")] },
        Hand,
        Zoom,
    ];

    public static ToolInfo? Find(string key) => All.FirstOrDefault(t => t.Key == key);
    public static ToolInfo? ForKey(Key key) => key == Key.None ? null : All.FirstOrDefault(t => t.Shortcut == key);
}
