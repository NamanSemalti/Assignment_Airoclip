using System;
using System.Linq;
using GhostExpress.Domain;
using NUnit.Framework;
using UnityEngine;
using static GhostExpress.Tests.Fixtures;

namespace GhostExpress.Tests
{
    public sealed class LevelDataTests
    {
        static string Json(int id) => Resources.Load<TextAsset>($"{LevelJson.ResourceFolder}/level_{id:00}").text;

        static string Edit(int id, string from, string to)
        {
            var json = Json(id);
            Assert.That(json, Does.Contain(from));
            return json.Replace(from, to);
        }

        [Test]
        public void ShippedLevels_AreValidOrderedAndWinnable()
        {
            var levels = LevelJson.LoadAll();
            Assert.That(levels.Select(l => l.Id), Is.EqualTo(new[] { 1, 2, 3 }));
            foreach (var level in levels) Assert.That(LevelValidator.ReplaySolution(level), Is.Null, level.Name);
        }

        [Test]
        public void ShippedLevels_MatchTheDesignTables()
        {
            string Describe(int id) => string.Join(" ", Level(id).Houses.OrderBy(h => h.Port)
                .Select(h => $"{h.Id}{h.Port}[{string.Concat(h.Rows.Select(r => r.ToString()[0]))}]"));
            Assert.That(Describe(1), Is.EqualTo("A0[RY] B4[YR] C10[]"));
            Assert.That(Describe(2), Is.EqualTo("A0[RB] B4[YR] C8[BY] D12[]"));
            Assert.That(Describe(3), Is.EqualTo("A0[RB] B4[YR] C7[BG] E9[GY] D12[]"));
            Assert.That(Level(3).Lock.HouseId, Is.EqualTo("E"));
            Assert.That(Level(3).Lock.Requires, Is.EqualTo(new[] { R, B }));
            Assert.That(Level(1).Lock, Is.Null);
            Assert.That(new[] { 1, 2, 3 }.Select(i => Level(i).Path.Shape),
                Is.EqualTo(new[] { PathShape.RoundedRect, PathShape.Circle, PathShape.RoundedRect }));
        }

        [Test]
        public void EditingTheJson_ChangesTheBoardWithoutCode()
        {
            var level = LevelJson.Parse(Edit(1, "\"tickMs\": 300", "\"tickMs\": 200").Replace("\"port\": 10", "\"port\": 12")
                .Replace("\"railCapacity\": 16", "\"railCapacity\": 8").Replace("\"easy\"", "\"brisk\""));
            Assert.That((level.TickMs, level.RailCapacity, level.Difficulty), Is.EqualTo((200, 8, "brisk")));
            var simulation = new Simulation(level);
            simulation.Release("A");
            simulation.Steps(11);
            Assert.That(simulation.Rows("C"), Is.Empty);
            simulation.Step();
            Assert.That(simulation.Rows("C"), Is.EqualTo(new[] { Y }));
        }

        [TestCase(1, "\"port\": 4", "\"port\": 0", "Port 0 is used twice")]
        [TestCase(1, "\"id\": \"B\"", "\"id\": \"A\"", "House id A is used twice")]
        [TestCase(1, "\"port\": 10", "\"port\": 16", "off the path")]
        [TestCase(1, "[\"R\", \"Y\"]", "[\"R\", \"Q\"]", "Unknown color \"Q\"")]
        [TestCase(1, "[\"R\", \"Y\"]", "[\"R\"]", "Yellow has 4 ghosts, expected 8")]
        [TestCase(1, "[\"R\", \"Y\"]", "[\"R\", \"Y\", \"G\"]", "too many rows")]
        [TestCase(1, "\"railCapacity\": 16", "\"railCapacity\": 15", "whole number of groups")]
        [TestCase(1, "\"roundedRect\"", "\"figureEight\"", "Unknown path shape")]
        [TestCase(3, "\"house\": \"E\"", "\"house\": \"X\"", "Lock refers to unknown house X")]
        [TestCase(1, "\"solution\"", "\"lock\": { \"house\": \"C\", \"requires\": [\"G\"] }, \"solution\"", "Lock needs Green")]
        public void BadContent_IsRejectedWithAReason(int id, string from, string to, string expected)
        {
            var error = Assert.Throws<FormatException>(() => LevelJson.Parse(Edit(id, from, to)));
            Assert.That(error.Message, Does.Contain(expected));
        }

        [Test]
        public void LockColorsHiddenBehindTheSeal_AreRejected()
        {
            var level = new LevelDefinition(1, "x", "x", 300, 4, 2, 16, new PathDefinition(PathShape.Circle, 16, 0, 0, 1, 1, 0),
                new[] { House("A", 0, G), House("E", 4, R), House("F", 6, G) }, new LockDefinition("E", new[] { R }));
            Assert.That(LevelValidator.Validate(level), Has.Some.Contains("behind the seal"));
        }

        [Test]
        public void ABrokenSolution_IsReported()
        {
            var level = LevelJson.Parse(Edit(1, "\"solution\": [\"A\", \"B\", \"C\"]", "\"solution\": [\"A\", \"B\"]"));
            Assert.That(LevelValidator.ReplaySolution(level), Does.Contain("not Won"));
        }
    }
}
