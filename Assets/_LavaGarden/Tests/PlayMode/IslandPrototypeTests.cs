using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LavaGarden.Construction;
using LavaGarden.Core;
using LavaGarden.Interaction;
using LavaGarden.Items;
using LavaGarden.PlayerControl;
using LavaGarden.UI;
using LavaGarden.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;
using Random = System.Random;

namespace LavaGarden.Tests
{
    /// <summary>
    /// Plays the real Island_Prototype scene through the real input path (virtual keyboard and gamepad).
    /// Screenshots of the key moments are written to Application.temporaryCachePath.
    /// </summary>
    public sealed class IslandPrototypeTests : InputTestFixture
    {
        private const string SceneName = "Island_Prototype";

        private Keyboard keyboard;
        private Gamepad gamepad;
        private IslandGrid grid;
        private PlayerMovement player;
        private PlayerInventory inventory;
        private BackpackVisual backpack;
        private ConstructionSite site;
        private ConstructionDeliveryZone zone;
        private WaterSpring spring;
        private PickupField pickups;
        private HudController hud;
        private IsometricCameraRig rig;
        private GameBalance balance;

        public override void Setup()
        {
            base.Setup();
            keyboard = InputSystem.AddDevice<Keyboard>();
            gamepad = InputSystem.AddDevice<Gamepad>();
        }

        public override void TearDown()
        {
            Time.timeScale = 1f;
            // The on-screen stick owns a virtual gamepad; let it go while the test input system still exists.
            foreach (OnScreenStick stick in Object.FindObjectsByType<OnScreenStick>(FindObjectsSortMode.None))
                stick.gameObject.SetActive(false);
            base.TearDown();
        }

        private IEnumerator LoadIsland()
        {
            SceneManager.LoadScene(SceneName, LoadSceneMode.Single);
            yield return null;
            yield return null;

            grid = Find<IslandGrid>();
            player = Find<PlayerMovement>();
            inventory = Find<PlayerInventory>();
            backpack = Find<BackpackVisual>();
            site = Find<ConstructionSite>();
            zone = Find<ConstructionDeliveryZone>();
            spring = Find<WaterSpring>();
            pickups = Find<PickupField>();
            hud = Find<HudController>();
            rig = Find<IsometricCameraRig>();
            balance = (GameBalance)typeof(PlayerInventory)
                .GetField("balance", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .GetValue(inventory);
        }

        [UnityTest]
        public IEnumerator Scene_StartsInTheExpectedState()
        {
            yield return LoadIsland();

            Assert.GreaterOrEqual(grid.CountTiles(TileType.Lava), 16, "enough lava for the first building");
            Assert.Greater(grid.CountTiles(TileType.Basalt), 0);
            Assert.AreEqual(3, spring.SpringCells.Length);
            Assert.IsTrue(grid.IsAreaWalkable(player.transform.position, balance.playerHalfExtent));
            Assert.AreEqual(4, inventory.Store.GetCapacity(balance.water));
            Assert.AreEqual(8, inventory.Store.GetCapacity(balance.basalt));
            Assert.AreEqual("0/4", hud.WaterValue.text);
            Assert.AreEqual("0/8", hud.BasaltValue.text);
            Assert.AreEqual("Basalt 0/16", hud.BuildingRequirement.text);
            Assert.AreEqual("0%", hud.BuildingPercent.text);
            Assert.AreEqual(ConstructionStage.Plot, site.Progress.Stage);
            Assert.IsTrue(site.Visual.Plot.activeSelf);
            Assert.IsFalse(Find<TouchControls>().IsShown, "no stick on desktop before the first touch");
            yield return Snapshot("01-start");
        }

        [UnityTest]
        public IEnumerator Keyboard_WasdAndArrowsMoveRelativeToTheCamera()
        {
            yield return LoadIsland();
            Vector3 start = player.transform.position;
            Quaternion yaw = Quaternion.Euler(0f, rig.Yaw, 0f);

            var cases = new (ButtonControl key, Vector3 screen)[]
            {
                (keyboard.wKey, Vector3.forward), (keyboard.sKey, Vector3.back),
                (keyboard.aKey, Vector3.left), (keyboard.dKey, Vector3.right),
                (keyboard.upArrowKey, Vector3.forward), (keyboard.downArrowKey, Vector3.back),
                (keyboard.leftArrowKey, Vector3.left), (keyboard.rightArrowKey, Vector3.right)
            };

            foreach ((ButtonControl key, Vector3 screen) in cases)
            {
                player.transform.position = start;
                yield return null;

                Press(key);
                yield return new WaitForSeconds(0.25f);
                Vector3 moved = player.transform.position - start;
                Release(key);
                yield return null;
                Vector3 settled = player.transform.position;
                yield return null;

                Assert.Greater(moved.magnitude, 0.4f, $"{key.name} should move the player");
                Assert.Greater(Vector3.Dot(moved.normalized, yaw * screen), 0.99f, $"{key.name} direction");
                Assert.AreEqual(0f, (player.transform.position - settled).magnitude, 0.001f, $"{key.name} release");
            }
        }

        [UnityTest]
        public IEnumerator Animator_SwitchesBetweenIdleAndWalk()
        {
            yield return LoadIsland();
            Animator animator = Find<PlayerAnimator>().Animator;
            Transform leg = animator.transform.Find("Rig_Medium/root/hips/upperleg.l");

            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("Idle"));

            Press(keyboard.sKey);
            yield return new WaitForSeconds(0.4f);
            Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("Walk"));
            Quaternion first = leg.localRotation;
            float swing = 0f;
            for (int i = 0; i < 12; i++)
            {
                yield return null;
                swing = Mathf.Max(swing, Quaternion.Angle(first, leg.localRotation));
            }

