using UnityEngine;

namespace Hvtk.Social.UI.Windows;

internal static class StatusIcons
{
    private const int Size = 32;

    private static Sprite? player;
    private static Sprite? deceased;
    private static Sprite? inactive;

    public static Sprite Player => Ensure(ref player, EvalPlayer);
    public static Sprite Deceased => Ensure(ref deceased, EvalDeceased);
    public static Sprite Inactive => Ensure(ref inactive, EvalInactive);

    private static Sprite Ensure(ref Sprite? cache, Func<float, float, float> evalSdf)
    {
        if (cache != null)
            return cache;

        var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave,
        };

        var aa = 2.2f / Size;
        for (var y = 0; y < Size; y++)
        {
            var v = ((y + 0.5f) / Size) * 2f - 1f;
            for (var x = 0; x < Size; x++)
            {
                var u = ((x + 0.5f) / Size) * 2f - 1f;
                var d = evalSdf(u, v);
                var alpha = SmoothStep(aa, -aa, d);
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        texture.Apply(false, true);

        cache = Sprite.Create(texture, new Rect(0f, 0f, Size, Size), new Vector2(0.5f, 0.5f), 100f);
        cache.hideFlags = HideFlags.HideAndDontSave;
        return cache;
    }

    // Centered head + rounded shoulder bust silhouette.
    private static float EvalPlayer(float u, float v)
    {
        var head = SdCircle(u, v - 0.38f, 0.28f);
        var arch = MathF.Max(SdCircle(u, v + 0.72f, 0.68f), -0.74f - v);
        var shoulders = MathF.Max(arch, MathF.Abs(u) - 0.64f);
        return MathF.Min(head, shoulders);
    }

    // Slender engraved Latin cross (†).
    private static float EvalDeceased(float u, float v)
    {
        var stem = SdRoundedBox(u, v, 0.10f, 0.76f, 0.04f);
        var crossbar = SdRoundedBox(u, v - 0.24f, 0.50f, 0.10f, 0.04f);
        return MathF.Min(stem, crossbar);
    }

    // Visibility-hidden eye with diagonal slash and crisp cutout gap.
    private static float EvalInactive(float u, float v)
    {
        var upperArc = SdCircle(u, v + 0.62f, 1.06f);
        var lowerArc = SdCircle(u, v - 0.62f, 1.06f);
        var eyeInterior = MathF.Max(upperArc, lowerArc);
        var eyeOutline = MathF.Abs(eyeInterior) - 0.085f;
        var pupil = SdCircle(u, v, 0.18f);
        var eye = MathF.Min(eyeOutline, pupil);

        var slash = SdSegment(u, v, -0.66f, 0.66f, 0.66f, -0.66f) - 0.085f;
        var eyeWithGap = MathF.Max(eye, -(slash - 0.10f));
        return MathF.Min(eyeWithGap, slash);
    }

    private static float SdCircle(float x, float y, float radius) =>
        MathF.Sqrt(x * x + y * y) - radius;

    private static float SdRoundedBox(float x, float y, float halfW, float halfH, float radius)
    {
        var qx = MathF.Abs(x) - halfW + radius;
        var qy = MathF.Abs(y) - halfH + radius;
        var ox = MathF.Max(qx, 0f);
        var oy = MathF.Max(qy, 0f);
        return MathF.Sqrt(ox * ox + oy * oy) + MathF.Min(MathF.Max(qx, qy), 0f) - radius;
    }

    private static float SdSegment(float px, float py, float ax, float ay, float bx, float by)
    {
        var pax = px - ax;
        var pay = py - ay;
        var bax = bx - ax;
        var bay = by - ay;
        var h = Math.Clamp((pax * bax + pay * bay) / (bax * bax + bay * bay), 0f, 1f);
        var dx = pax - bax * h;
        var dy = pay - bay * h;
        return MathF.Sqrt(dx * dx + dy * dy);
    }

    private static float SmoothStep(float edge0, float edge1, float x)
    {
        var t = Math.Clamp((x - edge0) / (edge1 - edge0), 0f, 1f);
        return t * t * (3f - 2f * t);
    }
}
