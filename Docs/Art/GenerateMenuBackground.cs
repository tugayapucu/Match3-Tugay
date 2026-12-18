// Galaxplode Main Menu background (Phase 18.5, approved Concept Revision B).
// .NET 10 file-based app, base class library only. From the repository root:
//   dotnet run --file Docs/Art/GenerateMenuBackground.cs -- Assets/Art/Backgrounds/MenuBackground.png
// (--file is needed because Unity keeps generated .csproj files in the repository root.)
// Paints a deterministic opaque 720x1560 sRGB illustration: the navy-violet gradient, a soft light behind the title,
// domain-warped nebulae kept calm behind the buttons, a seeded starfield, a ringed violet giant, a teal world, a warm
// dwarf, a small moon, a distant spiral galaxy and a few faint glints, then a gentle vignette. No gameplay art is used.
// The menu shows it top-anchored with the gameplay background's cover fit, so source rows 0-800 (1080x1200),
// 0-1280 (1080x1920) and the full image (1080x2400) are visible; the planets and galaxy stay clear of the controls.
#:property Nullable=disable
#:property ImplicitUsings=disable
#:property Optimize=true
#:property PublishAot=false
using System;
using System.IO;
using System.IO.Compression;
using System.Threading.Tasks;

if (args.Length != 1) { Console.Error.WriteLine("usage: dotnet run --file GenerateMenuBackground.cs -- <output.png>"); return 2; }
var image = Paint.Background();
byte[] png = Png.Encode(image);
File.WriteAllBytes(args[0], png);
Console.WriteLine($"{args[0]}: {image.W}x{image.H}, {png.Length} bytes");
return 0;

sealed class Img
{
    public readonly int W, H; public readonly float[] P; // sRGB 0..255, RGB interleaved
    public Img(int w, int h) { W = w; H = h; P = new float[w * h * 3]; }
}

static class Png
{
    static readonly uint[] Crc = MakeCrc();
    static uint[] MakeCrc() { var t = new uint[256]; for (uint n = 0; n < 256; n++) { uint c = n; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1; t[n] = c; } return t; }
    static uint CrcOf(byte[] a) { uint c = 0xFFFFFFFFu; foreach (byte b in a) c = Crc[(c ^ b) & 0xFF] ^ (c >> 8); return c ^ 0xFFFFFFFFu; }

    // Fixed per-pixel offset in [-0.5, 0.5) added to all three channels before 8-bit rounding (ordered dither).
    static float Dither(int x, int y) { uint v = (uint)((x + 1) * 0x9E3779B1u + (y + 1) * 0x85EBCA77u); v ^= v >> 16; v *= 0x7FEB352Du; v ^= v >> 15; v *= 0x846CA68Bu; v ^= v >> 16; return (v & 255) / 256f - .5f; }

    // Opaque 8-bit RGB PNG, filter 0 on every row, with an sRGB chunk.
    public static byte[] Encode(Img img)
    {
        int w = img.W, h = img.H; var raw = new byte[h * (w * 3 + 1)];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { float n = Dither(x, y); for (int k = 0; k < 3; k++) raw[y * (w * 3 + 1) + 1 + x * 3 + k] = (byte)Math.Clamp(MathF.Floor(img.P[(y * w + x) * 3 + k] + n + .5f), 0, 255); }
        var comp = new MemoryStream(); using (var z = new ZLibStream(comp, CompressionLevel.SmallestSize, true)) z.Write(raw, 0, raw.Length);
        var o = new MemoryStream(); o.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
        void Chunk(string t, byte[] data)
        {
            var buf = new byte[data.Length + 4]; System.Text.Encoding.ASCII.GetBytes(t).CopyTo(buf, 0); data.CopyTo(buf, 4);
            o.Write(new[] { (byte)(data.Length >> 24), (byte)(data.Length >> 16), (byte)(data.Length >> 8), (byte)data.Length }); o.Write(buf);
            uint c = CrcOf(buf); o.Write(new[] { (byte)(c >> 24), (byte)(c >> 16), (byte)(c >> 8), (byte)c });
        }
        Chunk("IHDR", new byte[] { (byte)(w >> 24), (byte)(w >> 16), (byte)(w >> 8), (byte)w, (byte)(h >> 24), (byte)(h >> 16), (byte)(h >> 8), (byte)h, 8, 2, 0, 0, 0 });
        Chunk("sRGB", new byte[] { 0 }); Chunk("IDAT", comp.ToArray()); Chunk("IEND", Array.Empty<byte>());
        return o.ToArray();
    }
}

