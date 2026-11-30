using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PixelHawk.Models;

/// <summary>
/// PixelHawk's little image engine: flattens layers into one bitmap, applies color adjustments to the pixels,
/// builds histograms and reads single pixels. Pixels are 32-bit BGRA with premultiplied alpha (WPF's Pbgra32).
/// </summary>
public static class Imaging
{
    /// <summary>Draws every visible layer, bottom first. An adjustment layer flattens what's below it, changes those
    /// pixels, and the layers above are drawn on top of the result.</summary>
    public static BitmapSource Flatten(Project p)
    {
        var size = new Size(p.Width, p.Height);
        var rect = new Rect(size);
        BitmapSource? below = null;
        var visual = new DrawingVisual();
        var dc = visual.RenderOpen();
        bool drewAnything = false;

        foreach (var layer in p.Layers)
        {
            if (!layer.Visible || layer.Opacity <= 0) continue;
            if (layer.Kind == LayerKind.Adjustment)
            {
                if (layer.Adjust.IsNone) continue;
                dc.Close();
                var flat = Render(visual, p.Width, p.Height);
                var adjusted = Apply(flat, layer.Adjust);
                below = layer.Opacity >= 0.999 ? adjusted : Mix(flat, adjusted, layer.Opacity);
                visual = new DrawingVisual();
                dc = visual.RenderOpen();
                dc.DrawImage(below, rect);
                continue;
            }
            dc.PushClip(new RectangleGeometry(rect));
            dc.PushOpacity(layer.Opacity);
            layer.Draw?.Invoke(dc, size);
            dc.Pop();
            dc.Pop();
            drewAnything = true;
        }
        dc.Close();
        if (!drewAnything && below != null) return below;
        return Render(visual, p.Width, p.Height);
    }

    private static BitmapSource Render(Visual visual, int width, int height)
    {
        var rtb = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        rtb.Render(visual);
        rtb.Freeze();
        return rtb;
    }

    public static byte[] Pixels(BitmapSource bmp)
    {
        var src = bmp.Format == PixelFormats.Pbgra32 ? bmp : new FormatConvertedBitmap(bmp, PixelFormats.Pbgra32, null, 0);
        var px = new byte[src.PixelWidth * src.PixelHeight * 4];
        src.CopyPixels(px, src.PixelWidth * 4, 0);
        return px;
    }

    public static BitmapSource FromPixels(byte[] px, int width, int height)
    {
        var bmp = BitmapSource.Create(width, height, 96, 96, PixelFormats.Pbgra32, null, px, width * 4);
        bmp.Freeze();
        return bmp;
    }

    /// <summary>A copy of <paramref name="bmp"/> with brightness, contrast, saturation and warmth changed.</summary>
    public static BitmapSource Apply(BitmapSource bmp, Adjust a)
    {
        if (a.IsNone) return bmp;
        var px = Pixels(bmp);
        ApplyInPlace(px, a);
        return FromPixels(px, bmp.PixelWidth, bmp.PixelHeight);
    }

    /// <summary>Changes BGRA (premultiplied) pixels in place. Uses a lookup table per channel for brightness, contrast
    /// and warmth, then pulls each pixel toward or away from its gray for saturation.</summary>
    public static void ApplyInPlace(byte[] px, Adjust a)
    {
        double brightness = a.Brightness / 100.0 * 0.35;        // shift, as a fraction of full scale
        double contrast = Math.Max(0, 1 + a.Contrast / 100.0);  // 0 (flat gray) to 2 (double)
        double saturation = Math.Max(0, 1 + a.Saturation / 100.0);
        double warmth = a.Warmth / 100.0 * 0.14;

        var lutR = new double[256];
        var lutG = new double[256];
        var lutB = new double[256];
        for (int i = 0; i < 256; i++)
        {
            double v = (i / 255.0 - 0.5) * contrast + 0.5 + brightness;
            lutR[i] = v + warmth;
            lutG[i] = v + warmth * 0.25;
            lutB[i] = v - warmth;
        }

        for (int i = 0; i < px.Length; i += 4)
        {
            int alpha = px[i + 3];
            if (alpha == 0) continue;
            int b = px[i], g = px[i + 1], r = px[i + 2];
            if (alpha < 255)
            {
                b = Math.Min(255, b * 255 / alpha);
                g = Math.Min(255, g * 255 / alpha);
                r = Math.Min(255, r * 255 / alpha);
            }
            double rf = lutR[r], gf = lutG[g], bf = lutB[b];
            if (saturation != 1)
            {
                double gray = 0.299 * rf + 0.587 * gf + 0.114 * bf;
                rf = gray + (rf - gray) * saturation;
                gf = gray + (gf - gray) * saturation;
                bf = gray + (bf - gray) * saturation;
            }
            px[i + 2] = ToByte(rf, alpha);
            px[i + 1] = ToByte(gf, alpha);
            px[i] = ToByte(bf, alpha);
        }
    }

