using System.Drawing;
using System.Windows.Forms;
using CouiSharp.Theme;

namespace CouiSharp.Controls;

public enum CouiTextTone
{
    Primary,
    Secondary,
    Tertiary,
    Accent,
    Danger
}

/// <summary>
/// Text primitive. <see cref="Control"/> labels use the system background pipeline, which leaves
/// stale pixels on a custom-painted card; this one paints the resolved backdrop itself.
/// </summary>
/// <remarks>
/// The control's window region is trimmed to the glyphs. Every WinForms control is an opaque
/// rectangle, so a label 460dp wide that only holds four characters still owns the pixels of its
/// empty right half and paints page colour over whatever sits there. When the neighbour is lower in
/// z-order (the usual result of adding the label first) it disappears without any exception or
/// warning — the exact failure reported as "controls that overlap silently lose one of them".
/// Clipping the window region means the empty area is not the label's at all: the sibling shows
/// through and also stays clickable.
/// </remarks>
public class CouiLabel : CouiControl
{
    private CouiTextTone _tone = CouiTextTone.Primary;
    private ContentAlignment _align = ContentAlignment.MiddleLeft;
    private bool _wrap;

    public CouiLabel()
    {
        SetStyle(ControlStyles.Selectable, false);
        TabStop = false;
        AutoSize = false;
        Size = new Size(200, Font.Height + Dp(4));
    }

    public override Color SurfaceColor => Color.Transparent;

    public CouiTextTone Tone
    {
        get => _tone;
        set { _tone = value; Invalidate(); }
    }

    public ContentAlignment TextAlign
    {
        get => _align;
        set { _align = value; ApplyRegion(); Invalidate(); }
    }

    /// <summary>Allows multi-line text; measured height follows the wrapped content.</summary>
    public bool Wrap
    {
        get => _wrap;
        set { _wrap = value; ApplyMetrics(); Invalidate(); }
    }

    private Color ToneColor => _tone switch
    {
        CouiTextTone.Secondary => Palette.LabelSecondary,
        CouiTextTone.Tertiary => Palette.LabelTertiary,
        CouiTextTone.Accent => Palette.PrimaryText,
        CouiTextTone.Danger => Palette.Error,
        _ => Palette.LabelPrimary
    };

    protected override void OnTextChanged(EventArgs e)
    {
        base.OnTextChanged(e);
        ApplyMetrics();
        Invalidate();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ApplyRegion();
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        ApplyRegion();
    }

    /// <summary>
    /// Builds the draw flags once, so measuring and painting cannot drift apart.
    /// </summary>
    private TextFormatFlags BuildFlags()
    {
        TextFormatFlags flags = TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis;
        if (_wrap)
        {
            flags |= TextFormatFlags.WordBreak;
        }
        else
        {
            flags |= TextFormatFlags.SingleLine;
        }

        flags |= _align switch
        {
            ContentAlignment.TopLeft or ContentAlignment.MiddleLeft or ContentAlignment.BottomLeft => TextFormatFlags.Left,
            ContentAlignment.TopCenter or ContentAlignment.MiddleCenter or ContentAlignment.BottomCenter => TextFormatFlags.HorizontalCenter,
            _ => TextFormatFlags.Right
        };
        flags |= _align switch
        {
            ContentAlignment.TopLeft or ContentAlignment.TopCenter or ContentAlignment.TopRight => TextFormatFlags.Top,
            ContentAlignment.BottomLeft or ContentAlignment.BottomCenter or ContentAlignment.BottomRight => TextFormatFlags.Bottom,
            _ => TextFormatFlags.VerticalCenter
        };
        return flags;
    }

    /// <summary>
    /// The sub-rectangle the glyphs actually land in, aligned inside the client area. Empty when
    /// there is no text. A 2px bleed covers the subpixel spill of ClearType.
    /// </summary>
    private Rectangle MeasureTextRect()
    {
        string text = Text ?? string.Empty;
        if (text.Length == 0 || ClientSize.Width <= 0 || ClientSize.Height <= 0) return Rectangle.Empty;

        Size measured = TextRenderer.MeasureText(text, Font, ClientSize, BuildFlags());

        int width = Math.Min(measured.Width, ClientSize.Width);
        int height = Math.Min(measured.Height, ClientSize.Height);

        int x = _align switch
        {
            ContentAlignment.TopCenter or ContentAlignment.MiddleCenter or ContentAlignment.BottomCenter => (ClientSize.Width - width) / 2,
            ContentAlignment.TopRight or ContentAlignment.MiddleRight or ContentAlignment.BottomRight => ClientSize.Width - width,
            _ => 0
        };
        int y = _align switch
        {
            ContentAlignment.BottomLeft or ContentAlignment.BottomCenter or ContentAlignment.BottomRight => ClientSize.Height - height,
            ContentAlignment.TopLeft or ContentAlignment.TopCenter or ContentAlignment.TopRight => 0,
            _ => (ClientSize.Height - height) / 2
        };

        var rect = new Rectangle(x, y, width, height);
        rect.Inflate(2, 2);
        return Rectangle.Intersect(ClientRectangle, rect);
    }

    /// <summary>
    /// Trims the window to the glyphs so an oversized label cannot paint over a neighbour. An empty
    /// label collapses to a single pixel instead of covering whatever is under it.
    /// </summary>
    private void ApplyRegion()
    {
        if (!IsHandleCreated) return;

        Rectangle area = MeasureTextRect();
        if (area.Width <= 0 || area.Height <= 0) area = new Rectangle(0, 0, 1, 1);

        Region previous = Region;
        Region = new Region(area);
        previous?.Dispose();
    }

    protected override void OnPaintContent(Graphics g)
    {
        TextRenderer.DrawText(g, Text ?? string.Empty, Font, ClientRectangle,
            Enabled ? ToneColor : Palette.Disabled, BuildFlags());
    }

    public override Size GetPreferredSize(Size proposedSize)
    {
        int width = proposedSize.Width > 0 && proposedSize.Width < int.MaxValue ? proposedSize.Width : Width;
        width = Math.Max(width, Dp(40));
        Size measured = TextRenderer.MeasureText(Text ?? string.Empty, Font, new Size(width, int.MaxValue),
            _wrap ? TextFormatFlags.WordBreak | TextFormatFlags.NoPadding : TextFormatFlags.NoPadding);
        return new Size(width, Math.Max(measured.Height, Font.Height));
    }

    protected override void ApplyMetrics()
    {
        if (AutoSize)
        {
            Size = GetPreferredSize(new Size(Width, int.MaxValue));
            ApplyRegion();
            return;
        }
        if (_wrap)
        {
            Height = GetPreferredSize(new Size(Width, int.MaxValue)).Height;
        }
        ApplyRegion();
        base.ApplyMetrics();
    }
}
