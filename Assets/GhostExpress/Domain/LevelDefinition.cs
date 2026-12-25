using System;
using System.Collections.Generic;

namespace GhostExpress.Domain
{
    public enum GhostColor { Red, Blue, Yellow, Green }

    public enum PathShape { RoundedRect, Circle }

    public enum DoorSide { Bottom, Top }

    /// <summary>Closed clockwise railway. Bounds are fractions of the board, measured from its top left.</summary>
    public sealed class PathDefinition
    {
        public PathDefinition(PathShape shape, int steps, float left, float top, float right, float bottom, float radius)
        {
            Shape = shape;
            Steps = steps;
            Left = left;
            Top = top;
            Right = right;
            Bottom = bottom;
            Radius = radius;
        }

        public PathShape Shape { get; }
        public int Steps { get; }
        public float Left { get; }
        public float Top { get; }
        public float Right { get; }
        public float Bottom { get; }
        /// <summary>Corner radius as a fraction of the shorter board side. Ignored by circles.</summary>
        public float Radius { get; }
    }

    public sealed class HouseDefinition
    {
        public HouseDefinition(string id, int port, IEnumerable<GhostColor> rows,
            float x = 0.5f, float y = 0.5f, DoorSide doorSide = DoorSide.Bottom, float doorX = 0.5f)
        {
            Id = id;
            Port = port;
            Rows = new List<GhostColor>(rows ?? Array.Empty<GhostColor>()).AsReadOnly();
            X = x;
            Y = y;
            DoorSide = doorSide;
            DoorX = doorX;
        }

        public string Id { get; }
        public int Port { get; }
        /// <summary>Back to front. The last element is the only row that can leave.</summary>
        public IReadOnlyList<GhostColor> Rows { get; }
        public float X { get; }
        public float Y { get; }
        public DoorSide DoorSide { get; }
        public float DoorX { get; }
    }

    public sealed class LockDefinition
    {
        public LockDefinition(string houseId, IEnumerable<GhostColor> requires)
        {
            HouseId = houseId;
            Requires = new List<GhostColor>(requires ?? Array.Empty<GhostColor>()).AsReadOnly();
        }

        public string HouseId { get; }
        public IReadOnlyList<GhostColor> Requires { get; }
    }

    public sealed class TutorialDefinition
    {
        public TutorialDefinition(string text, IEnumerable<string> taps)
        {
            Text = text ?? string.Empty;
            Taps = new List<string>(taps ?? Array.Empty<string>()).AsReadOnly();
        }

        public string Text { get; }
        /// <summary>Houses to highlight in order, while the player's own taps still match.</summary>
        public IReadOnlyList<string> Taps { get; }
    }

    public sealed class DecorDefinition
    {
        public DecorDefinition(string sprite, float x, float y, float height)
        {
            Sprite = sprite;
            X = x;
            Y = y;
            Height = height;
        }

        public string Sprite { get; }
        public float X { get; }
        public float Y { get; }
        /// <summary>Height as a fraction of the board height.</summary>
        public float Height { get; }
    }

    /// <summary>Immutable authored content. Mutable run state lives in <see cref="Simulation"/>.</summary>
    public sealed class LevelDefinition
    {
        public LevelDefinition(int id, string name, string difficulty, int tickMs, int groupSize, int houseRows,
            int railCapacity, PathDefinition path, IEnumerable<HouseDefinition> houses, LockDefinition seal = null,
            TutorialDefinition tutorial = null, IEnumerable<DecorDefinition> decor = null, IEnumerable<string> solution = null)
        {
            Id = id;
            Name = name ?? string.Empty;
            Difficulty = difficulty ?? string.Empty;
            TickMs = tickMs;
            GroupSize = groupSize;
            HouseRows = houseRows;
            RailCapacity = railCapacity;
            Path = path;
            Houses = new List<HouseDefinition>(houses ?? Array.Empty<HouseDefinition>()).AsReadOnly();
            Lock = seal;
            Tutorial = tutorial;
            Decor = new List<DecorDefinition>(decor ?? Array.Empty<DecorDefinition>()).AsReadOnly();
            Solution = new List<string>(solution ?? Array.Empty<string>()).AsReadOnly();
        }

        public int Id { get; }
        public string Name { get; }
        public string Difficulty { get; }
        public int TickMs { get; }
        public int GroupSize { get; }
        public int HouseRows { get; }
        public int RailCapacity { get; }
        public PathDefinition Path { get; }
        public IReadOnlyList<HouseDefinition> Houses { get; }
        public LockDefinition Lock { get; }
        public TutorialDefinition Tutorial { get; }
        public IReadOnlyList<DecorDefinition> Decor { get; }
        /// <summary>One known winning route. Used only to verify content, never by the rules.</summary>
        public IReadOnlyList<string> Solution { get; }
    }
}