    private static byte ToByte(double unit, int alpha)
    {
        double v = Math.Clamp(unit, 0, 1) * 255;
        if (alpha < 255) v = v * alpha / 255;
        return (byte)Math.Round(v);
    }

    /// <summary>Blends <paramref name="b"/> over <paramref name="a"/> by <paramref name="amount"/> (an adjustment layer below 100% opacity).</summary>
    private static BitmapSource Mix(BitmapSource a, BitmapSource b, double amount)
    {
        var pa = Pixels(a);
        var pb = Pixels(b);
        for (int i = 0; i < pa.Length; i++) pa[i] = (byte)Math.Round(pa[i] + (pb[i] - pa[i]) * amount);
        return FromPixels(pa, a.PixelWidth, a.PixelHeight);
    }

    /// <summary>Brightness histogram: how many pixels have each luminance from 0 to 255 (transparent pixels skipped).</summary>
    public static int[] Histogram(byte[] px)
    {
        var bins = new int[256];
        for (int i = 0; i < px.Length; i += 4)
        {
            int alpha = px[i + 3];
            if (alpha == 0) continue;
            int b = px[i], g = px[i + 1], r = px[i + 2];
            if (alpha < 255) { b = b * 255 / alpha; g = g * 255 / alpha; r = r * 255 / alpha; }
            int lum = (int)Math.Round(0.299 * r + 0.587 * g + 0.114 * b);
            bins[Math.Clamp(lum, 0, 255)]++;
        }
        return bins;
    }

    /// <summary>Average luminance (0 to 255) of the opaque pixels.</summary>
    public static double MeanLuminance(byte[] px)
    {
        var h = Histogram(px);
        long n = 0, sum = 0;
        for (int i = 0; i < 256; i++) { n += h[i]; sum += (long)h[i] * i; }
        return n == 0 ? 0 : sum / (double)n;
    }

    /// <summary>The un-premultiplied color of one pixel, or null outside the image.</summary>
    public static Color? PixelAt(byte[] px, int width, int height, int x, int y)
    {
        if (x < 0 || y < 0 || x >= width || y >= height) return null;
        int i = (y * width + x) * 4;
        int alpha = px[i + 3];
        if (alpha == 0) return Color.FromArgb(0, 0, 0, 0);
        int b = px[i], g = px[i + 1], r = px[i + 2];
        if (alpha < 255) { b = Math.Min(255, b * 255 / alpha); g = Math.Min(255, g * 255 / alpha); r = Math.Min(255, r * 255 / alpha); }
        return Color.FromArgb((byte)alpha, (byte)r, (byte)g, (byte)b);
    }

    public static string Hex(Color c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}";

    /// <summary>A small copy of the image (for thumbnails), at most <paramref name="max"/> pixels on its longer side.</summary>
    public static BitmapSource Thumbnail(BitmapSource bmp, int max)
    {
        double scale = Math.Min(1, max / (double)Math.Max(bmp.PixelWidth, bmp.PixelHeight));
        var t = new TransformedBitmap(bmp, new ScaleTransform(scale, scale));
        t.Freeze();
        return t;
    }

    /// <summary>A tiled checkerboard brush for showing transparent pixels.</summary>
    public static DrawingBrush Checkerboard(Brush light, Brush dark, double cell = 8)
    {
        var group = new DrawingGroup();
        group.Children.Add(new GeometryDrawing(light, null, new RectangleGeometry(new Rect(0, 0, cell * 2, cell * 2))));
        var squares = new GeometryGroup();
        squares.Children.Add(new RectangleGeometry(new Rect(0, 0, cell, cell)));
        squares.Children.Add(new RectangleGeometry(new Rect(cell, cell, cell, cell)));
        group.Children.Add(new GeometryDrawing(dark, null, squares));
        return new DrawingBrush(group)
        {
            TileMode = TileMode.Tile,
            Viewport = new Rect(0, 0, cell * 2, cell * 2),
            ViewportUnits = BrushMappingMode.Absolute,
        };
    }
}
