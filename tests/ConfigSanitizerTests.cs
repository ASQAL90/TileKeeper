using System.Collections.Generic;
using NUnit.Framework;
using TileKeeper.Class;

namespace TileKeeper.Tests
{
    /// <summary>
    /// Characterization tests for the config sanitizers. These cover the values a hand-edited
    /// app.config can contain: empty strings, non-numbers, negatives, values past 3×3, and
    /// positional CSV lists with holes.
    /// </summary>
    [TestFixture]
    public class ConfigSanitizerTests
    {
        [TestCase("15", true, 15)]
        [TestCase(" 30 ", true, 30)]
        [TestCase("1", true, 1)]
        [TestCase("3600", true, 3600)]
        [TestCase("0", false, 0)]
        [TestCase("-5", false, 0)]
        [TestCase("abc", false, 0)]
        [TestCase("", false, 0)]
        [TestCase("   ", false, 0)]
        [TestCase("3601", false, 0)]
        [TestCase("9999999999", false, 0)]
        public void TryParseCycleSeconds_OnlyAcceptsOneTo3600(string raw, bool expected, int seconds)
        {
            Assert.That(ConfigSanitizer.TryParseCycleSeconds(raw, out int actual), Is.EqualTo(expected));
            Assert.That(actual, Is.EqualTo(seconds));
        }

        [Test]
        public void NormalizeCycleSeconds_ClampsOutOfRangeNumbers()
        {
            Assert.That(ConfigSanitizer.NormalizeCycleSeconds("0", 15, out bool corrected), Is.EqualTo(1));
            Assert.That(corrected, Is.True);

            Assert.That(ConfigSanitizer.NormalizeCycleSeconds("-5", 30, out corrected), Is.EqualTo(1));
            Assert.That(corrected, Is.True);

            Assert.That(ConfigSanitizer.NormalizeCycleSeconds("3601", 15, out corrected), Is.EqualTo(3600));
            Assert.That(corrected, Is.True);

            Assert.That(ConfigSanitizer.NormalizeCycleSeconds("9999999999", 15, out corrected), Is.EqualTo(3600));
            Assert.That(corrected, Is.True);
        }

        [Test]
        public void NormalizeCycleSeconds_UsesFallbackForNonNumbers()
        {
            Assert.That(ConfigSanitizer.NormalizeCycleSeconds("abc", 15, out bool corrected), Is.EqualTo(15));
            Assert.That(corrected, Is.True);

            Assert.That(ConfigSanitizer.NormalizeCycleSeconds("", 30, out corrected), Is.EqualTo(30));
            Assert.That(corrected, Is.True);

            Assert.That(ConfigSanitizer.NormalizeCycleSeconds(" 45 ", 15, out corrected), Is.EqualTo(45));
            Assert.That(corrected, Is.False);
        }

        [Test]
        public void SplitPreserveEmpty_KeepsPositionalHoles()
        {
            Assert.That(ConfigSanitizer.SplitPreserveEmpty("a,,b,"),
                Is.EqualTo(new[] { "a", "", "b", "" }));
            Assert.That(ConfigSanitizer.SplitPreserveEmpty(" a , b "),
                Is.EqualTo(new[] { "a", "b" }));
            Assert.That(ConfigSanitizer.SplitPreserveEmpty(""), Is.Empty);
            Assert.That(ConfigSanitizer.SplitPreserveEmpty(null), Is.Empty);
        }

        [Test]
        public void ParseSlots_RejectsValuesOutsideThreeByThree()
        {
            Assert.That(ConfigSanitizer.ParseSlots("0,8,9,-1,abc", 5),
                Is.EqualTo(new[] { 0, 8, -1, -1, -1 }));
            Assert.That(ConfigSanitizer.ParseSlots("", 2),
                Is.EqualTo(new[] { -1, -1 }));
            Assert.That(ConfigSanitizer.ParseSlots("1", 3),
                Is.EqualTo(new[] { 1, -1, -1 }));
        }

        [Test]
        public void ParseSlotPins_RejectsBadCellsAndCountsDuplicates()
        {
            var pins = ConfigSanitizer.ParseSlotPins("id=0,id2=9,id3=abc,id4=2", out int rejected);

            Assert.That(rejected, Is.EqualTo(2));
            Assert.That(pins.Keys, Is.EquivalentTo(new[] { "id", "id4" }));
            Assert.That(pins["id"], Is.EqualTo(0));
            Assert.That(pins["id4"], Is.EqualTo(2));

            var duplicate = ConfigSanitizer.ParseSlotPins("same=1,same=2", out int duplicateRejected);
            Assert.That(duplicateRejected, Is.EqualTo(1));
            Assert.That(duplicate["same"], Is.EqualTo(2));
        }

        [Test]
        public void ParseReservedCells_IgnoresOutOfRangeValues()
        {
            var cells = ConfigSanitizer.ParseReservedCells("0,8,9,-1,abc", out int rejected);

            Assert.That(rejected, Is.EqualTo(3));
            Assert.That(cells, Is.EquivalentTo(new[] { 0, 8 }));
        }

        [Test]
        public void IsValidCell_AcceptsZeroThroughEightOnly()
        {
            Assert.That(ConfigSanitizer.IsValidCell(-1), Is.False);
            Assert.That(ConfigSanitizer.IsValidCell(0), Is.True);
            Assert.That(ConfigSanitizer.IsValidCell(8), Is.True);
            Assert.That(ConfigSanitizer.IsValidCell(9), Is.False);
        }

        [Test]
        public void EnableFlags_UnknownValueStaysEnabledAndIsReported()
        {
            bool[] flags = ProgramEnableFlags.Parse(
                "1,0,false,no,off,yes,on,abc", 8, out List<int> unknownRows);

            Assert.That(flags, Is.EqualTo(new[]
            {
                true, false, false, false, false, true, true, true
            }));
            Assert.That(unknownRows, Is.EqualTo(new[] { 7 }));
        }

        [Test]
        public void EnableFlags_ShortListDefaultsToEnabled()
        {
            bool[] flags = ProgramEnableFlags.Parse("0", 3, out List<int> unknownRows);

            Assert.That(flags, Is.EqualTo(new[] { false, true, true }));
            Assert.That(unknownRows, Is.Empty);
        }
    }
}
