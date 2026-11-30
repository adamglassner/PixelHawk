using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PixelHawk.Models;
using PixelHawk.Views;

namespace PixelHawk.Services;

/// <summary>
/// <c>PixelHawk.exe --screenshots &lt;folder&gt;</c>: captures every page and every sample image in the Editor, in
/// light and dark mode, as PNGs, then exits. Used by CI to publish screenshots.
/// </summary>
public static class Screenshots
{
    public static string? OutputFolder { get; set; }
    public static bool IsRunning => OutputFolder != null;

    private const double Width = 1440, Height = 920, Scale = 1.25;
    private static int _failures;

    public static async Task<int> RunAsync(MainWindow window)
    {
        Directory.CreateDirectory(OutputFolder!);
        window.WindowState = WindowState.Normal;
        window.Left = 0; window.Top = 0;
        window.Width = Width; window.Height = Height;
        await SelfTest.Idle();

        int n = 1;
        foreach (var mode in new[] { AppTheme.Light, AppTheme.Dark })
        {
            App.ApplyTheme(mode);
            string m = mode.ToLowerInvariant();
            foreach (var module in ModuleCatalog.All)
            {
                window.GoTo(module.Key, force: true);
                await Capture(window, $"{n++:00}-{module.Key}-{m}");
            }

            foreach (var p in SampleProjects.All)
            {
                window.OpenProject(p);
                await Capture(window, $"{n++:00}-editor-{p.Title.ToLowerInvariant().Replace(' ', '-')}-{m}");
            }

            window.OpenProject(SampleProjects.NightCity);
            if (window.CurrentPage is EditorView e1)
            {
                e1.SelectTool("brush");
                e1.SetQuickAdjust(new Adjust(Brightness: 12, Contrast: 20, Saturation: 35, Warmth: 25));
            }
            await Capture(window, $"{n++:00}-editor-quick-adjust-{m}");
            if (window.CurrentPage is EditorView e2) { e2.SetQuickAdjust(default); e2.SelectTool("move"); }

            window.OpenProject(SampleProjects.Badge);
            if (window.CurrentPage is EditorView e3) { e3.SelectTool("zoom"); e3.SetZoom(2); }
            await Capture(window, $"{n++:00}-editor-zoom-200-{m}");
            if (window.CurrentPage is EditorView e4) e4.SelectTool("move");
        }
        return _failures;
    }

    private static async Task Capture(Window window, string name)
    {
        try
        {
            await SelfTest.Idle();
            await Task.Delay(150);
            await SelfTest.Idle();
            var root = (FrameworkElement)window.Content;
            var bmp = new RenderTargetBitmap((int)(root.ActualWidth * Scale), (int)(root.ActualHeight * Scale), 96 * Scale, 96 * Scale, PixelFormats.Pbgra32);
            bmp.Render(root);
            var png = new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(bmp));
            using var file = File.Create(Path.Combine(OutputFolder!, name + ".png"));
            png.Save(file);
        }
        catch (Exception ex)
        {
            _failures++;
            File.WriteAllText(Path.Combine(OutputFolder!, name + ".error.txt"), ex.ToString());
        }
    }
}
