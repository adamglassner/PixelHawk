using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using PixelHawk.Models;
using PixelHawk.Views;

namespace PixelHawk.Services;

/// <summary>
/// <c>PixelHawk.exe --self-test &lt;file&gt;</c>: checks the image engine (flattening, adjustment layers, Quick adjust,
/// histograms, reading pixels) on every sample image, then opens every page in light and dark mode, every image in the
/// Editor, picks every tool, zooms, uses the eyedropper, swaps colors, hides layers and changes layer opacity.
/// Writes PASS/FAIL lines to the file and exits with the number of failures. Used by CI.
/// </summary>
public static class SelfTest
{
    public static string? OutputFile { get; set; }
    public static bool IsRunning => OutputFile != null;

    private static readonly List<string> Lines = [];
    private static int _failures;

    public static void RecordUnhandled(Exception ex) => Fail("unhandled", ex);

    private static void Pass(string what) => Lines.Add($"PASS  {what}");

    private static void Fail(string what, Exception ex)
    {
        _failures++;
        Lines.Add($"FAIL  {what}: {ex.GetType().Name}: {ex.Message}");
    }

    private static async Task Check(string what, Func<Task> action)
    {
        try { await action(); Pass(what); }
        catch (Exception ex) { Fail(what, ex); }
    }

    private static Task Check(string what, Action action) => Check(what, () => { action(); return Task.CompletedTask; });

    private static void Expect(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    public static Task Idle() => Application.Current.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle).Task;

    private static async Task<EditorView> Open(MainWindow window, Project project)
    {
        window.OpenProject(project);
        await Idle();
        var view = window.CurrentPage as EditorView ?? throw new InvalidOperationException("Editor not shown");
        Expect(view.Project == project, $"opened {project.Title} but the Editor shows {view.Project.Title}");
        return view;
    }

    /// <summary>A 2×2 image: red, green, blue and 50%-gray pixels (opaque), as Pbgra32 bytes.</summary>
    private static byte[] Swatch() =>
    [
        0, 0, 255, 255,     0, 255, 0, 255,
        255, 0, 0, 255,     128, 128, 128, 255,
    ];

