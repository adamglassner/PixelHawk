"""Builds PixelHawk's icon fonts from Microsoft's Fluent UI System Icons (MIT) and writes the matching C# constants.

Each icon gets a private-use code point; the app refers to icons by name through the Ic class (Models/Ic.cs),
e.g. Text="{x:Static m:Ic.Home}" in XAML or Ic.Home in code.

    python tools/make_icon_font.py <path to fluentui-system-icons/fonts>

Output: src/PixelHawk.Desktop/Assets/Fonts/PixelHawkIcons-{Regular,Filled}.ttf and src/PixelHawk.Desktop/Models/Ic.cs
"""
import json, sys
from fontTools import subset
from fontTools.ttLib import TTFont
from fontTools.ttLib.tables._c_m_a_p import cmap_format_4

# C# name -> Fluent icon name. Code points are assigned in this order from U+E000, so only ever append.
ICONS = [
    ('Home', 'home'),
    ('Image', 'image'),
    ('ImageEdit', 'image_edit'),
    ('ImageAdd', 'image_add'),
    ('Images', 'image_multiple'),
    ('Cursor', 'cursor'),
    ('Move', 'arrow_move'),
    ('Hand', 'hand_left'),
    ('ZoomIn', 'zoom_in'),
    ('ZoomOut', 'zoom_out'),
    ('Select', 'select_object'),
    ('Lasso', 'lasso'),
    ('Wand', 'wand'),
    ('Crop', 'crop'),
    ('Eyedropper', 'eyedropper'),
    ('Brush', 'paint_brush'),
    ('Pencil', 'edit'),
    ('Eraser', 'eraser_tool'),
    ('Bucket', 'paint_bucket'),
    ('Heal', 'paint_brush_sparkle'),
    ('Stamp', 'copy_select'),
    ('Blur', 'blur'),
    ('Dodge', 'brightness_high'),
    ('Burn', 'brightness_low'),
    ('Text', 'text_t'),
    ('Shapes', 'shapes'),
    ('Square', 'square'),
    ('Circle', 'circle'),
    ('Triangle', 'triangle'),
    ('Pen', 'pen'),
    ('Layer', 'layer'),
    ('Layers', 'layer_diagonal'),
    ('LayerAdd', 'layer_diagonal_add'),
    ('Group', 'folder'),
    ('Mask', 'person_square'),
    ('Color', 'color'),
    ('ColorFill', 'color_fill'),
    ('Options', 'options'),
    ('Sliders', 'options'),
    ('Filter', 'photo_filter'),
    ('Sparkle', 'sparkle'),
    ('Wand2', 'wand'),
    ('Resize', 'resize_image'),
    ('Rotate', 'arrow_rotate_clockwise'),
    ('RotateLeft', 'arrow_rotate_counterclockwise'),
    ('FlipH', 'flip_horizontal'),
    ('FlipV', 'flip_vertical'),
    ('Grid', 'grid'),
    ('Ruler', 'ruler'),
    ('History', 'history'),
    ('Undo', 'arrow_undo'),
    ('Redo', 'arrow_redo'),
    ('Eye', 'eye'),
    ('EyeOff', 'eye_off'),
    ('Lock', 'lock_closed'),
    ('Unlock', 'lock_open'),
    ('Link', 'link'),
    ('Delete', 'delete'),
    ('Add', 'add'),
    ('Check', 'checkmark'),
    ('Dismiss', 'dismiss'),
    ('Info', 'info'),
    ('Warning', 'warning'),
    ('Search', 'search'),
    ('Settings', 'settings'),
    ('Sun', 'weather_sunny'),
    ('Moon', 'weather_moon'),
    ('Cloud', 'cloud'),
    ('Save', 'save'),
    ('Print', 'print'),
    ('Share', 'share'),
    ('Export', 'arrow_export'),
    ('Import', 'arrow_import'),
    ('Download', 'arrow_download'),
    ('Upload', 'arrow_upload'),
    ('FolderOpen', 'folder_open'),
    ('Folder', 'folder'),
    ('Star', 'star'),
    ('ChevronUp', 'chevron_up'),
    ('ChevronDown', 'chevron_down'),
    ('ChevronLeft', 'chevron_left'),
    ('ChevronRight', 'chevron_right'),
    ('More', 'more_horizontal'),
    ('Copy', 'copy'),
    ('Cut', 'cut'),
    ('Paste', 'clipboard_paste'),
    ('Document', 'document'),
    ('DocAdd', 'document_add'),
    ('Apps', 'apps'),
    ('Sync', 'arrow_sync'),
    ('Clock', 'clock'),
    ('Calendar', 'calendar_ltr'),
    ('Tag', 'tag'),
    ('Help', 'question_circle'),
    ('Code', 'code'),
    ('Macro', 'flash'),
    ('Batch', 'stack'),
    ('Puzzle', 'puzzle_piece'),
    ('Camera', 'camera'),
    ('Person', 'person'),
    ('People', 'people'),
    ('Scan', 'scan_object'),
    ('Maximize', 'arrow_maximize'),
    ('Fit', 'arrow_fit'),
    ('Frame', 'frame'),
    ('Contrast', 'circle_half_fill'),
    ('Drop', 'drop'),
    ('Temperature', 'temperature'),
    ('Histogram', 'data_histogram'),
    ('Curves', 'data_line'),
    ('Gradient', 'color_background'),
    ('Mountain', 'image_multiple'),
    ('Paint', 'paint_brush_arrow_down'),
    ('Stack', 'stack'),
    ('Target', 'target'),
    ('Lightbulb', 'lightbulb'),
    ('Globe', 'globe'),
    ('Beaker', 'beaker'),
    ('Verified', 'shield_checkmark'),
    ('Pin', 'pin'),
    ('Pattern', 'grid_dots'),
    ('Smudge', 'hand_draw'),
    ('Sharpen', 'triangle'),
    ('Panel', 'panel_right'),
    ('Cube', 'cube'),
    ('Web', 'globe'),
    ('Filmstrip', 'filmstrip'),
    ('Bot', 'bot_sparkle'),
    ('Erase', 'eraser'),
    ('SelectAll', 'select_all_on'),
    ('Sort', 'arrow_sort'),
]
CP = {name: 0xE000 + i for i, (name, _) in enumerate(ICONS)}


