using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using PixelHawk.Models;
using PixelHawk.Services;

namespace PixelHawk.Views;

/// <summary>Projects: every image with filters (all, starred, shared, by kind), shown as picture cards, plus preset
/// sizes for new images.</summary>
public sealed class ProjectsView : UserControl
{
    /// <summary>Sizes for a new image (name, glyph, width, height, note).</summary>
    public static readonly (string Name, string Glyph, int Width, int Height, string Note)[] Presets =
    [
        ("Custom size", Ic.Add, 0, 0, "Any width, height and resolution"),
        ("Photo 6 × 4 in", Ic.Camera, 1800, 1200, "300 ppi, for printing"),
        ("Square post", Ic.Image, 1080, 1080, "Instagram and Facebook"),
        ("Story", Ic.Image, 1080, 1920, "Phone screen, 9:16"),
        ("Full HD wallpaper", Ic.Frame, 1920, 1080, "Desktop, 16:9"),
        ("4K wallpaper", Ic.Frame, 3840, 2160, "Desktop, 16:9"),
        ("Letter poster", Ic.Document, 2550, 3300, "8.5 × 11 in at 300 ppi"),
        ("A4 poster", Ic.Document, 2480, 3508, "210 × 297 mm at 300 ppi"),
        ("Web banner", Ic.Globe, 1500, 500, "Header or cover image"),
        ("App icon", Ic.Apps, 1024, 1024, "Transparent background"),
    ];

    private readonly UniformGrid _grid = new() { Columns = 3, Margin = new Thickness(0, 0, -16, 0) };
    private string _filter = "All";

    public ProjectsView()
    {
        var root = new StackPanel();

        var header = new DockPanel { Margin = new Thickness(0, 0, 0, 20) };
        var actions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        actions.Children.Add(Ui.SoonButton("Opening your own photos", Ic.FolderOpen, "Open…", "GhostButton", "Open an image (Ctrl+O)").Also(b => b.Margin = new Thickness(0, 0, 8, 0)));
        actions.Children.Add(Ui.SoonButton("Creating a new image", Ic.Add, "New image", "PrimaryButton", "New image (Ctrl+N)"));
        DockPanel.SetDock(actions, Dock.Right);
        header.Children.Add(actions);
        var titles = new StackPanel();
        titles.Children.Add(new TextBlock { Text = "Projects", Style = Ui.S("PageTitle") });
        titles.Children.Add(new TextBlock { Text = $"{SampleProjects.All.Length} sample images · {SampleProjects.All.Sum(p => p.Layers.Length)} layers", Style = Ui.S("Muted"), FontSize = 14, Margin = new Thickness(0, 4, 0, 0) });
        header.Children.Add(titles);
        root.Children.Add(header);

        // Filters
        var bar = new DockPanel { Margin = new Thickness(0, 0, 0, 18) };
        bar.Children.Add(Ui.SearchBox("Search images…", 300).Also(s => { DockPanel.SetDock(s, Dock.Right); }));
        var chips = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var f in new[] { "All", "Starred", "Shared", "Photo", "Wallpaper", "Flyer", "Logo" })
        {
            var rb = new RadioButton { Style = Ui.S("ChipRadio"), Content = f, GroupName = "ProjectFilter", IsChecked = f == "All", Margin = new Thickness(0, 0, 8, 0) };
            var key = f;
            rb.Checked += (_, _) => { _filter = key; Fill(); };
            chips.Children.Add(rb);
        }
        bar.Children.Add(chips);
        root.Children.Add(bar);

        root.Children.Add(_grid);
        Fill();

