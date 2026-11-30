using System.ComponentModel;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PixelHawk.Models;

public enum LayerKind { Pixel, Text, Shape, Adjustment }

/// <summary>One layer of an image. Pixel, text and shape layers draw themselves; adjustment layers change the colors of
/// everything below them (like Photoshop's adjustment layers).</summary>
public sealed class Layer : INotifyPropertyChanged
{
    public required string Name { get; init; }
    public LayerKind Kind { get; init; } = LayerKind.Pixel;
    /// <summary>Draws the layer at full document size (pixel, text and shape layers).</summary>
    public Action<DrawingContext, Size>? Draw { get; init; }
    /// <summary>What an adjustment layer does to the layers below it.</summary>
    public Adjust Adjust { get; init; }
    /// <summary>Shown in the Layers panel ("Multiply", "Screen", …). The preview draws every layer as Normal.</summary>
    public string Blend { get; init; } = "Normal";
    public bool Locked { get; init; }
    public bool HasMask { get; init; }
    public Project Project { get; internal set; } = null!;

    private bool _visible = true;
    public bool Visible
    {
        get => _visible;
        set { if (_visible == value) return; _visible = value; Changed(nameof(Visible)); Project?.Invalidate(); }
    }

    private double _opacity = 1;
    /// <summary>0 to 1.</summary>
    public double Opacity
    {
        get => _opacity;
        set { value = Math.Clamp(value, 0, 1); if (Math.Abs(_opacity - value) < 0.0001) return; _opacity = value; Changed(nameof(Opacity)); Project?.Invalidate(); }
    }

    public string Glyph => Kind switch
    {
        LayerKind.Text => Ic.Text,
        LayerKind.Shape => Ic.Shapes,
        LayerKind.Adjustment => Ic.Contrast,
        _ => Ic.Image,
    };

    public string KindText => Kind switch
    {
        LayerKind.Text => "Text layer",
        LayerKind.Shape => "Shape layer",
        LayerKind.Adjustment => "Adjustment layer",
        _ => "Pixel layer",
    };

    private void Changed(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    public event PropertyChangedEventHandler? PropertyChanged;
}

/// <summary>An image made of layers (a sample "project"), with its size, color and when it was last opened.</summary>
public sealed class Project
{
    public required string Title { get; init; }
    public required string FileName { get; init; }
    public required int Width { get; init; }
    public required int Height { get; init; }
    /// <summary>Accent color for the sidebar dot and cards.</summary>
    public string Color { get; init; } = "#6D3FE0";
    public string Description { get; init; } = "";
    public string Kind { get; init; } = "Photo";
    public DateTime LastOpened { get; init; }
    public bool Starred { get; init; }
    public bool Shared { get; init; }
    public int Dpi { get; init; } = 300;
    /// <summary>True when the bottom layer doesn't cover the canvas, so the checkerboard shows through.</summary>
    public bool Transparent { get; init; }

    private Layer[] _layers = [];
    /// <summary>Bottom layer first (the Layers panel shows them top first, like Photoshop).</summary>
    public required Layer[] Layers
    {
        get => _layers;
        init { _layers = value; foreach (var l in value) l.Project = this; }
    }

    public string SizeText => $"{Width:N0} × {Height:N0} px";
    public string LayersText => Layers.Length == 1 ? "1 layer" : $"{Layers.Length} layers";
    public double Megapixels => Width * (double)Height / 1_000_000;

    private BitmapSource? _composite;
    /// <summary>Raised after a layer change so open views can redraw.</summary>
    public event EventHandler? Invalidated;

    /// <summary>All visible layers flattened into one image (cached until a layer changes).</summary>
    public BitmapSource Composite => _composite ??= Imaging.Flatten(this);

    public void Invalidate()
    {
        _composite = null;
        Invalidated?.Invoke(this, EventArgs.Empty);
    }

    public Layer? FindLayer(string name) => Layers.FirstOrDefault(l => l.Name == name);
}

/// <summary>Color adjustments, each from -100 to 100 (0 = no change).</summary>
public readonly record struct Adjust(double Brightness = 0, double Contrast = 0, double Saturation = 0, double Warmth = 0)
{
    public bool IsNone => Brightness == 0 && Contrast == 0 && Saturation == 0 && Warmth == 0;
}

public static class When
{
    public static string Ago(DateTime d)
    {
        var span = DateTime.Now - d;
        if (span.TotalMinutes < 1) return "Just now";
        if (span.TotalMinutes < 60) return $"{(int)span.TotalMinutes} min ago";
        if (d.Date == DateTime.Today) return "Today, " + d.ToString("h:mm tt");
        if (d.Date == DateTime.Today.AddDays(-1)) return "Yesterday, " + d.ToString("h:mm tt");
        if (span.TotalDays < 7) return d.ToString("dddd, h:mm tt");
        return d.Year == DateTime.Today.Year ? d.ToString("MMM d") : d.ToString("MMM d, yyyy");
    }
}
