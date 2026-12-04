# CouiSharp

A ColorOS 17 (COUI) styled control library for **WinForms**, written in pure C#. It is a
**separate library** from [MiuixSharp-WinForms](https://github.com/Jonah-77/MiuixSharp-WinForms):
different namespace (`CouiSharp`), different repository, different version line. The two only
share engineering conventions (DPI maths, self-painted surfaces), not code or design tokens.

![Light theme](docs/screenshots/light.png)
![Dark theme](docs/screenshots/dark.png)

## Why it looks the way it does

The visual language is taken from **COUI**, the Compose Multiplatform ColorOS 17 theme
([suqi8/coui](https://github.com/suqi8/coui), Apache-2.0). The tokens implemented here were read
from that project's sources and re-theme spec:

| Area | Value | Token / source |
| --- | --- | --- |
| Accent | `#0080FF` light / `#1A8CFF` dark | `primary`, `containerTheme` |
| Page | `#F0F1F2` light / `#000000` dark | `backgroundWithCard` |
| Card | `#FFFFFF` light / `#1E1E1E` dark | `card` |
| Text | 90% / 54% / 26% black (inverse in dark) | `labelPrimary`, `labelSecondary`, `labelTertiary` |
| Dividers | 12% black, 15% white in dark | `divider` |
| Card radius | **12dp** | card token |
| Button | **capsule**, 44dp tall (radius 21.5dp) | button spec |
| Input | **10dp** radius, 44dp tall | text field spec |
| Switch | **36 × 22dp**, 18dp thumb | switch spec |
| Slider | 20dp min height, 4dp track | slider spec |
| Type | 15sp body, 13sp caption, 18sp header, 20sp title | `TextStyles.kt` |
| Shape | squircle, continuous curvature | `coui-squircle` |

Success / warning / error use `#00BD13`, `#FF7700` and `#E82A18`; the semantic set also carries
`red` `#EB3B2F`, `orange`, `yellow` and `green` so a host can express state without inventing
colors.

## Controls

| Control | What it is |
| --- | --- |
| `CouiCard` | 12dp squircle container on the page color; optional hairline and press feedback |
| `CouiButton` | Capsule action: `Primary`, `Tonal`, `Text`, `Danger` |
| `CouiSwitch` | 36 × 22dp switch with an 18dp thumb |
| `CouiCheckBox` | 18dp squircle box with a drawn tick |
| `CouiRadioButton` | 18dp ring, `GroupName` unchecks siblings |
| `CouiChip` | 32dp checkable filter chip |
| `CouiTextBox` | 10dp field with a real `TextBox` inside (IME, selection, caret stay native) |
| `CouiSlider` | 4dp track, accent fill, keyboard support |
| `CouiProgressBar` | 4dp capsule, determinate and indeterminate |
| `CouiDivider` | 1dp rule with the 16dp leading inset |
| `CouiLabel` | Text primitive so labels never leave stale pixels on a painted card |
| `CouiRow` | One preference row: title + optional detail, one trailing control pinned right |
| `CouiStack` | Vertical stack that places card children and can size the card from its content |
| `CouiIcon` | Vector icon from the built-in set, stroked on a 24dp canvas in the theme colour |

## Icons

20 icons ship as `GraphicsPath` outlines — no bitmaps, no traced system assets:

`Search  Close  Add  Minus  More  ChevronLeft/Right/Up/Down  ArrowBack  Check  Delete  Edit
Settings  Info  Warning  Refresh  Download  Copy  Share`

Every icon uses a 24dp canvas, a 1.5dp stroke with round caps and a 2dp safety margin, so it stays
crisp at any DPI and re-colours with the theme (`CouiIcon.Tint` overrides). Icons paint no backdrop
(`FillsBackdrop = false`), so a glyph never drags a rectangle of page colour across the card it sits
on.


## Quick start

```csharp
using CouiSharp.Controls;
using CouiSharp.Theme;

CouiTheme.Mode = CouiThemeMode.Dark;          // or System / Light
CouiTheme.SeedColor = Color.FromArgb(0xFF, 0x00, 0xBD, 0x13); // optional accent override

var card = new CouiCard { Bounds = new Rectangle(16, 16, 400, 160) };
var title = new CouiLabel { Text = "外观", Font = CouiTypography.Header(), Bounds = new Rectangle(16, 12, 360, 28) };
var toggle = new CouiSwitch { Checked = true, Location = new Point(340, 60) };
var save = new CouiButton { Text = "保存", Variant = CouiButtonVariant.Primary, Location = new Point(16, 100) };

card.Controls.AddRange(new Control[] { title, toggle, save });
Controls.Add(card);
```

The demo in `samples/CouiSharp.Demo` is the same page shape as a ColorOS settings screen and
accepts `--dark`, `--light` and `--accent=green|purple|orange|teal` so visual states can be
reproduced without clicking.

Prefer rows over hand-placed labels when a control sits on the same line — the row splits the line
between the text and the trailing control instead of letting both claim it:

```csharp
var stack = new CouiStack { Bounds = new Rectangle(16, 40, 396, 0) };
stack.Controls.Add(new CouiRow { Text = "允许通知", Trailing = new CouiSwitch { Checked = true } });
stack.Controls.Add(new CouiRow
{
    Text = "锁屏显示详情",
    Detail = "通知内容会在锁屏上完整显示",
    Trailing = new CouiSwitch()
});
card.Controls.Add(stack);
```

## Design rules the controls follow

1. **No `Region` clipping for rounded corners.** At 125–150% DPI a clipped region aliases into a
   dashed edge. Every control paints its own squircle path instead. (`CouiLabel` is the one user of
   a region, and it clips a *rectangle* to the glyphs rather than rounding anything — a WinForms
   control owns every pixel of its bounds, so this is the only way an oversized label can stop
   covering the control beside it.)
2. **Paint the backdrop first.** `CouiBackdrop.Resolve` walks the parent chain (including custom
   surfaces exposed through `SurfaceColor`), so a rounded corner never shows a foreign color.
3. **Never declare `ControlStyles.Opaque`.** It would skip the backdrop fill; the library fills a
   double-buffered surface instead.
4. **Flatten translucent text colors.** GDI's text renderer does not blend alpha reliably, so
   tokens such as a 26% label are composited with the surface before drawing.
5. **Metrics are recomputed, not baked.** `ApplyMetrics()` runs on handle creation, DPI change,
   theme change and resize.
6. **dp everywhere.** `CouiTheme.Dp(control, dp)` = dp × (monitor DPI / 96) × user scale; fonts use
   points, which GDI already scales, so they only follow the user scale.

## Build

```
dotnet build CouiSharp.sln
dotnet run --project samples/CouiSharp.Demo
```

Targets `net8.0-windows` and `net6.0-windows`. The demo targets `net8.0-windows` and is
PerMonitorV2 aware.

## Known limits

- Controls are **self-painted**, not native wrappers; a `CouiTextBox` hosts a borderless native
  `TextBox` but everything else is drawn by the library.
- **No frosted glass, by design.** Neither a CPU blur of the library's own paint tree nor a DWM
  system backdrop ships here: GDI+ cannot sample the pixels behind a control, and a system backdrop
  only works on a whole top-level window, never on a panel inside a page. Anything translucent
  needs a compositor (Direct2D / Composition), which is out of scope.
- **No backdrop API, deliberately.** If the window itself should be Mica or acrylic, that is a
  top-level window concern and belongs to
  [`MiuixSharp-WinForms`](https://github.com/Jonah-77/MiuixSharp-WinForms) —
  `MiuBackdrop.Apply(form, MiuSystemBackdrop.Mica)`. The two libraries are independent; mixing
  CouiSharp content into a MiuixSharp window is a supported combination, and neither library
  reaches into the other's surface.
- **Children do not composite across z-order.** A WinForms control paints its whole client area, so
  two controls that overlap keep whichever is higher in z-order. Use `CouiRow`/`CouiStack` (or place
  the interactive control first) instead of stacking labels on top of controls.
- No shader-based squircle, no metaball/ Lottie effects, no navigation stack — those are COUI
  modules that need effects WinForms cannot cheaply provide.
- Icon set is the 20 hand-drawn outlines above; COUI's `coui-icons` pack is larger and is not
  redistributed here (its glyphs are traced from ColorOS system packages).
- High contrast mode is not wired into the token layer yet; `CouiTheme` exposes the switch point.

## Credits and license

Design tokens are derived from **COUI** (Copyright the COUI contributors, Apache-2.0) and from the
ColorOS 17 design language. Icons are drawn for this library, not traced from ColorOS system assets. This library ships under
the MIT license; see `LICENSE` and `NOTICE`.

Not affiliated with OPPO / ColorOS. ColorOS is a trademark of its owner.

