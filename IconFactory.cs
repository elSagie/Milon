using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Media.Imaging;

namespace Milon;

/// <summary>
/// Draws the Milon icon at runtime, so the app needs no binary resources: an orange tile with two black "swap" arrows
/// around a white "A", a clicking cursor and "文". Every size is drawn natively rather than scaled down. Below 48 px only
/// the arrows and an enlarged cursor are kept, so the tray icon stays readable.
/// </summary>
internal static class IconFactory
{
    /// <summary>The frames written to assets\Milon.ico (Explorer, taskbar, Start menu and the installer).</summary>
    public static readonly int[] IcoSizes = [16, 20, 24, 32, 40, 48, 64, 96, 128, 256];

    private const int FullArtworkMinSize = 48;
    private const int ClickRaysMinSize = 64;
    private const int PaddedMinSize = 48;

    private static readonly Color Orange = Color.FromArgb(252, 91, 2);
    private static readonly Color Ink = Color.FromArgb(18, 18, 17);

    // All shapes use the pixel coordinates of the original artwork: a 926 px tile at (164, 164).
    private const float TileOrigin = 164f;
    private const float TileSize = 926f;
    private const float TileCornerRadius = 190f;
    private static readonly PointF Center = new(627f, 626.5f);

    private static readonly PointF[] Cursor =
        [new(592, 576), new(723, 675), new(672, 684), new(707, 745), new(679, 762), new(643, 700), new(609, 740)];

    private static readonly PointF[] LetterA =
        [new(313, 712), new(370, 548), new(410, 548), new(467, 712), new(434, 712), new(421, 673), new(358, 673), new(345, 712)];

    private static readonly PointF[] LetterACounter = [new(367, 647), new(390, 579), new(412, 647)];

    private static readonly (PointF From, PointF To)[] ClickRays =
    [
        (new(552, 520), new(571, 548)),
        (new(611, 506), new(605, 542)),
        (new(634, 560), new(664, 540)),
        (new(518, 573), new(553, 579)),
        (new(532, 632), new(560, 612)),
    ];

    /// <summary>The tray icon, drawn at the exact small-icon size of the primary display (16 px at 100%, 20 at 125%, ...).</summary>
    public static Icon CreateTrayIcon()
    {
        var size = Math.Clamp(System.Windows.Forms.SystemInformation.SmallIconSize.Width, 16, 64);
        using var bitmap = Render(size);

        // The handle lives for the whole process lifetime (one tray icon), so it is intentionally not destroyed.
        return Icon.FromHandle(bitmap.GetHicon());
    }

    /// <summary>A multi-size window icon; WPF picks the best frame for the title bar, taskbar and Alt+Tab.</summary>
    public static System.Windows.Media.ImageSource CreateWindowIcon()
    {
        var frame = BitmapFrame.Create(new MemoryStream(CreateIco(IcoSizes)), BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        frame.Freeze();
        return frame;
    }

    public static void WriteIco(string path)
    {
        var directory = Path.GetDirectoryName(Path.GetFullPath(path));
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllBytes(path, CreateIco(IcoSizes));
    }

    /// <summary>
    /// The Store package's logos (packaging\build-msix.ps1), with the scale and target-size qualifiers Windows picks
    /// from: Start, taskbar, Settings → Apps and the Store listing.
    /// </summary>
    public static void WriteStoreLogos(string folder)
    {
        Directory.CreateDirectory(folder);

        void Save(Bitmap bitmap, string name)
        {
            using (bitmap)
            {
                bitmap.Save(Path.Combine(folder, name), ImageFormat.Png);
            }
        }

        foreach (var scale in new[] { 100, 125, 150, 200, 400 })
        {
            int Scaled(int size) => (int)Math.Round(size * scale / 100.0);
            Save(Render(Scaled(44)), $"Square44x44Logo.scale-{scale}.png");
            Save(Render(Scaled(150)), $"Square150x150Logo.scale-{scale}.png");
            Save(Render(Scaled(50)), $"StoreLogo.scale-{scale}.png");
            Save(RenderWide(Scaled(310), Scaled(150)), $"Wide310x150Logo.scale-{scale}.png");
        }

        // Taskbar and Start list icons: "unplated" means drawn without a tile plate behind them.
        foreach (var size in new[] { 16, 20, 24, 30, 32, 36, 40, 48, 60, 64, 72, 80, 96, 256 })
        {
            Save(Render(size), $"Square44x44Logo.targetsize-{size}.png");
            Save(Render(size), $"Square44x44Logo.targetsize-{size}_altform-unplated.png");
            Save(Render(size), $"Square44x44Logo.targetsize-{size}_altform-lightunplated.png");
        }
    }

    /// <summary>The icon centered on a transparent wide tile.</summary>
    private static Bitmap RenderWide(int width, int height)
    {
        var bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bitmap);
        g.Clear(Color.Transparent);
        var iconSize = (int)Math.Round(height * 0.8);
        using var icon = Render(iconSize);
        g.DrawImageUnscaled(icon, (width - iconSize) / 2, (height - iconSize) / 2);
        return bitmap;
    }

