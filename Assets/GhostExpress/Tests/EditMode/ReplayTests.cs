using System.Collections.Generic;
using System.Linq;
using GhostExpress.Domain;
using NUnit.Framework;
using static GhostExpress.Tests.Fixtures;

namespace GhostExpress.Tests
{
    /// <summary>Whole-level routes against the shipped JSON, using only house ids and whole steps.</summary>
    public sealed class ReplayTests
    {
        static List<DomainEvent> Play(Simulation simulation, params string[] taps)
        {
            var log = new List<DomainEvent>();
            var totals = simulation.GhostTotals();
            foreach (var tap in taps)
            {
                var result = simulation.TryRelease(tap);
                Assert.That(result.Accepted, Is.True, $"tap {tap}: {result.Reason}");
                log.AddRange(result.Events);
                Assert.That(simulation.GhostTotals(), Is.EquivalentTo(totals));
                for (var i = 0; i < 16 && simulation.Outcome == Outcome.Playing; i++)
                {
                    log.AddRange(simulation.Step());
                    Assert.That(simulation.GhostTotals(), Is.EquivalentTo(totals));
                }
            }

            return log;
        }

        static void AssertFinal(Simulation simulation, params (string house, GhostColor? color)[] expected)
        {
            Assert.That(simulation.Outcome, Is.EqualTo(Outcome.Won));
            Assert.That(simulation.Occupied, Is.Zero);
            var snapshot = simulation.Snapshot();
            foreach (var (house, color) in expected)
            {
                Assert.That(snapshot.House(house).Completed, Is.EqualTo(color.HasValue), house);
                Assert.That(snapshot.House(house).Rows.Select(r => r.Color),
                    Is.EqualTo(color.HasValue ? new[] { color.Value, color.Value } : new GhostColor[0]), house);
            }
        }

        [Test]
        public void Level1_ABC_Wins()
        {
            var simulation = new Simulation(Level(1));
            Play(simulation, "A", "B", "C");
            AssertFinal(simulation, ("A", R), ("B", Y), ("C", null));
        }

        [Test]
        public void Level2_ABCD_Wins()
        {
            var simulation = new Simulation(Level(2));
            Play(simulation, "A", "B", "C", "D");
            AssertFinal(simulation, ("A", R), ("B", Y), ("C", B), ("D", null));
        }

        [Test]
        public void Level3_BACED_Wins_AndUnlockingGroupKeepsCirculating()
        {
            var simulation = new Simulation(Level(3));
            Play(simulation, "B");
            Assert.That(simulation.Snapshot().Lit, Is.EqualTo(new[] { R }));
            Assert.That(simulation.Rows("D"), Is.EqualTo(new[] { R }));

            Play(simulation, "A");
            Assert.That(simulation.Snapshot().House("E").Sealed, Is.False);
            Assert.That(simulation.Snapshot().Travelling.Single().Color, Is.EqualTo(B));

            Play(simulation, "C", "E", "D");
            AssertFinal(simulation, ("A", R), ("B", Y), ("C", B), ("D", null), ("E", G));
        }

        [Test]
        public void Level3_CA_LosesWithBlueUnlit()
        {
            var simulation = new Simulation(Level(3));
            var log = Play(simulation, "C", "A");
            Assert.That(simulation.Snapshot().House("D").Rows.Single().Color, Is.EqualTo(G));
            Assert.That(simulation.Snapshot().House("C").Completed, Is.True);
            Assert.That(simulation.Outcome, Is.EqualTo(Outcome.LostCrystal));
            Assert.That(simulation.MissingColor, Is.EqualTo(B));
            Assert.That(log.Last().Type, Is.EqualTo(DomainEventType.RunEnded));
            Assert.That(log.Last().Color, Is.EqualTo(B));
        }

        [Test]
        public void SameInputs_ProduceTheSameEventLog()
        {
            var first = Play(new Simulation(Level(3)), "B", "A", "C", "E", "D").Select(e => e.ToString());
            var second = Play(new Simulation(Level(3)), "B", "A", "C", "E", "D").Select(e => e.ToString());
            Assert.That(second, Is.EqualTo(first));
        }
    }
}
