using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GhostExpress.Domain;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GhostExpress.Tests
{
    /// <summary>Drives the shipped scene through the same pointer path a finger uses: raycast, down, up, click.</summary>
    public sealed class SmokeTests
    {
        GameController game;
        RenderTexture screen;

        [UnitySetUp]
        public IEnumerator Open()
        {
            SceneManager.LoadScene("GhostExpress");
            yield return null;
            yield return null;
            game = Object.FindFirstObjectByType<GameController>();
            Time.timeScale = 1f;
        }

        [UnityTearDown]
        public IEnumerator Close()
        {
            Time.timeScale = 1f;
            if (Camera.main != null) Camera.main.targetTexture = null;
            if (screen != null) Object.Destroy(screen);
            yield return null;
        }

        static Rect ScreenRect(string name)
        {
            var target = GameObject.Find(name);
            Assert.That(target, Is.Not.Null, name);
            var corners = new Vector3[4];
            ((RectTransform)target.transform).GetWorldCorners(corners);
            var low = RectTransformUtility.WorldToScreenPoint(Camera.main, corners[0]);
            var high = RectTransformUtility.WorldToScreenPoint(Camera.main, corners[2]);
            return Rect.MinMaxRect(low.x, low.y, high.x, high.y);
        }

        static GameObject Raycast(Vector2 position, out PointerEventData pointer)
        {
            pointer = new PointerEventData(EventSystem.current) { position = position, button = PointerEventData.InputButton.Left };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            return hits.Count > 0 ? hits[0].gameObject : null;
        }

        static void Click(string name)
        {
            var hit = Raycast(ScreenRect(name).center, out var pointer);
            Assert.That(hit, Is.Not.Null, $"nothing to tap at {name}");
            var receiver = ExecuteEvents.GetEventHandler<IPointerClickHandler>(hit);
            Assert.That(receiver != null ? receiver.name : hit.name, Is.EqualTo(name));
            ExecuteEvents.ExecuteHierarchy(hit, pointer, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.ExecuteHierarchy(hit, pointer, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(receiver, pointer, ExecuteEvents.pointerClickHandler);
        }

        IEnumerator Until(System.Func<bool> condition, string what)
        {
            var limit = Time.realtimeSinceStartup + 12f;
            while (!condition())
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(limit), $"timed out waiting for {what}: {game.Simulation.Snapshot().Signature}");
                yield return null;
            }

            // uGUI can only be hit once a new panel has been drawn.
            yield return null;
        }

        IEnumerator Play(params string[] houses)
        {
            Time.timeScale = 6f;
            foreach (var house in houses)
            {
                var target = game.Simulation.Tick + 16;
                Click($"Hit {house}");
                yield return null;
                Assert.That(game.Simulation.IsRailEmpty, Is.False, $"tap {house} released nothing");
                yield return Until(() => game.Simulation.Tick >= target || game.Simulation.IsRailEmpty || game.Simulation.Outcome != Outcome.Playing, house);
            }
        }

        [UnityTest]
        public IEnumerator Scene_OpensPlayableLevelOne()
        {
            Assert.That(game.Level.Id, Is.EqualTo(1));
            Assert.That((game.HudTitle, game.HudCount), Is.EqualTo(("LEVEL 1", "0/16")));
            Assert.That(game.PanelOpen, Is.False);
            Click("Hit A");
            yield return null;
            yield return null;
            Assert.That(game.HudCount, Is.EqualTo("4/16"));
        }

        [UnityTest]
        public IEnumerator WholeGame_IsWinnableByTapping_AndLoopsBackToLevelOne()
        {
            yield return Play("A", "B", "C");
            yield return Until(() => game.PanelOpen, "win panel");
            Assert.That((game.PanelTitle, game.PanelPrimary, game.PanelSecondary), Is.EqualTo(("All aboard!", "Next Level", "Restart")));
            Click("PrimaryButton");
            yield return null;
            Assert.That(game.Level.Id, Is.EqualTo(2));

            yield return Play("A", "B", "C", "D");
            yield return Until(() => game.PanelOpen, "win panel");
            Click("PrimaryButton");
            yield return null;
            Assert.That(game.Level.Id, Is.EqualTo(3));

            yield return Play("B", "A", "C", "E", "D");
            yield return Until(() => game.PanelOpen, "final panel");
            Assert.That((game.PanelTitle, game.PanelPrimary, game.PanelSecondary), Is.EqualTo(("Village complete!", "Play Again", "Restart")));
            Click("PrimaryButton");
            yield return null;
            Assert.That(game.Level.Id, Is.EqualTo(1));
            Assert.That(game.PanelOpen, Is.False);
        }

        [UnityTest]
        public IEnumerator LostCrystal_ExplainsTheColor_AndOnlyOffersRestart()
        {
            game.OpenLevel(3);
            yield return null;
            var fresh = game.Simulation.Snapshot().Signature;
            yield return Play("C", "A");
            yield return Until(() => game.PanelOpen, "loss panel");
            Assert.That(game.PanelBody, Is.EqualTo("Blue settled before the crystal lit."));
            Assert.That((game.PanelPrimary, game.PanelSecondary), Is.EqualTo(("Restart", (string)null)));
            Click("PrimaryButton");
            yield return null;
            Assert.That(game.Simulation.Snapshot().Signature, Is.EqualTo(fresh));
            Assert.That(game.PanelOpen, Is.False);
        }

        [UnityTest]
        public IEnumerator Pause_FreezesTheRunAndItsPictures_WithNoCatchUp()
        {
            Click("Hit A");
            yield return new WaitForSeconds(0.5f);
            Click("PauseButton");
            yield return null;
            var state = game.Simulation.Snapshot().Signature;
            var ghosts = GhostPositions();
            yield return new WaitForSeconds(1f);
            Assert.That(game.Simulation.Snapshot().Signature, Is.EqualTo(state));
            Assert.That(GhostPositions(), Is.EqualTo(ghosts));
            var tick = game.Simulation.Tick;
            Click("PrimaryButton");
            yield return null;
            yield return null;
            Assert.That(game.Simulation.IsPaused, Is.False);
            Assert.That(game.Simulation.Tick - tick, Is.LessThanOrEqualTo(1));
        }

        static Vector2[] GhostPositions() => GameObject.Find("Ghosts").GetComponentsInChildren<RectTransform>()
            .Where(r => r.name.StartsWith("Ghost ")).Select(r => r.anchoredPosition).ToArray();

        [UnityTest]
        public IEnumerator RestartButton_AsksFirst_ThenRestoresTheBoard()
        {
            var fresh = game.Simulation.Snapshot().Signature;
            Click("Hit A");
            yield return new WaitForSeconds(0.4f);
            Click("RestartButton");
            yield return null;
            Assert.That(game.PanelTitle, Is.EqualTo("Start over?"));
            Click("SecondaryButton");
            yield return null;
            Assert.That(game.Simulation.IsRailEmpty, Is.False);
            Click("RestartButton");
            yield return null;
            Click("PrimaryButton");
            yield return null;
            yield return null;
            Assert.That(game.Simulation.Snapshot().Signature, Is.EqualTo(fresh));
            Assert.That(game.HudCount, Is.EqualTo("0/16"));
            Assert.That(GhostPositions().Length, Is.EqualTo(16));
        }

        [UnityTest]
        public IEnumerator TwoFingers_LeaveNoHouseStuckPressed()
        {
            var a = Raycast(ScreenRect("Hit A").center, out var first);
            var b = Raycast(ScreenRect("Hit B").center, out var second);
            ExecuteEvents.ExecuteHierarchy(a, first, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.ExecuteHierarchy(b, second, ExecuteEvents.pointerDownHandler);
            yield return new WaitForSeconds(0.15f);
            Assert.That(GameObject.Find("House A").transform.localScale.x, Is.LessThan(0.97f));
            ExecuteEvents.ExecuteHierarchy(a, first, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.ExecuteHierarchy(b, second, ExecuteEvents.pointerUpHandler);
            yield return new WaitForSeconds(0.3f);
            foreach (var name in new[] { "House A", "House B" })
                Assert.That(GameObject.Find(name).transform.localScale.x, Is.EqualTo(1f).Within(0.001f), name);
        }

        [UnityTest]
        public IEnumerator EveryScreenShape_ShowsWholeBoardWithReachableTargets([Values(1920, 2400)] int height, [Values(1, 2, 3)] int level)
        {
            screen = new RenderTexture(1080, height, 24);
            Camera.main.targetTexture = screen;
            game.OpenLevel(level);
            for (var i = 0; i < 4; i++) yield return null;

            var names = game.Level.Houses.Select(h => $"Hit {h.Id}").ToList();
            var rects = names.Concat(new[] { "PauseButton", "RestartButton" }).ToDictionary(n => n, ScreenRect);
            foreach (var pair in rects)
            {
                Assert.That(pair.Value.xMin >= 0f && pair.Value.yMin >= 0f && pair.Value.xMax <= 1080f && pair.Value.yMax <= height, Is.True, $"{pair.Key} {pair.Value}");
                Assert.That(Mathf.Min(pair.Value.width, pair.Value.height), Is.GreaterThanOrEqualTo(48f), pair.Key);
                foreach (var other in rects)
                    if (other.Key != pair.Key) Assert.That(pair.Value.Overlaps(other.Value), Is.False, $"{pair.Key} overlaps {other.Key}");
            }

            foreach (var name in names)
            {
                var rect = rects[name];
                foreach (var spot in new[] { new Vector2(0.1f, 0.1f), new Vector2(0.5f, 0.35f), new Vector2(0.9f, 0.9f) })
                    Assert.That(Raycast(Rect.NormalizedToPoint(rect, spot), out _)?.name, Is.EqualTo(name));
            }
        }
    }
}
