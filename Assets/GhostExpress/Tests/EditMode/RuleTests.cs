using System.Linq;
using GhostExpress.Domain;
using NUnit.Framework;
using static GhostExpress.Tests.Fixtures;

namespace GhostExpress.Tests
{
    public sealed class RuleTests
    {
        static LockDefinition RedBlueLock => new LockDefinition("E", new[] { R, B });

        static void AssertRefused(Simulation simulation, string house, RejectReason reason)
        {
            var before = simulation.Snapshot().Signature;
            Assert.That(simulation.CanRelease(house), Is.EqualTo(reason));
            var result = simulation.TryRelease(house);
            Assert.That(result.Accepted, Is.False);
            Assert.That(result.Reason, Is.EqualTo(reason));
            Assert.That(result.Events, Is.Empty);
            Assert.That(simulation.Snapshot().Signature, Is.EqualTo(before));
        }

        [Test]
        public void Release_SendsOnlyTheFrontRow()
        {
            var simulation = Board(House("A", 0, R, B), House("Z", 8, G));
            var result = simulation.TryRelease("A");
            Assert.That(result.Events.Select(e => e.Type), Is.EqualTo(new[] { DomainEventType.Released }));
            Assert.That(simulation.Rows("A"), Is.EqualTo(new[] { R }));
            Assert.That(simulation.Occupied, Is.EqualTo(4));
            var group = simulation.Snapshot().Travelling.Single();
            Assert.That((group.Color, group.Position), Is.EqualTo((B, 0)));
        }

        [Test]
        public void Release_AllowsTheLastRemainingRow()
        {
            var simulation = Board(House("A", 0, R), House("Z", 8, G));
            simulation.Release("A");
            Assert.That(simulation.Rows("A"), Is.Empty);
        }

        [Test]
        public void CanRelease_DoesNotChangeState()
        {
            var simulation = Board(House("A", 0, R, B));
            var before = simulation.Snapshot().Signature;
            Assert.That(simulation.CanRelease("A"), Is.EqualTo(RejectReason.None));
            simulation.PreviewRelease("A");
            Assert.That(simulation.Snapshot().Signature, Is.EqualTo(before));
        }

        [Test]
        public void IllegalTaps_AreRefusedWithoutChangingAnything()
        {
            var simulation = Board(16, RedBlueLock, House("A", 0, R, R), House("B", 4), House("E", 8, G, Y), House("F", 12, Y, B));
            // A starts complete with red dark, so use a separate board for the completed case.
            Assert.That(simulation.Outcome, Is.EqualTo(Outcome.LostCrystal));
            AssertRefused(simulation, "F", RejectReason.Ended);

            simulation = Board(16, RedBlueLock, House("A", 0, G, G), House("B", 4), House("E", 8, G, Y), House("F", 12, Y, B));
            AssertRefused(simulation, "A", RejectReason.Completed);
            AssertRefused(simulation, "B", RejectReason.Empty);
            AssertRefused(simulation, "E", RejectReason.Sealed);
            AssertRefused(simulation, "nope", RejectReason.UnknownHouse);
            simulation.Pause();
            AssertRefused(simulation, "F", RejectReason.Paused);
        }

        [Test]
        public void OccupiedPort_BlocksReleaseUntilTheLeaderMovesOn()
        {
            var simulation = Board(House("A", 0, R, B), House("Z", 8, G, Y));
            simulation.Release("A");
            AssertRefused(simulation, "A", RejectReason.PortOccupied);
            simulation.Step();
            Assert.That(simulation.CanRelease("A"), Is.EqualTo(RejectReason.None));
        }

        [Test]
        public void SimultaneousTaps_AreRevalidatedInOrder()
        {
            var simulation = Board(4, null, House("A", 0, R, B), House("Z", 8, G, Y));
            Assert.That(simulation.CanRelease("Z"), Is.EqualTo(RejectReason.None));
            simulation.Release("A");
            AssertRefused(simulation, "Z", RejectReason.RailFull);
        }

        [Test]
        public void FirstCompatibleHouse_WinsOverALaterMatch()
        {
            var simulation = Board(House("A", 0, R, B), House("Empty", 3), House("Match", 6, B));
            simulation.Release("A");
            simulation.Steps(3);
            Assert.That(simulation.Rows("Empty"), Is.EqualTo(new[] { B }));
            Assert.That(simulation.Rows("Match"), Is.EqualTo(new[] { B }));
            Assert.That(simulation.Occupied, Is.Zero);
        }

