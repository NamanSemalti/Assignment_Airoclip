using System;
using System.Collections.Generic;
using System.Linq;
using GhostExpress.Domain;
using UnityEngine;

namespace GhostExpress
{
    /// <summary>Draws one run. It reads snapshots and events, and nothing it does feeds back into the rules.</summary>
    sealed class BoardView
    {
        sealed class GroupView
        {
            public GhostColor Color;
            public GhostView[] Ghosts;
            public HouseView House;
            public int Row;
            public int Position = -1;
            public float Spacing = MaxSpacing;
            public bool Celebrating;
        }

        const float RailGhostSize = 84f, MaxSpacing = 58f, HopSeconds = 0.16f, ArrivalStagger = 0.035f;

        readonly Ui ui;
        readonly Sfx sfx;
        readonly BoardLayout layout;
        readonly Tweens tweens = new Tweens();
        readonly Particles particles;
        readonly RailView rail;
        readonly SealView seal;
        readonly Dictionary<string, HouseView> houses = new Dictionary<string, HouseView>();
        readonly Dictionary<int, GroupView> groups = new Dictionary<int, GroupView>();
        readonly HashSet<GhostColor> wanted = new HashSet<GhostColor>();
        readonly int steps;
        float time;

        public BoardView(Ui ui, Sfx sfx, RectTransform root, LevelDefinition level, BoardSnapshot snapshot, Action<string> onPress,
            Action<string> onRelease, Action<string> onTap)
        {
            this.ui = ui;
            this.sfx = sfx;
            Root = root;
            layout = new BoardLayout(level);
            steps = level.Path.Steps;

            var decor = ui.BoardLayer("Decor", root);
            var trays = ui.BoardLayer("Trays", root);
            var ramps = ui.BoardLayer("Ramps", root, true);
            var railLayer = ui.BoardLayer("RailLayer", root, true);
            var chevrons = ui.BoardLayer("Chevrons", root);
            var roofs = ui.BoardLayer("Roofs", root);
            var ghosts = ui.BoardLayer("Ghosts", root);
            var spirits = ui.BoardLayer("Spirits", root);
            var seals = ui.BoardLayer("Seal", root);
            var sparks = ui.BoardLayer("Sparks", root);
            var hits = ui.BoardLayer("HitAreas", root);
            particles = new Particles(ui, sparks);

            BuildDecor(decor, level);
            rail = new RailView(ui, railLayer, chevrons, layout, level);
            foreach (var definition in level.Houses)
            {
                var house = new HouseView(ui, tweens, definition, layout, trays, ramps, roofs, spirits);
                houses.Add(definition.Id, house);
                var area = house.HitArea;
                var hit = ui.BoardImage($"Hit {definition.Id}", hits, null, area.center, area.size, Color.clear);
                hit.raycastTarget = true;
                hit.canvasRenderer.cullTransparentMesh = true;
                hit.gameObject.AddComponent<HouseHitArea>().Bind(definition.Id, onPress, onRelease, onTap);
            }

            foreach (var house in snapshot.Houses)
                for (var row = 0; row < house.Rows.Count; row++)
                {
                    var data = house.Rows[row];
                    var group = new GroupView
                    {
                        Color = data.Color, House = houses[house.Id], Row = row,
                        Ghosts = Enumerable.Range(0, level.GroupSize).Select(i => new GhostView(ui, ghosts, data.Color, i)).ToArray()
                    };
                    groups.Add(data.Id, group);
                }

            if (level.Lock != null)
            {
                seal = new SealView(ui, tweens, particles, houses[level.Lock.HouseId], level.Lock, seals);
                foreach (var color in level.Lock.Requires) wanted.Add(color);
            }
        }

        public RectTransform Root { get; }
        public IEnumerable<HouseView> Houses => houses.Values;
        public HouseView House(string id) => houses[id];

        void BuildDecor(RectTransform layer, LevelDefinition level)
        {
            if (level.Lock == null)
                ui.BoardImage("Moon", layer, "ui_moon", layout.Center, new Vector2(230f, 230f), Palette.Rail.Alpha(0.16f));
            foreach (var item in level.Decor)
            {
                var sprite = ui.Sprite(item.Sprite);
                if (sprite == null) continue;
                var height = item.Height * BoardLayout.Height;
                var at = new Vector2(item.X * BoardLayout.Width, item.Y * BoardLayout.Height);
                if (item.Sprite == "lantern")
                    ui.BoardImage("LampGlow", layer, "ui_glow", at - new Vector2(0f, height * 0.2f), Vector2.one * height * 1.3f, Palette.Warm.Alpha(0.3f));
                ui.BoardImage(item.Sprite, layer, item.Sprite, at, new Vector2(height * sprite.rect.width / sprite.rect.height, height), Color.white);
            }
        }

        /// <summary>Plays the pictures and sounds for events that already happened.</summary>
        public void Apply(IReadOnlyList<DomainEvent> events, BoardSnapshot after)
        {
            foreach (var e in events)
            {
                var house = e.HouseId != null ? houses[e.HouseId] : null;
                switch (e.Type)
                {
                    case DomainEventType.Released: Release(groups[e.GroupId], house, e.Port); break;
                    case DomainEventType.Collected: Collect(groups[e.GroupId], house, after.House(e.HouseId).Rows.Count - 1); break;
                    case DomainEventType.Completed: Complete(house, e.Color.Value); break;
                    case DomainEventType.CrystalLit:
                        wanted.Remove(e.Color.Value);
                        seal.Light(e.Color.Value, groups[e.GroupId].Ghosts[0].Position);
                        sfx.Play(after.Lit.Count == 1 ? Cue.BellLow : Cue.BellHigh, 0.8f);
                        break;
                    case DomainEventType.Unlocked:
                        seal.Unlock();
                        tweens.After(house, 0.2f, () => sfx.Play(Cue.Unlock, 0.9f));
                        break;
                    case DomainEventType.Passed:
                        if (after.House(e.HouseId).Sealed && after.Lit.Contains(e.Color.Value)
                            && !events.Any(x => x.Type == DomainEventType.CrystalLit)) seal.Glint(e.Color.Value);
                        break;
                }
            }

            foreach (var group in after.Travelling) groups[group.Id].Position = group.Position;
        }

