using System;
using System.Collections.Generic;
using System.Linq;
using GhostExpress.Domain;
using UnityEngine;

namespace GhostExpress
{
    /// <summary>One house: tray, sockets, doorway, upright roof, highlights and its celebration.</summary>
    sealed class HouseView
    {
        const float RowPitch = 101f, ColumnPitch = 104f, FrameInset = 14f;
        public const float GhostSize = 112f;
        const float RoofAspect = 1024f / 384f, RoofBaseline = 0.92f;

        readonly RectTransform tray, roof;
        readonly UnityEngine.UI.Image outline, frontGlow, lane, check;
        readonly List<UnityEngine.UI.Image> sockets = new List<UnityEngine.UI.Image>();
        readonly List<UnityEngine.UI.Image> windows = new List<UnityEngine.UI.Image>();
        readonly UnityEngine.UI.Image spirit;
        readonly Tweens tweens;
        readonly int[] columns;
        Vector2 shake;
        float squash = 1f, flash, time;
        Color flashColor = Color.white;

        public HouseView(Ui ui, Tweens tweens, HouseDefinition definition, BoardLayout layout, RectTransform trays, RectTransform ramps,
            RectTransform roofs, RectTransform spirits)
        {
            this.tweens = tweens;
            Definition = definition;
            Center = BoardLayout.TrayCenter(definition);
            Door = BoardLayout.Door(definition);
            Port = layout.PointAt(layout.PortDistance(definition.Port));
            // The leader always leaves from, and settles in, the socket nearest the doorway.
            columns = Enumerable.Range(0, 4).OrderBy(c => Mathf.Abs(ColumnX(c) - (Door.x - Center.x))).ToArray();

            var size = new Vector2(BoardLayout.HouseWidth, BoardLayout.TrayHeight);
            tray = ui.Node($"House {definition.Id}", trays);
            tray.sizeDelta = size;
            Ui.At(tray, Center);
            var shadow = ui.Box("Shadow", tray, size + new Vector2(26f, 26f), 46f, Palette.Shadow);
            shadow.rectTransform.anchoredPosition = new Vector2(0f, -12f);
            outline = ui.Box("Outline", tray, size + new Vector2(22f, 22f), 44f, Color.clear);
            ui.Box("FrameEdge", tray, size, 34f, Palette.FrameDark);
            var frame = ui.Box("Frame", tray, size - new Vector2(0f, 7f), 34f, Palette.Frame);
            frame.rectTransform.anchoredPosition = new Vector2(0f, 3.5f);
            ui.Box("Velvet", tray, size - Vector2.one * FrameInset * 2f, 22f, Palette.Velvet);
            frontGlow = ui.Box("FrontRow", tray, new Vector2(size.x - 34f, RowPitch + 2f), 22f, Color.clear);
            for (var row = 0; row < 2; row++)
            for (var column = 0; column < 4; column++)
            {
                var lip = ui.Box("Socket", tray, new Vector2(94f, 90f), 20f, Palette.SocketLip);
                lip.rectTransform.anchoredPosition = SocketOffset(row, column) * new Vector2(1f, -1f);
                var hole = ui.Box("Hole", lip.transform, new Vector2(88f, 84f), 18f, Palette.Socket);
                hole.rectTransform.anchoredPosition = new Vector2(0f, -1f);
                sockets.Add(lip);
            }

            lane = BuildRamp(ui, layout, ramps);

            roof = ui.Node($"Roof {definition.Id}", roofs);
            roof.sizeDelta = size;
            Ui.At(roof, Center);
            BuildRoofs(ui);

            spirit = ui.BoardImage($"Spirit {definition.Id}", spirits, "ghost_red", Center, Vector2.zero, Color.white);
            spirit.enabled = false;
            check = ui.BoardImage($"Home {definition.Id}", spirits, "ui_disc", Center + new Vector2(172f, 60f), Vector2.zero, Palette.Success);
            var tick = ui.Image("Check", check.transform, "ui_check", Vector2.zero, Palette.PlumDark);
            Ui.Fill(tick.rectTransform);
            tick.rectTransform.offsetMin = Vector2.one * 13f;
            tick.rectTransform.offsetMax = Vector2.one * -13f;
            check.gameObject.SetActive(false);
        }

