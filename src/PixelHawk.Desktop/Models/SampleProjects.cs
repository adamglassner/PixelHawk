using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace PixelHawk.Models;

/// <summary>
/// The sample images in the preview. Every layer is drawn in code (no photos are bundled), so they stay small and
/// can be flattened at full size. The places and businesses are made up.
/// </summary>
public static class SampleProjects
{
    public static readonly Project Lakeside = MakeLakeside();
    public static readonly Project NightCity = MakeNightCity();
    public static readonly Project Bakery = MakeBakery();
    public static readonly Project Badge = MakeBadge();

    public static readonly Project[] All = [Lakeside, NightCity, Bakery, Badge];
    public static IEnumerable<Project> Recent => All.OrderByDescending(p => p.LastOpened);

    // ----- Drawing helpers -----

    private static SolidColorBrush B(string hex) => Freeze(new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex)));

    private static SolidColorBrush B(string hex, double alpha)
    {
        var c = (Color)ColorConverter.ConvertFromString(hex);
        c.A = (byte)Math.Round(alpha * 255);
        return Freeze(new SolidColorBrush(c));
    }

    private static T Freeze<T>(T f) where T : Freezable { f.Freeze(); return f; }

    private static LinearGradientBrush Vertical(params (string hex, double at)[] stops)
    {
        var g = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
        foreach (var (hex, at) in stops) g.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(hex), at));
        return Freeze(g);
    }

    private static RadialGradientBrush Glow(string hex, double innerAlpha)
    {
        var c = (Color)ColorConverter.ConvertFromString(hex);
        var inner = c; inner.A = (byte)(innerAlpha * 255);
        var outer = c; outer.A = 0;
        var g = new RadialGradientBrush();
        g.GradientStops.Add(new GradientStop(inner, 0));
        g.GradientStops.Add(new GradientStop(outer, 1));
        return Freeze(g);
    }

    private static Geometry Poly(params Point[] pts)
    {
        var g = new StreamGeometry();
        using (var ctx = g.Open())
        {
            ctx.BeginFigure(pts[0], true, true);
            ctx.PolyLineTo(pts.Skip(1).ToArray(), true, true);
        }
        g.Freeze();
        return g;
    }

    /// <summary>A ridge line across the width: points at the given x fractions and heights, closed down to the bottom.</summary>
    private static Geometry Ridge(Size s, double bottom, params (double x, double y)[] pts)
    {
        var list = new List<Point> { new(0, bottom) };
        list.AddRange(pts.Select(p => new Point(p.x * s.Width, p.y * s.Height)));
        list.Add(new Point(s.Width, bottom));
        return Poly(list.ToArray());
    }

    private static readonly FontFamily Display = new("Segoe UI Variable Display, Segoe UI");
    private static readonly FontFamily Script = new("Segoe Script, Segoe Print, Segoe UI");

    private static FormattedText Text(string text, double size, Brush brush, FontWeight? weight = null, FontFamily? family = null, double spacing = 0)
    {
        var ft = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            new Typeface(family ?? Display, FontStyles.Normal, weight ?? FontWeights.Bold, FontStretches.Normal), size, brush, 1.0);
        return ft;
    }

    /// <summary>Draws text centered on x at top y.</summary>
    private static void Centered(DrawingContext dc, FormattedText ft, double x, double y) => dc.DrawText(ft, new Point(x - ft.Width / 2, y));

    // ----- Lakeside Sunset (landscape photo) -----

    private static Project MakeLakeside() => new()
    {
        Title = "Lakeside Sunset",
        FileName = "Lakeside Sunset.phk",
        Width = 1800, Height = 1200,
        Color = "#F08A4B",
        Kind = "Photo",
        Description = "A sunset over a mountain lake with pines, a warm adjustment layer and a vignette.",
        LastOpened = DateTime.Today.AddHours(9).AddMinutes(42),
        Starred = true,
        Layers =
        [
            new Layer
            {
                Name = "Sky", Locked = true,
                Draw = (dc, s) => dc.DrawRectangle(Vertical(("#2B2A6B", 0), ("#7A4C8F", 0.32), ("#E8806A", 0.5), ("#FFC27A", 0.6)), null, new Rect(s)),
            },
            new Layer
            {
                Name = "Sun",
                Draw = (dc, s) =>
                {
                    var c = new Point(s.Width * 0.62, s.Height * 0.53);
                    dc.DrawEllipse(Glow("#FFD9A0", 0.85), null, c, 420, 300);
                    dc.DrawEllipse(B("#FFF1C9"), null, c, 74, 74);
                },
            },
            new Layer
            {
                Name = "Far mountains", Kind = LayerKind.Shape,
                Draw = (dc, s) => dc.DrawGeometry(Vertical(("#8E5A8C", 0), ("#B4708A", 1)), null, Ridge(s, s.Height * 0.62,
                    (0, 0.46), (0.12, 0.40), (0.22, 0.44), (0.36, 0.33), (0.47, 0.42), (0.58, 0.47), (0.7, 0.38), (0.82, 0.43), (0.93, 0.35), (1, 0.4))),
            },
            new Layer
            {
                Name = "Near mountains", Kind = LayerKind.Shape,
                Draw = (dc, s) =>
                {
                    dc.DrawGeometry(Vertical(("#4B2E62", 0), ("#5D3A6E", 1)), null, Ridge(s, s.Height * 0.62,
                        (0, 0.5), (0.1, 0.43), (0.2, 0.52), (0.3, 0.47), (0.42, 0.57), (0.75, 0.58), (0.86, 0.48), (0.95, 0.53), (1, 0.5)));
                    // snow caps
                    dc.DrawGeometry(B("#E9DDF2", 0.85), null, Poly(new(s.Width * 0.1, s.Height * 0.43), new(s.Width * 0.125, s.Height * 0.455),
                        new(s.Width * 0.11, s.Height * 0.46), new(s.Width * 0.095, s.Height * 0.452), new(s.Width * 0.083, s.Height * 0.458)));
                    dc.DrawGeometry(B("#E9DDF2", 0.85), null, Poly(new(s.Width * 0.86, s.Height * 0.48), new(s.Width * 0.885, s.Height * 0.5),
                        new(s.Width * 0.87, s.Height * 0.505), new(s.Width * 0.855, s.Height * 0.498), new(s.Width * 0.842, s.Height * 0.503)));
                },
            },
            new Layer
            {
                Name = "Lake",
                Draw = (dc, s) =>
                {
                    var lake = new Rect(0, s.Height * 0.62, s.Width, s.Height * 0.38);
                    dc.DrawRectangle(Vertical(("#E9937A", 0), ("#7A4C8F", 0.45), ("#2B2A6B", 1)), null, lake);
                    // sun reflection: short horizontal streaks
                    var rnd = new Random(7);
                    for (int i = 0; i < 26; i++)
                    {
                        double y = lake.Top + 8 + i * 15;
                        double w = (160 - i * 5) * (0.7 + rnd.NextDouble() * 0.6);
                        dc.DrawRoundedRectangle(B("#FFE2B0", 0.75 - i * 0.025), null, new Rect(s.Width * 0.62 - w / 2 + rnd.Next(-14, 15), y, w, 5), 2.5, 2.5);
                    }
                },
            },
            new Layer
            {
                Name = "Pines", HasMask = true,
                Draw = (dc, s) =>
                {
                    var dark = B("#1E1430");
                    void Pine(double x, double baseY, double h)
                    {
                        double w = h * 0.36;
                        for (int t = 0; t < 4; t++)
                        {
                            double top = baseY - h + t * h * 0.2;
                            double tw = w * (0.45 + t * 0.2);
                            dc.DrawGeometry(dark, null, Poly(new(x, top), new(x + tw / 2, top + h * 0.34), new(x - tw / 2, top + h * 0.34)));
                        }
                        dc.DrawRectangle(dark, null, new Rect(x - h * 0.02, baseY - h * 0.12, h * 0.04, h * 0.14));
                    }
                    double shore = s.Height * 0.64;
                    dc.DrawGeometry(dark, null, Ridge(s, s.Height, (0, 0.63), (0.16, 0.65), (0.25, 0.7), (0.32, 0.8), (0.3, 1)));
                    Pine(60, shore + 30, 330); Pine(150, shore + 40, 260); Pine(225, shore + 60, 210); Pine(300, shore + 120, 170); Pine(20, shore + 80, 240);
                    Pine(s.Width - 70, shore + 10, 280); Pine(s.Width - 150, shore + 20, 210); Pine(s.Width - 210, shore + 26, 150);
                    dc.DrawGeometry(dark, null, Ridge(s, s.Height * 0.69, (0.82, 0.69), (0.86, 0.64), (1, 0.63)));
                },
            },
            new Layer
            {
                Name = "Warm evening", Kind = LayerKind.Adjustment,
                Adjust = new Adjust(Brightness: 4, Contrast: 8, Saturation: 14, Warmth: 22),
            },
            new Layer
            {
                Name = "Vignette", Blend = "Multiply", Kind = LayerKind.Shape,
                Draw = (dc, s) =>
                {
                    var g = new RadialGradientBrush { RadiusX = 0.75, RadiusY = 0.75 };
                    g.GradientStops.Add(new GradientStop(Color.FromArgb(0, 10, 0, 20), 0.55));
                    g.GradientStops.Add(new GradientStop(Color.FromArgb(150, 10, 0, 20), 1));
                    g.Freeze();
                    dc.DrawRectangle(g, null, new Rect(s));
                },
            },
        ],
    };

    // ----- Night City (skyline) -----

    private static Project MakeNightCity() => new()
    {
        Title = "Night City",
        FileName = "Night City.phk",
        Width = 1920, Height = 1080,
        Color = "#3B82F6",
        Kind = "Wallpaper",
        Description = "A city skyline at night with stars, a moon, lit windows, a cool color grade and a title.",
        LastOpened = DateTime.Today.AddDays(-1).AddHours(20).AddMinutes(15),
        Shared = true,
        Dpi = 72,
        Layers =
        [
            new Layer { Name = "Night sky", Locked = true, Draw = (dc, s) => dc.DrawRectangle(Vertical(("#060A1F", 0), ("#14204A", 0.55), ("#3A3570", 0.8), ("#6A4A7E", 1)), null, new Rect(s)) },
            new Layer
            {
                Name = "Stars",
                Draw = (dc, s) =>
                {
                    var rnd = new Random(42);
                    for (int i = 0; i < 260; i++)
                    {
                        double x = rnd.NextDouble() * s.Width, y = rnd.NextDouble() * s.Height * 0.62;
                        double r = rnd.NextDouble() < 0.08 ? 2.6 : 1 + rnd.NextDouble();
                        dc.DrawEllipse(B("#FFFFFF", 0.35 + rnd.NextDouble() * 0.6), null, new Point(x, y), r, r);
                    }
                },
            },
            new Layer
            {
                Name = "Moon",
                Draw = (dc, s) =>
                {
                    var c = new Point(s.Width * 0.8, s.Height * 0.2);
                    dc.DrawEllipse(Glow("#BFD2FF", 0.45), null, c, 230, 230);
                    dc.DrawEllipse(B("#F4F1E4"), null, c, 66, 66);
                    dc.DrawEllipse(B("#D9D3BF"), null, new Point(c.X - 20, c.Y - 14), 13, 13);
                    dc.DrawEllipse(B("#D9D3BF"), null, new Point(c.X + 18, c.Y + 20), 9, 9);
                    dc.DrawEllipse(B("#E2DDCB"), null, new Point(c.X + 24, c.Y - 22), 6, 6);
                },
            },
            new Layer { Name = "Far skyline", Kind = LayerKind.Shape, Opacity = 0.9, Draw = (dc, s) => Skyline(dc, s, 11, s.Height * 0.5, "#2A2C5A", "#8FA6FF", 0.18) },
            new Layer { Name = "Near skyline", Kind = LayerKind.Shape, Draw = (dc, s) => Skyline(dc, s, 23, s.Height * 0.36, "#0B0D22", "#FFD27A", 0.4) },
            new Layer
            {
                Name = "Street glow", Blend = "Screen",
                Draw = (dc, s) => dc.DrawRectangle(Vertical(("#00FF9A5A", 0), ("#55FF9A5A", 1)), null, new Rect(0, s.Height * 0.78, s.Width, s.Height * 0.22)),
            },
            new Layer { Name = "Cool grade", Kind = LayerKind.Adjustment, Adjust = new Adjust(Contrast: 10, Saturation: 8, Warmth: -18) },
            new Layer
            {
                Name = "After Dark", Kind = LayerKind.Text,
                Draw = (dc, s) =>
                {
                    var ft = Text("AFTER DARK", 132, B("#FFFFFF", 0.92), FontWeights.Black);
                    dc.DrawText(ft, new Point(110, 120));
                    dc.DrawText(Text("A city that never sleeps", 40, B("#C9D6FF", 0.9), FontWeights.SemiLight), new Point(116, 300));
                },
            },
        ],
    };

    private static void Skyline(DrawingContext dc, Size s, int seed, double tallest, string body, string light, double lit)
    {
        var rnd = new Random(seed);
        var bodyBrush = B(body);
        var lightBrush = B(light, 0.9);
        double x = -20;
        while (x < s.Width)
        {
            double w = 70 + rnd.Next(0, 110);
            double h = tallest * (0.35 + rnd.NextDouble() * 0.65);
            double top = s.Height - h;
            dc.DrawRectangle(bodyBrush, null, new Rect(x, top, w, h));
            if (rnd.NextDouble() < 0.25) dc.DrawRectangle(bodyBrush, null, new Rect(x + w * 0.4, top - 40, w * 0.2, 40)); // roof box
            if (rnd.NextDouble() < 0.15) dc.DrawRectangle(bodyBrush, null, new Rect(x + w * 0.48, top - 110, 4, 110));   // antenna
            for (double wy = top + 16; wy < s.Height - 20; wy += 22)
                for (double wx = x + 10; wx < x + w - 14; wx += 18)
                    if (rnd.NextDouble() < lit) dc.DrawRectangle(lightBrush, null, new Rect(wx, wy, 8, 11));
            x += w + rnd.Next(4, 16);
        }
    }

    // ----- Bakery Flyer (poster) -----

    private static Project MakeBakery() => new()
    {
        Title = "Bakery Flyer",
        FileName = "Sunrise Bakery Flyer.phk",
        Width = 1200, Height = 1600,
        Color = "#E25C7A",
        Kind = "Flyer",
        Description = "A grand-opening flyer: paper background, confetti, a cupcake drawn from shapes and three text layers.",
        LastOpened = DateTime.Today.AddDays(-3).AddHours(14).AddMinutes(5),
        Starred = true,
        Layers =
        [
            new Layer { Name = "Paper", Locked = true, Draw = (dc, s) => dc.DrawRectangle(Vertical(("#FFF6EC", 0), ("#FCE3D8", 1)), null, new Rect(s)) },
            new Layer
            {
                Name = "Confetti", Kind = LayerKind.Shape, Opacity = 0.85,
                Draw = (dc, s) =>
                {
                    var rnd = new Random(5);
                    string[] colors = ["#F59EB5", "#FFD27A", "#8BD3C7", "#B7A6FF", "#FF8E6E"];
                    for (int i = 0; i < 90; i++)
                    {
                        var brush = B(colors[i % colors.Length]);
                        double x = rnd.NextDouble() * s.Width, y = rnd.NextDouble() * s.Height;
                        if (y > s.Height * 0.28 && y < s.Height * 0.72 && x > s.Width * 0.2 && x < s.Width * 0.8) continue;
                        if (i % 3 == 0) dc.DrawEllipse(brush, null, new Point(x, y), 9, 9);
                        else
                        {
                            dc.PushTransform(new RotateTransform(rnd.Next(0, 180), x, y));
                            dc.DrawRoundedRectangle(brush, null, new Rect(x - 14, y - 5, 28, 10), 4, 4);
                            dc.Pop();
                        }
                    }
                },
            },
            new Layer
            {
                Name = "Cupcake", Kind = LayerKind.Shape,
                Draw = (dc, s) =>
                {
                    double cx = s.Width / 2, top = s.Height * 0.33;
                    dc.DrawEllipse(B("#000000", 0.08), null, new Point(cx, top + 520), 230, 30);                                  // shadow
                    dc.DrawGeometry(Vertical(("#F2A65A", 0), ("#D9822B", 1)), null,
                        Poly(new(cx - 200, top + 270), new(cx + 200, top + 270), new(cx + 160, top + 520), new(cx - 160, top + 520))); // wrapper
                    for (int i = -3; i <= 3; i++)
                        dc.DrawLine(new Pen(B("#C4701F", 0.6), 6), new Point(cx + i * 52, top + 278), new Point(cx + i * 41, top + 512));
                    dc.DrawEllipse(B("#F7B6C8"), null, new Point(cx, top + 250), 235, 90);                                         // frosting
                    dc.DrawEllipse(B("#F59EB5"), null, new Point(cx, top + 175), 185, 85);
                    dc.DrawEllipse(B("#F7B6C8"), null, new Point(cx, top + 110), 125, 70);
                    dc.DrawEllipse(B("#FFFFFF", 0.45), null, new Point(cx - 60, top + 95), 34, 16);
                    var rnd = new Random(9);
                    string[] sprinkles = ["#FFD27A", "#8BD3C7", "#B7A6FF", "#FFFFFF"];
                    for (int i = 0; i < 34; i++)
                    {
                        double x = cx + (rnd.NextDouble() - 0.5) * 380, y = top + 90 + rnd.NextDouble() * 190;
                        dc.PushTransform(new RotateTransform(rnd.Next(0, 180), x, y));
                        dc.DrawRoundedRectangle(B(sprinkles[i % 4]), null, new Rect(x - 9, y - 3, 18, 6), 3, 3);
                        dc.Pop();
                    }
                    dc.DrawEllipse(B("#D7263D"), null, new Point(cx, top + 20), 40, 40);                                        // cherry
                    dc.DrawEllipse(B("#FFFFFF", 0.5), null, new Point(cx - 13, top + 8), 10, 7);
                    dc.DrawLine(new Pen(B("#6B3E26"), 7), new Point(cx + 8, top - 16), new Point(cx + 34, top - 70));
                },
            },
            new Layer
            {
                Name = "Sunrise Bakery", Kind = LayerKind.Text,
                Draw = (dc, s) =>
                {
                    Centered(dc, Text("Sunrise Bakery", 112, B("#7A2E3B"), FontWeights.Bold, Script), s.Width / 2, 110);
                    Centered(dc, Text("FRESH EVERY MORNING", 34, B("#C0566B"), FontWeights.SemiBold), s.Width / 2, 290);
                },
            },
            new Layer
            {
                Name = "Grand opening", Kind = LayerKind.Text,
                Draw = (dc, s) =>
                {
                    var band = new Rect(120, s.Height * 0.74, s.Width - 240, 150);
                    dc.DrawRoundedRectangle(B("#7A2E3B"), null, band, 75, 75);
                    Centered(dc, Text("GRAND OPENING", 78, B("#FFF6EC"), FontWeights.Black), s.Width / 2, band.Top + 26);
                },
            },
            new Layer
            {
                Name = "Date and address", Kind = LayerKind.Text,
                Draw = (dc, s) =>
                {
                    Centered(dc, Text("Saturday, 8:00 AM", 54, B("#7A2E3B"), FontWeights.SemiBold), s.Width / 2, s.Height * 0.74 + 190);
                    Centered(dc, Text("Free coffee with every pastry · 41 Orchard Road", 32, B("#9C4A5A"), FontWeights.Normal), s.Width / 2, s.Height * 0.74 + 270);
                },
            },
        ],
    };

    // ----- Team badge (logo with a transparent background) -----

    private static Project MakeBadge() => new()
    {
        Title = "Riverside Hawks Badge",
        FileName = "Riverside Hawks Badge.phk",
        Width = 1024, Height = 1024,
        Color = "#14B8A6",
        Kind = "Logo",
        Description = "A team badge on a transparent background, so the checkerboard shows through around it.",
        LastOpened = DateTime.Today.AddDays(-6).AddHours(11).AddMinutes(30),
        Transparent = true,
        Dpi = 72,
        Layers =
        [
            new Layer
            {
                Name = "Shield", Kind = LayerKind.Shape,
                Draw = (dc, s) =>
                {
                    double cx = s.Width / 2;
                    Geometry Shield(double inset) => Poly(new(cx, 90 + inset), new(s.Width - 150 - inset, 200 + inset), new(s.Width - 170 - inset, 600),
                        new(cx, 930 - inset * 1.4), new(170 + inset, 600), new(150 + inset, 200 + inset));
                    dc.DrawGeometry(B("#0B3B3A"), null, Shield(0));
                    dc.DrawGeometry(Vertical(("#18C3AE", 0), ("#0E7C72", 1)), null, Shield(26));
                    dc.DrawGeometry(null, new Pen(B("#FFFFFF", 0.85), 10), Shield(46));
                },
            },
            new Layer
            {
                Name = "Hawk", Kind = LayerKind.Shape,
                Draw = (dc, s) =>
                {
                    double cx = s.Width / 2;
                    var white = B("#FFFFFF");
                    // wings
                    dc.DrawGeometry(white, null, Poly(new(cx - 30, 470), new(cx - 300, 330), new(cx - 250, 400), new(cx - 310, 410), new(cx - 240, 460), new(cx - 290, 480), new(cx - 70, 540)));
                    dc.DrawGeometry(white, null, Poly(new(cx + 30, 470), new(cx + 300, 330), new(cx + 250, 400), new(cx + 310, 410), new(cx + 240, 460), new(cx + 290, 480), new(cx + 70, 540)));
                    // body and head
                    dc.DrawGeometry(white, null, Poly(new(cx, 330), new(cx + 62, 380), new(cx + 52, 560), new(cx, 640), new(cx - 52, 560), new(cx - 62, 380)));
                    dc.DrawGeometry(B("#FFC24B"), null, Poly(new(cx - 18, 382), new(cx + 18, 382), new(cx, 420)));
                    dc.DrawEllipse(B("#0B3B3A"), null, new Point(cx - 24, 364), 8, 8);
                    dc.DrawEllipse(B("#0B3B3A"), null, new Point(cx + 24, 364), 8, 8);
                },
            },
            new Layer
            {
                Name = "Team name", Kind = LayerKind.Text,
                Draw = (dc, s) =>
                {
                    var ribbon = new Rect(120, 655, s.Width - 240, 120);
                    dc.DrawRoundedRectangle(B("#FFC24B"), new Pen(B("#0B3B3A"), 10), ribbon, 22, 22);
                    Centered(dc, Text("RIVERSIDE HAWKS", 64, B("#0B3B3A"), FontWeights.Black), s.Width / 2, ribbon.Top + 22);
                    Centered(dc, Text("EST. 2026", 30, B("#FFFFFF"), FontWeights.Bold), s.Width / 2, 236);
                },
            },
            new Layer { Name = "Punchy", Kind = LayerKind.Adjustment, Adjust = new Adjust(Contrast: 6, Saturation: 10), Visible = false },
        ],
    };
}
