using System.Collections.Generic;
using System.Linq;
using GhostExpress.Domain;
using NUnit.Framework;

namespace GhostExpress.Tests
{
    static class Fixtures
    {
        public const GhostColor R = GhostColor.Red, B = GhostColor.Blue, Y = GhostColor.Yellow, G = GhostColor.Green;

        public static HouseDefinition House(string id, int port, params GhostColor[] rows) => new HouseDefinition(id, port, rows);

        /// <summary>Small boards that isolate one rule. They skip content validation on purpose.</summary>
        public static Simulation Board(params HouseDefinition[] houses) => Board(16, null, houses);

        public static Simulation Board(int capacity, LockDefinition seal, params HouseDefinition[] houses) =>
            new Simulation(new LevelDefinition(1, "fixture", "test", 300, 4, 2, capacity,
                new PathDefinition(PathShape.Circle, 16, 0.1f, 0.1f, 0.9f, 0.9f, 0f), houses, seal));

        public static LevelDefinition Level(int id) => LevelJson.LoadAll().Single(l => l.Id == id);

        public static List<DomainEvent> Steps(this Simulation simulation, int count)
        {
            var events = new List<DomainEvent>();
            for (var i = 0; i < count; i++) events.AddRange(simulation.Step());
            return events;
        }

        public static void Release(this Simulation simulation, string house)
        {
            var result = simulation.TryRelease(house);
            Assert.That(result.Reason, Is.EqualTo(RejectReason.None), $"release {house}");
        }

        public static GhostColor[] Rows(this Simulation simulation, string house) =>
            simulation.Snapshot().House(house).Rows.Select(r => r.Color).ToArray();

        public static Dictionary<GhostColor, int> GhostTotals(this Simulation simulation)
        {
            var snapshot = simulation.Snapshot();
            return snapshot.Houses.SelectMany(h => h.Rows).Concat(snapshot.Travelling)
                .GroupBy(g => g.Color).ToDictionary(g => g.Key, g => g.Count() * simulation.Level.GroupSize);
        }
    }
}
