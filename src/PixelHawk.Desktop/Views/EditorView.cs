using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using PixelHawk.Models;
using PixelHawk.Services;
using Path = System.Windows.Shapes.Path;

namespace PixelHawk.Views;

/// <summary>
/// The Editor, laid out like Photoshop and GIMP: open images as tabs, a tool options bar, the toolbox on the left with
/// foreground and background colors, the image in a grey workspace (zoom, scroll, checkerboard behind transparency),
/// and panels on the right (histogram, quick adjust, layers). A status bar shows the zoom, image size and the pixel
/// under the pointer. Hand, Zoom and Eyedropper work; the Quick adjust sliders, layer visibility and layer opacity
/// change the picture for real; painting and the other tools say they're coming soon.
/// </summary>
public sealed class EditorView : UserControl
{
    private static readonly double[] ZoomLevels = [0.05, 1 / 12.0, 0.125, 1 / 6.0, 0.25, 1 / 3.0, 0.5, 2 / 3.0, 1, 1.5, 2, 3, 4, 6, 8, 12, 16];
    /// <summary>The tool stays picked when you switch images or pages, like in Photoshop.</summary>
    private static string _lastTool = "move";
    private static Color _fg = Colors.Black, _bg = Colors.White;

    public Project Project { get; }
    public ToolInfo Tool { get; private set; }
    public double Zoom => _scale.ScaleX;
    public Adjust QuickAdjust { get; private set; }
    public bool ShowOriginal { get; private set; }
    public Layer? SelectedLayer { get; private set; }
    public Color ForegroundColor => _fg;
    public Color BackgroundColor => _bg;
    /// <summary>The pixels on screen (layers flattened, plus Quick adjust).</summary>
    public byte[] DisplayPixels { get; private set; } = [];
    public int[] Histogram { get; private set; } = new int[256];
    public string PointerText => _pointer.Text;

    private readonly ScaleTransform _scale = new(1, 1);
    private readonly Image _image = new() { Stretch = Stretch.Fill, SnapsToDevicePixels = true };
    private readonly Grid _paper = new();
    private readonly Border _checker = new();
    private readonly Grid _host = new();
    private readonly ScrollViewer _scroll = new() { HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false };
    private readonly StackPanel _toolbox = new();
    private readonly Dictionary<string, RadioButton> _toolButtons = [];
    private readonly DockPanel _options = new() { LastChildFill = false };
    private readonly TextBlock _zoomText = new() { FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, MinWidth = 48 };
    private readonly TextBlock _pointer = new() { VerticalAlignment = VerticalAlignment.Center };
    private readonly Border _pointerSwatch = new() { Width = 12, Height = 12, CornerRadius = new CornerRadius(3), Margin = new Thickness(0, 0, 7, 0), Visibility = Visibility.Collapsed, VerticalAlignment = VerticalAlignment.Center };
    private readonly Border _fgSwatch = new(), _bgSwatch = new();
    private readonly Path _histogramPath = new();
    private readonly TextBlock _histogramStats = new() { FontSize = 11.5, Margin = new Thickness(0, 8, 0, 0) };
    private readonly StackPanel _layerList = new();
    private readonly Slider _layerOpacity = new() { Minimum = 0, Maximum = 100, SmallChange = 1, LargeChange = 10 };
    private readonly TextBlock _layerOpacityText = new() { FontSize = 12, VerticalAlignment = VerticalAlignment.Center, MinWidth = 38, TextAlignment = TextAlignment.Right };
    private readonly TextBlock _layerBlend = new() { FontSize = 12, VerticalAlignment = VerticalAlignment.Center };
    private readonly Dictionary<string, Slider> _adjustSliders = [];
    private readonly DispatcherTimer _refresh = new() { Interval = TimeSpan.FromMilliseconds(45) };
    private bool _fitted, _syncingOpacity, _spaceHand, _panning;
    private Point _panStart;
    private double _panH, _panV;

    public EditorView(Project project)
    {
        Project = project;
        Tool = Tools.Find(_lastTool) ?? Tools.Move;
        SelectedLayer = project.Layers.LastOrDefault(l => l.Kind != LayerKind.Adjustment) ?? project.Layers.Last();
        Focusable = true;
        _refresh.Tick += (_, _) => { _refresh.Stop(); RefreshDisplay(); };

        var root = new DockPanel();
        root.SetResourceReference(BackgroundProperty, "Brush.Workspace");
        root.Children.Add(TabsBar().Also(t => DockPanel.SetDock(t, Dock.Top)));
        root.Children.Add(OptionsBar().Also(t => DockPanel.SetDock(t, Dock.Top)));
        root.Children.Add(StatusBar().Also(t => DockPanel.SetDock(t, Dock.Bottom)));
        root.Children.Add(Toolbox().Also(t => DockPanel.SetDock(t, Dock.Left)));
        root.Children.Add(Panels().Also(t => DockPanel.SetDock(t, Dock.Right)));
        root.Children.Add(Workspace());
        Content = root;

        SelectTool(Tool.Key);
        UpdateSwatches();
        RebuildLayers();
        RefreshDisplay();

        Loaded += (_, _) =>
        {
            Project.Invalidated += OnProjectInvalidated;
            App.ThemeChanged += OnThemeChanged;
        };
        Unloaded += (_, _) =>
        {
            Project.Invalidated -= OnProjectInvalidated;
            App.ThemeChanged -= OnThemeChanged;
        };
        _scroll.SizeChanged += (_, _) =>
        {
            if (!_fitted && _scroll.ViewportWidth > 0) { _fitted = true; FitOnScreen(); }
        };
    }

    // ===== Layout =====