static class Paint
{
    // ---- deterministic value noise / fbm ----
    static float Hash(int x, int y, int s) { uint v = (uint)(x * 374761393 + y * 668265263 + s * 2246822519u); v = (v ^ (v >> 13)) * 1274126177u; v ^= v >> 16; return (v & 0xFFFFFF) / 16777216f; }
    static float S(float t) => t * t * (3 - 2 * t);
    static float VNoise(float x, float y, int s)
    {
        int xi = (int)MathF.Floor(x), yi = (int)MathF.Floor(y); float fx = S(x - xi), fy = S(y - yi);
        float a = Hash(xi, yi, s), b = Hash(xi + 1, yi, s), c = Hash(xi, yi + 1, s), d = Hash(xi + 1, yi + 1, s);
        return a + (b - a) * fx + (c - a) * fy + (a - b - c + d) * fx * fy;
    }
    static float Fbm(float x, float y, int s, int oct = 5) { float sum = 0, amp = .5f, f = 1; for (int i = 0; i < oct; i++) { sum += amp * VNoise(x * f, y * f, s + i * 17); f *= 2.03f; amp *= .5f; } return sum; }
    static float Smooth(float a, float b, float x) { float t = Math.Clamp((x - a) / (b - a), 0, 1); return S(t); }
    static void Screen(float[] p, int i, float r, float g, float b, float a) { p[i] = 255 - (255 - p[i]) * (1 - r / 255 * a); p[i + 1] = 255 - (255 - p[i + 1]) * (1 - g / 255 * a); p[i + 2] = 255 - (255 - p[i + 2]) * (1 - b / 255 * a); }
    static void Over(float[] p, int i, float r, float g, float b, float a) { p[i] += (r - p[i]) * a; p[i + 1] += (g - p[i + 1]) * a; p[i + 2] += (b - p[i + 2]) * a; }