    public static async Task<int> RunAsync(MainWindow window)
    {
        Lines.Add($"PixelHawk {App.VersionText} self-test, {DateTime.Now:yyyy-MM-dd h:mm tt}");

        await Check("adjustments change pixels the right way", () =>
        {
            var px = Swatch();
            Imaging.ApplyInPlace(px, new Adjust(Saturation: -100));
            for (int i = 0; i < px.Length; i += 4) Expect(px[i] == px[i + 1] && px[i + 1] == px[i + 2], $"saturation -100 leaves pixel {i / 4} colored ({px[i + 2]},{px[i + 1]},{px[i]})");

            var a = Swatch();
            double before = Imaging.MeanLuminance(a);
            Imaging.ApplyInPlace(a, new Adjust(Brightness: 50));
            Expect(Imaging.MeanLuminance(a) > before + 20, "brightness +50 should lighten");

            var w = Swatch();
            Imaging.ApplyInPlace(w, new Adjust(Warmth: 60));
            Expect(w[14] > 128 && w[12] < 128, $"warmth +60 should push gray toward orange (got R{w[14]} B{w[12]})");

            var c = Swatch();
            Imaging.ApplyInPlace(c, new Adjust(Contrast: -100));
            Expect(Math.Abs(c[2] - 128) <= 2 && Math.Abs(c[5] - 128) <= 2, "contrast -100 should flatten to gray");

            var none = Swatch();
            Imaging.ApplyInPlace(none, default);
            Expect(none.SequenceEqual(Swatch()), "no adjustment should leave pixels alone");
        });

        await Check("histogram and pixel reading", () =>
        {
            var px = Swatch();
            var h = Imaging.Histogram(px);
            Expect(h.Sum() == 4, $"histogram counts {h.Sum()} pixels, expected 4");
            Expect(h[128] == 1, "the gray pixel should land in bin 128");
            var red = Imaging.PixelAt(px, 2, 2, 0, 0);
            Expect(red is Color r && r.R == 255 && r.G == 0 && r.B == 0, "pixel (0,0) should be red");
            Expect(Imaging.PixelAt(px, 2, 2, 2, 0) == null, "pixels outside the image are null");
            Expect(Imaging.Hex(Color.FromRgb(255, 136, 0)) == "#FF8800", "hex colors");
        });

        foreach (var p in SampleProjects.All)
        {
            await Check($"{p.Title}: flattens at full size", () =>
            {
                var bmp = p.Composite;
                Expect(bmp.PixelWidth == p.Width && bmp.PixelHeight == p.Height, $"composite is {bmp.PixelWidth}×{bmp.PixelHeight}");
                var px = Imaging.Pixels(bmp);
                var h = Imaging.Histogram(px);
                int used = h.Count(v => v > 0);
                Expect(used > 30, $"only {used} brightness levels: the picture looks empty");
                int opaque = h.Sum();
                if (p.Transparent) Expect(opaque < p.Width * p.Height, "transparent image has no transparent pixels");
                else Expect(opaque == p.Width * p.Height, $"{p.Width * p.Height - opaque} transparent pixels in an opaque image");
            });

            await Check($"{p.Title}: hiding a layer changes the picture", () =>
            {
                var layer = p.Layers.Last(l => l.Kind != LayerKind.Adjustment);
                var before = Imaging.Pixels(p.Composite);
                layer.Visible = false;
                var after = Imaging.Pixels(p.Composite);
                layer.Visible = true;
                Expect(!before.SequenceEqual(after), $"hiding {layer.Name} changed nothing");
                Expect(Imaging.Pixels(p.Composite).SequenceEqual(before), "showing it again didn't bring the picture back");
            });

            var adjustment = p.Layers.FirstOrDefault(l => l.Kind == LayerKind.Adjustment);
            if (adjustment != null)
                await Check($"{p.Title}: adjustment layer \"{adjustment.Name}\" works", () =>
                {
                    bool was = adjustment.Visible;
                    adjustment.Visible = true;
                    var on = Imaging.Pixels(p.Composite);
                    adjustment.Visible = false;
                    var off = Imaging.Pixels(p.Composite);
                    adjustment.Visible = was;
                    Expect(!on.SequenceEqual(off), "turning the adjustment layer on and off changed nothing");
                });
        }

        await Check("every tool has a unique name, icon and shortcut", () =>
        {
            Expect(Tools.All.Select(t => t.Key).Distinct().Count() == Tools.All.Count, "duplicate tool keys");
            var keys = Tools.All.Where(t => t.Shortcut != System.Windows.Input.Key.None).Select(t => t.Shortcut).ToList();
            Expect(keys.Distinct().Count() == keys.Count, "two tools share a shortcut");
            Expect(Tools.All.All(t => !string.IsNullOrEmpty(t.Glyph) && !string.IsNullOrEmpty(t.Hint)), "a tool is missing its icon or hint");
        });

        foreach (var mode in new[] { AppTheme.Light, AppTheme.Dark })
        {
            App.ApplyTheme(mode);
            foreach (var module in ModuleCatalog.All)
                await Check($"{mode}: open {module.Title}", async () =>
                {
                    window.GoTo(module.Key, force: true);
                    await Idle();
                    Expect(window.CurrentPage != null, "no page");
                });

            foreach (var p in SampleProjects.All)
                await Check($"{mode}: Editor shows {p.Title}", async () =>
                {
                    var view = await Open(window, p);
                    Expect(view.DisplayPixels.Length == p.Width * p.Height * 4, "display pixels are the wrong size");
                    Expect(view.Histogram.Sum() > 0, "empty histogram");
                    Expect(view.Zoom > 0.04 && view.Zoom <= 4, $"fit zoom is {view.Zoom}");
                });
        }
        App.ApplyTheme(AppTheme.Light);

        var editor = await Open(window, SampleProjects.Lakeside);

        await Check("Editor: every tool can be picked", async () =>
        {
            foreach (var t in Tools.All)
            {
                editor.SelectTool(t.Key);
                await Idle();
                Expect(editor.Tool == t, $"picked {t.Name} but {editor.Tool.Name} is active");
            }
            editor.SelectTool("move");
        });

        await Check("Editor: zoom in, out, 100% and fit", async () =>
        {
            editor.SetZoom(1);
            await Idle();
            Expect(Math.Abs(editor.Zoom - 1) < 0.001, "100% didn't stick");
            editor.ZoomIn();
            Expect(editor.Zoom > 1.01, "zoom in didn't zoom in");
            editor.ZoomOut();
            editor.ZoomOut();
            Expect(editor.Zoom < 0.99, "zoom out didn't zoom out");
            for (int i = 0; i < 30; i++) editor.ZoomIn();
            Expect(Math.Abs(editor.Zoom - 16) < 0.001, $"max zoom is {editor.Zoom}, expected 1600%");
            for (int i = 0; i < 30; i++) editor.ZoomOut();
            Expect(Math.Abs(editor.Zoom - 0.05) < 0.001, $"min zoom is {editor.Zoom}, expected 5%");
            editor.FitOnScreen();
            await Idle();
            Expect(editor.Zoom > 0.1 && editor.Zoom < 1, $"fit is {editor.Zoom}");
        });

        await Check("Editor: eyedropper and colors", () =>
        {
            editor.ResetColors();
            Expect(editor.ForegroundColor == Colors.Black && editor.BackgroundColor == Colors.White, "default colors aren't black and white");
            Expect(editor.PickColor(SampleProjects.Lakeside.Width / 2, 40), "picking a sky pixel failed");
            var picked = editor.ForegroundColor;
            Expect(picked != Colors.Black && picked.B > picked.G, $"sky color {Imaging.Hex(picked)} doesn't look like an evening sky");
            editor.SwapColors();
            Expect(editor.BackgroundColor == picked && editor.ForegroundColor == Colors.White, "swap didn't swap");
            Expect(!editor.PickColor(-5, 10), "picking outside the image should do nothing");
            editor.ResetColors();
        });

        await Check("Editor: Quick adjust changes the picture and the histogram", async () =>
        {
            double before = Imaging.MeanLuminance(editor.DisplayPixels);
            editor.SetQuickAdjust(new Adjust(Brightness: 40));
            await Idle();
            double after = Imaging.MeanLuminance(editor.DisplayPixels);
            Expect(after > before + 10, $"brightness +40 moved the mean from {before:0.0} to {after:0.0}");
            editor.SetQuickAdjust(default);
            await Idle();
            Expect(Math.Abs(Imaging.MeanLuminance(editor.DisplayPixels) - before) < 0.01, "reset didn't restore the picture");
        });

        await Check("Editor: hide a layer and change its opacity", async () =>
        {
            var p = SampleProjects.Lakeside;
            var sun = p.FindLayer("Sun")!;
            var before = editor.DisplayPixels;
            editor.ToggleLayer(sun);
            editor.RefreshDisplay();
            await Idle();
            Expect(!sun.Visible && !before.SequenceEqual(editor.DisplayPixels), "hiding the sun changed nothing on screen");
            editor.ToggleLayer(sun);
            editor.SelectLayer(sun);
            sun.Opacity = 0.3;
            editor.RefreshDisplay();
            Expect(!before.SequenceEqual(editor.DisplayPixels), "30% opacity changed nothing");
            sun.Opacity = 1;
            editor.RefreshDisplay();
            Expect(before.SequenceEqual(editor.DisplayPixels), "back to 100% isn't the same picture");
        });

        await Check("Projects: filters", async () =>
        {
            window.GoTo("projects", force: true);
            await Idle();
            var view = window.CurrentPage as ProjectsView ?? throw new InvalidOperationException("Projects not shown");
            Expect(view.Shown.Count() == SampleProjects.All.Length, "All doesn't show every image");
            view.SetFilter("Starred");
            Expect(view.Shown.All(p => p.Starred) && view.Shown.Any(), "Starred filter");
            view.SetFilter("Logo");
            Expect(view.Shown.Single() == SampleProjects.Badge, "Logo filter");
        });

        Lines.Add(_failures == 0 ? "All checks passed." : $"{_failures} check(s) failed.");
        try { File.WriteAllLines(OutputFile!, Lines); } catch { /* CI shows the exit code either way */ }
        return _failures;
    }
}
