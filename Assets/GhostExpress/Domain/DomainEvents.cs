using System;
using System.Collections.Generic;

namespace GhostExpress.Domain
{
    public enum Outcome { Playing, Won, LostCrystal, LostNoProgress }

    public enum RejectReason { None, Paused, Ended, UnknownHouse, Empty, Completed, Sealed, PortOccupied, RailFull }

    public enum DomainEventType { Released, Passed, Collected, Completed, CrystalLit, Unlocked, RunEnded }

    /// <summary>One thing that happened, in the order it happened. Unused fields keep their defaults.</summary>
    public sealed class DomainEvent
    {
        public DomainEvent(DomainEventType type, int tick, string houseId = null, int groupId = 0,
            GhostColor? color = null, int port = -1, Outcome outcome = Outcome.Playing)
        {
            Type = type;
            Tick = tick;
            HouseId = houseId;
            GroupId = groupId;
            Color = color;
            Port = port;
            Outcome = outcome;
        }

        public DomainEventType Type { get; }
        public int Tick { get; }
        public string HouseId { get; }
        public int GroupId { get; }
        /// <summary>The group's color, or for a lost-crystal ending the color that never signalled.</summary>
        public GhostColor? Color { get; }
        public int Port { get; }
        public Outcome Outcome { get; }

        public override string ToString() => $"{Tick}:{Type} {HouseId} g{GroupId} {Color} p{Port} {Outcome}";
    }

    public sealed class ReleaseResult
    {
        public ReleaseResult(RejectReason reason, IReadOnlyList<DomainEvent> events)
        {
            Reason = reason;
            Events = events ?? Array.Empty<DomainEvent>();
        }

        public bool Accepted => Reason == RejectReason.None;
        public RejectReason Reason { get; }
        public IReadOnlyList<DomainEvent> Events { get; }
    }

    /// <summary>What a release would lead to if the player did nothing else for one lap.</summary>
    public sealed class RoutePreview
    {
        public RoutePreview(string stopHouseId, GhostColor? missedSignal)
        {
            StopHouseId = stopHouseId;
            MissedSignal = missedSignal;
        }

        /// <summary>First house that collects the group, or null when it keeps circulating.</summary>
        public string StopHouseId { get; }
        /// <summary>A required color that would settle for good before lighting its crystal.</summary>
        public GhostColor? MissedSignal { get; }
    }
}
