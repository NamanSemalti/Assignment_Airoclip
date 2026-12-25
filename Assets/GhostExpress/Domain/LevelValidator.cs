using System.Collections.Generic;
using System.Linq;

namespace GhostExpress.Domain
{
    public static class LevelValidator
    {
        /// <summary>Structural problems. An empty list means the level can be loaded.</summary>
        public static List<string> Validate(LevelDefinition level)
        {
            var errors = new List<string>();
            if (level == null)
            {
                errors.Add("Level is missing.");
                return errors;
            }

            if (level.Id < 1) errors.Add("id must be 1 or greater.");
            if (level.TickMs < 50) errors.Add("tickMs must be at least 50.");
            if (level.GroupSize != 4) errors.Add("groupSize must be 4.");
            if (level.HouseRows != 2) errors.Add("houseRows must be 2.");
            if (level.RailCapacity < level.GroupSize || level.GroupSize > 0 && level.RailCapacity % level.GroupSize != 0)
                errors.Add("railCapacity must be a positive whole number of groups.");

            var steps = 0;
            if (level.Path == null)
            {
                errors.Add("path is missing.");
            }
            else
            {
                steps = level.Path.Steps;
                if (steps < 4) errors.Add("path.steps must be at least 4.");
                if (level.GroupSize > 0 && level.RailCapacity / level.GroupSize > steps)
                    errors.Add("railCapacity needs more groups than the path has steps.");
                if (!(level.Path.Left >= 0f && level.Path.Top >= 0f && level.Path.Right <= 1f && level.Path.Bottom <= 1f
                      && level.Path.Left < level.Path.Right && level.Path.Top < level.Path.Bottom))
                    errors.Add("path.bounds must be left, top, right, bottom fractions from 0 to 1.");
                if (level.Path.Shape == PathShape.RoundedRect && !(level.Path.Radius > 0f && level.Path.Radius <= 0.5f))
                    errors.Add("path.radius must be above 0 and at most 0.5.");
            }

            var ids = new HashSet<string>();
            var ports = new HashSet<int>();
            var rowsPerColor = new Dictionary<GhostColor, int>();
            if (level.Houses.Count == 0) errors.Add("At least one house is required.");
            foreach (var house in level.Houses)
            {
                if (string.IsNullOrEmpty(house.Id)) errors.Add("A house has no id.");
                else if (!ids.Add(house.Id)) errors.Add($"House id {house.Id} is used twice.");
                if (house.Port < 0 || house.Port >= steps) errors.Add($"House {house.Id} port {house.Port} is off the path.");
                else if (!ports.Add(house.Port)) errors.Add($"Port {house.Port} is used twice.");
                if (house.X < 0f || house.X > 1f || house.Y < 0f || house.Y > 1f || house.DoorX < 0f || house.DoorX > 1f)
                    errors.Add($"House {house.Id} is positioned outside the board.");
                if (house.Rows.Count > level.HouseRows) errors.Add($"House {house.Id} has too many rows.");
                if (house.Rows.Count > 1 && house.Rows.Distinct().Count() == 1)
                    errors.Add($"House {house.Id} starts already completed.");
                foreach (var color in house.Rows)
                {
                    rowsPerColor.TryGetValue(color, out var count);
                    rowsPerColor[color] = count + 1;
                }
            }

            if (rowsPerColor.Count == 0) errors.Add("The level has no ghosts.");
            foreach (var pair in rowsPerColor)
                if (pair.Value != level.HouseRows)
                    errors.Add($"{pair.Key} has {pair.Value * level.GroupSize} ghosts, expected {level.HouseRows * level.GroupSize}.");

            ValidateLock(level, ids, rowsPerColor, errors);

            if (level.Tutorial != null)
                foreach (var tap in level.Tutorial.Taps)
                    if (!ids.Contains(tap)) errors.Add($"Tutorial refers to unknown house {tap}.");
            foreach (var tap in level.Solution)
                if (!ids.Contains(tap)) errors.Add($"Solution refers to unknown house {tap}.");
            return errors;
        }

        static void ValidateLock(LevelDefinition level, HashSet<string> ids, Dictionary<GhostColor, int> rowsPerColor, List<string> errors)
        {
            if (level.Lock == null) return;
            if (!ids.Contains(level.Lock.HouseId ?? string.Empty))
            {
                errors.Add($"Lock refers to unknown house {level.Lock.HouseId}.");
                return;
            }

            if (level.Lock.Requires.Count == 0) errors.Add("Lock requires no colors.");
            if (level.Lock.Requires.Distinct().Count() != level.Lock.Requires.Count) errors.Add("Lock repeats a color.");
            foreach (var color in level.Lock.Requires)
            {
                if (!rowsPerColor.ContainsKey(color)) errors.Add($"Lock needs {color}, which is not in the level.");
                else if (!level.Houses.Any(h => h.Id != level.Lock.HouseId && h.Rows.Contains(color)))
                    errors.Add($"Lock needs {color}, but every {color} row is behind the seal.");
            }
        }

        /// <summary>
        /// Plays the authored route, one lap between taps, and returns null when it wins.
        /// The one-lap wait is a content-check convention, not a game rule.
        /// </summary>
        public static string ReplaySolution(LevelDefinition level)
        {
            if (level.Solution.Count == 0) return "No solution is recorded, so winnability is unchecked.";
            var simulation = new Simulation(level);
            foreach (var tap in level.Solution)
            {
                var result = simulation.TryRelease(tap);
                if (!result.Accepted) return $"Solution tap {tap} was refused: {result.Reason}.";
                for (var i = 0; i < level.Path.Steps && simulation.Outcome == Outcome.Playing; i++) simulation.Step();
            }

            return simulation.Outcome == Outcome.Won ? null : $"Solution ends as {simulation.Outcome}, not Won.";
        }
    }
}