    private FrameworkElement TabsBar()
    {
        var bar = new DockPanel { LastChildFill = false };
        var border = new Border { Child = bar, Padding = new Thickness(10, 8, 12, 0), BorderThickness = new Thickness(0, 0, 0, 1) };
        border.SetResourceReference(Border.BackgroundProperty, "Brush.PanelHeader");
        border.SetResourceReference(Border.BorderBrushProperty, "Brush.Border");

        var right = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
        right.Children.Add(Ui.ToolButton("Undo", Ic.Undo, "Undo (Ctrl+Z)"));
        right.Children.Add(Ui.ToolButton("Redo", Ic.Redo, "Redo (Ctrl+Shift+Z)"));
        right.Children.Add(Ui.Separator());
        right.Children.Add(Ui.ToolButton("Sharing images", Ic.Share, "Share"));
        right.Children.Add(Ui.SoonButton("Exporting images", Ic.Export, "Export", "PrimaryButton", "Export as JPEG, PNG, WebP… (Ctrl+Alt+Shift+W)").Also(b => { b.Margin = new Thickness(8, 0, 0, 0); b.Padding = new Thickness(12, 6, 14, 6); }));
        DockPanel.SetDock(right, Dock.Right);
        bar.Children.Add(right);

        foreach (var p in SampleProjects.All)
        {
            bool current = p == Project;
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            row.Children.Add(Ui.Dot(p.Color, 8).Also(d => d.Margin = new Thickness(0, 0, 8, 0)));
            row.Children.Add(Ui.Text(p.FileName, size: 12.5, weight: current ? FontWeights.SemiBold : FontWeights.Normal, muted: !current));
            var tab = new Border
            {
                Child = row, Padding = new Thickness(14, 8, 16, 8), Margin = new Thickness(0, 0, 4, 0), CornerRadius = new CornerRadius(9, 9, 0, 0),
                Cursor = current ? null : Cursors.Hand, BorderThickness = new Thickness(1, 1, 1, 0),
                ToolTip = $"{p.Title}\n{p.SizeText} · {p.LayersText}",
            };
            if (current)
            {
                tab.SetResourceReference(Border.BackgroundProperty, "Brush.Panel");
                tab.SetResourceReference(Border.BorderBrushProperty, "Brush.Border");
            }
            else
            {
                tab.Background = Brushes.Transparent;
                tab.BorderBrush = Brushes.Transparent;
                var target = p;
                tab.MouseLeftButtonUp += (_, _) => MainWindow.Instance?.OpenProject(target);
            }
            System.Windows.Automation.AutomationProperties.SetName(tab, p.Title);
            bar.Children.Add(tab);
        }
        return border;
    }

    private FrameworkElement OptionsBar()
    {
        var border = new Border { Child = _options, Padding = new Thickness(12, 6, 12, 6), BorderThickness = new Thickness(0, 0, 0, 1), MinHeight = 48 };
        border.SetResourceReference(Border.BackgroundProperty, "Brush.Panel");
        border.SetResourceReference(Border.BorderBrushProperty, "Brush.Border");
        return border;
    }

    private void BuildOptions()
    {
        _options.Children.Clear();

        // Zoom controls on the right, always there.
        var zoom = new StackPanel { Orientation = Orientation.Horizontal };
        zoom.Children.Add(Action(Ic.ZoomOut, "Zoom out (Ctrl+−)", ZoomOut));
        zoom.Children.Add(Action(Ic.ZoomIn, "Zoom in (Ctrl++)", ZoomIn));
        zoom.Children.Add(TextAction("100%", "Actual pixels (Ctrl+1)", () => SetZoom(1)));
        zoom.Children.Add(TextAction("Fit", "Fit on screen (Ctrl+0)", FitOnScreen));
        DockPanel.SetDock(zoom, Dock.Right);
        _options.Children.Add(zoom);

        var tile = new Border { Width = 32, Height = 32, CornerRadius = new CornerRadius(8), Margin = new Thickness(0, 0, 10, 0) };
        tile.SetResourceReference(Border.BackgroundProperty, "Brush.AccentSoft");
        tile.Child = Ui.Icon(Tool.Glyph, 16, "Brush.Accent").Also(i => i.HorizontalAlignment = HorizontalAlignment.Center);
        _options.Children.Add(tile);
        _options.Children.Add(Ui.Text(Tool.Name, size: 14, weight: FontWeights.SemiBold).Also(t => t.Margin = new Thickness(0, 0, 14, 0)));

        if (!Tool.Works)
            _options.Children.Add(Ui.Pill().Also(p => { p.Margin = new Thickness(0, 0, 14, 0); p.VerticalAlignment = VerticalAlignment.Center; }));

        foreach (var (label, value) in Tool.Options)
        {
            var chip = new Border { CornerRadius = new CornerRadius(8), Padding = new Thickness(10, 5, 8, 5), Margin = new Thickness(0, 0, 8, 0), BorderThickness = new Thickness(1), Cursor = Cursors.Hand, Tag = $"Changing {label.ToLowerInvariant()}" };
            chip.SetResourceReference(Border.BackgroundProperty, "Brush.Surface");
            chip.SetResourceReference(Border.BorderBrushProperty, "Brush.Border");
            var sp = new StackPanel { Orientation = Orientation.Horizontal };
            sp.Children.Add(Ui.Text(label + ":", muted: true, size: 12).Also(t => t.Margin = new Thickness(0, 0, 6, 0)));
            sp.Children.Add(Ui.Text(value, size: 12, weight: FontWeights.SemiBold));
            sp.Children.Add(Ui.Icon(Ic.ChevronDown, 9, "Brush.TextMuted").Also(i => i.Margin = new Thickness(6, 1, 0, 0)));
            chip.Child = sp;
            chip.MouseLeftButtonUp += (s, _) => Toaster.Soon(s);
            _options.Children.Add(chip);
        }

        if (Tool.Options.Length == 0 || Tool.Works)
            _options.Children.Add(Ui.Text(Tool.Hint, muted: true, size: 12.5).Also(t => { t.Margin = new Thickness(4, 0, 0, 0); t.MaxWidth = 520; }));
    }

    private static Button Action(string glyph, string tooltip, Action click)
    {
        var b = new Button { Style = Ui.S("BaseButton"), Padding = new Thickness(7), MinHeight = 32, MinWidth = 32, ToolTip = tooltip, Content = Ui.Icon(glyph, 15) };
        b.SetResourceReference(Control.ForegroundProperty, "Brush.Text");
        b.Click += (_, _) => click();
        System.Windows.Automation.AutomationProperties.SetName(b, tooltip);
        return b;
    }