        // New image presets
        root.Children.Add(new TextBlock { Text = "Start something new", Style = Ui.S("CardTitle"), Margin = new Thickness(0, 26, 0, 12) });
        var presets = new UniformGrid { Columns = 5, Margin = new Thickness(0, 0, -12, 0) };
        foreach (var p in Presets) presets.Children.Add(PresetCard(p).Also(c => c.Margin = new Thickness(0, 0, 12, 12)));
        root.Children.Add(presets);
        Content = root;
    }

    public IEnumerable<Project> Shown => _filter switch
    {
        "Starred" => SampleProjects.Recent.Where(p => p.Starred),
        "Shared" => SampleProjects.Recent.Where(p => p.Shared),
        "All" => SampleProjects.Recent,
        _ => SampleProjects.Recent.Where(p => p.Kind == _filter),
    };

    public void SetFilter(string filter)
    {
        _filter = filter;
        Fill();
    }

    private void Fill()
    {
        _grid.Children.Clear();
        var shown = Shown.ToList();
        foreach (var p in shown) _grid.Children.Add(ProjectCard(p).Also(c => c.Margin = new Thickness(0, 0, 16, 16)));
        if (shown.Count == 0)
            _grid.Children.Add(Ui.Card(Ui.Text("No images match this filter.", muted: true)).Also(c => c.Margin = new Thickness(0, 0, 16, 16)));
    }

    /// <summary>A picture card: the flattened image on a checkerboard if transparent, with title, size and layers.</summary>
    public static Button ProjectCard(Project p, double previewHeight = 190)
    {
        var sp = new StackPanel();
        var preview = new Border { Height = previewHeight, CornerRadius = new CornerRadius(10), ClipToBounds = true, Margin = new Thickness(0, 0, 0, 12) };
        preview.SetResourceReference(Border.BackgroundProperty, "Brush.Canvas");
        var pic = new Grid { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12) };
        var thumb = Imaging.Thumbnail(p.Composite, 520);
        if (p.Transparent)
            pic.Children.Add(new Border { Background = Imaging.Checkerboard(Brushes.White, new SolidColorBrush(Color.FromRgb(0xE3, 0xE1, 0xE8)), 6) });
        pic.Children.Add(new Image { Source = thumb, Stretch = Stretch.Uniform, MaxHeight = previewHeight - 24 });
        preview.Child = pic;
        sp.Children.Add(preview);

        var top = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
        top.Children.Add(Ui.Dot(p.Color, 8).Also(x => { x.Margin = new Thickness(0, 0, 8, 0); DockPanel.SetDock(x, Dock.Left); }));
        if (p.Starred) top.Children.Add(Ui.Icon(Ic.Star, 13, "Brush.Amber", filled: true).Also(i => DockPanel.SetDock(i, Dock.Right)));
        if (p.Shared) top.Children.Add(Ui.Icon(Ic.People, 13, "Brush.TextMuted").Also(i => { DockPanel.SetDock(i, Dock.Right); i.Margin = new Thickness(0, 0, 6, 0); i.ToolTip = "Shared"; }));
        top.Children.Add(Ui.Text(p.Kind, muted: true, size: 11.5));
        sp.Children.Add(top);
        sp.Children.Add(Ui.Text(p.Title, size: 14.5, weight: FontWeights.SemiBold));
        sp.Children.Add(Ui.Text(p.FileName, muted: true, size: 11.5).Also(t => t.Margin = new Thickness(0, 2, 0, 10)));
        var foot = new DockPanel();
        foot.Children.Add(Ui.Text(When.Ago(p.LastOpened), muted: true, size: 11.5).Also(t => DockPanel.SetDock(t, Dock.Right)));
        foot.Children.Add(Ui.Text($"{p.SizeText} · {p.LayersText}", size: 11.5, brushKey: "Brush.Accent"));
        sp.Children.Add(foot);

        var button = new Button { Style = Ui.S("CardButton"), Content = new Border { Style = Ui.S("Card"), Padding = new Thickness(14), Child = sp }, ToolTip = p.Description };
        button.Click += (_, _) => MainWindow.Instance?.OpenProject(p);
        System.Windows.Automation.AutomationProperties.SetName(button, p.Title);
        return button;
    }

    private static FrameworkElement PresetCard((string Name, string Glyph, int Width, int Height, string Note) p)
    {
        var sp = new StackPanel();
        // A little outline in the preset's shape.
        double max = 46, w = p.Width == 0 ? max : max * Math.Min(1, p.Width / (double)Math.Max(p.Width, p.Height)), h = p.Height == 0 ? max : max * Math.Min(1, p.Height / (double)Math.Max(p.Width, p.Height));
        var shapeBox = new Grid { Height = 52, Margin = new Thickness(0, 0, 0, 10) };
        var outline = new Border { Width = w, Height = h, CornerRadius = new CornerRadius(5), BorderThickness = new Thickness(2), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center };
        outline.SetResourceReference(Border.BorderBrushProperty, "Brush.Accent");
        outline.SetResourceReference(Border.BackgroundProperty, "Brush.AccentSoft");
        outline.Child = Ui.Icon(p.Glyph, 14, "Brush.Accent").Also(i => i.HorizontalAlignment = HorizontalAlignment.Center);
        shapeBox.Children.Add(outline);
        sp.Children.Add(shapeBox);
        sp.Children.Add(Ui.Text(p.Name, size: 13, weight: FontWeights.SemiBold));
        sp.Children.Add(Ui.Text(p.Width == 0 ? "Choose a size" : $"{p.Width:N0} × {p.Height:N0} px", size: 11.5, brushKey: "Brush.Accent").Also(t => t.Margin = new Thickness(0, 2, 0, 0)));
        sp.Children.Add(Ui.Text(p.Note, muted: true, size: 11.5));
        var b = new Button { Style = Ui.S("CardButton"), Content = new Border { Style = Ui.S("Card"), Padding = new Thickness(14), Child = sp }, Tag = $"New {p.Name.ToLowerInvariant()} images" };
        b.Click += (s, _) => Toaster.Soon(s);
        System.Windows.Automation.AutomationProperties.SetName(b, p.Name);
        return b;
    }
}
