#nullable enable
using System;
using Fogbound.Core;
using NUnit.Framework;

namespace Fogbound.Tests.Core
{
    public class PaletteTests
    {
        [Test]
        public void Should_ParseHex_When_SixOrEightDigits()
        {
            Assert.AreEqual(new Rgba(0x2E, 0x3B, 0x40), Palette.Fog);
            Assert.AreEqual(new Rgba(1, 2, 3, 4), Rgba.FromHex("#01020304"));
            Assert.AreEqual("#E8A33D", Palette.Gaslight.ToHex());
        }

        /// <summary>Text/background pairs the screens use for body text and button captions (Design Bible §15.3).</summary>
        private static readonly object[] BodyTextPairs =
        {
            new object[] { "ink on parchment", Palette.Ink, Palette.Parchment },
            new object[] { "ink on mist", Palette.Ink, Palette.Mist },
            new object[] { "ink on brass (button bottom)", Palette.Ink, Palette.Brass },
            new object[] { "ink on gaslight", Palette.Ink, Palette.Gaslight },
            new object[] { "parchment on fog", Palette.Parchment, Palette.Fog },
            new object[] { "parchment on ink", Palette.Parchment, Palette.Ink },
            new object[] { "parchment on oxblood", Palette.Parchment, Palette.Oxblood },
            new object[] { "oxblood on parchment", Palette.Oxblood, Palette.Parchment },
            new object[] { "fog on parchment", Palette.Fog, Palette.Parchment },
            new object[] { "gaslight on ink", Palette.Gaslight, Palette.Ink },
        };

        [TestCaseSource(nameof(BodyTextPairs))]
        public void Should_MeetBodyTextContrast_When_PairUsedForText(string pair, Rgba text, Rgba background)
        {
            Assert.GreaterOrEqual(Palette.Contrast(text, background), 4.5, pair);
        }

        [Test]
        public void Should_ComputeWcagContrast_When_BlackOnWhite()
        {
            Assert.AreEqual(21.0, Palette.Contrast(new Rgba(0, 0, 0), new Rgba(255, 255, 255)), 1e-6);
            Assert.AreEqual(1.0, Palette.Contrast(Palette.Moss, Palette.Moss), 1e-9);
            Assert.Less(Palette.Contrast(Palette.Parchment, Palette.Moss), 4.5, "why the Tea button is ink on mist");
        }

        [Test]
        public void Should_Throw_When_HexIsMalformed()
        {
            Assert.Throws<FormatException>(() => Rgba.FromHex("#123"));
        }
    }
}