    public static Img Background()
    {
        const int W = 720, H = 1560; var img = new Img(W, H); var p = img.P;
        // Base gradient: the accepted B4-A navy family, pushed slightly toward violet.
        float[][] stops = { new[] { 0f, 30, 22, 96 }, new[] { .42f, 16, 20, 74 }, new[] { 1f, 8, 9, 36 } };
        Parallel.For(0, H, y => // rows are independent, so the result does not depend on scheduling
        {
            float t = (y + .5f) / H; var s0 = t < stops[1][0] ? stops[0] : stops[1]; var s1 = t < stops[1][0] ? stops[1] : stops[2];
            float f = (t - s0[0]) / (s1[0] - s0[0]);
            for (int x = 0; x < W; x++)
            {
                int i = (y * W + x) * 3; for (int k = 0; k < 3; k++) p[i + k] = s0[k + 1] + (s1[k + 1] - s0[k + 1]) * f;
                // Soft light behind the title zone.
                float gx = (x - 360) / 430f, gy = (y - 430) / 330f, g = MathF.Max(0, 1 - MathF.Sqrt(gx * gx + gy * gy)); Screen(p, i, 104, 92, 255, .34f * g * g);
                // Nebulae: domain-warped fbm masked into regions, calmer behind the button column.
                float wx = Fbm(x / 260f, y / 260f, 11, 3) * 120, wy = Fbm(x / 260f + 7, y / 260f, 23, 3) * 120;
                float n = Fbm((x + wx) / 210f, (y + wy) / 210f, 5), n2 = Fbm((x - wy) / 150f, (y + wx) / 150f, 41);
                float dBand = MathF.Abs((y - 170 - x * .55f)) / 250f; float band = MathF.Exp(-dBand * dBand * 2.2f);
                float calm = 1 - .55f * Smooth(0, 1, 1 - MathF.Max(MathF.Abs(x - 360) / 260f, MathF.Abs(y - 720) / 340f));
                float purple = Smooth(.42f, .82f, n) * band * calm; Screen(p, i, 150, 70, 255, .58f * purple);
                float bx = (x - 120) / 420f, by = (y - 1050) / 380f, blue = MathF.Max(0, 1 - (bx * bx + by * by)) * Smooth(.38f, .78f, n2) * calm; Screen(p, i, 50, 110, 255, .55f * blue);
                float ridge = 1 - MathF.Abs(2 * Fbm(x / 120f, y / 190f, 77, 4) - 1); ridge = ridge * ridge * ridge * ridge;
                float cx = (x - 590) / 330f, cy = (y - 900) / 300f, cyan = MathF.Max(0, 1 - (cx * cx + cy * cy)) * ridge * calm; Screen(p, i, 60, 230, 240, .45f * cyan);
                float mx = (x - 650) / 280f, my = (y - 150) / 240f, mag = MathF.Max(0, 1 - (mx * mx + my * my)) * Smooth(.4f, .8f, n); Screen(p, i, 230, 90, 220, .32f * mag);
            }
        });
        // Stars: fixed LCG seed, small soft dots plus a few four-point glints.
        uint seed = 20261218; float Rnd() { seed = seed * 1664525 + 1013904223; return (seed >> 8) / 16777216f; }
        for (int s = 0; s < 760; s++)
        {
            float x = Rnd() * W, y = Rnd() * H, b = MathF.Pow(Rnd(), 2.6f), size = .55f + Rnd() * .9f, tint = Rnd();
            float r = tint < .2f ? 190 : 255, g = tint < .2f ? 205 : tint > .9f ? 240 : 255, bl = 255; Dot(img, x, y, size, r, g, bl, .25f + .75f * b);
        }
        (float x, float y, float len)[] glints = { (130, 190, 13), (430, 70, 10), (92, 560, 9), (676, 470, 12), (250, 1150, 10), (520, 1230, 8), (300, 120, 7) };
        foreach (var gl in glints) { Glint(img, gl.x, gl.y, gl.len); Dot(img, gl.x, gl.y, 1.6f, 255, 255, 255, 1); }
        // Planets: ringed violet giant (top right), teal world (left), warm dwarf (bottom right), small moon.
        Ring(img, 676, 118, 138, 18, 290, 62, back: true);
        Planet(img, 676, 118, 138, (238, 128, 255), (124, 58, 214), 9f, 18, (140, 240, 255), (180, 120, 255));
        Ring(img, 676, 118, 138, 18, 290, 62, back: false);
        Planet(img, 50, 760, 86, (110, 245, 225), (24, 120, 170), 6f, 12, (190, 255, 245), (70, 200, 230));
        Planet(img, 660, 1080, 44, (255, 196, 110), (214, 92, 60), 5f, -8, (255, 236, 190), (255, 150, 90));
        Planet(img, 612, 300, 18, (232, 224, 255), (130, 120, 190), 3f, 0, (255, 255, 255), (190, 180, 255));
        // A small distant spiral galaxy (top left, above the title at every screen shape) and five faint glints.
        Galaxy(img, 112, 118, 58, -24, .42f);
        (float x, float y, float len)[] faint = { (96, 340, 8), (636, 612, 7), (606, 868, 9), (72, 1012, 6), (332, 1182, 7) };
        foreach (var gl in faint) { Glint(img, gl.x, gl.y, gl.len); Dot(img, gl.x, gl.y, 1.1f, 235, 240, 255, .8f); }
        // Gentle edge vignette.
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { float vx = (x - 360) / 360f, vy = (y - 640) / 780f; float v = 1 - .22f * Smooth(.55f, 1.25f, MathF.Sqrt(vx * vx + vy * vy)); int i = (y * W + x) * 3; p[i] *= v; p[i + 1] *= v; p[i + 2] *= v; }
        return img;
    }