        [Test]
        public void Arrival_SkipsMismatchAndFullHouses_ThenCompletesAMatchAtOnce()
        {
            var simulation = Board(House("A", 0, G, R), House("Blue", 2, B), House("Full", 4, Y, B), House("Red", 6, R));
            simulation.Release("A");
            var events = simulation.Steps(6);
            Assert.That(events.Select(e => (e.Type, e.HouseId)), Is.EqualTo(new[]
            {
                (DomainEventType.Passed, "Blue"), (DomainEventType.Passed, "Full"),
                (DomainEventType.Collected, "Red"), (DomainEventType.Completed, "Red")
            }));
            Assert.That(simulation.Rows("Red"), Is.EqualTo(new[] { R, R }));
            Assert.That(simulation.GhostTotals()[R], Is.EqualTo(8));
            AssertRefused(simulation, "Red", RejectReason.Completed);
        }

        [Test]
        public void CompletedHouse_AcceptsNothing()
        {
            var simulation = Board(House("A", 0, G, R), House("Done", 4, R, R), House("Z", 8, G, Y));
            simulation.Release("A");
            simulation.Steps(4);
            Assert.That(simulation.Occupied, Is.EqualTo(4));
            Assert.That(simulation.Rows("Done").Length, Is.EqualTo(2));
        }

        [Test]
        public void Group_ReturnsToItsOwnHouseAfterAFullLap()
        {
            var simulation = Board(House("A", 5, R), House("Z", 8, G, Y));
            simulation.Release("A");
            simulation.Steps(15);
            Assert.That(simulation.Rows("A"), Is.Empty);
            simulation.Step();
            Assert.That(simulation.Rows("A"), Is.EqualTo(new[] { R }));
        }

        [Test]
        public void Leader_WrapsFromFifteenToZero()
        {
            var simulation = Board(House("A", 15, R, B), House("Z", 8, G, Y));
            simulation.Release("A");
            simulation.Step();
            Assert.That(simulation.Snapshot().Travelling.Single().Position, Is.Zero);
        }

