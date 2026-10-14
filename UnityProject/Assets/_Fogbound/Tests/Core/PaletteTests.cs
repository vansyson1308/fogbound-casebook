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

        [Test]
        public void Should_Throw_When_HexIsMalformed()
        {
            Assert.Throws<FormatException>(() => Rgba.FromHex("#123"));
        }
    }
}
