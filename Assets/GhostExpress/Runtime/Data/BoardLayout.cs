using System.Collections.Generic;
using GhostExpress.Domain;
using UnityEngine;

namespace GhostExpress
{
    /// <summary>
    /// Turns level fractions into board pixels. Origin is the top left of a fixed 1080 x 1574 board and y points down.
    /// The rail that is drawn and the rail that ghosts ride are the same arc-length table.
    /// </summary>
    public sealed class BoardLayout
    {
        public const float Width = 1080f;
        public const float Height = 1574f;
        public const float HouseWidth = 460f;
        public const float TrayHeight = 226f;
        const int Samples = 720;

        readonly Vector2[] points = new Vector2[Samples + 1];
        readonly float[] lengths = new float[Samples + 1];
        readonly float portZero;
        readonly int steps;

        public BoardLayout(LevelDefinition level)
        {
            steps = level.Path.Steps;
            Center = new Vector2((level.Path.Left + level.Path.Right) * 0.5f * Width, (level.Path.Top + level.Path.Bottom) * 0.5f * Height);
            BuildPath(level.Path);
            var first = level.Houses[0];
            foreach (var house in level.Houses)
                if (house.Port == 0) first = house;
            portZero = NearestDistance(Door(first));
        }

        public Vector2 Center { get; }
        public float Length => lengths[Samples];
        public float StepLength => Length / steps;

        public static Vector2 TrayCenter(HouseDefinition house) => new Vector2(house.X * Width, house.Y * Height);

        /// <summary>Middle of the doorway, on the tray's rail-side edge.</summary>
        public static Vector2 Door(HouseDefinition house) =>
            new Vector2(house.DoorX * Width, house.Y * Height + (house.DoorSide == DoorSide.Bottom ? 0.5f : -0.5f) * TrayHeight);

        public float PortDistance(float port) => port * StepLength;

        /// <summary>Point at a distance travelled clockwise from port zero.</summary>
        public Vector2 PointAt(float distance)
        {
            var target = Mathf.Repeat(portZero + distance, Length);
            int low = 0, high = Samples;
            while (high - low > 1)
            {
                var middle = (low + high) / 2;
                if (lengths[middle] <= target) low = middle;
                else high = middle;
            }

            var span = lengths[high] - lengths[low];
            return Vector2.Lerp(points[low], points[high], span > 0f ? (target - lengths[low]) / span : 0f);
        }

        /// <summary>Unit direction of travel.</summary>
        public Vector2 TangentAt(float distance) => (PointAt(distance + 2f) - PointAt(distance - 2f)).normalized;

        /// <summary>Continuous curve from the doorway to the logical stop, leaving the house straight.</summary>
        public List<Vector2> Ramp(HouseDefinition house, int samples = 40)
        {
            var from = Door(house);
            var to = PointAt(PortDistance(house.Port));
            var straight = new Vector2(0f, house.DoorSide == DoorSide.Bottom ? 1f : -1f);
            var control = from + straight * Mathf.Abs(to.y - from.y) * 0.62f;
            var curve = new List<Vector2>(samples + 1);
            for (var i = 0; i <= samples; i++)
            {
                var t = i / (float)samples;
                curve.Add((1 - t) * (1 - t) * from + 2 * (1 - t) * t * control + t * t * to);
            }

            return curve;
        }

        void BuildPath(PathDefinition path)
        {
            float left = path.Left * Width, right = path.Right * Width, top = path.Top * Height, bottom = path.Bottom * Height;
            var raw = new List<Vector2>();
            if (path.Shape == PathShape.Circle)
            {
                // One radius in board pixels keeps it round on every screen shape.
                var radius = Mathf.Min(right - left, bottom - top) * 0.5f;
                AddArc(raw, Center, radius, -90f, 270f, 360);
            }
            else
            {
                var radius = Mathf.Min(path.Radius * Mathf.Min(Width, Height), (right - left) * 0.5f, (bottom - top) * 0.5f);
                AddArc(raw, new Vector2(right - radius, top + radius), radius, -90f, 0f, 60);
                AddArc(raw, new Vector2(right - radius, bottom - radius), radius, 0f, 90f, 60);
                AddArc(raw, new Vector2(left + radius, bottom - radius), radius, 90f, 180f, 60);
                AddArc(raw, new Vector2(left + radius, top + radius), radius, 180f, 270f, 60);
                raw.Add(raw[0]);
            }

            Resample(raw);
        }

        // Angles run clockwise on screen because y points down.
        static void AddArc(List<Vector2> target, Vector2 center, float radius, float from, float to, int segments)
        {
            for (var i = 0; i <= segments; i++)
            {
                var angle = Mathf.Lerp(from, to, i / (float)segments) * Mathf.Deg2Rad;
                target.Add(center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius);
            }
        }

        void Resample(List<Vector2> raw)
        {
            var total = 0f;
            for (var i = 1; i < raw.Count; i++) total += Vector2.Distance(raw[i - 1], raw[i]);
            int segment = 1;
            float walked = 0f, length = Vector2.Distance(raw[0], raw[1]);
            for (var i = 0; i <= Samples; i++)
            {
                var target = total * i / Samples;
                while (walked + length < target && segment < raw.Count - 1)
                {
                    walked += length;
                    segment++;
                    length = Vector2.Distance(raw[segment - 1], raw[segment]);
                }

                points[i] = Vector2.Lerp(raw[segment - 1], raw[segment], length > 0f ? (target - walked) / length : 0f);
                lengths[i] = target;
            }
        }

        public float DistanceToRail(Vector2 position) => Vector2.Distance(points[NearestIndex(position)], position);

        float NearestDistance(Vector2 position) => lengths[NearestIndex(position)];

        int NearestIndex(Vector2 position)
        {
            var best = 0;
            for (var i = 1; i < Samples; i++)
                if ((points[i] - position).sqrMagnitude < (points[best] - position).sqrMagnitude) best = i;
            return best;
        }
    }
}
