using Content.Client._WG.Cockpit;
using NUnit.Framework;
using Robust.Shared.Maths;

namespace Content.Tests._WG.Cockpit;

/// <summary>Checks when the dial column swaps to compact faces and how small they get.</summary>
[TestFixture]
public sealed class WGCockpitInstrumentSizingTest
{
    [TestCase(0, 0, 1f, 0f, 0f)]
    [TestCase(5, 36, 1f, 0f, 30f)]
    [TestCase(56, 5, 1f, 50f, 0f)]
    [TestCase(9, 9, 1.5f, 0f, 0f)]
    [TestCase(7, 45, 1.25f, 0f, 37.5f)]
    [TestCase(56, 36, 1f, 50f, 30f)]
    public void LampLegendFitsEvenDuringLayout(int width, int height, float scale, float expectedWidth, float expectedHeight)
    {
        var inner = new UIBox2(4, 4, 4 + width, 4 + height);
        var legend = WGCockpitInstrumentSizing.LampLegend(inner, scale);
        Assert.That(legend.Left, Is.EqualTo(4 + 3 * scale));
        Assert.That(legend.Top, Is.EqualTo(4 + 3 * scale));
        Assert.That(legend.Width, Is.EqualTo(expectedWidth));
        Assert.That(legend.Height, Is.EqualTo(expectedHeight));
    }

    [TestCase(-8f, 1f, 0f)]
    [TestCase(0f, 1f, 0f)]
    [TestCase(2f, 1.25f, 0f)]
    [TestCase(3f, 1.5f, 0f)]
    [TestCase(72f, 1f, 35f)]
    public void CoordinateFieldsReserveTheDividerBeforeClamping(float available, float scale, float expected)
    {
        Assert.That(WGCockpitInstrumentSizing.CoordinateFieldWidth(available, scale), Is.EqualTo(expected));
    }

    [Test]
    public void FullDialsNeedAColumnThatShowsThemWhole()
    {
        var fits = WGCockpitInstrumentSizing.FullColumnHeight + WGCockpitInstrumentSizing.ColumnChrome;
        Assert.That(WGCockpitInstrumentSizing.UseCompact(fits), Is.False);
        Assert.That(WGCockpitInstrumentSizing.UseCompact(fits + 200), Is.False);
        Assert.That(WGCockpitInstrumentSizing.UseCompact(fits - 1), Is.True);
        Assert.That(WGCockpitInstrumentSizing.UseCompact(80), Is.True);
    }

    [Test]
    public void DialScaleFillsShortColumns()
    {
        var fits = WGCockpitInstrumentSizing.FullColumnHeight + WGCockpitInstrumentSizing.ColumnChrome;
        Assert.That(WGCockpitInstrumentSizing.DialScale(fits), Is.EqualTo(1f));
        Assert.That(WGCockpitInstrumentSizing.DialScale(80), Is.EqualTo(WGCockpitInstrumentSizing.MinScale));

        var shortBy = fits - 60;
        var scale = WGCockpitInstrumentSizing.DialScale(shortBy);
        Assert.That(scale, Is.GreaterThan(WGCockpitInstrumentSizing.MinScale).And.LessThan(1f));
        var used = WGCockpitInstrumentSizing.FullColumnHeight - WGCockpitInstrumentSizing.DialStackHeight
                   + WGCockpitInstrumentSizing.DialStackHeight * scale;
        Assert.That(used, Is.LessThanOrEqualTo(shortBy - WGCockpitInstrumentSizing.ColumnChrome));
        Assert.That(used, Is.GreaterThan(shortBy - WGCockpitInstrumentSizing.ColumnChrome - 10));
    }

    [TestCase(176, 110)]
    [TestCase(160, 100)]
    public void CompactFacesKeepTheEarlierReadableSizes(float full, float compact)
    {
        Assert.That(WGCockpitInstrumentSizing.CompactHeight(full), Is.EqualTo(compact));
        Assert.That(WGCockpitInstrumentSizing.CompactHeight(full), Is.LessThan(full));
    }
}