            Assert.Greater(swing, 3f, "the walk clip must actually drive the character's bones");
            yield return Snapshot("02-walking");

            Release(keyboard.sKey);
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("Idle"));
        }

        [UnityTest]
        public IEnumerator OnScreenStick_MovesThePlayerThroughTheSameAction()
        {
            yield return LoadIsland();
            Find<TouchControls>().SetShown(true);
            yield return null;

            var stick = Find<OnScreenStick>();
            var handle = (RectTransform)stick.transform;
            Vector2 origin = RectTransformUtility.WorldToScreenPoint(null, handle.position);
            var pointer = new PointerEventData(EventSystem.current) { position = origin };
            Vector3 start = player.transform.position;

            ExecuteEvents.Execute(stick.gameObject, pointer, ExecuteEvents.pointerDownHandler);
            pointer.position = origin + new Vector2(0f, 400f);
            ExecuteEvents.Execute(stick.gameObject, pointer, ExecuteEvents.dragHandler);
            InputSystem.Update();
            yield return new WaitForSeconds(0.3f);
            Vector3 moved = player.transform.position - start;
            yield return Snapshot("03-touch-stick");

            ExecuteEvents.Execute(stick.gameObject, pointer, ExecuteEvents.pointerUpHandler);
            InputSystem.Update();
            yield return null;
            Vector3 settled = player.transform.position;
            yield return null;

            Assert.Greater(moved.magnitude, 0.4f);
            Assert.Greater(Vector3.Dot(moved.normalized, Quaternion.Euler(0f, rig.Yaw, 0f) * Vector3.forward), 0.99f);
            Assert.AreEqual(0f, (player.transform.position - settled).magnitude, 0.001f);
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Player_NeverEntersLavaWaterPropsOrSea()
        {
            yield return LoadIsland();
            Time.timeScale = 6f;
            var random = new Random(1234);
            int frames = 0;
            var visited = new HashSet<Vector2Int>();
            float end = Time.time + 90f;
            Vector2 stick = Vector2.up;
            float nextTurn = 0f;

            while (Time.time < end)
            {
                if (Time.time >= nextTurn)
                {
                    float angle = (float)random.NextDouble() * Mathf.PI * 2f;
                    stick = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    nextTurn = Time.time + 0.4f + (float)random.NextDouble() * 1.4f;
                }

                Set(gamepad.leftStick, stick);
                yield return null;
                frames++;

                Vector3 position = player.transform.position;
                Assert.IsTrue(grid.IsAreaWalkable(position, balance.playerHalfExtent - 0.005f),
                    $"illegal position {position}");
                visited.Add(grid.WorldToCell(position));
            }

            Set(gamepad.leftStick, Vector2.zero);
            Debug.Log($"Random walk: {frames} frames, {visited.Count} cells visited.");
            Assert.Greater(visited.Count, 15);
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator FullLoop_FillCoolCollectCarryDeliverBuild()
        {
            yield return LoadIsland();
            Time.timeScale = 3f;
            var stages = new List<ConstructionStage>();
            site.ProgressChanged += s =>
            {
                if (stages.Count == 0 || stages[stages.Count - 1] != s.Progress.Stage) stages.Add(s.Progress.Stage);
            };
            int lavaAtStart = grid.CountTiles(TileType.Lava);

            yield return FillWater();
            Assert.AreEqual(4, inventory.Store.GetAmount(balance.water));
            Assert.AreEqual("4/4", hud.WaterValue.text);
            yield return Snapshot("04-water-full");

            // First load: fill the backpack to its limit.
            yield return GatherBasalt(8);
            Assert.AreEqual(8, inventory.Store.GetAmount(balance.basalt));
            Assert.AreEqual(8, backpack.ShownCount, "the stack on the back mirrors the inventory");
            Assert.AreEqual("8/8", hud.BasaltValue.text);
            Assert.Less(grid.CountTiles(TileType.Lava), lavaAtStart);
            yield return Snapshot("05-backpack-full");

            // A chunk that does not fit must stay on the ground.
            if (pickups.ActiveCount == 0) yield return CoolOneTile();
            Vector3 spare = pickups.GetPosition(pickups.ActiveCount - 1);
            yield return WalkTo(grid.WorldToCell(spare));
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(8, inventory.Store.GetAmount(balance.basalt));
            Assert.Greater(pickups.ActiveCount, 0);

            yield return DeliverUntil(8);
            Assert.AreEqual(ConstructionStage.Frame, site.Progress.Stage);
            Assert.IsTrue(site.Visual.Foundation.activeSelf && site.Visual.Frame.activeSelf);
            Assert.IsFalse(site.Visual.Finished.activeSelf);
            Assert.AreEqual("50%", hud.BuildingPercent.text);
            Assert.AreEqual(0, backpack.ShownCount);
            yield return Snapshot("06-frame-stage");

            yield return GatherBasalt(8);
            yield return DeliverUntil(16);

            Assert.IsTrue(site.Progress.IsComplete);
            Assert.AreEqual(0, inventory.Store.GetAmount(balance.basalt));
            Assert.IsTrue(site.Visual.Finished.activeSelf);
            Assert.IsFalse(site.Visual.Frame.activeSelf);
            Assert.AreEqual("Basalt 16/16", hud.BuildingRequirement.text);
            Assert.AreEqual("100%", hud.BuildingPercent.text);
            Assert.IsTrue(hud.CompleteBanner.activeSelf);
            CollectionAssert.AreEqual(new[]
            {
                ConstructionStage.Foundation, ConstructionStage.Frame, ConstructionStage.Complete
            }, stages);
            yield return new WaitForSeconds(0.8f);
            yield return Snapshot("07-complete");

            // After completion the square takes nothing more.
            yield return GatherBasalt(1);
            yield return WalkTo(grid.WorldToCell(zone.transform.position));
            yield return new WaitForSeconds(0.6f);
            Assert.GreaterOrEqual(inventory.Store.GetAmount(balance.basalt), 1);
        }

        // ------------------------------------------------------------------ bot

        private IEnumerator FillWater()
        {
            Vector2Int water = default;
            List<Vector2Int> path = FindPath(cell =>
            {
                foreach (Vector2Int spot in spring.SpringCells)
                {
                    if ((spot - cell).sqrMagnitude != 1) continue;
                    water = spot;
                    return true;
                }

                return false;
            });
            Assert.IsNotNull(path, "no walkable tile next to the spring");
            yield return Follow(path);
            yield return Push(grid.CellToWorld(water), () =>
                inventory.Store.GetFreeSpace(balance.water) == 0, 8f, "water did not fill");
        }

        private IEnumerator CoolOneTile()
        {
            if (inventory.Store.GetAmount(balance.water) == 0) yield return FillWater();

            Tile target = null;
            List<Vector2Int> path = FindPath(cell =>
            {
                foreach (Vector2Int side in Sides)
                {
                    Tile tile = grid.GetTile(cell + side);
                    if (tile == null || !tile.CanBeCooled) continue;
                    target = tile;
                    return true;
                }

                return false;
            });
            Assert.IsNotNull(path, "no lava left within reach");
            int before = grid.CountTiles(TileType.Lava);
            yield return Follow(path);

            // Walking up may already have poured; otherwise lean toward the tile until a tile turns to basalt.
            Vector3 aim = grid.CellToWorld(target.Cell);
            yield return Push(aim, () => grid.CountTiles(TileType.Lava) < before, 8f, "lava did not cool");
            yield return new WaitForSeconds(balance.pickupDelay + 0.05f);
        }

        private IEnumerator GatherBasalt(int wanted)
        {
            int guard = 0;
            while (inventory.Store.GetAmount(balance.basalt) < wanted)
            {
                Assert.Less(guard++, 60, "basalt gathering is not progressing");
                if (pickups.ActiveCount == 0)
                {
                    yield return CoolOneTile();
                    continue;
                }

                Vector3 chunk = pickups.GetPosition(pickups.ActiveCount - 1);
                int before = inventory.Store.GetAmount(balance.basalt);
                yield return WalkTo(grid.WorldToCell(chunk));
                if (inventory.Store.GetAmount(balance.basalt) == before)
                {
                    yield return Push(chunk, () => inventory.Store.GetAmount(balance.basalt) > before, 5f,
                        "walking over a chunk did not collect it");
                }
            }
        }

        private IEnumerator DeliverUntil(int delivered)
        {
            yield return WalkTo(grid.WorldToCell(zone.transform.position));
            float end = Time.time + 12f;
            while (site.Progress.TotalDelivered < delivered)
            {
                Assert.Less(Time.time, end, $"delivery stalled at {site.Progress.TotalDelivered}");
                yield return null;
            }
        }

        private static readonly Vector2Int[] Sides =
            { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };

        private List<Vector2Int> FindPath(Func<Vector2Int, bool> isGoal)
        {
            Vector2Int start = grid.WorldToCell(player.transform.position);
            var cameFrom = new Dictionary<Vector2Int, Vector2Int> { { start, start } };
            var open = new Queue<Vector2Int>();
            open.Enqueue(start);

            while (open.Count > 0)
            {
                Vector2Int cell = open.Dequeue();
                if (isGoal(cell))
                {
                    var path = new List<Vector2Int> { cell };
                    while (cell != start) path.Add(cell = cameFrom[cell]);
                    path.Reverse();
                    return path;
                }

                foreach (Vector2Int side in Sides)
                {
                    Vector2Int next = cell + side;
                    if (cameFrom.ContainsKey(next) || !grid.IsWalkable(next)) continue;
                    cameFrom[next] = cell;
                    open.Enqueue(next);
                }
            }

            return null;
        }

        private IEnumerator WalkTo(Vector2Int cell)
        {
            List<Vector2Int> path = FindPath(c => c == cell);
            Assert.IsNotNull(path, $"no path to {cell}");
            yield return Follow(path);
        }

        private IEnumerator Follow(List<Vector2Int> path)
        {
            foreach (Vector2Int cell in path)
            {
                Vector3 goal = grid.CellToWorld(cell);
                float end = Time.time + 4f;
                while (true)
                {
                    Vector3 offset = goal - player.transform.position;
                    offset.y = 0f;
                    if (offset.magnitude < 0.12f) break;
                    Assert.Less(Time.time, end, $"stuck on the way to {cell} at {player.transform.position}");

                    // Slow down close to the goal so a long frame does not overshoot it.
                    float reach = balance.moveSpeed * Mathf.Max(Time.deltaTime, 0.001f);
                    Steer(offset.normalized * Mathf.Clamp(offset.magnitude / reach, 0.35f, 1f));
                    yield return null;
                    AssertOnIsland();
                }
            }

            Set(gamepad.leftStick, Vector2.zero);
            yield return null;
        }

        private IEnumerator Push(Vector3 toward, Func<bool> done, float seconds, string failure)
        {
            float end = Time.time + seconds;
            while (!done())
            {
                Assert.Less(Time.time, end, failure);
                Vector3 offset = toward - player.transform.position;
                offset.y = 0f;
                if (offset.magnitude > 0.1f) Steer(offset.normalized * 0.6f);
                else Set(gamepad.leftStick, Vector2.zero);
                yield return null;
                AssertOnIsland();
            }

            Set(gamepad.leftStick, Vector2.zero);
            yield return null;
        }

        private void Steer(Vector3 world)
        {
            Vector3 local = Quaternion.Euler(0f, -rig.Yaw, 0f) * world;
            var stick = new Vector2(local.x, local.z);
            // Undo the stick dead zone (0.125 - 0.925) so partial speeds come through.
            float magnitude = Mathf.Clamp01(stick.magnitude);
            Set(gamepad.leftStick, stick.normalized * Mathf.Lerp(0.125f, 0.925f, magnitude));
        }

        private void AssertOnIsland()
        {
            Assert.IsTrue(grid.IsAreaWalkable(player.transform.position, balance.playerHalfExtent - 0.005f),
                $"illegal position {player.transform.position}");
        }

        private static IEnumerator Snapshot(string name)
        {
            float scale = Time.timeScale;
            Time.timeScale = 0f;
            yield return null;
            string path = Path.Combine(Application.temporaryCachePath, $"lava-{name}.png");
            if (File.Exists(path)) File.Delete(path);
            ScreenCapture.CaptureScreenshot(path);
            yield return null;
            yield return null;
            Time.timeScale = scale;
        }

        private static T Find<T>() where T : Object
        {
            T found = Object.FindFirstObjectByType<T>();
            Assert.IsNotNull(found, $"{typeof(T).Name} missing from the scene");
            return found;
        }
    }
}