def build(src_dir, style, family, out_dir):
    names = json.load(open(f'{src_dir}/FluentSystemIcons-{style}.json'))
    font = TTFont(f'{src_dir}/FluentSystemIcons-{style}.ttf')
    cmap = font.getBestCmap()
    chosen = {}
    for name, fluent in ICONS:
        for size in (20, 24, 16, 28):
            key = f'ic_fluent_{fluent}_{size}_{style.lower()}'
            if key in names:
                chosen[CP[name]] = cmap[names[key]]
                break
        else:
            sys.exit(f'missing icon: {fluent} ({style})')
    opts = subset.Options()
    opts.glyph_names = True
    opts.notdef_outline = True
    opts.name_IDs = ['*']
    opts.layout_features = []
    sub = subset.Subsetter(opts)
    sub.populate(glyphs=sorted(set(chosen.values())))
    sub.subset(font)
    table = cmap_format_4(4)
    table.platformID, table.platEncID, table.language = 3, 1, 0
    table.cmap = chosen
    font['cmap'].tables = [table]
    for rec in font['name'].names:
        if rec.nameID in (1, 4, 16):
            rec.string = family
        elif rec.nameID == 6:
            rec.string = family.replace(' ', '')
        elif rec.nameID in (2, 17):
            rec.string = 'Regular'
    out = f'{out_dir}/PixelHawkIcons-{style}.ttf'
    font.save(out)
    print(out, len(chosen), 'icons')


def write_constants(path):
    lines = [
        '// Generated by tools/make_icon_font.py. Do not edit by hand; add icons there and re-run it.',
        'namespace PixelHawk.Models;',
        '',
        '/// <summary>Icon glyphs in the PixelHawk icon fonts (Fluent UI System Icons). XAML: {x:Static m:Ic.Home}.</summary>',
        'public static class Ic',
        '{',
    ]
    for name, fluent in ICONS:
        lines.append(f'    public const string {name} = "\\u{CP[name]:04X}"; // {fluent}')
    lines.append('}')
    open(path, 'w', newline='\n').write('\n'.join(lines) + '\n')
    print(path)


if __name__ == '__main__':
    src = sys.argv[1]
    out = 'src/PixelHawk.Desktop/Assets/Fonts'
    build(src, 'Regular', 'PixelHawk Icons', out)
    build(src, 'Filled', 'PixelHawk Icons Filled', out)
    write_constants('src/PixelHawk.Desktop/Models/Ic.cs')