    static void Dot(Img img, float cx, float cy, float r, float R, float G, float B, float a)
    {
        int x0 = (int)(cx - 3 * r - 1), x1 = (int)(cx + 3 * r + 1), y0 = (int)(cy - 3 * r - 1), y1 = (int)(cy + 3 * r + 1);
        for (int y = Math.Max(0, y0); y <= Math.Min(img.H - 1, y1); y++) for (int x = Math.Max(0, x0); x <= Math.Min(img.W - 1, x1); x++)
        { float dx = x + .5f - cx, dy = y + .5f - cy; float k = MathF.Exp(-(dx * dx + dy * dy) / (2 * r * r)); Screen(img.P, (y * img.W + x) * 3, R, G, B, a * k); }
    }

    // A small inclined two-arm logarithmic spiral: warm core, lilac-blue arms, dusty fbm breakup, screen-blended.
    static void Galaxy(Img img, float cx, float cy, float radius, float rotDeg, float incline)
    {
        float t = rotDeg * MathF.PI / 180, c = MathF.Cos(t), s = MathF.Sin(t), pitch = MathF.Tan(17 * MathF.PI / 180);
        for (int y = Math.Max(0, (int)(cy - radius)); y <= Math.Min(img.H - 1, (int)(cy + radius)); y++)
            for (int x = Math.Max(0, (int)(cx - radius)); x <= Math.Min(img.W - 1, (int)(cx + radius)); x++)
            {
                float dx = x + .5f - cx, dy = y + .5f - cy, u = dx * c + dy * s, v = (-dx * s + dy * c) / incline;
                float r = MathF.Sqrt(u * u + v * v) / radius; if (r > 1) continue;
                float th = MathF.Atan2(v, u), phase = 2 * (th - MathF.Log(MathF.Max(r, .02f) / .08f) / pitch);
                float arm = MathF.Pow(.5f + .5f * MathF.Cos(phase), 3.2f), fade = MathF.Exp(-r * 3.1f) * (1 - Smooth(.75f, 1, r));
                float dust = .55f + .45f * Fbm(x / 9f, y / 9f, 313, 3), i = (y * img.W + x) * 3;
                Screen(img.P, (int)i, 168, 186, 255, .55f * arm * fade * dust);
                float core = MathF.Exp(-(r * r) / .012f); Screen(img.P, (int)i, 255, 232, 214, .85f * core);
                float halo = MathF.Exp(-(r * r) / .09f); Screen(img.P, (int)i, 150, 130, 255, .18f * halo);
            }
    }

    static void Glint(Img img, float cx, float cy, float len)
    {
        for (int y = (int)(cy - len); y <= cy + len; y++) for (int x = (int)(cx - len); x <= cx + len; x++)
        {
            if (x < 0 || y < 0 || x >= img.W || y >= img.H) continue; float dx = MathF.Abs(x + .5f - cx), dy = MathF.Abs(y + .5f - cy);
            float a = MathF.Max(MathF.Exp(-dy * dy / .8f) * MathF.Max(0, 1 - dx / len), MathF.Exp(-dx * dx / .8f) * MathF.Max(0, 1 - dy / len));
            Screen(img.P, (y * img.W + x) * 3, 225, 235, 255, .85f * a * a);
        }
    }

