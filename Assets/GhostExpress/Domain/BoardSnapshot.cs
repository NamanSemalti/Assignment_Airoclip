using System.Collections.Generic;
using System.Linq;

namespace GhostExpress.Domain
{
    public readonly struct GroupSnapshot
    {
        public GroupSnapshot(int id, GhostColor color, int position)
        {
            Id = id;
            Color = color;
            Position = position;
        }

        public int Id { get; }
        public GhostColor Color { get; }
        /// <summary>Leader step on the railway, or -1 while housed.</summary>
        public int Position { get; }
    }

    public sealed class HouseSnapshot
    {
        public HouseSnapshot(string id, int port, IReadOnlyList<GroupSnapshot> rows, bool completed, bool isSealed)
        {
            Id = id;
            Port = port;
            Rows = rows;
            Completed = completed;
            Sealed = isSealed;
        }

        public string Id { get; }
        public int Port { get; }
        public IReadOnlyList<GroupSnapshot> Rows { get; }
        public bool Completed { get; }
        public bool Sealed { get; }
    }

    /// <summary>Immutable copy of a run. Two runs in the same state produce equal signatures.</summary>
    public sealed class BoardSnapshot
    {
        public BoardSnapshot(int levelId, int tick, bool paused, Outcome outcome, GhostColor? missingColor, int stalledSteps,
            int occupied, int capacity, IReadOnlyList<HouseSnapshot> houses, IReadOnlyList<GroupSnapshot> travelling,
            IReadOnlyList<GhostColor> lit)
        {
            LevelId = levelId;
            Tick = tick;
            Paused = paused;
            Outcome = outcome;
            MissingColor = missingColor;
            StalledSteps = stalledSteps;
            Occupied = occupied;
            Capacity = capacity;
            Houses = houses;
            Travelling = travelling;
            Lit = lit;
        }

        public int LevelId { get; }
        public int Tick { get; }
        public bool Paused { get; }
        public Outcome Outcome { get; }
        public GhostColor? MissingColor { get; }
        public int StalledSteps { get; }
        public int Occupied { get; }
        public int Capacity { get; }
        public IReadOnlyList<HouseSnapshot> Houses { get; }
        public IReadOnlyList<GroupSnapshot> Travelling { get; }
        public IReadOnlyList<GhostColor> Lit { get; }

        public HouseSnapshot House(string id) => Houses.First(h => h.Id == id);

        public string Signature =>
            $"L{LevelId} t{Tick} p{Paused} {Outcome} m{MissingColor} s{StalledSteps} {Occupied}/{Capacity} "
            + string.Join(" ", Houses.Select(h =>
                $"{h.Id}@{h.Port}[{string.Join(",", h.Rows.Select(r => $"{r.Color}#{r.Id}"))}]{(h.Completed ? "C" : "")}{(h.Sealed ? "S" : "")}"))
            + " | " + string.Join(" ", Travelling.Select(g => $"{g.Color}#{g.Id}@{g.Position}"))
            + " | " + string.Join(",", Lit);
    }
}