    /// <summary>An .ico file with one PNG-compressed frame per size (supported since Windows Vista).</summary>
    public static byte[] CreateIco(IReadOnlyList<int> sizes)
    {
        var frames = sizes.Select(size =>
        {
            using var bitmap = Render(size);
            using var png = new MemoryStream();
            bitmap.Save(png, ImageFormat.Png);
            return (Size: size, Bytes: png.ToArray());
        }).ToList();

        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write((ushort)0);
        writer.Write((ushort)1);
        writer.Write((ushort)frames.Count);
        var offset = 6 + 16 * frames.Count;
        foreach (var (size, bytes) in frames)
        {
            var dimension = (byte)(size >= 256 ? 0 : size);
            writer.Write(dimension);
            writer.Write(dimension);
            writer.Write((byte)0);
            writer.Write((byte)0);
            writer.Write((ushort)1);
            writer.Write((ushort)32);
            writer.Write((uint)bytes.Length);
            writer.Write((uint)offset);
            offset += bytes.Length;
        }

        foreach (var (_, bytes) in frames)
        {
            writer.Write(bytes);
        }

        writer.Flush();
        return stream.ToArray();
    }

    /// <summary>Draws the icon at <paramref name="size"/> × <paramref name="size"/> pixels.</summary>
    public static Bitmap Render(int size)
    {
        var bitmap = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bitmap);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.CompositingQuality = CompositingQuality.HighQuality;
        g.Clear(Color.Transparent);

