using System;
using System.Collections.Generic;
using System.Linq;

namespace GhostExpress.Domain
{
    /// <summary>
    /// The complete rules of Ghost Express. Driven only by house ids and whole steps: no engine types,
    /// clocks, randomness or presentation callbacks. Nothing here depends on which level is loaded.
    /// </summary>
    public sealed class Simulation
    {
        sealed class Group
        {
            public int Id;
            public GhostColor Color;
            public int Position;

            public Group Copy() => new Group { Id = Id, Color = Color, Position = Position };
        }

        sealed class House
        {
            public HouseDefinition Definition;
            public readonly List<Group> Rows = new List<Group>();
            public bool Completed;
            public bool Sealed;
        }

        static readonly IReadOnlyList<DomainEvent> NoEvents = Array.Empty<DomainEvent>();

        readonly List<House> housesByPort = new List<House>();
        readonly Dictionary<string, House> housesById = new Dictionary<string, House>();
        readonly List<Group> travelling = new List<Group>();
        readonly List<GhostColor> lit = new List<GhostColor>();
        readonly List<GhostColor> colors = new List<GhostColor>();
        int stalledSteps;

        public Simulation()
        {
        }

        public Simulation(LevelDefinition level)
        {
            LoadLevel(level);
        }

        public LevelDefinition Level { get; private set; }
        public int Tick { get; private set; }
        public bool IsPaused { get; private set; }
        public Outcome Outcome { get; private set; }
        public GhostColor? MissingColor { get; private set; }
        /// <summary>Individual ghosts on the railway.</summary>
        public int Occupied => travelling.Count * (Level?.GroupSize ?? 0);
        public bool IsRailEmpty => travelling.Count == 0;

        public IReadOnlyList<DomainEvent> LoadLevel(LevelDefinition level)
        {
            Level = level ?? throw new ArgumentNullException(nameof(level));
            return Restart();
        }

        /// <summary>Rebuilds the run from the authored data. Returns a RunEnded event only for a board that cannot start.</summary>
        public IReadOnlyList<DomainEvent> Restart()
        {
            if (Level == null) throw new InvalidOperationException("Load a level first.");
            housesByPort.Clear();
            housesById.Clear();
            travelling.Clear();
            lit.Clear();
            colors.Clear();
            stalledSteps = 0;
            Tick = 0;
            IsPaused = false;
            Outcome = Outcome.Playing;
            MissingColor = null;

            var nextGroupId = 1;
            foreach (var definition in Level.Houses)
            {
                var house = new House { Definition = definition, Sealed = Level.Lock != null && Level.Lock.HouseId == definition.Id };
                foreach (var color in definition.Rows)
                {
                    house.Rows.Add(new Group { Id = nextGroupId++, Color = color, Position = -1 });
                    if (!colors.Contains(color)) colors.Add(color);
                }

                house.Completed = IsMatchingPair(house);
                housesByPort.Add(house);
                housesById.Add(definition.Id, house);
            }

            housesByPort.Sort((a, b) => a.Definition.Port.CompareTo(b.Definition.Port));
            var events = new List<DomainEvent>();
            Evaluate(events, true, false);
            return events;
        }

        public void Pause()
        {
            if (Outcome == Outcome.Playing) IsPaused = true;
        }

        public void Resume() => IsPaused = false;

        /// <summary>Returns None when the release is legal right now. Never changes state.</summary>
        public RejectReason CanRelease(string houseId)
        {
            if (IsPaused) return RejectReason.Paused;
            if (Outcome != Outcome.Playing) return RejectReason.Ended;
            if (houseId == null || !housesById.TryGetValue(houseId, out var house)) return RejectReason.UnknownHouse;
            return CheckHouse(house);
        }

        RejectReason CheckHouse(House house)
        {
            if (house.Rows.Count == 0) return RejectReason.Empty;
            if (house.Completed) return RejectReason.Completed;
            if (house.Sealed) return RejectReason.Sealed;
            foreach (var group in travelling)
                if (group.Position == house.Definition.Port) return RejectReason.PortOccupied;
            return Occupied + Level.GroupSize > Level.RailCapacity ? RejectReason.RailFull : RejectReason.None;
        }

        public ReleaseResult TryRelease(string houseId)
        {
            var reason = CanRelease(houseId);
            if (reason != RejectReason.None) return new ReleaseResult(reason, NoEvents);

            var house = housesById[houseId];
            var group = house.Rows[house.Rows.Count - 1];
            house.Rows.RemoveAt(house.Rows.Count - 1);
            group.Position = house.Definition.Port;
            travelling.Add(group);

            var events = new List<DomainEvent>
            {
                new DomainEvent(DomainEventType.Released, Tick, houseId, group.Id, group.Color, group.Position)
            };
            Evaluate(events, true, false);
            return new ReleaseResult(RejectReason.None, events);
        }

        /// <summary>Moves every leader one step at once, then resolves arrivals in port order.</summary>
        public IReadOnlyList<DomainEvent> Step()
        {
            if (Level == null || IsPaused || Outcome != Outcome.Playing) return NoEvents;
            Tick++;
            foreach (var group in travelling) group.Position = (group.Position + 1) % Level.Path.Steps;

            var events = new List<DomainEvent>();
            var progress = false;
            foreach (var house in housesByPort)
            {
                var index = travelling.FindIndex(g => g.Position == house.Definition.Port);
                if (index < 0) continue;
                progress |= house.Sealed
                    ? ResolveSealedArrival(house, travelling[index], events)
                    : ResolveArrival(house, index, events);
            }

            Evaluate(events, progress, true);
            return events;
        }

