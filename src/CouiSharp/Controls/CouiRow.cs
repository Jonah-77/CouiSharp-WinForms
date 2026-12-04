using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using CouiSharp.Drawing;
using CouiSharp.Theme;

namespace CouiSharp.Controls;

/// <summary>
/// One preference row: a title (plus an optional detail line) on the left, one trailing control
/// pinned to the right edge.
/// <para>
/// Both slots come from a single measurement, so they cannot overlap — which is the failure mode of
/// hand-placed labels and switches. Every control paints an opaque backdrop over its own bounds, and
/// a label added before a switch sits above it in z-order, so an over-wide label silently erased the
/// switch's left half. A row takes that arithmetic away: the text area ends where the trailing
/// control begins, and the text ellipsises inside it.
/// </para>
/// </summary>
[ToolboxItem(true)]
public class CouiRow : CouiControl
{
    private string _detail = string.Empty;
    private Control _trailing;
    private bool _showDivider;
    private float _rowHeight = CouiShape.RowHeight;
    private float _gap = 12f;
    private float _textInset;
    private Font _detailFont;

    public CouiRow()
    {
        AccessibleRole = AccessibleRole.Grouping;
        Height = Dp(_rowHeight);
    }

    /// <summary>Second line under the title, in the secondary tone. Empty hides it.</summary>
    [Category("CouiSharp")]
    [Description("Secondary line under the title; empty hides it.")]
    public string Detail
    {
        get => _detail;
        set
        {
            string text = value ?? string.Empty;
            if (_detail == text) return;
            _detail = text;
            Invalidate();
        }
    }

    /// <summary>
    /// The control on the right, typically a <see cref="CouiSwitch"/>, a <see cref="CouiChip"/> or a
    /// small button. It keeps its own size; the row only positions it.
    /// </summary>
    [Category("CouiSharp")]
    [Description("Control pinned to the right edge.")]
    public Control Trailing
    {
        get => _trailing;
        set
        {
            if (ReferenceEquals(_trailing, value)) return;
            if (_trailing != null && !_trailing.IsDisposed)
            {
                Controls.Remove(_trailing);
                _trailing.Dispose();
            }
            _trailing = value;
            if (_trailing != null) Controls.Add(_trailing);
            LayoutTrailing();
            Invalidate();
        }
    }

    /// <summary>Draws a hairline at the bottom.</summary>
    [Category("CouiSharp")]
    [Description("Draws a hairline at the bottom of the row.")]
    public bool ShowDivider
    {
        get => _showDivider;
        set { _showDivider = value; Invalidate(); }
    }

    /// <summary>Row height in dp. Rows own their height, so a stack of them needs no arithmetic.</summary>
    [Category("CouiSharp")]
    [Description("Row height in dp.")]
    public float RowHeight
    {
        get => _rowHeight;
        set
        {
            _rowHeight = Math.Max(24f, value);
            ApplyMetrics();
            Invalidate();
        }
    }

    /// <summary>Space between the text block and the trailing control, in dp.</summary>
    [Category("CouiSharp")]
    [Description("Gap before the trailing control, in dp.")]
    public float Gap
    {
        get => _gap;
        set { _gap = Math.Max(0f, value); LayoutTrailing(); Invalidate(); }
    }

    /// <summary>Leading inset of the text, in dp.</summary>
    [Category("CouiSharp")]
    [Description("Leading inset of the text, in dp.")]
    public float TextInset
    {
        get => _textInset;
        set { _textInset = Math.Max(0f, value); Invalidate(); }
    }

    public override Color SurfaceColor => Color.Transparent;

    /// <summary>Area the title and detail may use: everything left of the trailing control.</summary>
    private Rectangle TextArea
    {
        get
        {
            int left = Dp(_textInset);
            int right = Dp(_textInset) + (TrailingWidth > 0 ? TrailingWidth + Dp(_gap) : 0);
            int width = Math.Max(0, Width - left - right);
            return new Rectangle(left, 0, width, Height);
        }
    }

    private int TrailingWidth => _trailing == null || _trailing.IsDisposed ? 0 : _trailing.Width;

    private Font DetailFont => _detailFont ??= CouiTypography.Note();

    private void LayoutTrailing()
    {
        if (_trailing == null || _trailing.IsDisposed) return;
        int x = Width - Dp(_textInset) - _trailing.Width;
        int y = (Height - _trailing.Height) / 2;
        _trailing.SetBounds(x, y, _trailing.Width, _trailing.Height);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        LayoutTrailing();
    }

    protected override void OnLayout(LayoutEventArgs levent)
    {
        base.OnLayout(levent);
        LayoutTrailing();
    }

    protected override void ApplyMetrics()
    {
        int target = Dp(_rowHeight);
        if (Height != target) Height = target;
        LayoutTrailing();
        base.ApplyMetrics();
    }

    protected override void OnPaintContent(Graphics g)
    {
        Rectangle area = TextArea;
        if (area.Width > 0)
        {
            bool hasDetail = !string.IsNullOrEmpty(_detail);
            TextFormatFlags flags = TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding
                                  | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis
                                  | TextFormatFlags.Left | TextFormatFlags.VerticalCenter;

            if (hasDetail)
            {
                int titleHeight = Math.Min(area.Height, TextRenderer.MeasureText(Text ?? string.Empty, Font).Height);
                int detailHeight = Math.Min(area.Height, TextRenderer.MeasureText(_detail, DetailFont).Height);
                int gap = Dp(2);
                int total = titleHeight + gap + detailHeight;
                int top = Math.Max(0, (Height - total) / 2);

                DrawText(g, Text ?? string.Empty, Font, Palette.LabelPrimary,
                         new Rectangle(area.Left, top, area.Width, titleHeight), flags);
                DrawText(g, _detail, DetailFont, Palette.LabelSecondary,
                         new Rectangle(area.Left, top + titleHeight + gap, area.Width, detailHeight), flags);
            }
            else
            {
                DrawText(g, Text ?? string.Empty, Font, Palette.LabelPrimary, area, flags);
            }
        }

        if (_showDivider)
        {
            int left = Dp(_textInset);
            int width = Math.Max(0, Width - left - Dp(_textInset));
            using var pen = new Pen(Palette.Divider, Math.Max(1f, Dpf(1f)));
            float y = Height - pen.Width / 2f;
            g.DrawLine(pen, left, y, left + width, y);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _detailFont?.Dispose();
        base.Dispose(disposing);
    }
}