        // Small icons fill their square, like other tray icons; app-icon sizes get a little breathing room.
        var inset = size >= PaddedMinSize ? MathF.Round(size / 24f) : 0f;
        Draw(g, new RectangleF(inset, inset, size - 2 * inset, size - 2 * inset), size);
        return bitmap;
    }

    private static void Draw(Graphics g, RectangleF tile, int size)
    {
        var pixelsPerUnit = tile.Width / TileSize;
        float Pixels(float pixels) => pixels / pixelsPerUnit;

        g.TranslateTransform(tile.X, tile.Y);
        g.ScaleTransform(pixelsPerUnit, pixelsPerUnit);
        g.TranslateTransform(-TileOrigin, -TileOrigin);

        using (var background = RoundedRect(new RectangleF(TileOrigin, TileOrigin, TileSize, TileSize), TileCornerRadius))
        using (var orange = new SolidBrush(Orange))
        {
            g.FillPath(orange, background);
        }

        using var ink = new SolidBrush(Ink);
        if (size < FullArtworkMinSize)
        {
            // Tray sizes: bolder, larger arrows around a big cursor; the letters would be only 3-7 px tall.
            DrawArrows(g, ink, 324f, Math.Max(111f, Pixels(1.9f)), 1f);
            // Doubles the cursor around the middle of its tip-to-tail diagonal (642.5, 665) and centres it in the ring.
            using var enlarge = new Matrix();
            enlarge.Translate(Center.X, Center.Y);
            enlarge.Scale(2f, 2f);
            enlarge.Translate(-642.5f, -665f);
            var cursor = (PointF[])Cursor.Clone();
            enlarge.TransformPoints(cursor);
            g.FillPolygon(Brushes.White, cursor);
            return;
        }

        DrawArrows(g, ink, 278f, 54f, 0.975f);

        using (var letterA = new GraphicsPath(FillMode.Alternate))
        {
            letterA.AddPolygon(LetterA);
            letterA.AddPolygon(LetterACounter);
            g.FillPath(Brushes.White, letterA);
        }

        g.FillPolygon(Brushes.White, Cursor);
        DrawWen(g, Math.Max(23f, Pixels(1.1f)));

        if (size >= ClickRaysMinSize)
        {
            using var ray = new Pen(Color.White, Math.Max(13f, Pixels(1f))) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            foreach (var (from, to) in ClickRays)
            {
                g.DrawLine(ray, from, to);
            }
        }
    }

    /// <summary>
    /// Two point-symmetric arrows on an oval: one over the top pointing right, one under the bottom pointing left.
    /// <paramref name="squeeze"/> narrows the oval horizontally, as in the original artwork.
    /// </summary>
    private static void DrawArrows(Graphics g, Brush brush, float radius, float stroke, float squeeze)
    {
        const float Start = 207.5f, End = 311f, HeadTurn = 6f;
        using var oval = new Matrix();
        oval.Translate(Center.X, Center.Y);
        oval.Scale(squeeze, 1f);
        oval.Translate(-Center.X, -Center.Y);

        foreach (var turn in new[] { 0f, 180f })
        {
            // The band runs a few degrees under the head, so the two shapes join without a seam.
            var sweep = End + 4f - Start;
            var outer = radius + stroke / 2;
            var inner = radius - stroke / 2;
            using (var band = new GraphicsPath())
            {
                band.AddArc(Center.X - outer, Center.Y - outer, 2 * outer, 2 * outer, Start + turn, sweep);
                band.AddArc(Center.X - inner, Center.Y - inner, 2 * inner, 2 * inner, Start + turn + sweep, -sweep);
                band.CloseFigure();
                band.Transform(oval);
                g.FillPath(brush, band);
            }

            var baseAngle = (End + turn) * MathF.PI / 180f;
            var mid = new PointF(Center.X + squeeze * radius * MathF.Cos(baseAngle), Center.Y + radius * MathF.Sin(baseAngle));
            var headAngle = (End + turn + HeadTurn) * MathF.PI / 180f;
            var normal = new PointF(MathF.Cos(headAngle), MathF.Sin(headAngle));
            var tangent = new PointF(-normal.Y, normal.X);
            var half = stroke * 1.31f;
            var length = stroke * 2.08f;
            g.FillPolygon(brush, [
                new PointF(mid.X + normal.X * half, mid.Y + normal.Y * half),
                new PointF(mid.X + tangent.X * length, mid.Y + tangent.Y * length),
                new PointF(mid.X - normal.X * half, mid.Y - normal.Y * half),
            ]);
        }
    }
    /// <summary>The CJK character 文 ("writing"), drawn as strokes so it needs no East Asian font.</summary>
    private static void DrawWen(Graphics g, float stroke)
    {
        g.FillRectangle(Brushes.White, 842f, 535f, 25f, 30f);
        g.FillRectangle(Brushes.White, 768f, 562.5f, 174f, 23f);
        using var pen = new Pen(Color.White, stroke);
        g.DrawBezier(pen, new PointF(809, 598), new PointF(836, 652), new PointF(880, 696), new PointF(938, 706));
        g.DrawBezier(pen, new PointF(901, 586), new PointF(881, 642), new PointF(832, 693), new PointF(773, 706));
    }

    private static GraphicsPath RoundedRect(RectangleF r, float radius)
    {
        var d = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}