        public HouseDefinition Definition { get; }
        public Vector2 Center { get; }
        public Vector2 Door { get; }
        public Vector2 Port { get; }
        public bool Celebrated { get; private set; }

        /// <summary>Tap rectangle in board pixels: tray and roof together.</summary>
        public Rect HitArea => new Rect(Center.x - 238f, Center.y - 113f - 118f, 476f, 226f + 128f);

        static float ColumnX(int column) => (column - 1.5f) * ColumnPitch;

        /// <summary>Row 0 is the back. The front row always sits on the doorway side.</summary>
        Vector2 SocketOffset(int row, int column)
        {
            var towardsDoor = Definition.DoorSide == DoorSide.Bottom ? 1f : -1f;
            return new Vector2(ColumnX(column), (row == 0 ? -0.5f : 0.5f) * RowPitch * towardsDoor);
        }

        public Vector2 GhostPosition(int row, int index) => Center + shake + SocketOffset(row, columns[index]) * squash;

        UnityEngine.UI.Image BuildRamp(Ui ui, BoardLayout layout, RectTransform ramps)
        {
            var curve = layout.Ramp(Definition);
            var inward = new Vector2(0f, Definition.DoorSide == DoorSide.Bottom ? -1f : 1f);
            curve.Insert(0, Door + inward * (FrameInset + 4f));
            // The walls end where the lane meets the rails; the glow runs all the way to the logical stop.
            var merge = curve.FindIndex(p => layout.DistanceToRail(p) < 34f);
            var walls = curve.GetRange(0, merge > 1 ? merge : curve.Count);
            var mesh = ui.Stretch($"Ramp {Definition.Id}", ramps).gameObject.AddComponent<PathMesh>();
            mesh.rectTransform.pivot = new Vector2(0f, 1f);
            mesh.raycastTarget = false;
            mesh.AddRibbon(walls, false, 0f, 92f, 14f, Palette.Shadow, false);
            mesh.AddRibbon(walls, false, 0f, 88f, 1.5f, Palette.Frame);
            mesh.AddRibbon(walls, false, 0f, 66f, 1.5f, Palette.Velvet);
            mesh.AddRibbon(curve, false, 0f, 14f, 24f, Palette.RailGlow.Alpha(0.75f));
            return ui.BoardImage($"Stop {Definition.Id}", ramps, "ui_glow", Port, new Vector2(120f, 120f), Palette.RailGlow.Alpha(0.5f));
        }

        void BuildRoofs(Ui ui)
        {
            if (Definition.DoorSide == DoorSide.Bottom)
            {
                AddRoof(ui, 0f, 506f);
                return;
            }

            // The rail is above, so upright gables stand beside the doorway and leave it clear.
            var door = Door.x - Center.x;
            const float edge = BoardLayout.HouseWidth * 0.5f + 12f;
            AddRoofBetween(ui, -edge, door - 48f);
            AddRoofBetween(ui, door + 48f, edge);
        }

        void AddRoofBetween(Ui ui, float left, float right)
        {
            var width = right - left;
            if (width < 150f) return;
            // The art keeps 7% clear on each side; a little of it may tuck under the frame.
            AddRoof(ui, (left + right) * 0.5f, Mathf.Min(width * 1.1f, 318f));
        }

        void AddRoof(Ui ui, float x, float width)
        {
            var height = width / RoofAspect;
            var image = ui.Image("Gable", roof, "roof", new Vector2(width, height), Color.white);
            image.rectTransform.anchoredPosition = new Vector2(x, BoardLayout.TrayHeight * 0.5f - 6f + height * (RoofBaseline - 0.5f));
            var glow = ui.Image("AtticGlow", image.transform, "ui_glow", Vector2.one * height * 1.1f, Color.clear);
            glow.rectTransform.anchoredPosition = new Vector2(0f, -height * 0.1f);
            windows.Add(glow);
        }

        public void Press() => tweens.Run(this, 0f, 0.08f, t => squash = Mathf.Lerp(1f, 0.95f, t));