    // Lit sphere with posterized latitude bands, a back-lit rim, a small specular and a thin outer atmosphere.
    static void Planet(Img img, float cx, float cy, float r, (float, float, float) light, (float, float, float) dark, float bands, float tiltDeg,
        (float, float, float) rim, (float, float, float) atmosphere)
    {
        float lx = -.62f, ly = -.58f, lz = .53f, t = tiltDeg * MathF.PI / 180;
        int x0 = (int)(cx - r * 1.25f), x1 = (int)(cx + r * 1.25f), y0 = (int)(cy - r * 1.25f), y1 = (int)(cy + r * 1.25f);
        for (int y = Math.Max(0, y0); y <= Math.Min(img.H - 1, y1); y++) for (int x = Math.Max(0, x0); x <= Math.Min(img.W - 1, x1); x++)
        {
            float dx = x + .5f - cx, dy = y + .5f - cy, d = MathF.Sqrt(dx * dx + dy * dy); int i = (y * img.W + x) * 3;
            if (d > r) { float g = 1 - (d - r) / (r * .22f); if (g > 0) Screen(img.P, i, atmosphere.Item1, atmosphere.Item2, atmosphere.Item3, .55f * g * g); if (d > r + 1) continue; }
            float nx = dx / r, ny = dy / r, nz = MathF.Sqrt(MathF.Max(0, 1 - nx * nx - ny * ny));
            float diffuse = MathF.Max(0, nx * lx + ny * ly + nz * lz), shade = .42f + .7f * Smooth(0, 1, diffuse);
            float lat = -nx * MathF.Sin(t) + ny * MathF.Cos(t); float w = Fbm(nx * 3 + 20, ny * 3, 91, 3);
            float band = .5f + .5f * MathF.Sin(lat * bands + w * .9f); band = MathF.Round(band * 3) / 3; band = .15f + .85f * band;
            float R = (dark.Item1 + (light.Item1 - dark.Item1) * band) * shade, G = (dark.Item2 + (light.Item2 - dark.Item2) * band) * shade, B = (dark.Item3 + (light.Item3 - dark.Item3) * band) * shade;
            float rimA = MathF.Pow(1 - nz, 3) * Smooth(-.2f, .6f, -(nx * .7f + ny * .7f)); // back-lit rim opposite the key light
            R += (rim.Item1 - R) * rimA * .7f; G += (rim.Item2 - G) * rimA * .7f; B += (rim.Item3 - B) * rimA * .7f;
            float spec = MathF.Pow(diffuse, 24) * .35f; R += (255 - R) * spec; G += (255 - G) * spec; B += (255 - B) * spec;
            Over(img.P, i, R, G, B, Math.Clamp(r - d + .5f, 0, 1));
        }
    }

    // Elliptical striped ring; the back half is drawn before the planet and the front half after it.
    static void Ring(Img img, float cx, float cy, float r, float tiltDeg, float a, float b, bool back)
    {
        float t = tiltDeg * MathF.PI / 180, c = MathF.Cos(t), s = MathF.Sin(t);
        for (int y = Math.Max(0, (int)(cy - a)); y <= Math.Min(img.H - 1, (int)(cy + a)); y++) for (int x = Math.Max(0, (int)(cx - a)); x <= Math.Min(img.W - 1, (int)(cx + a)); x++)
        {
            float dx = x + .5f - cx, dy = y + .5f - cy, u = dx * c + dy * s, v = -dx * s + dy * c; if ((v < 0) != back) continue;
            float e = MathF.Sqrt((u / a) * (u / a) + (v / b) * (v / b)); if (e < .66f || e > 1.01f) continue;
            if (!back && dx * dx + dy * dy < r * r && v < 0) continue;
            float edge = Smooth(.66f, .70f, e) * (1 - Smooth(.97f, 1.01f, e));
            float stripes = .55f + .45f * MathF.Sin(e * 70) * MathF.Sin(e * 23 + 1.3f), lit = .75f + .25f * (-u / a);
            float shadow = back ? .55f : 1; // the far half sits partly in the planet's shadow
            Screen(img.P, (y * img.W + x) * 3, 190 * lit, 230 * lit, 255 * lit, .62f * edge * stripes * shadow);
        }
    }
}