        /// <summary>A sealed house only listens. The group that opens it still travels on.</summary>
        bool ResolveSealedArrival(House house, Group group, List<DomainEvent> events)
        {
            events.Add(new DomainEvent(DomainEventType.Passed, Tick, house.Definition.Id, group.Id, group.Color, group.Position));
            if (!Level.Lock.Requires.Contains(group.Color) || lit.Contains(group.Color)) return false;

            lit.Add(group.Color);
            events.Add(new DomainEvent(DomainEventType.CrystalLit, Tick, house.Definition.Id, group.Id, group.Color, group.Position));
            if (Level.Lock.Requires.All(lit.Contains))
            {
                house.Sealed = false;
                events.Add(new DomainEvent(DomainEventType.Unlocked, Tick, house.Definition.Id, group.Id, group.Color, group.Position));
            }

            return true;
        }

        bool ResolveArrival(House house, int index, List<DomainEvent> events)
        {
            var group = travelling[index];
            var port = group.Position;
            var accepts = !house.Completed
                          && (house.Rows.Count == 0
                              || house.Rows.Count < Level.HouseRows && house.Rows[0].Color == group.Color);
            if (!accepts)
            {
                events.Add(new DomainEvent(DomainEventType.Passed, Tick, house.Definition.Id, group.Id, group.Color, port));
                return false;
            }

            travelling.RemoveAt(index);
            group.Position = -1;
            house.Rows.Add(group);
            events.Add(new DomainEvent(DomainEventType.Collected, Tick, house.Definition.Id, group.Id, group.Color, port));
            if (IsMatchingPair(house))
            {
                house.Completed = true;
                events.Add(new DomainEvent(DomainEventType.Completed, Tick, house.Definition.Id, group.Id, group.Color, port));
            }

            return true;
        }

        bool IsMatchingPair(House house) =>
            house.Rows.Count == Level.HouseRows && house.Rows.All(r => r.Color == house.Rows[0].Color);

        void Evaluate(List<DomainEvent> events, bool progress, bool afterStep)
        {
            if (HasWon())
            {
                End(Outcome.Won, null, events);
                return;
            }

            if (Level.Lock != null)
                foreach (var color in Level.Lock.Requires)
                    if (!lit.Contains(color) && housesByPort.Any(h => h.Completed && h.Rows[0].Color == color))
                    {
                        End(Outcome.LostCrystal, color, events);
                        return;
                    }

            if (progress || HasLegalRelease()) stalledSteps = 0;
            else if (afterStep) stalledSteps++;

            // Waiting cannot change an idle board, so no lap is needed to prove it stuck.
            if (IsRailEmpty && !HasLegalRelease() || stalledSteps >= Level.Path.Steps)
                End(Outcome.LostNoProgress, null, events);
        }

        bool HasLegalRelease() => housesByPort.Any(h => CheckHouse(h) == RejectReason.None);

        bool HasWon() =>
            IsRailEmpty
            && housesByPort.All(h => !h.Sealed && (h.Completed || h.Rows.Count == 0))
            && colors.All(c => housesByPort.Any(h => h.Completed && h.Rows[0].Color == c));

        void End(Outcome outcome, GhostColor? missing, List<DomainEvent> events)
        {
            Outcome = outcome;
            MissingColor = missing;
            events.Add(new DomainEvent(DomainEventType.RunEnded, Tick, color: missing, outcome: outcome));
        }

        /// <summary>Plays the release forward for one lap on a copy. Returns null when the release is illegal.</summary>
        public RoutePreview PreviewRelease(string houseId)
        {
            if (CanRelease(houseId) != RejectReason.None) return null;
            var copy = Clone();
            var released = copy.TryRelease(houseId).Events[0].GroupId;
            string stop = null;
            for (var i = 0; i < Level.Path.Steps && copy.Outcome == Outcome.Playing; i++)
                foreach (var e in copy.Step())
                    if (stop == null && e.Type == DomainEventType.Collected && e.GroupId == released) stop = e.HouseId;
            return new RoutePreview(stop, copy.Outcome == Outcome.LostCrystal ? copy.MissingColor : null);
        }

        public Simulation Clone()
        {
            var copy = new Simulation
            {
                Level = Level,
                Tick = Tick,
                IsPaused = IsPaused,
                Outcome = Outcome,
                MissingColor = MissingColor,
                stalledSteps = stalledSteps
            };
            foreach (var house in housesByPort)
            {
                var houseCopy = new House { Definition = house.Definition, Completed = house.Completed, Sealed = house.Sealed };
                foreach (var row in house.Rows) houseCopy.Rows.Add(row.Copy());
                copy.housesByPort.Add(houseCopy);
                copy.housesById.Add(house.Definition.Id, houseCopy);
            }

            foreach (var group in travelling) copy.travelling.Add(group.Copy());
            copy.lit.AddRange(lit);
            copy.colors.AddRange(colors);
            return copy;
        }

        public BoardSnapshot Snapshot()
        {
            var houses = Level.Houses.Select(d => housesById[d.Id]).Select(h => new HouseSnapshot(h.Definition.Id, h.Definition.Port,
                h.Rows.Select(ToSnapshot).ToArray(), h.Completed, h.Sealed)).ToArray();
            return new BoardSnapshot(Level.Id, Tick, IsPaused, Outcome, MissingColor, stalledSteps, Occupied, Level.RailCapacity,
                houses, travelling.Select(ToSnapshot).ToArray(), lit.ToArray());
        }

        static GroupSnapshot ToSnapshot(Group group) => new GroupSnapshot(group.Id, group.Color, group.Position);
    }
}
