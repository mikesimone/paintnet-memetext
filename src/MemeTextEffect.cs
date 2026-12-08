using System;
using System.Collections.Generic;
using System.Drawing.Text;
using System.Linq;
using PaintDotNet;
using PaintDotNet.Effects;
using PaintDotNet.Imaging;
using PaintDotNet.PropertySystem;
using PaintDotNet.IndirectUI;
using PaintDotNet.Rendering;

[assembly: PaintDotNet.PluginSupportInfo(typeof(MemeText.PluginInfo))]

namespace MemeText;

public sealed class PluginInfo : IPluginSupportInfo
{
    public string Author => "Mike Simone";
    public string Copyright => "© 2026 Mike Simone";
    public string DisplayName => "Meme Text";
    public Version Version => typeof(PluginInfo).Assembly.GetName().Version ?? new Version(1, 0);
    public Uri WebsiteUri => new("https://github.com/mikesimone/paintnet-memetext");
}

public sealed class MemeTextEffect : PropertyBasedBitmapEffect
{
    enum P
    {
        Text, FontFamily, FontSize, Bold, AllCaps, WrapWidth, Position,
        TextColor, OutlineColor, LockOutline, OutlinePercent,
        Shadow, ShadowColor, ShadowOpacity, ShadowDistance, ShadowAngle, ShadowBlur,
    }

    static string[]? fontNames;
    static string[] FontNames => fontNames ??= LoadFonts();

    static string[] LoadFonts()
    {
        using InstalledFontCollection fc = new();
        return fc.Families.Select(f => f.Name).Where(n => !string.IsNullOrEmpty(n))
                 .Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToArray();
    }

    uint[]? overlay;
    RectInt32 area;
    MemeSettings? lastSaved;

    public MemeTextEffect()
        : base("Meme Text", LoadIcon(), "Text Formations", BitmapEffectOptions.Create() with { IsConfigurable = true })
    {
    }

    /// <summary>Menu icon: 16 px at 100% scaling, the closest larger embedded size on high-DPI screens.</summary>
    static System.Drawing.Image? LoadIcon()
    {
        try
        {
            float scale;
            using (System.Drawing.Graphics g = System.Drawing.Graphics.FromHwnd(IntPtr.Zero)) scale = g.DpiX / 96f;
            int want = (int)Math.Ceiling(16 * scale);
            int size = new[] { 16, 20, 24, 32, 48, 64 }.FirstOrDefault(s => s >= want, 64);
            using System.IO.Stream? s = typeof(MemeTextEffect).Assembly.GetManifestResourceStream($"MemeText.icon{size}.png");
            return s is null ? null : new System.Drawing.Bitmap(s);
        }
        catch { return null; }
    }

    protected override PropertyCollection OnCreatePropertyCollection()
    {
        MemeSettings d = MemeSettings.Load();
        string[] fonts = FontNames;
        int fontIndex = Math.Max(0, Array.FindIndex(fonts, f => f.Equals(d.FontFamily, StringComparison.OrdinalIgnoreCase)));
        if (fontIndex == 0 && !fonts[0].Equals(d.FontFamily, StringComparison.OrdinalIgnoreCase))
            fontIndex = Math.Max(0, Array.FindIndex(fonts, f => f.Equals("Impact", StringComparison.OrdinalIgnoreCase)));

        List<Property> props =
        [
            new StringProperty(P.Text, "", 4000),
            new StaticListChoiceProperty(P.FontFamily, fonts, fontIndex),
            new Int32Property(P.FontSize, Math.Clamp(d.FontSize, 6, 1000), 6, 1000),
            new BooleanProperty(P.Bold, d.Bold),
            new BooleanProperty(P.AllCaps, d.AllCaps),
            new Int32Property(P.WrapWidth, Math.Clamp(d.WrapWidthPercent, 10, 100), 10, 100),
            new DoubleVectorProperty(P.Position, new Vector2Double(d.PositionX, d.PositionY), new Vector2Double(-1.5, -1.5), new Vector2Double(1.5, 1.5)),
            new Int32Property(P.TextColor, d.TextColor & 0xFFFFFF, 0, 0xFFFFFF),
            new Int32Property(P.OutlineColor, d.OutlineColor & 0xFFFFFF, 0, 0xFFFFFF),
            new BooleanProperty(P.LockOutline, d.LockOutline),
            new DoubleProperty(P.OutlinePercent, Math.Clamp(d.OutlinePercent, 0, 30), 0, 30),
            new BooleanProperty(P.Shadow, d.Shadow),
            new Int32Property(P.ShadowColor, d.ShadowColor & 0xFFFFFF, 0, 0xFFFFFF),
            new Int32Property(P.ShadowOpacity, Math.Clamp(d.ShadowOpacity, 0, 100), 0, 100),
            new Int32Property(P.ShadowDistance, Math.Clamp(d.ShadowDistance, 0, 200), 0, 200),
            new DoubleProperty(P.ShadowAngle, Math.Clamp(d.ShadowAngle, -180, 180), -180, 180),
            new Int32Property(P.ShadowBlur, Math.Clamp(d.ShadowBlur, 0, 50), 0, 50),
        ];

        List<PropertyCollectionRule> rules =
        [
            // Outline slider is locked at 5% until "Lock outline" is unchecked.
            new ReadOnlyBoundToBooleanRule(P.OutlinePercent, P.LockOutline, false),
            new ReadOnlyBoundToBooleanRule(P.ShadowColor, P.Shadow, true),
            new ReadOnlyBoundToBooleanRule(P.ShadowOpacity, P.Shadow, true),
            new ReadOnlyBoundToBooleanRule(P.ShadowDistance, P.Shadow, true),
            new ReadOnlyBoundToBooleanRule(P.ShadowAngle, P.Shadow, true),
            new ReadOnlyBoundToBooleanRule(P.ShadowBlur, P.Shadow, true),
        ];

        return new PropertyCollection(props, rules);
    }

