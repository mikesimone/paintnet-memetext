using System;
using System.IO;
using System.Linq;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
const string Pdn = @"C:\Program Files\paint.net";
if (args.Length > 1 && args[0] == "meta")
{
    foreach (var f in Directory.GetFiles(Pdn, "PaintDotNet*.dll"))
    {
        using var fs = File.OpenRead(f);
        using var pe = new PEReader(fs);
        if (!pe.HasMetadata) continue;
        var md = pe.GetMetadataReader();
        foreach (var h in md.TypeDefinitions)
        {
            var t = md.GetTypeDefinition(h);
            if (md.GetString(t.Name) != args[1]) continue;
            var names = t.GetFields().Select(x => md.GetString(md.GetFieldDefinition(x).Name))
                .Concat(t.GetMethods().Select(x => md.GetString(md.GetMethodDefinition(x).Name)))
                .Concat(t.GetProperties().Select(x => md.GetString(md.GetPropertyDefinition(x).Name))).Distinct();
            Console.WriteLine($"{Path.GetFileName(f)}: {md.GetString(t.Namespace)}.{args[1]}: {string.Join(", ", names)}");
        }
    }
    return;
}
if (args.Length > 1 && args[0] == "render")
{
    int w = 900, h = 600;
    var s = new MemeText.MemeSettings { Text = "one does not simply\nwrite a paint.net plugin", FontSize = 64, PositionY = -0.6 };
    var s2 = s with { Text = "bottom text", PositionY = 0.75, ShadowAngle = -45, ShadowDistance = 10, LockOutline = false, OutlinePercent = 9 };
    using var bmp = new System.Drawing.Bitmap(w, h);
    using (var g = System.Drawing.Graphics.FromImage(bmp))
    using (var br = new System.Drawing.Drawing2D.LinearGradientBrush(new System.Drawing.Rectangle(0, 0, w, h), System.Drawing.Color.SkyBlue, System.Drawing.Color.DarkOliveGreen, 90f))
        g.FillRectangle(br, 0, 0, w, h);
    foreach (var st in new[] { s, s2 })
    {
        var ov = MemeText.MemeRenderer.Render(st, w, h)!;
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
        {
            uint p = ov[y * w + x]; int a = (int)(p >> 24); if (a == 0) continue;
            var b = bmp.GetPixel(x, y);
            int M(int t, int u) => (t * a + u * (255 - a)) / 255;
            bmp.SetPixel(x, y, System.Drawing.Color.FromArgb(M((int)(p >> 16) & 255, b.R), M((int)(p >> 8) & 255, b.G), M((int)p & 255, b.B)));
        }
    }
    bmp.Save(args[1], System.Drawing.Imaging.ImageFormat.Png);
}
if (args.Length > 1 && args[0] == "icon")
{
    // Menu icon: a bold white "T" with a black outline and a soft drop shadow, transparent background.
    foreach (int size in new[] { 16, 20, 24, 32, 48, 64, 256 })
    {
        var st = new MemeText.MemeSettings
        {
            Text = "T", FontFamily = "Impact", AllCaps = true, FontSize = (int)(size * 1.02),
            LockOutline = false, OutlinePercent = size <= 24 ? 11 : 9,
            PositionY = -0.02, PositionX = -0.04, WrapWidthPercent = 100,
            ShadowDistance = Math.Max(1, size / 14), ShadowAngle = -45, ShadowBlur = Math.Max(0, size / 20), ShadowOpacity = 75,
        };
        var px = MemeText.MemeRenderer.Render(st, size, size)!;
        using var bmp = new System.Drawing.Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        for (int y = 0; y < size; y++) for (int x = 0; x < size; x++) bmp.SetPixel(x, y, System.Drawing.Color.FromArgb(unchecked((int)px[y * size + x])));
        bmp.Save(Path.Combine(args[1], $"icon{size}.png"), System.Drawing.Imaging.ImageFormat.Png);
    }
}
if (args.Length > 1 && args[0] == "preview")
{
    // Upscaled nearest-neighbour preview of the small icons on light and dark backgrounds.
    int[] sizes = { 16, 24, 32, 48 }; int scale = 6, pad = 10;
    using var outBmp = new System.Drawing.Bitmap(sizes.Sum(s => s * scale + pad) + pad, 2 * (48 * scale + pad) + pad);
    using var g = System.Drawing.Graphics.FromImage(outBmp);
    g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor; g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
    g.FillRectangle(System.Drawing.Brushes.WhiteSmoke, 0, 0, outBmp.Width, outBmp.Height / 2);
    g.FillRectangle(new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(43, 43, 43)), 0, outBmp.Height / 2, outBmp.Width, outBmp.Height / 2);
    for (int row = 0; row < 2; row++) { int x = pad; foreach (int s in sizes) { using var ic = new System.Drawing.Bitmap(Path.Combine(args[1], $"icon{s}.png")); g.DrawImage(ic, x, pad + row * (48 * scale + pad), s * scale, s * scale); x += s * scale + pad; } }
    outBmp.Save(Path.Combine(args[1], "preview.png"));
}
if (args.Length > 2 && args[0] == "ico")
{
    // ICO with PNG-compressed entries (Vista+), from icon<size>.png files in args[1].
    int[] sizes = { 16, 24, 32, 48, 64, 256 };
    var blobs = sizes.Select(s => File.ReadAllBytes(Path.Combine(args[1], $"icon{s}.png"))).ToArray();
    using var fs = File.Create(args[2]); using var w = new BinaryWriter(fs);
    w.Write((short)0); w.Write((short)1); w.Write((short)sizes.Length);
    int offset = 6 + 16 * sizes.Length;
    for (int i = 0; i < sizes.Length; i++)
    {
        w.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i])); w.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i]));
        w.Write((byte)0); w.Write((byte)0); w.Write((short)1); w.Write((short)32);
        w.Write(blobs[i].Length); w.Write(offset); offset += blobs[i].Length;
    }
    foreach (var b in blobs) w.Write(b);
}