        [Test]
        public void FullRail_RefusesTheFifthGroup_DoesNotLose_AndRecovers()
        {
            // Four mismatched groups circulate; house F stays blocked by capacity, then S frees four spaces.
            var simulation = Board(House("A", 0, R, B), House("C", 2, R, Y), House("D", 4, R, G), House("E", 6, B, Y),
                House("F", 8, Y, G), House("S", 15, B, B));
            foreach (var house in new[] { "A", "C", "D", "E" }) simulation.Release(house);
            Assert.That(simulation.Occupied, Is.EqualTo(16));
            AssertRefused(simulation, "F", RejectReason.RailFull);
            Assert.That(simulation.Outcome, Is.EqualTo(Outcome.Playing));

            // E now exposes blue; the blue leader launched at 0 arrives there on step 6.
            simulation.Steps(6);
            Assert.That(simulation.Snapshot().House("E").Completed, Is.True);
            Assert.That(simulation.Occupied, Is.EqualTo(12));
            Assert.That(simulation.CanRelease("F"), Is.EqualTo(RejectReason.PortOccupied), "C's leader is passing F right now");
            simulation.Step();
            Assert.That(simulation.CanRelease("F"), Is.EqualTo(RejectReason.None));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Crystals_LightOncePerColorInEitherOrder_AndNeverConsumeGroups(bool redFirst)
        {
            // Everything but E is full, so every group keeps circulating. Release order sets arrival order.
            var simulation = Board(16, RedBlueLock,
                House("P", 0, Y, redFirst ? B : R), House("Q", 2, Y, redFirst ? R : B), House("S", 4, Y, G), House("E", 8, G, Y));
            foreach (var house in new[] { "P", "Q", "S" }) simulation.Release(house);
            var events = simulation.Steps(4);
            Assert.That(events.Any(e => e.Type == DomainEventType.CrystalLit), Is.False, "green must not signal");

            events = simulation.Steps(4);
            Assert.That(events.Where(e => e.Type == DomainEventType.CrystalLit).Select(e => e.Color.Value),
                Is.EqualTo(redFirst ? new[] { R, B } : new[] { B, R }));
            Assert.That(events.Count(e => e.Type == DomainEventType.Unlocked), Is.EqualTo(1));
            Assert.That(events.Any(e => e.Type == DomainEventType.Collected && e.HouseId == "E"), Is.False);
            Assert.That(simulation.Rows("E"), Is.EqualTo(new[] { G, Y }));
            Assert.That(simulation.Snapshot().House("E").Sealed, Is.False);
        }

        [Test]
        public void RepeatedSignal_GivesNoSecondCredit()
        {
            var simulation = Board(16, RedBlueLock, House("P", 0, Y, R), House("E", 8, G, Y), House("F", 4, G, B));
            simulation.Release("P");
            var events = simulation.Steps(16 + 8);
            Assert.That(events.Count(e => e.Type == DomainEventType.CrystalLit), Is.EqualTo(1));
            Assert.That(events.Count(e => e.Type == DomainEventType.Passed && e.HouseId == "E"), Is.EqualTo(2));
            Assert.That(simulation.Snapshot().Lit, Is.EqualTo(new[] { R }));
            Assert.That(simulation.Snapshot().House("E").Sealed, Is.True);
        }

        [Test]
        public void UnlockingGroup_IsNotCollectedOnThatPass_ButCanBeLater()
        {
            var simulation = Board(16, new LockDefinition("E", new[] { R }), House("A", 0, G, R), House("E", 4, R), House("Z", 8, G, Y));
            simulation.Release("A");
            simulation.Steps(4);
            Assert.That(simulation.Snapshot().House("E").Sealed, Is.False);
            Assert.That(simulation.Occupied, Is.EqualTo(4));
            simulation.Steps(16);
            Assert.That(simulation.Snapshot().House("E").Completed, Is.True);
            Assert.That(simulation.Occupied, Is.Zero);
        }

        [Test]
        public void Tapping_GivesNoCrystalCredit()
        {
            var simulation = Board(16, RedBlueLock, House("A", 0, G, R), House("E", 8, G, Y));
            simulation.Release("A");
            simulation.Steps(7);
            Assert.That(simulation.Snapshot().Lit, Is.Empty);
        }

        [Test]
        public void SimultaneousArrivals_ResolveInPortOrder()
        {
            var simulation = Board(House("Late", 10), House("A", 1, G, R), House("Early", 3), House("B", 8, Y, B));
            simulation.Release("B");
            simulation.Release("A");
            var events = simulation.Steps(2);
            Assert.That(events.Where(e => e.Type == DomainEventType.Collected).Select(e => (e.HouseId, e.Color.Value)),
                Is.EqualTo(new[] { ("Early", R), ("Late", B) }));
        }

        [Test]
        public void ArrivalsResolveBeforeATapInTheSameInstant()
        {
            var simulation = Board(House("A", 0, G, R), House("Red", 1, R), House("Z", 8, G, Y));
            simulation.Release("A");
            simulation.Step();
            AssertRefused(simulation, "Red", RejectReason.Completed);
        }

        [Test]
        public void WaitingByChoice_NeverLoses()
        {
            var idle = new Simulation(Level(1));
            idle.Steps(200);
            Assert.That(idle.Outcome, Is.EqualTo(Outcome.Playing));

            var circulating = Board(House("A", 0, R, B), House("Z", 8, G, Y));
            circulating.Release("A");
            circulating.Steps(200);
            Assert.That(circulating.Outcome, Is.EqualTo(Outcome.Playing));
            Assert.That(circulating.Occupied, Is.EqualTo(4));
        }

        [Test]
        public void StalledRail_LosesAfterExactlyOneLap()
        {
            var simulation = Board(4, null, House("A", 0, R, B), House("Z", 8, G, Y));
            simulation.Release("A");
            simulation.Steps(15);
            Assert.That(simulation.Outcome, Is.EqualTo(Outcome.Playing));
            var events = simulation.Step();
            Assert.That(simulation.Outcome, Is.EqualTo(Outcome.LostNoProgress));
            Assert.That(events.Last().Outcome, Is.EqualTo(Outcome.LostNoProgress));
            Assert.That(simulation.Step(), Is.Empty);
        }

        [Test]
        public void IdleRailWithNoLegalMove_LosesImmediately()
        {
            var simulation = Board(16, RedBlueLock, House("E", 8, R, B));
            Assert.That(simulation.Outcome, Is.EqualTo(Outcome.LostNoProgress));
            Assert.That(simulation.Tick, Is.Zero);
        }

        [Test]
        public void Victory_IsCheckedBeforeLoss()
        {
            var simulation = Board(House("A", 0, R), House("B", 3, R));
            simulation.Release("A");
            simulation.Steps(3);
            Assert.That(simulation.Outcome, Is.EqualTo(Outcome.Won));
        }

        [Test]
        public void Pause_FreezesStepsAndInput_AndResumeContinuesUnchanged()
        {
            var simulation = new Simulation(Level(1));
            simulation.Release("A");
            simulation.Steps(3);
            var before = simulation.Snapshot().Signature;
            simulation.Pause();
            Assert.That(simulation.Steps(10), Is.Empty);
            simulation.Resume();
            Assert.That(simulation.Snapshot().Signature, Is.EqualTo(before));
            simulation.Step();
            Assert.That(simulation.Snapshot().Travelling.Single().Position, Is.EqualTo(4));
        }

        [Test]
        public void Restart_RestoresTheAuthoredBoard()
        {
            var simulation = new Simulation(Level(3));
            var fresh = simulation.Snapshot().Signature;
            simulation.Release("B");
            simulation.Steps(5);
            Assert.That(simulation.Snapshot().Lit, Is.EqualTo(new[] { R }));
            simulation.Restart();
            Assert.That(simulation.Snapshot().Signature, Is.EqualTo(fresh));

            simulation.Release("C");
            simulation.Steps(16);
            simulation.Release("A");
            simulation.Steps(16);
            Assert.That(simulation.Outcome, Is.EqualTo(Outcome.LostCrystal));
            simulation.Restart();
            Assert.That(simulation.Snapshot().Signature, Is.EqualTo(fresh));
        }

        [Test]
        public void Preview_NamesTheFirstStop_AndWarnsOnlyWhenASignalWouldBeMissed()
        {
            var simulation = new Simulation(Level(3));
            Assert.That(simulation.PreviewRelease("B").StopHouseId, Is.EqualTo("D"));
            Assert.That(simulation.PreviewRelease("B").MissedSignal, Is.Null);
            Assert.That(simulation.PreviewRelease("E"), Is.Null);
            Assert.That(simulation.PreviewRelease("A").StopHouseId, Is.EqualTo("D"));

            simulation.Release("C");
            simulation.Steps(16);
            var before = simulation.Snapshot().Signature;
            var risky = simulation.PreviewRelease("A");
            Assert.That(risky.StopHouseId, Is.EqualTo("C"));
            Assert.That(risky.MissedSignal, Is.EqualTo(B));
            Assert.That(simulation.Snapshot().Signature, Is.EqualTo(before));
        }

        [Test]
        public void RandomPlay_AlwaysConservesGhostsAndRespectsCapacity([Values(1, 2, 3)] int levelId)
        {
            var random = new System.Random(levelId * 7919);
            for (var run = 0; run < 60; run++)
            {
                var simulation = new Simulation(Level(levelId));
                var houses = simulation.Level.Houses;
                var totals = simulation.GhostTotals();
                for (var i = 0; i < 400 && simulation.Outcome == Outcome.Playing; i++)
                {
                    if (random.Next(3) == 0) simulation.TryRelease(houses[random.Next(houses.Count)].Id);
                    else simulation.Step();
                    Assert.That(simulation.GhostTotals(), Is.EquivalentTo(totals));
                    var snapshot = simulation.Snapshot();
                    Assert.That(snapshot.Occupied, Is.InRange(0, snapshot.Capacity));
                    Assert.That(snapshot.Travelling.Select(g => g.Position).Distinct().Count(), Is.EqualTo(snapshot.Travelling.Count));
                }
            }
        }

        [Test]
        public void StepClock_CarriesRemainderAndResets()
        {
            var clock = new StepClock(300);
            clock.Add(299);
            Assert.That(clock.TryConsumeStep(), Is.False);
            clock.Add(451);
            Assert.That(clock.TryConsumeStep(), Is.True);
            Assert.That(clock.TryConsumeStep(), Is.True);
            Assert.That(clock.TryConsumeStep(), Is.False);
            Assert.That(clock.Alpha, Is.EqualTo(0.5f).Within(0.001f));
            clock.Reset();
            Assert.That(clock.Alpha, Is.Zero);
        }
    }
}