    protected override ControlInfo OnCreateConfigUI(PropertyCollection props)
    {
        ControlInfo ui = CreateDefaultConfigUI(props);

        void Name(P p, string text) => ui.SetPropertyControlValue(p, ControlInfoPropertyNames.DisplayName, text);
        void Desc(P p, string text) => ui.SetPropertyControlValue(p, ControlInfoPropertyNames.Description, text);

        Name(P.Text, "Text");
        ui.SetPropertyControlValue(P.Text, ControlInfoPropertyNames.Multiline, true);

        Name(P.FontFamily, "Font");
        Name(P.FontSize, "Font size (px)");
        Name(P.Bold, string.Empty); Desc(P.Bold, "Bold");
        Name(P.AllCaps, string.Empty); Desc(P.AllCaps, "ALL CAPS");
        Name(P.WrapWidth, "Wrap width (% of canvas)");

        Name(P.Position, "Position");
        ui.SetPropertyControlType(P.Position, PropertyControlType.PanAndSlider);

        Name(P.TextColor, "Text color");
        ui.SetPropertyControlType(P.TextColor, PropertyControlType.ColorWheel);
        Name(P.OutlineColor, "Outline color");
        ui.SetPropertyControlType(P.OutlineColor, PropertyControlType.ColorWheel);

        Name(P.LockOutline, "Outline width");
        Desc(P.LockOutline, "Lock at 5% of font size (uncheck to adjust)");
        Name(P.OutlinePercent, string.Empty);
        ui.SetPropertyControlValue(P.OutlinePercent, ControlInfoPropertyNames.DecimalPlaces, 1);
        ui.SetPropertyControlValue(P.OutlinePercent, ControlInfoPropertyNames.SliderSmallChange, 0.5);
        ui.SetPropertyControlValue(P.OutlinePercent, ControlInfoPropertyNames.SliderLargeChange, 1.0);
        ui.SetPropertyControlValue(P.OutlinePercent, ControlInfoPropertyNames.UpDownIncrement, 0.5);

        Name(P.Shadow, "Drop shadow");
        Desc(P.Shadow, "Enabled");
        Name(P.ShadowColor, "Shadow color");
        ui.SetPropertyControlType(P.ShadowColor, PropertyControlType.ColorWheel);
        Name(P.ShadowOpacity, "Shadow opacity (%)");
        Name(P.ShadowDistance, "Shadow distance (px)");
        Name(P.ShadowAngle, "Shadow angle");
        ui.SetPropertyControlType(P.ShadowAngle, PropertyControlType.AngleChooser);
        Name(P.ShadowBlur, "Shadow softness (px)");

        return ui;
    }

    protected override void OnCustomizeConfigUIWindowProperties(PropertyCollection props)
    {
        props[ControlInfoPropertyNames.WindowTitle].Value = "Meme Text";
        props[ControlInfoPropertyNames.WindowIsSizable].Value = true;
        base.OnCustomizeConfigUIWindowProperties(props);
    }

