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