        void Release(GroupView group, HouseView house, int port)
        {
            group.House = null;
            group.Position = port;
            group.Spacing = MaxSpacing;
            for (var i = 0; i < group.Ghosts.Length; i++)
            {
                group.Ghosts[i].ToFront();
                group.Ghosts[i].Hop(house.Door, i * 0.03f, HopSeconds);
            }

            sfx.Play(Cue.Release, 0.7f);
            particles.Burst(house.Door, Palette.Of(group.Color), 6, 180f, 0.35f, 26f);
        }

        void Collect(GroupView group, HouseView house, int row)
        {
            group.House = house;
            group.Row = row;
            group.Position = -1;
            for (var i = 0; i < group.Ghosts.Length; i++) group.Ghosts[i].Hop((house.Door + house.Port) * 0.5f, i * ArrivalStagger, HopSeconds);
            sfx.Play(Cue.Arrive, 0.7f);
            house.Flash(Palette.Of(group.Color), 0.5f);
        }

        void Complete(HouseView house, GhostColor color)
        {
            var family = groups.Values.Where(g => g.House == house).ToList();
            var delay = HopSeconds + ArrivalStagger * 3f + 0.03f;
            house.Celebrate(ui, color, family.SelectMany(g => g.Ghosts).ToList(), delay, particles);
            tweens.After(house, delay, () =>
            {
                foreach (var group in family) group.Celebrating = true;
                sfx.Play(Cue.Complete, 0.8f);
            });
        }

        public void Refuse(string houseId, RejectReason reason)
        {
            var house = houses[houseId];
            house.Wobble();
            house.Flash(Palette.Alert, 0.3f);
            if (reason == RejectReason.Sealed) seal.Refuse();
            sfx.Play(Cue.Denied, 0.8f);
        }

        public void WarnMissedSignal(GhostColor color) => seal?.Warn(color, 1.4f);

        /// <param name="alpha">Progress from the last whole step to the next.</param>
        public void Tick(float dt, float alpha, Simulation simulation, string suggested, string previewed)
        {
            time += dt;
            foreach (var house in houses.Values)
            {
                var id = house.Definition.Id;
                house.Tick(dt, simulation.CanRelease(id) == RejectReason.None, FrontRow(house), id == suggested, id == previewed);
            }

            foreach (var group in groups.Values)
                if (group.House != null) DrawHoused(group, dt, simulation);
                else DrawRiding(group, dt, alpha);

            tweens.Tick(dt);
            seal?.Tick(dt);
            particles.Tick(dt);
            rail.Tick(dt);
        }

        int FrontRow(HouseView house)
        {
            var front = -1;
            foreach (var group in groups.Values)
                if (group.House == house) front = Mathf.Max(front, group.Row);
            return front;
        }

        /// <summary>Colors a dark crystal still needs stay outlined wherever they are.</summary>
        float Halo(GroupView group) => wanted.Contains(group.Color) ? 0.32f + 0.22f * Mathf.Sin(time * 3.2f) : 0f;

        void DrawHoused(GroupView group, float dt, Simulation simulation)
        {
            if (group.Celebrating) return;
            var lively = group.Row == FrontRow(group.House) && simulation.CanRelease(group.House.Definition.Id) == RejectReason.None;
            for (var i = 0; i < group.Ghosts.Length; i++)
            {
                var at = group.House.GhostPosition(group.Row, i);
                if (lively) at.y += group.House.Bob(i);
                group.Ghosts[i].Place(at, HouseView.GhostSize, dt, Halo(group));
            }
        }

        void DrawRiding(GroupView group, float dt, float alpha)
        {
            // Followers close up behind their leader when another group is right behind them.
            var gap = steps;
            foreach (var other in groups.Values)
                if (other != group && other.Position >= 0 && other.House == null)
                    gap = Mathf.Min(gap, (group.Position - other.Position + steps) % steps);
            var wantedSpacing = Mathf.Clamp((gap * layout.StepLength - 52f) / 3f, 20f, MaxSpacing);
            group.Spacing = Mathf.Lerp(group.Spacing, wantedSpacing, 1f - Mathf.Exp(-dt * 12f));
            var squeeze = Mathf.InverseLerp(44f, 24f, group.Spacing);

            // The leader is drawn ahead of its last logical step and reaches each port exactly when that step resolves.
            var leader = layout.PortDistance(group.Position + alpha);
            for (var i = group.Ghosts.Length - 1; i >= 0; i--)
            {
                var distance = leader - i * group.Spacing;
                var tangent = layout.TangentAt(distance);
                var sway = (i % 2 == 0 ? -1f : 1f) * 17f * squeeze;
                var at = layout.PointAt(distance) + new Vector2(-tangent.y, tangent.x) * sway;
                at.y += Mathf.Sin(time * 7f + i * 0.9f) * 2.5f - 8f;
                group.Ghosts[i].Place(at, RailGhostSize, dt, Mathf.Max(0.22f, Halo(group)));
            }
        }

        public void Dispose()
        {
            tweens.Clear();
            if (Root != null) UnityEngine.Object.Destroy(Root.gameObject);
        }
    }
}