    protected override void OnSetToken(PropertyBasedEffectConfigToken? token)
    {
        if (token is not null)
        {
            Vector2Double pos = token.GetProperty<DoubleVectorProperty>(P.Position)!.Value;
            MemeSettings s = new()
            {
                Text = token.GetProperty<StringProperty>(P.Text)!.Value,
                FontFamily = (string)token.GetProperty<StaticListChoiceProperty>(P.FontFamily)!.Value,
                FontSize = token.GetProperty<Int32Property>(P.FontSize)!.Value,
                Bold = token.GetProperty<BooleanProperty>(P.Bold)!.Value,
                AllCaps = token.GetProperty<BooleanProperty>(P.AllCaps)!.Value,
                WrapWidthPercent = token.GetProperty<Int32Property>(P.WrapWidth)!.Value,
                PositionX = pos.X,
                PositionY = pos.Y,
                TextColor = token.GetProperty<Int32Property>(P.TextColor)!.Value,
                OutlineColor = token.GetProperty<Int32Property>(P.OutlineColor)!.Value,
                LockOutline = token.GetProperty<BooleanProperty>(P.LockOutline)!.Value,
                OutlinePercent = token.GetProperty<DoubleProperty>(P.OutlinePercent)!.Value,
                Shadow = token.GetProperty<BooleanProperty>(P.Shadow)!.Value,
                ShadowColor = token.GetProperty<Int32Property>(P.ShadowColor)!.Value,
                ShadowOpacity = token.GetProperty<Int32Property>(P.ShadowOpacity)!.Value,
                ShadowDistance = token.GetProperty<Int32Property>(P.ShadowDistance)!.Value,
                ShadowAngle = token.GetProperty<DoubleProperty>(P.ShadowAngle)!.Value,
                ShadowBlur = token.GetProperty<Int32Property>(P.ShadowBlur)!.Value,
            };

            // Remember everything except the text itself for next time.
            MemeSettings toSave = s with { Text = "" };
            if (toSave != lastSaved) { toSave.Save(); lastSaved = toSave; }

            area = Environment.Selection.RenderBounds;
            overlay = MemeRenderer.Render(s, area.Width, area.Height);
        }
        base.OnSetToken(token);
    }

    protected override unsafe void OnRender(IBitmapEffectOutput output)
    {
        RectInt32 ob = output.Bounds;
        using IEffectInputBitmap<ColorBgra32> src = Environment.GetSourceBitmapBgra32();
        using IBitmapLock<ColorBgra32> srcLock = src.Lock(ob);
        using IBitmapLock<ColorBgra32> outLock = output.LockBgra32();
        RegionPtr<ColorBgra32> s = srcLock.AsRegionPtr();
        RegionPtr<ColorBgra32> d = outLock.AsRegionPtr();
        uint[]? ov = overlay;
        RectInt32 a = area;

        for (int y = 0; y < ob.Height; y++)
        {
            if (IsCancelRequested) return;
            int ay = ob.Y + y - a.Y;
            for (int x = 0; x < ob.Width; x++)
            {
                ColorBgra32 sp = s[x, y];
                int ax = ob.X + x - a.X;
                if (ov is null || ay < 0 || ay >= a.Height || ax < 0 || ax >= a.Width)
                {
                    d[x, y] = sp;
                    continue;
                }
                d[x, y] = Over(ov[ay * a.Width + ax], sp);
            }
        }
    }

    /// <summary>Straight-alpha "normal" blend of top over bottom.</summary>
    static ColorBgra32 Over(uint top, ColorBgra32 bottom)
    {
        int ta = (int)(top >> 24);
        if (ta == 0) return bottom;
        int tr = (int)(top >> 16) & 0xFF, tg = (int)(top >> 8) & 0xFF, tb = (int)top & 0xFF;
        if (ta == 255) return ColorBgra32.FromBgra((byte)tb, (byte)tg, (byte)tr, 255);
        int ba = bottom.A;
        int inv = 255 - ta;
        int oa255 = ta * 255 + ba * inv;               // alpha * 255
        if (oa255 == 0) return default;
        byte Mix(int t, int b) => (byte)((t * ta * 255 + b * ba * inv + oa255 / 2) / oa255);
        return ColorBgra32.FromBgra(Mix(tb, bottom.B), Mix(tg, bottom.G), Mix(tr, bottom.R), (byte)((oa255 + 127) / 255));
    }
}
