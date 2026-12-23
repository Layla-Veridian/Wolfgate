using System.Linq;
using System.Numerics;
using Content.Shared._WG.Psionics;
using Robust.Shared.Prototypes;

namespace Content.Client._WG.Psionics.Awakening;

/// <summary>One power as a star. Its place runs from -1 to 1 across its constellation, y down.</summary>
public readonly record struct WGAwakeningStar(ProtoId<WGPsionicPowerPrototype> Power, int Depth, Vector2 At);

/// <summary>
/// The six constellations: which powers are their stars, where they stand and the lines between them. Everything is in game
/// pixels, and drawn by <see cref="WGAwakeningOverlay"/>.
/// </summary>
public static class WGAwakeningSky
{
    public const int Hush = 0;
    public const int Null = 1;
    public const int Stasis = 2;
    public const int Kinesis = 3;
    public const int Fold = 4;
    public const int Echo = 5;

    /// <summary>The disciplines as they are read, two to a row. A new one needs a constellation here and a cloud in <c>awakening.swsl</c>.</summary>
    public static readonly ProtoId<WGPsionicDisciplinePrototype>[] Order =
    {
        "WGPsionicHush", "WGPsionicNull", "WGPsionicStasis", "WGPsionicKinesis", "WGPsionicFold", "WGPsionicEcho",
    };

    /// <summary>The spiral Hush's stars sit on, from its first star inwards.</summary>
    public static readonly Vector2[] Spiral = Line(60, t =>
    {
        var angle = MathF.PI / 2f - t * 1.62f * MathF.PI;
        var far = 0.95f * MathF.Pow(1f - t, 0.6f);
        return new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * far;
    });

    /// <summary>Two places that are one line.</summary>
    public static readonly Vector2[] Eight = Line(90, t => new Vector2(0.8f * MathF.Sin(t * MathF.Tau * 2f), 0.95f * MathF.Cos(t * MathF.Tau)));

    /// <summary>The lower lid of an eye. The upper one is this upside down.</summary>
    public static readonly Vector2[] Lid = Line(40, t => new Vector2(t * 2f - 1f, 0.56f * (1f - (t * 2f - 1f) * (t * 2f - 1f))));

    /// <summary>The corner of Stasis's hexagon that no power stands on.</summary>
    public static readonly Vector2 Corner = new(-0.82f, 0.48f);

    /// <summary>The heart of Kinesis, which all its lines come from.</summary>
    public static readonly Vector2 Palm = new(0f, 0.25f);

    public static readonly WGAwakeningStar[][] Stars =
    {
        new[]
        {
            Star("WGPsionicHush", 1, 0f, 0.95f),
            new WGAwakeningStar("WGPsionicStillwater", 2, Spiral[18]),
            new WGAwakeningStar("WGPsionicSeverance", 3, Spiral[37]),
            Star("WGPsionicDeadAir", 4, 0f, 0f),
        },
        new[]
        {
            Star("WGPsionicSnuff", 1, -0.38f, 0.95f),
            Star("WGPsionicJam", 2, 0.5f, 0.4f),
            Star("WGPsionicBlackout", 3, -0.5f, -0.4f),
            Star("WGPsionicDeadShip", 4, 0.38f, -0.95f),
        },
        new[]
        {
            Star("WGPsionicCatch", 1, 0f, 0.95f),
            Star("WGPsionicBarrier", 2, 0.82f, 0.48f),
            Star("WGPsionicHold", 3, 0.82f, -0.48f),
            Star("WGPsionicStop", 4, 0f, -0.95f),
            Star("WGPsionicReturn", 4, -0.82f, -0.48f),
        },
        new[]
        {
            Star("WGPsionicGrip", 1, 0f, 0.95f),
            Star("WGPsionicManifest", 1, -0.92f, 0.1f),
            Star("WGPsionicPull", 2, -0.52f, -0.6f),
            Star("WGPsionicCrush", 4, 0.02f, -0.95f),
            Star("WGPsionicWrest", 3, 0.52f, -0.68f),
            Star("WGPsionicLift", 3, 0.9f, -0.12f),
        },
        new[]
        {
            Star("WGPsionicBlink", 1, 0f, 0.95f),
            Star("WGPsionicEntangle", 2, 0.8f, 0.66f),
            Star("WGPsionicSwap", 2, -0.8f, 0.66f),
            Star("WGPsionicExile", 3, -0.8f, -0.66f),
            Star("WGPsionicGate", 4, 0f, -0.95f),
        },
        new[]
        {
            Star("WGPsionicRead", 1, -0.98f, 0f),
            Star("WGPsionicUnobserved", 2, 0f, 0.56f),
            Star("WGPsionicDread", 3, 0.98f, 0f),
            Star("WGPsionicSummon", 4, 0f, 0f),
        },
    };

    public static int IndexOf(string? discipline) => discipline == null ? -1 : Array.FindIndex(Order, id => id.Id == discipline);

    /// <summary>The name a discipline's words go by in <c>awakening.ftl</c>.</summary>
    public static string Key(int discipline) => $"wg-awakening-{Order[discipline].Id.Replace("WGPsionic", string.Empty).ToLowerInvariant()}";

    /// <summary>The middle of a constellation and half its size: in its own place among the six, or opened over all of it.</summary>
    public static (Vector2 Middle, Vector2 Half) Frame(int discipline, WGAwakeningCell cell, Vector2 size)
    {
        var tall = Math.Min(cell.Height * 0.29f, cell.Width * 0.83f) * (1f + 0.08f * cell.Near);
        var middle = new Vector2(cell.Left + cell.Width / 2f, cell.Top + cell.Height * 0.6f);

        var high = Math.Min(Math.Min(size.Y * 0.225f, 90f), Math.Max(50f, (size.Y - 164f) / 1.9f));
        var wide = Math.Min(size.X * 0.37f, high * 1.06f) * (discipline == Fold ? 0.8f : 1f);
        var opened = new Vector2(size.X / 2f, Math.Max(61f + high * 0.95f, size.Y * 0.36f));
        return (Vector2.Lerp(middle, opened, cell.Hot), Vector2.Lerp(new Vector2(tall * 1.06f, tall), new Vector2(wide, high), cell.Hot));
    }

    private static WGAwakeningStar Star(string power, int depth, float x, float y) => new(power, depth, new Vector2(x, y));

    private static Vector2[] Line(int steps, Func<float, Vector2> at)
    {
        return Enumerable.Range(0, steps + 1).Select(i => at(i / (float) steps)).ToArray();
    }
}
