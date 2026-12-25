using System;
using System.Collections.Generic;
using System.Linq;
using GhostExpress.Domain;
using UnityEngine;

namespace GhostExpress
{
    /// <summary>Reads the authored JSON files and converts them to plain, validated level definitions.</summary>
    public static class LevelJson
    {
        public const string ResourceFolder = "GhostExpress/Levels";

#pragma warning disable 0649
        [Serializable]
        class LevelDto
        {
            public int id;
            public string name;
            public string difficulty;
            public int tickMs;
            public int groupSize;
            public int houseRows;
            public int railCapacity;
            public PathDto path;
            public HouseDto[] houses;
            public LockDto @lock;
            public TutorialDto tutorial;
            public DecorDto[] decor;
            public string[] solution;
        }

        [Serializable]
        class PathDto
        {
            public string shape;
            public int steps;
            public float radius;
            public float[] bounds;
            public bool clockwise = true;
        }

        [Serializable]
        class HouseDto
        {
            public string id;
            public int port;
            public float[] at;
            public DoorDto door;
            public string[] rows;
        }

        [Serializable]
        class DoorDto
        {
            public string side;
            public float x;
        }

        [Serializable]
        class LockDto
        {
            public string house;
            public string[] requires;
        }

        [Serializable]
        class TutorialDto
        {
            public string text;
            public string[] taps;
        }

        [Serializable]
        class DecorDto
        {
            public string sprite;
            public float[] at;
            public float height;
        }
#pragma warning restore 0649

        /// <summary>Throws <see cref="FormatException"/> listing every problem when the text is not a playable level.</summary>
        public static LevelDefinition Parse(string json, string source = "level")
        {
            LevelDto dto;
            try
            {
                dto = JsonUtility.FromJson<LevelDto>(json);
            }
            catch (ArgumentException e)
            {
                throw new FormatException($"{source}: {e.Message}");
            }

            if (dto == null) throw new FormatException($"{source}: file is empty.");
            var errors = new List<string>();
            var level = Convert(dto, errors);
            if (errors.Count == 0) errors.AddRange(LevelValidator.Validate(level));
            if (errors.Count > 0) throw new FormatException($"{source}: {string.Join(" ", errors)}");
            return level;
        }

        /// <summary>Loads every file in the Levels folder, ordered by id. Adding a file adds a level.</summary>
        public static List<LevelDefinition> LoadAll()
        {
            var levels = Resources.LoadAll<TextAsset>(ResourceFolder).Select(t => Parse(t.text, t.name)).OrderBy(l => l.Id).ToList();
            if (levels.Count == 0) throw new FormatException($"No level files found in Resources/{ResourceFolder}.");
            if (levels.Select(l => l.Id).Distinct().Count() != levels.Count) throw new FormatException("Two level files share an id.");
            return levels;
        }

        static LevelDefinition Convert(LevelDto dto, List<string> errors)
        {
            // JsonUtility fills absent objects with empty instances, so blank content means "not present".
            var hasLock = dto.@lock != null && !string.IsNullOrEmpty(dto.@lock.house);
            var hasTutorial = dto.tutorial != null && !string.IsNullOrEmpty(dto.tutorial.text);
            return new LevelDefinition(dto.id, dto.name, dto.difficulty, dto.tickMs, dto.groupSize, dto.houseRows, dto.railCapacity,
                ConvertPath(dto.path, errors),
                (dto.houses ?? Array.Empty<HouseDto>()).Select(h => ConvertHouse(h, errors)).ToList(),
                hasLock ? new LockDefinition(dto.@lock.house, ParseColors(dto.@lock.requires, "lock", errors)) : null,
                hasTutorial ? new TutorialDefinition(dto.tutorial.text, dto.tutorial.taps) : null,
                (dto.decor ?? Array.Empty<DecorDto>()).Select(d => new DecorDefinition(d.sprite, At(d.at, 0), At(d.at, 1), d.height)),
                dto.solution);
        }

        static PathDefinition ConvertPath(PathDto dto, List<string> errors)
        {
            if (dto?.bounds == null || dto.bounds.Length != 4)
            {
                errors.Add("path.bounds needs four numbers.");
                return null;
            }

            var shape = PathShape.RoundedRect;
            if (dto.shape == "circle") shape = PathShape.Circle;
            else if (dto.shape != "roundedRect") errors.Add($"Unknown path shape \"{dto.shape}\".");
            if (!dto.clockwise) errors.Add("Only clockwise paths are supported.");
            return new PathDefinition(shape, dto.steps, dto.bounds[0], dto.bounds[1], dto.bounds[2], dto.bounds[3], dto.radius);
        }

        static HouseDefinition ConvertHouse(HouseDto dto, List<string> errors)
        {
            if (dto.at == null || dto.at.Length != 2) errors.Add($"House {dto.id} needs a two-number \"at\".");
            var x = At(dto.at, 0);
            var side = DoorSide.Bottom;
            var doorX = x;
            if (dto.door != null && !string.IsNullOrEmpty(dto.door.side))
            {
                if (dto.door.side == "top") side = DoorSide.Top;
                else if (dto.door.side != "bottom") errors.Add($"House {dto.id} door side must be top or bottom.");
                doorX = dto.door.x;
            }

            return new HouseDefinition(dto.id, dto.port, ParseColors(dto.rows, $"house {dto.id}", errors), x, At(dto.at, 1), side, doorX);
        }

        static List<GhostColor> ParseColors(string[] letters, string owner, List<string> errors)
        {
            var colors = new List<GhostColor>();
            foreach (var letter in letters ?? Array.Empty<string>())
                switch (letter)
                {
                    case "R": colors.Add(GhostColor.Red); break;
                    case "B": colors.Add(GhostColor.Blue); break;
                    case "Y": colors.Add(GhostColor.Yellow); break;
                    case "G": colors.Add(GhostColor.Green); break;
                    default: errors.Add($"Unknown color \"{letter}\" in {owner}."); break;
                }

            return colors;
        }

        static float At(float[] pair, int index) => pair != null && pair.Length > index ? pair[index] : 0f;
    }
}