    private static Button TextAction(string text, string tooltip, Action click)
    {
        var b = new Button { Style = Ui.S("BaseButton"), Padding = new Thickness(9, 5, 9, 5), MinHeight = 32, ToolTip = tooltip, Content = Ui.Text(text, size: 12.5, weight: FontWeights.SemiBold), Margin = new Thickness(2, 0, 0, 0) };
        b.Click += (_, _) => click();
        System.Windows.Automation.AutomationProperties.SetName(b, tooltip);
        return b;
    }

    private FrameworkElement Toolbox()
    {
        int group = -1;
        foreach (var tool in Tools.All)
        {
            if (group != -1 && tool.Group != group) _toolbox.Children.Add(new Border { Height = 1, Margin = new Thickness(8, 5, 8, 5) }.Also(b => b.SetResourceReference(Border.BackgroundProperty, "Brush.Border")));
            group = tool.Group;
            var rb = new RadioButton { GroupName = "EditorTools", ToolTip = tool.Tooltip, Tag = tool, Style = ToolRadioStyle(), Content = tool.Glyph, Margin = new Thickness(0, 1, 0, 1) };
            var t = tool;
            rb.Checked += (_, _) => { if (Tool != t) SelectTool(t.Key); };
            System.Windows.Automation.AutomationProperties.SetName(rb, tool.Name);
            _toolButtons[tool.Key] = rb;
            _toolbox.Children.Add(rb);
        }

        // Foreground and background colors, with swap (X) and reset (D) like Photoshop.
        var colors = new Grid { Width = 46, Height = 46, Margin = new Thickness(0, 14, 0, 2), HorizontalAlignment = HorizontalAlignment.Center };
        foreach (var (sw, align, tip) in new[] { (_bgSwatch, HorizontalAlignment.Right, "Background color"), (_fgSwatch, HorizontalAlignment.Left, "Foreground color") })
        {
            sw.Width = 30; sw.Height = 30; sw.CornerRadius = new CornerRadius(6); sw.BorderThickness = new Thickness(2);
            sw.HorizontalAlignment = align;
            sw.VerticalAlignment = align == HorizontalAlignment.Left ? VerticalAlignment.Top : VerticalAlignment.Bottom;
            sw.SetResourceReference(Border.BorderBrushProperty, "Brush.Panel");
            sw.ToolTip = tip + "\nPicking colors from a color wheel is coming soon. Use the Eyedropper (I).";
            sw.Effect = new DropShadowEffect { BlurRadius = 4, ShadowDepth = 1, Opacity = 0.3 };
            colors.Children.Add(sw);
        }
        var colorRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
        colorRow.Children.Add(Small(Ic.Sync, "Swap colors (X)", SwapColors));
        colorRow.Children.Add(Small(Ic.RotateLeft, "Default colors, black and white (D)", ResetColors));

        var stack = new StackPanel();
        stack.Children.Add(_toolbox);
        stack.Children.Add(colors);
        stack.Children.Add(colorRow);
        var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = stack, Focusable = false };
        var border = new Border { Width = 58, Padding = new Thickness(6, 8, 6, 8), BorderThickness = new Thickness(0, 0, 1, 0), Child = scroll };
        border.SetResourceReference(Border.BackgroundProperty, "Brush.Panel");
        border.SetResourceReference(Border.BorderBrushProperty, "Brush.Border");
        return border;
    }

    private static Button Small(string glyph, string tooltip, Action click)
    {
        var b = new Button { Style = Ui.S("BaseButton"), Padding = new Thickness(4), MinHeight = 22, MinWidth = 22, ToolTip = tooltip, Content = Ui.Icon(glyph, 11) };
        b.SetResourceReference(Control.ForegroundProperty, "Brush.TextMuted");
        b.Click += (_, _) => click();
        System.Windows.Automation.AutomationProperties.SetName(b, tooltip);
        return b;
    }

    private static Style? _toolStyle;

    /// <summary>A square toolbox button: icon, hover tint, accent fill when picked.</summary>
    private static Style ToolRadioStyle()
    {
        if (_toolStyle != null) return _toolStyle;
        var template = new ControlTemplate(typeof(RadioButton));
        var bd = new FrameworkElementFactory(typeof(Border), "bd");
        bd.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));
        bd.SetValue(Border.BackgroundProperty, Brushes.Transparent);
        bd.SetValue(FrameworkElement.WidthProperty, 40.0);
        bd.SetValue(FrameworkElement.HeightProperty, 36.0);
        var icon = new FrameworkElementFactory(typeof(TextBlock), "icon");
        icon.SetBinding(TextBlock.TextProperty, new System.Windows.Data.Binding("Content") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
        icon.SetResourceReference(TextBlock.FontFamilyProperty, "IconFont");
        icon.SetValue(TextBlock.FontSizeProperty, 18.0);
        icon.SetValue(TextBlock.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        icon.SetValue(TextBlock.VerticalAlignmentProperty, VerticalAlignment.Center);
        icon.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Text");
        bd.AppendChild(icon);
        template.VisualTree = bd;

        var hover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        hover.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("Brush.ToolHover"), "bd"));
        template.Triggers.Add(hover);
        var on = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true };
        on.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("Brush.ToolSelected"), "bd"));
        on.Setters.Add(new Setter(TextBlock.ForegroundProperty, new DynamicResourceExtension("Brush.ToolSelectedText"), "icon"));
        on.Setters.Add(new Setter(TextBlock.FontFamilyProperty, new DynamicResourceExtension("IconFontFilled"), "icon"));
        template.Triggers.Add(on);

        _toolStyle = new Style(typeof(RadioButton));
        _toolStyle.Setters.Add(new Setter(TemplateProperty, template));
        _toolStyle.Setters.Add(new Setter(CursorProperty, Cursors.Hand));
        _toolStyle.Setters.Add(new Setter(FocusVisualStyleProperty, null));
        _toolStyle.Setters.Add(new Setter(HorizontalAlignmentProperty, HorizontalAlignment.Center));
        return _toolStyle;
    }

    private FrameworkElement Workspace()
    {
        _image.Width = Project.Width;
        _image.Height = Project.Height;
        RenderOptions.SetBitmapScalingMode(_image, BitmapScalingMode.HighQuality);
        _paper.Width = Project.Width;
        _paper.Height = Project.Height;
        _paper.LayoutTransform = _scale;
        _paper.HorizontalAlignment = HorizontalAlignment.Center;
        _paper.VerticalAlignment = VerticalAlignment.Center;
        _paper.Children.Add(_checker);
        _paper.Children.Add(_image);
        UpdateChecker();

        // A thin edge instead of a drop shadow: an effect on an image zoomed to 1600% would be huge to render.
        var frame = new Border
        {
            Child = _paper, Margin = new Thickness(48), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            BorderThickness = new Thickness(1), SnapsToDevicePixels = true,
        };
        frame.SetResourceReference(Border.BorderBrushProperty, "Brush.CanvasShadow");
        _host.Children.Add(frame);
        _host.Background = Brushes.Transparent; // so clicks and drags on the grey area reach us
        _scroll.Content = _host;

        _image.MouseMove += Image_MouseMove;
        _image.MouseLeave += (_, _) => { _pointer.Text = $"{Project.SizeText}"; _pointerSwatch.Visibility = Visibility.Collapsed; };
        _scroll.PreviewMouseLeftButtonDown += Scroll_MouseDown;
        _scroll.PreviewMouseMove += Scroll_MouseMove;
        _scroll.PreviewMouseLeftButtonUp += Scroll_MouseUp;
        _scroll.PreviewMouseWheel += Scroll_Wheel;
        return _scroll;
    }

    private FrameworkElement Panels()
    {
        var grid = new Grid { Width = 316 };
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        grid.Children.Add(HistogramPanel().At(0, 0));
        grid.Children.Add(AdjustPanel().At(0, 1));
        grid.Children.Add(LayersPanel().At(0, 2));
        var border = new Border { Child = grid, BorderThickness = new Thickness(1, 0, 0, 0), Padding = new Thickness(10, 10, 10, 10) };
        border.SetResourceReference(Border.BackgroundProperty, "Brush.Panel");
        border.SetResourceReference(Border.BorderBrushProperty, "Brush.Border");
        return border;
    }

    private static Border PanelCard(string glyph, string title, UIElement body, UIElement? right = null, Thickness? margin = null)
    {
        var dock = new DockPanel();
        var head = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
        if (right != null) { DockPanel.SetDock(right, Dock.Right); head.Children.Add(right); }
        head.Children.Add(Ui.Icon(glyph, 14, "Brush.Accent").Also(i => { i.Margin = new Thickness(0, 0, 8, 0); DockPanel.SetDock(i, Dock.Left); }));
        head.Children.Add(Ui.Text(title, size: 13, weight: FontWeights.SemiBold));
        DockPanel.SetDock(head, Dock.Top);
        dock.Children.Add(head);
        dock.Children.Add(body);
        var card = new Border { Child = dock, CornerRadius = new CornerRadius(12), Padding = new Thickness(14, 12, 14, 12), BorderThickness = new Thickness(1), Margin = margin ?? new Thickness(0, 0, 0, 10) };
        card.SetResourceReference(Border.BackgroundProperty, "Brush.Surface");
        card.SetResourceReference(Border.BorderBrushProperty, "Brush.Border");
        return card;
    }

    private FrameworkElement HistogramPanel()
    {
        var area = new Grid { Height = 74, ClipToBounds = true };
        var bg = new Border { CornerRadius = new CornerRadius(6) };
        bg.SetResourceReference(Border.BackgroundProperty, "Brush.SurfaceAlt");
        area.Children.Add(bg);
        _histogramPath.Stretch = Stretch.Fill;
        _histogramPath.SetResourceReference(Shape.FillProperty, "Brush.Accent");
        _histogramPath.Opacity = 0.75;
        _histogramPath.Margin = new Thickness(4, 6, 4, 0);
        area.Children.Add(_histogramPath);
        _histogramStats.SetResourceReference(TextBlock.ForegroundProperty, "Brush.TextMuted");
        var body = new StackPanel();
        body.Children.Add(area);
        body.Children.Add(_histogramStats);
        return PanelCard(Ic.Histogram, "Histogram", body, Ui.Text("Luminosity", muted: true, size: 11.5));
    }

    private FrameworkElement AdjustPanel()
    {
        var body = new StackPanel();
        foreach (var (key, label) in new[] { ("Brightness", "Brightness"), ("Contrast", "Contrast"), ("Saturation", "Saturation"), ("Warmth", "Warmth") })
        {
            var value = Ui.Text("0", size: 12, weight: FontWeights.SemiBold).Also(t => { t.MinWidth = 34; t.TextAlignment = TextAlignment.Right; DockPanel.SetDock(t, Dock.Right); });
            var top = new DockPanel();
            top.Children.Add(value);
            top.Children.Add(Ui.Text(label, size: 12.5));
            var slider = new Slider { Minimum = -100, Maximum = 100, Value = 0, SmallChange = 1, LargeChange = 10, Margin = new Thickness(0, 2, 0, 6), ToolTip = $"{label} (double-click to reset)" };
            slider.ValueChanged += (_, e) =>
            {
                value.Text = e.NewValue > 0.5 ? $"+{Math.Round(e.NewValue)}" : $"{Math.Round(e.NewValue)}";
                QuickAdjust = ReadSliders();
                _refresh.Stop();
                _refresh.Start();
            };
            slider.MouseDoubleClick += (_, _) => slider.Value = 0;
            System.Windows.Automation.AutomationProperties.SetName(slider, label);
            _adjustSliders[key] = slider;
            body.Children.Add(top);
            body.Children.Add(slider);
        }
        var original = new CheckBox { Content = "Show original", Margin = new Thickness(0, 4, 0, 0), ToolTip = "Hide the Quick adjust changes to compare" };
        original.Checked += (_, _) => { ShowOriginal = true; RefreshDisplay(); };
        original.Unchecked += (_, _) => { ShowOriginal = false; RefreshDisplay(); };
        var foot = new DockPanel { Margin = new Thickness(0, 4, 0, 0) };
        var apply = new Button { Style = Ui.S("LinkButton"), Content = "Apply as layer", Tag = "Applying Quick adjust as an adjustment layer" };
        apply.Click += (s, _) => Toaster.Soon(s);
        DockPanel.SetDock(apply, Dock.Right);
        foot.Children.Add(apply);
        foot.Children.Add(original);
        body.Children.Add(foot);

        var reset = new Button { Style = Ui.S("LinkButton"), Content = "Reset", ToolTip = "Put every slider back to 0" };
        reset.Click += (_, _) => SetQuickAdjust(default);
        return PanelCard(Ic.Sliders, "Quick adjust", body, reset);
    }

    private FrameworkElement LayersPanel()
    {
        var body = new DockPanel();

        // Blend mode and opacity of the selected layer
        var top = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
        var blend = new Border { CornerRadius = new CornerRadius(7), BorderThickness = new Thickness(1), Padding = new Thickness(9, 4, 8, 4), Margin = new Thickness(0, 0, 10, 0), Cursor = Cursors.Hand, Tag = "Changing blend modes" };
        blend.SetResourceReference(Border.BorderBrushProperty, "Brush.Border");
        var blendRow = new StackPanel { Orientation = Orientation.Horizontal };
        _layerBlend.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Text");
        blendRow.Children.Add(_layerBlend);
        blendRow.Children.Add(Ui.Icon(Ic.ChevronDown, 9, "Brush.TextMuted").Also(i => i.Margin = new Thickness(8, 1, 0, 0)));
        blend.Child = blendRow;
        blend.MouseLeftButtonUp += (s, _) => Toaster.Soon(s);
        blend.ToolTip = "Blend mode (the preview draws every layer as Normal)";
        DockPanel.SetDock(blend, Dock.Left);
        top.Children.Add(blend);
        _layerOpacityText.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Text");
        DockPanel.SetDock(_layerOpacityText, Dock.Right);
        top.Children.Add(_layerOpacityText);
        _layerOpacity.ToolTip = "Opacity of the selected layer";
        _layerOpacity.ValueChanged += (_, e) =>
        {
            _layerOpacityText.Text = $"{Math.Round(e.NewValue)}%";
            if (_syncingOpacity || SelectedLayer == null) return;
            SelectedLayer.Opacity = e.NewValue / 100.0;
        };
        System.Windows.Automation.AutomationProperties.SetName(_layerOpacity, "Layer opacity");
        top.Children.Add(_layerOpacity);
        DockPanel.SetDock(top, Dock.Top);
        body.Children.Add(top);

        // Add layer, mask, adjustment, group, delete
        var foot = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 6, 0, 0) };
        foot.Children.Add(Ui.ToolButton("Adding layer styles", Ic.Sparkle, "Layer style (fx)"));
        foot.Children.Add(Ui.ToolButton("Layer masks", Ic.Mask, "Add a mask"));
        foot.Children.Add(Ui.ToolButton("New adjustment layers", Ic.Contrast, "New adjustment layer"));
        foot.Children.Add(Ui.ToolButton("Layer groups", Ic.Group, "New group"));
        foot.Children.Add(Ui.ToolButton("New layers", Ic.LayerAdd, "New layer (Ctrl+Shift+N)"));
        foot.Children.Add(Ui.ToolButton("Deleting layers", Ic.Delete, "Delete layer"));
        DockPanel.SetDock(foot, Dock.Bottom);
        body.Children.Add(foot);

        body.Children.Add(new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = _layerList, Focusable = false });
        return PanelCard(Ic.Layers, "Layers", body, Ui.Text(Project.LayersText, muted: true, size: 11.5), new Thickness(0));
    }

    private FrameworkElement StatusBar()
    {
        var bar = new DockPanel { LastChildFill = false };
        var border = new Border { Child = bar, Padding = new Thickness(14, 6, 14, 6), BorderThickness = new Thickness(0, 1, 0, 0) };
        border.SetResourceReference(Border.BackgroundProperty, "Brush.Panel");
        border.SetResourceReference(Border.BorderBrushProperty, "Brush.Border");
        _zoomText.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Text");
        _zoomText.ToolTip = "Zoom (Ctrl+mouse wheel)";
        bar.Children.Add(_zoomText);
        bar.Children.Add(Ui.Separator());
        string mode = Project.Transparent ? "RGB/8 + transparency" : "RGB/8";
        bar.Children.Add(Ui.Text($"{Project.SizeText} · {mode} · {Project.Dpi} ppi · {Project.Megapixels:0.0} MP", muted: true, size: 12));
        bar.Children.Add(Ui.Separator());
        bar.Children.Add(_pointerSwatch);
        _pointer.SetResourceReference(TextBlock.ForegroundProperty, "Brush.TextMuted");
        _pointer.FontSize = 12;
        _pointer.Text = Project.SizeText;
        bar.Children.Add(_pointer);
        var right = Ui.Text("Preview: Hand, Zoom and Eyedropper work. Painting and saving are coming soon.", muted: true, size: 12);
        DockPanel.SetDock(right, Dock.Right);
        bar.Children.Add(right);
        return border;
    }

    // ===== Rendering =====

    private void OnProjectInvalidated(object? sender, EventArgs e)
    {
        _refresh.Stop();
        _refresh.Start();
        UpdateLayerRows();
    }

    private void OnThemeChanged(object? sender, EventArgs e) => UpdateChecker();

    private void UpdateChecker()
    {
        if (!Project.Transparent) { _checker.Background = Brushes.White; return; }
        var light = (Brush)FindResourceOrDefault("Brush.Checker1", Brushes.White);
        var dark = (Brush)FindResourceOrDefault("Brush.Checker2", Brushes.LightGray);
        _checker.Background = Imaging.Checkerboard(light, dark, 16);
    }

    private static object FindResourceOrDefault(string key, object fallback) => Application.Current.TryFindResource(key) ?? fallback;

    /// <summary>Flattens the layers (cached by the project), applies Quick adjust and shows the result.</summary>
    public void RefreshDisplay()
    {
        var composite = Project.Composite;
        BitmapSource shown = composite;
        if (!ShowOriginal && !QuickAdjust.IsNone) shown = Imaging.Apply(composite, QuickAdjust);
        _image.Source = shown;
        DisplayPixels = Imaging.Pixels(shown);
        Histogram = Imaging.Histogram(DisplayPixels);
        DrawHistogram();
    }

    private void DrawHistogram()
    {
        int max = 1;
        long total = 0, sum = 0;
        for (int i = 0; i < 256; i++) { total += Histogram[i]; sum += (long)Histogram[i] * i; }
        // Scale to the 4th-highest bin so one spike (a flat sky) doesn't flatten the rest.
        var sorted = Histogram.OrderByDescending(v => v).ToArray();
        max = Math.Max(1, sorted[Math.Min(3, sorted.Length - 1)]);
        var geo = new StreamGeometry();
        using (var ctx = geo.Open())
        {
            ctx.BeginFigure(new Point(0, 100), true, true);
            for (int i = 0; i < 256; i++) ctx.LineTo(new Point(i, 100 - Math.Min(100, Histogram[i] * 100.0 / max)), true, false);
            ctx.LineTo(new Point(255, 100), true, false);
        }
        geo.Freeze();
        _histogramPath.Data = geo;

        double mean = total == 0 ? 0 : sum / (double)total;
        long half = total / 2, run = 0;
        int median = 0;
        for (int i = 0; i < 256; i++) { run += Histogram[i]; if (run >= half) { median = i; break; } }
        _histogramStats.Text = $"Mean {mean:0.0} · Median {median} · {total:N0} pixels";
    }

    // ===== Layers =====

    private readonly Dictionary<Layer, Border> _layerRows = [];

    private void RebuildLayers()
    {
        _layerList.Children.Clear();
        _layerRows.Clear();
        foreach (var layer in Enumerable.Reverse(Project.Layers))
        {
            var row = LayerRow(layer);
            _layerRows[layer] = row;
            _layerList.Children.Add(row);
        }
        UpdateLayerRows();
    }

    private Border LayerRow(Layer layer)
    {
        var dock = new DockPanel();

        var eye = new Button { Style = Ui.S("BaseButton"), Padding = new Thickness(5), MinWidth = 28, MinHeight = 28, ToolTip = "Show or hide this layer", Tag = layer };
        eye.SetResourceReference(Control.ForegroundProperty, "Brush.Text");
        eye.Click += (_, _) => ToggleLayer(layer);
        System.Windows.Automation.AutomationProperties.SetName(eye, $"Show or hide {layer.Name}");
        DockPanel.SetDock(eye, Dock.Left);
        dock.Children.Add(eye);

        var thumb = new Border { Width = 44, Height = 32, CornerRadius = new CornerRadius(4), Margin = new Thickness(4, 0, 10, 0), BorderThickness = new Thickness(1), ClipToBounds = true };
        thumb.SetResourceReference(Border.BorderBrushProperty, "Brush.Border");
        if (layer.Kind == LayerKind.Adjustment)
        {
            thumb.SetResourceReference(Border.BackgroundProperty, "Brush.AccentSoft");
            thumb.Child = Ui.Icon(Ic.Contrast, 15, "Brush.Accent").Also(i => i.HorizontalAlignment = HorizontalAlignment.Center);
        }
        else
        {
            thumb.Background = Imaging.Checkerboard(Brushes.White, new SolidColorBrush(Color.FromRgb(0xE3, 0xE1, 0xE8)), 4);
            thumb.Child = new Image { Source = LayerThumbnail(layer, 44, 32), Stretch = Stretch.Uniform };
        }
        DockPanel.SetDock(thumb, Dock.Left);
        dock.Children.Add(thumb);

        var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        if (layer.HasMask) right.Children.Add(Ui.Icon(Ic.Mask, 12, "Brush.TextMuted").Also(i => { i.Margin = new Thickness(6, 0, 0, 0); i.ToolTip = "Has a layer mask"; }));
        if (layer.Locked) right.Children.Add(Ui.Icon(Ic.Lock, 12, "Brush.TextMuted").Also(i => { i.Margin = new Thickness(6, 0, 0, 0); i.ToolTip = "Locked"; }));
        DockPanel.SetDock(right, Dock.Right);
        dock.Children.Add(right);

        var texts = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        texts.Children.Add(Ui.Text(layer.Name, size: 12.5));
        string detail = layer.Kind == LayerKind.Adjustment ? AdjustText(layer.Adjust) : layer.Blend == "Normal" ? layer.KindText : $"{layer.KindText} · {layer.Blend}";
        texts.Children.Add(Ui.Text(detail, muted: true, size: 11));
        dock.Children.Add(texts);

        var row = new Border { Child = dock, CornerRadius = new CornerRadius(8), Padding = new Thickness(2, 4, 8, 4), Margin = new Thickness(0, 0, 0, 2), Cursor = Cursors.Hand, Tag = layer, ToolTip = $"{layer.Name}\n{layer.KindText}" };
        row.MouseLeftButtonDown += (_, e) => { if (e.OriginalSource is DependencyObject d && IsInside(d, eye)) return; SelectLayer(layer); };
        System.Windows.Automation.AutomationProperties.SetName(row, layer.Name);
        return row;
    }

    private static bool IsInside(DependencyObject d, DependencyObject container)
    {
        for (var x = d; x != null; x = x is Visual or System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetParent(x) : LogicalTreeHelper.GetParent(x))
            if (x == container) return true;
        return false;
    }

    private static string AdjustText(Adjust a)
    {
        var parts = new List<string>();
        if (a.Brightness != 0) parts.Add($"Brightness {a.Brightness:+0;-0}");
        if (a.Contrast != 0) parts.Add($"Contrast {a.Contrast:+0;-0}");
        if (a.Saturation != 0) parts.Add($"Saturation {a.Saturation:+0;-0}");
        if (a.Warmth != 0) parts.Add($"Warmth {a.Warmth:+0;-0}");
        return parts.Count == 0 ? "Adjustment layer" : string.Join(", ", parts);
    }

    /// <summary>Draws one layer on its own, shrunk to fit the thumbnail.</summary>
    private BitmapSource LayerThumbnail(Layer layer, int w, int h)
    {
        double scale = Math.Min(w * 2.0 / Project.Width, h * 2.0 / Project.Height);
        int pw = Math.Max(1, (int)Math.Ceiling(Project.Width * scale)), ph = Math.Max(1, (int)Math.Ceiling(Project.Height * scale));
        var dv = new DrawingVisual();
        using (var dc = dv.RenderOpen())
        {
            dc.PushTransform(new ScaleTransform(scale, scale));
            dc.PushClip(new RectangleGeometry(new Rect(0, 0, Project.Width, Project.Height)));
            layer.Draw?.Invoke(dc, new Size(Project.Width, Project.Height));
            dc.Pop();
            dc.Pop();
        }
        var rtb = new RenderTargetBitmap(pw, ph, 96, 96, PixelFormats.Pbgra32);
        rtb.Render(dv);
        rtb.Freeze();
        return rtb;
    }

    private void UpdateLayerRows()
    {
        foreach (var (layer, row) in _layerRows)
        {
            bool selected = layer == SelectedLayer;
            if (selected) row.SetResourceReference(Border.BackgroundProperty, "Brush.RowSelected");
            else row.Background = Brushes.Transparent;
            row.Opacity = layer.Visible ? 1 : 0.55;
            if (row.Child is DockPanel { Children.Count: > 0 } dock && dock.Children[0] is Button eye)
                eye.Content = Ui.Icon(layer.Visible ? Ic.Eye : Ic.EyeOff, 14, layer.Visible ? "Brush.Text" : "Brush.TextMuted");
        }
        if (SelectedLayer != null)
        {
            _syncingOpacity = true;
            _layerOpacity.Value = Math.Round(SelectedLayer.Opacity * 100);
            _layerOpacityText.Text = $"{Math.Round(SelectedLayer.Opacity * 100)}%";
            _syncingOpacity = false;
            _layerBlend.Text = SelectedLayer.Kind == LayerKind.Adjustment ? "Normal" : SelectedLayer.Blend;
        }
    }

    public void SelectLayer(Layer layer)
    {
        SelectedLayer = layer;
        UpdateLayerRows();
    }

    public void ToggleLayer(Layer layer) => layer.Visible = !layer.Visible; // the project redraws through Invalidated

    // ===== Tools =====

    public void SelectTool(string key)
    {
        var tool = Tools.Find(key);
        if (tool == null) return;
        Tool = tool;
        _lastTool = key;
        if (_toolButtons.TryGetValue(key, out var rb) && rb.IsChecked != true) rb.IsChecked = true;
        BuildOptions();
        UpdateCursor();
    }

    private void UpdateCursor()
    {
        _host.Cursor = _spaceHand || Tool == Tools.Hand ? (_panning ? Cursors.ScrollAll : Cursors.Hand)
            : Tool == Tools.Zoom ? Cursors.Cross
            : Tool == Tools.Eyedropper ? Cursors.Pen
            : Tool.Key is "move" ? Cursors.SizeAll
            : Cursors.Cross;
    }

    public void SwapColors()
    {
        (_fg, _bg) = (_bg, _fg);
        UpdateSwatches();
    }

    public void ResetColors()
    {
        _fg = Colors.Black;
        _bg = Colors.White;
        UpdateSwatches();
    }

    private void UpdateSwatches()
    {
        _fgSwatch.Background = new SolidColorBrush(_fg);
        _bgSwatch.Background = new SolidColorBrush(_bg);
        _fgSwatch.ToolTip = $"Foreground color {Imaging.Hex(_fg)}\nPicking colors from a color wheel is coming soon. Use the Eyedropper (I).";
        _bgSwatch.ToolTip = $"Background color {Imaging.Hex(_bg)}";
    }

    /// <summary>Eyedropper: picks the color at an image pixel as the foreground (or background) color.</summary>
    public bool PickColor(int x, int y, bool background = false)
    {
        var c = Imaging.PixelAt(DisplayPixels, Project.Width, Project.Height, x, y);
        if (c is not Color color) return false;
        if (color.A == 0) { Toaster.Show("That pixel is transparent. Pick somewhere on the picture."); return false; }
        color.A = 255;
        if (background) _bg = color; else _fg = color;
        UpdateSwatches();
        Toaster.Show($"{(background ? "Background" : "Foreground")} color set to {Imaging.Hex(color)}");
        return true;
    }

    // ===== Quick adjust =====

    private Adjust ReadSliders() => new(
        Math.Round(_adjustSliders["Brightness"].Value), Math.Round(_adjustSliders["Contrast"].Value),
        Math.Round(_adjustSliders["Saturation"].Value), Math.Round(_adjustSliders["Warmth"].Value));

    public void SetQuickAdjust(Adjust a)
    {
        _adjustSliders["Brightness"].Value = a.Brightness;
        _adjustSliders["Contrast"].Value = a.Contrast;
        _adjustSliders["Saturation"].Value = a.Saturation;
        _adjustSliders["Warmth"].Value = a.Warmth;
        QuickAdjust = a;
        _refresh.Stop();
        RefreshDisplay();
    }

    // ===== Zoom =====

    public void SetZoom(double zoom, Point? keepViewportPoint = null)
    {
        _fitted = true; // an explicit zoom wins over the first automatic "fit on screen"
        zoom = Math.Clamp(zoom, ZoomLevels[0], ZoomLevels[^1]);
        // Remember which image point is under the anchor (the pointer, or the middle of the view).
        var anchor = keepViewportPoint ?? new Point(_scroll.ViewportWidth / 2, _scroll.ViewportHeight / 2);
        Point imagePoint = _scroll.IsLoaded && _image.IsLoaded ? _scroll.TranslatePoint(anchor, _image) : new Point(Project.Width / 2.0, Project.Height / 2.0);

        _scale.ScaleX = _scale.ScaleY = zoom;
        _zoomText.Text = zoom >= 0.995 ? $"{zoom * 100:0}%" : $"{zoom * 100:0.#}%";
        _image.UpdateLayout();
        if (_scroll.IsLoaded)
        {
            _scroll.UpdateLayout();
            var now = _image.TranslatePoint(imagePoint, _host);
            _scroll.ScrollToHorizontalOffset(now.X - anchor.X);
            _scroll.ScrollToVerticalOffset(now.Y - anchor.Y);
        }
        RenderOptions.SetBitmapScalingMode(_image, zoom >= 2 ? BitmapScalingMode.NearestNeighbor : BitmapScalingMode.HighQuality);
    }

    public void ZoomIn() => SetZoom(ZoomLevels.FirstOrDefault(z => z > Zoom + 0.001, ZoomLevels[^1]));
    public void ZoomOut() => SetZoom(ZoomLevels.LastOrDefault(z => z < Zoom - 0.001, ZoomLevels[0]));

    public void FitOnScreen()
    {
        double vw = _scroll.ViewportWidth > 0 ? _scroll.ViewportWidth : Math.Max(400, ActualWidth - 400);
        double vh = _scroll.ViewportHeight > 0 ? _scroll.ViewportHeight : Math.Max(300, ActualHeight - 160);
        double z = Math.Min((vw - 96) / Project.Width, (vh - 96) / Project.Height);
        SetZoom(Math.Clamp(z, ZoomLevels[0], 4));
    }

    // ===== Mouse =====

    private void Image_MouseMove(object sender, MouseEventArgs e)
    {
        var p = e.GetPosition(_image);
        int x = (int)Math.Floor(p.X), y = (int)Math.Floor(p.Y);
        var c = Imaging.PixelAt(DisplayPixels, Project.Width, Project.Height, x, y);
        if (c is Color color)
        {
            _pointerSwatch.Visibility = Visibility.Visible;
            _pointerSwatch.Background = color.A == 0 ? Brushes.Transparent : new SolidColorBrush(Color.FromRgb(color.R, color.G, color.B));
            _pointerSwatch.SetResourceReference(Border.BorderBrushProperty, "Brush.Border");
            _pointerSwatch.BorderThickness = new Thickness(1);
            _pointer.Text = color.A == 0
                ? $"X {x}  Y {y}  ·  transparent"
                : $"X {x}  Y {y}  ·  R {color.R}  G {color.G}  B {color.B}  ·  {Imaging.Hex(color)}" + (color.A < 255 ? $"  ·  {color.A * 100 / 255}% opaque" : "");
        }
    }

    private bool HandActive => _spaceHand || Tool == Tools.Hand;

    private void Scroll_MouseDown(object sender, MouseButtonEventArgs e)
    {
        // Leave the scroll bars alone.
        if (e.OriginalSource is DependencyObject d && FindAncestor<ScrollBar>(d) != null) return;
        Focus();
        if (HandActive)
        {
            _panning = true;
            _panStart = e.GetPosition(_scroll);
            _panH = _scroll.HorizontalOffset;
            _panV = _scroll.VerticalOffset;
            _scroll.CaptureMouse();
            UpdateCursor();
            e.Handled = true;
            return;
        }

        bool onImage = e.OriginalSource is DependencyObject o && FindAncestor<Image>(o) == _image;
        if (Tool == Tools.Zoom)
        {
            var at = e.GetPosition(_scroll);
            if (Keyboard.Modifiers.HasFlag(ModifierKeys.Alt)) SetZoom(ZoomLevels.LastOrDefault(z => z < Zoom - 0.001, ZoomLevels[0]), at);
            else SetZoom(ZoomLevels.FirstOrDefault(z => z > Zoom + 0.001, ZoomLevels[^1]), at);
            e.Handled = true;
            return;
        }
        if (!onImage) return;
        if (Tool == Tools.Eyedropper)
        {
            var p = e.GetPosition(_image);
            PickColor((int)Math.Floor(p.X), (int)Math.Floor(p.Y), Keyboard.Modifiers.HasFlag(ModifierKeys.Alt));
            e.Handled = true;
            return;
        }
        Toaster.Show($"The {Tool.Name} tool is coming soon. In this preview, try Hand (H), Zoom (Z) and the Eyedropper (I).");
        e.Handled = true;
    }

    private void Scroll_MouseMove(object sender, MouseEventArgs e)
    {
        if (!_panning) return;
        var p = e.GetPosition(_scroll);
        _scroll.ScrollToHorizontalOffset(_panH - (p.X - _panStart.X));
        _scroll.ScrollToVerticalOffset(_panV - (p.Y - _panStart.Y));
    }

    private void Scroll_MouseUp(object sender, MouseButtonEventArgs e)
    {
        if (!_panning) return;
        _panning = false;
        _scroll.ReleaseMouseCapture();
        UpdateCursor();
    }

    private void Scroll_Wheel(object sender, MouseWheelEventArgs e)
    {
        if (!Keyboard.Modifiers.HasFlag(ModifierKeys.Control) && !Keyboard.Modifiers.HasFlag(ModifierKeys.Alt)) return;
        var at = e.GetPosition(_scroll);
        if (e.Delta > 0) SetZoom(ZoomLevels.FirstOrDefault(z => z > Zoom + 0.001, ZoomLevels[^1]), at);
        else SetZoom(ZoomLevels.LastOrDefault(z => z < Zoom - 0.001, ZoomLevels[0]), at);
        e.Handled = true;
    }

    private static T? FindAncestor<T>(DependencyObject d) where T : DependencyObject
    {
        for (var x = d; x != null; x = x is Visual or System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetParent(x) : LogicalTreeHelper.GetParent(x))
            if (x is T t) return t;
        return null;
    }

    // ===== Keyboard (called by MainWindow, so shortcuts work wherever the focus is) =====

    public bool HandleKeyDown(KeyEventArgs e)
    {
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        var mods = Keyboard.Modifiers;
        if (mods == ModifierKeys.Control)
        {
            switch (key)
            {
                case Key.D0: case Key.NumPad0: FitOnScreen(); return true;
                case Key.D1: case Key.NumPad1: SetZoom(1); return true;
                case Key.OemPlus: case Key.Add: ZoomIn(); return true;
                case Key.OemMinus: case Key.Subtract: ZoomOut(); return true;
                case Key.Z: Toaster.Soon("Undo"); return true;
                case Key.J: Toaster.Soon("Duplicating layers"); return true;
                case Key.A: Toaster.Soon("Select all"); return true;
            }
            return false;
        }
        if (mods != ModifierKeys.None) return false;
        if (e.OriginalSource is TextBox) return false;
        if (key == Key.Space)
        {
            if (!_spaceHand) { _spaceHand = true; UpdateCursor(); }
            return true;
        }
        if (key == Key.X) { SwapColors(); return true; }
        if (key == Key.D) { ResetColors(); return true; }
        var tool = Tools.ForKey(key);
        if (tool != null) { SelectTool(tool.Key); return true; }
        return false;
    }

    public bool HandleKeyUp(KeyEventArgs e)
    {
        if (e.Key != Key.Space || !_spaceHand) return false;
        _spaceHand = false;
        UpdateCursor();
        return true;
    }
}