        public void Unpress()
        {
            var start = squash;
            tweens.Run(this, 0f, 0.12f, t => squash = Mathf.LerpUnclamped(start, 1f, Tweens.OutBack(t)));
        }

        public void Wobble() => tweens.Run(this, 0f, 0.12f, t => shake = new Vector2(Mathf.Sin(t * Mathf.PI * 4f) * 9f * (1f - t), 0f));

        public void Flash(Color color, float seconds)
        {
            flashColor = color;
            tweens.Run(this, 0f, seconds, t => flash = 1f - t);
        }

        /// <summary>The settled family swirls into one large spirit and the windows light.</summary>
        public void Celebrate(Ui ui, GhostColor color, IReadOnlyList<GhostView> family, float delay, Particles particles)
        {
            Celebrated = true;
            var starts = new Vector2[family.Count];
            var tint = Palette.Of(color);
            spirit.sprite = ui.Sprite($"ghost_{Palette.Key(color)}");
            tweens.After(this, delay, () =>
            {
                for (var i = 0; i < family.Count; i++) starts[i] = family[i].Position - Center;
                particles.Burst(Center, tint, 14, 420f, 0.6f, 40f);
            });
            tweens.Run(this, delay, 0.45f, t =>
            {
                var eased = Tweens.Smooth(t);
                var angle = eased * Mathf.PI * 1.6f;
                float sin = Mathf.Sin(angle), cos = Mathf.Cos(angle);
                for (var i = 0; i < family.Count; i++)
                {
                    var arm = starts[i] * (1f - eased);
                    family[i].Draw(Center + new Vector2(arm.x * cos - arm.y * sin, arm.x * sin + arm.y * cos), GhostSize * (1f - 0.45f * eased), 0f);
                }

                foreach (var socket in sockets) socket.color = Palette.SocketLip.Alpha(1f - t);
                foreach (var window in windows) window.color = Palette.Warm.Alpha(0.85f * t);
            }, () =>
            {
                foreach (var ghost in family) ghost.Visible = false;
                foreach (var socket in sockets) socket.gameObject.SetActive(false);
                spirit.enabled = true;
                check.gameObject.SetActive(true);
                particles.Burst(Center, Palette.Warm, 12, 360f, 0.7f, 34f);
            });
            tweens.Run(this, delay + 0.45f, 0.28f, t =>
            {
                spirit.rectTransform.sizeDelta = Vector2.one * 232f * Tweens.OutBack(t);
                check.rectTransform.sizeDelta = Vector2.one * 66f * Tweens.OutBack(t);
            });
            flashColor = tint;
        }

        public void Tick(float dt, bool canRelease, int frontRow, bool suggested, bool previewed)
        {
            time += dt;
            tray.localScale = roof.localScale = new Vector3(squash, squash, 1f);
            Ui.At(tray, Center + shake);
            Ui.At(roof, Center + shake);

            var pulse = 0.5f + 0.5f * Mathf.Sin(time * 5f);
            var ready = canRelease && frontRow >= 0;
            frontGlow.color = Color.Lerp(frontGlow.color, Palette.Rail.Alpha(ready ? 0.34f : 0f), 1f - Mathf.Exp(-dt * 14f));
            if (frontRow >= 0) frontGlow.rectTransform.anchoredPosition = new Vector2(0f, -SocketOffset(frontRow, 0).y);

            var rim = Color.clear;
            if (Celebrated) rim = flashColor.Alpha(0.65f);
            if (suggested) rim = Color.Lerp(Palette.Gold, Palette.Cream, pulse).Alpha(0.55f + 0.45f * pulse);
            if (previewed) rim = Palette.Success;
            if (flash > 0.01f) rim = Color.Lerp(rim, flashColor, flash);
            outline.color = rim;
            lane.color = Palette.RailGlow.Alpha(previewed ? 0.95f : Celebrated ? 0.12f : 0.5f);

            if (!spirit.enabled) return;
            Ui.At(spirit.rectTransform, Center + new Vector2(0f, Mathf.Sin(time * 2.4f) * 5f));
        }

        public float Bob(int index) => Mathf.Sin(time * 4.2f + index * 0.55f) * 3.5f;
    }
}
