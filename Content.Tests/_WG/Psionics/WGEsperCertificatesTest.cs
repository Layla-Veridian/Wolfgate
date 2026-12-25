using System;
using Content.Shared._WG.Psionics.Academy;
using NUnit.Framework;
using static Content.Shared._WG.Psionics.Academy.WGEsperCertificate;
using static Content.Shared._WG.Psionics.Academy.WGEsperProof;

namespace Content.Tests._WG.Psionics;

/// <summary>Each certificate asks for everything the ones below it do, and nobody earns the Astral one.</summary>
[TestFixture]
[TestOf(typeof(WGEsperCertificates))]
public sealed class WGEsperCertificatesTest
{
    [Test]
    public void EachCertificateAsksForTheOnesBelowIt()
    {
        Assert.Multiple(() =>
        {
            Assert.That(WGEsperCertificates.Earned(Array.Empty<WGEsperProof>()), Is.EqualTo(None));
            Assert.That(WGEsperCertificates.Earned(new[] { Reading }), Is.EqualTo(None));
            Assert.That(WGEsperCertificates.Earned(new[] { Reading, Stillness }), Is.EqualTo(Spark));
            Assert.That(WGEsperCertificates.Earned(new[] { Reading, Stillness, BlindPlate }), Is.EqualTo(Spark));
            Assert.That(WGEsperCertificates.Earned(new[] { Reading, Stillness, Taught }), Is.EqualTo(Spark), "Teaching alone skipped a certificate.");
            Assert.That(WGEsperCertificates.Earned(new[] { Reading, Stillness, BlindPlate, ControlledCast }), Is.EqualTo(Luminary));
            Assert.That(WGEsperCertificates.Earned(new[] { Reading, Stillness, BlindPlate, ControlledCast, Taught }), Is.EqualTo(Radiant));
            Assert.That(WGEsperCertificates.Earned(new[] { BlindPlate, ControlledCast, Taught, Pin }), Is.EqualTo(None), "A pin or a trial stood in for a reading.");
            Assert.That(WGEsperCertificates.Earned(Enum.GetValues<WGEsperProof>()), Is.EqualTo(Radiant), "Somebody can be signed for as Astral.");
        });
    }

    [Test]
    public void EveryProofBelongsToOneCertificate()
    {
        foreach (var proof in Enum.GetValues<WGEsperProof>())
        {
            var asked = 0;
            foreach (var certificate in Enum.GetValues<WGEsperCertificate>())
            {
                foreach (var needed in WGEsperCertificates.Needs(certificate))
                {
                    asked += needed == proof ? 1 : 0;
                }
            }

            Assert.That(asked, Is.EqualTo(1), $"{proof} is asked for {asked} times.");
        }
    }

    [Test]
    public void TheAcademyWritesItsOwnYear()
    {
        var day = WGEsperCertificates.Day(new DateTime(2026, 12, 5));
        Assert.Multiple(() =>
        {
            Assert.That(day, Is.EqualTo("05 DEC 2526"));
            Assert.That(WGEsperCertificates.Short(day), Is.EqualTo("05 DEC"));
            Assert.That(WGEsperCertificates.Number(7), Is.EqualTo("AX 0007"));
        });
    }
}
