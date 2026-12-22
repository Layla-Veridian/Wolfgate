using System.Numerics;
using Content.Shared._WG.Psionics.Lab;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;

namespace Content.Client._WG.Psionics.Lab;

/// <summary>The lab seen from above, as the console knows it: its machines, their state, and the subject.</summary>
public sealed class WGEsperLabPlan : Control
{
    private static readonly Color Back = Color.FromHex("#12131F");
    private static readonly Color Grid = Color.FromHex("#22243A");
    private static readonly Color Edge = Color.FromHex("#515978");
    private static readonly Color Dim = Color.FromHex("#98A3C4");
    private static readonly Color Cyan = Color.FromHex("#8CE6FD");
    private static readonly Color Gold = Color.FromHex("#F5C579");
    private static readonly Color Green = Color.FromHex("#35B8B0");
    private static readonly Color Rose = Color.FromHex("#C84A6A");
    private static readonly Color Violet = Color.FromHex("#A279CD");
    private static readonly Color White = Color.FromHex("#F3F7FB");

    private readonly List<WGEsperLabMark> _marks = new();
    private readonly Vector2[] _shape = new Vector2[7];

    public WGEsperLabPlan()
    {
        MinSize = new Vector2(260, 220);
        RectClipContent = true;
    }

    public void Show(List<WGEsperLabMark> marks)
    {
        _marks.Clear();
        _marks.AddRange(marks);
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);
        var size = (Vector2) PixelSize;
        handle.DrawRect(new UIBox2(Vector2.Zero, size), Back);

        // Fit everything, with a tile and a half to spare.
        var low = new Vector2(-3f, -3f);
        var high = new Vector2(3f, 3f);
        foreach (var mark in _marks)
        {
            low = Vector2.Min(low, mark.At - new Vector2(1.5f));
            high = Vector2.Max(high, mark.At + new Vector2(1.5f));
        }

        var span = high - low;
        var scale = Math.Min(size.X / span.X, size.Y / span.Y);
        var middle = (low + high) / 2f;

        Vector2 At(Vector2 tile)
        {
            var from = (tile - middle) * scale;
            return new Vector2(size.X / 2f + from.X, size.Y / 2f - from.Y);
        }

        for (var x = MathF.Floor(low.X) + 0.5f; x < high.X; x++)
            handle.DrawLine(At(new Vector2(x, low.Y)), At(new Vector2(x, high.Y)), Grid);
        for (var y = MathF.Floor(low.Y) + 0.5f; y < high.Y; y++)
            handle.DrawLine(At(new Vector2(low.X, y)), At(new Vector2(high.X, y)), Grid);

        foreach (var mark in _marks)
        {
            Mark(handle, mark, At(mark.At), scale);
        }

        handle.DrawRect(new UIBox2(Vector2.Zero, size), Edge, false);
    }

    private void Mark(DrawingHandleScreen handle, WGEsperLabMark mark, Vector2 at, float scale)
    {
        switch (mark.Device)
        {
            case WGEsperLabDevice.Console:
                handle.DrawRect(UIBox2.FromDimensions(at - new Vector2(scale * 0.4f), new Vector2(scale * 1.8f, scale * 0.8f)), Dim, false);
                break;
            case WGEsperLabDevice.Plate:
                var state = (WGEsperPlateState) mark.State;
                Hexagon(handle, at, scale * 0.42f, state switch
                {
                    WGEsperPlateState.Armed => Gold,
                    WGEsperPlateState.Recording => Green,
                    WGEsperPlateState.Interrupted => Rose,
                    _ => Dim,
                }, state != WGEsperPlateState.Idle);
                break;
            case WGEsperLabDevice.Generator:
                var colour = (WGEsperInterferenceLevel) mark.State switch
                {
                    WGEsperInterferenceLevel.Dampen => Gold,
                    WGEsperInterferenceLevel.Suppress => Color.FromHex("#FF8E5C"),
                    WGEsperInterferenceLevel.Silence => White,
                    _ => Dim,
                };
                handle.DrawRect(UIBox2.FromDimensions(at - new Vector2(scale * 0.22f), new Vector2(scale * 0.44f)), colour, mark.State != 0);
                if (mark.State != 0)
                {
                    handle.DrawCircle(at, scale * 0.6f, colour.WithAlpha(0.7f), false);
                    handle.DrawCircle(at, scale * 1.0f, colour.WithAlpha(0.35f), false);
                }

                break;
            case WGEsperLabDevice.Door:
                handle.DrawRect(UIBox2.FromDimensions(at - new Vector2(scale * 0.45f, scale * 0.12f), new Vector2(scale * 0.9f, scale * 0.24f)),
                    mark.State != 0 ? Rose : Dim, mark.State != 0);
                break;
            case WGEsperLabDevice.Lamp:
                if ((WGEsperLabLights) mark.State != WGEsperLabLights.Off)
                    handle.DrawCircle(at, scale * 0.12f, (WGEsperLabLights) mark.State == WGEsperLabLights.Emergency ? Gold : Violet);
                break;
            case WGEsperLabDevice.Coil:
                handle.DrawCircle(at, scale * 0.38f, mark.State != 0 ? Cyan : Dim, false);
                handle.DrawCircle(at, scale * 0.24f, mark.State != 0 ? Cyan : Dim, false);
                break;
            case WGEsperLabDevice.Subject:
                var arm = scale * 0.34f;
                handle.DrawLine(at - new Vector2(arm, 0), at + new Vector2(arm, 0), White);
                handle.DrawLine(at - new Vector2(0, arm), at + new Vector2(0, arm), White);
                handle.DrawCircle(at, arm * 0.7f, White, false);
                break;
        }
    }

    private void Hexagon(DrawingHandleScreen handle, Vector2 at, float radius, Color colour, bool filled)
    {
        for (var i = 0; i < 7; i++)
        {
            var angle = MathF.PI / 3f * i;
            _shape[i] = at + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * radius;
        }

        if (filled)
            handle.DrawPrimitives(DrawPrimitiveTopology.TriangleFan, _shape, colour.WithAlpha(0.45f));
        handle.DrawPrimitives(DrawPrimitiveTopology.LineStrip, _shape, colour);
    }
}
