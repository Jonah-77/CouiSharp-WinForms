using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using CouiSharp.Theme;

namespace CouiSharp.Controls;

/// <summary>
/// Vertical stack for card contents. Children are placed top to bottom at their own height and
/// stretched to the stack width, so nobody has to compute row tops by hand — and two rows can never
/// land on the same pixels.
/// <para>
/// With <see cref="FitHeight"/> the stack takes the height of its content, which lets a card size
/// itself from <see cref="ContentHeight"/> instead of a hard-coded number.
/// </para>
/// </summary>
[ToolboxItem(true)]
public class CouiStack : CouiControl
{
    private bool _arranging;
    private float _spacing = 4f;
    private float _insetX;
    private bool _fitHeight = true;

    /// <summary>Gap between children, in dp.</summary>
    [Category("CouiSharp")]
    [Description("Gap between children, in dp.")]
    public float Spacing
    {
        get => _spacing;
        set { _spacing = Math.Max(0f, value); Arrange(); Invalidate(); }
    }

    /// <summary>Left and right inset applied to every child, in dp.</summary>
    [Category("CouiSharp")]
    [Description("Left and right inset applied to every child, in dp.")]
    public float InsetX
    {
        get => _insetX;
        set { _insetX = Math.Max(0f, value); Arrange(); Invalidate(); }
    }

    /// <summary>Keeps <see cref="Control.Height"/> equal to the stacked content height.</summary>
    [Category("CouiSharp")]
    [Description("Keep the stack as tall as its content.")]
    public bool FitHeight
    {
        get => _fitHeight;
        set { _fitHeight = value; Arrange(); }
    }

    /// <summary>Height in pixels the children occupy, including spacing and padding.</summary>
    [Browsable(false)]
    public int ContentHeight { get; private set; }

    /// <summary>
    /// Places every child and returns <see cref="ContentHeight"/>. Safe to call before the control is
    /// parented: the height does not depend on the stack's own height.
    /// </summary>
    public int Arrange()
    {
        if (_arranging) return ContentHeight;
        _arranging = true;
        try
        {
            int inset = Dp(_insetX);
            int gap = Dp(_spacing);
            int width = Math.Max(0, Width - inset * 2);
            int y = Padding.Top;
            bool any = false;

            foreach (Control child in Controls)
            {
                if (!child.Visible) continue;
                child.SetBounds(inset, y, width, child.Height);
                y += child.Height + gap;
                any = true;
            }

            ContentHeight = (any ? y - gap : 0) + Padding.Bottom;
            if (_fitHeight && Height != ContentHeight) Height = ContentHeight;
            return ContentHeight;
        }
        finally
        {
            _arranging = false;
        }
    }

    protected override void OnLayout(LayoutEventArgs levent)
    {
        base.OnLayout(levent);
        Arrange();
    }

    protected override void OnControlAdded(ControlEventArgs e)
    {
        base.OnControlAdded(e);
        e.Control.VisibleChanged += OnChildVisibilityChanged;
        Arrange();
    }

    protected override void OnControlRemoved(ControlEventArgs e)
    {
        e.Control.VisibleChanged -= OnChildVisibilityChanged;
        base.OnControlRemoved(e);
        Arrange();
    }

    private void OnChildVisibilityChanged(object sender, EventArgs e) => Arrange();

    protected override void ApplyMetrics()
    {
        Arrange();
        base.ApplyMetrics();
    }

    protected override void OnPaintContent(Graphics g) { }
}
