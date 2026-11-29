using System.Collections.Generic;
using LavaGarden.Construction;
using LavaGarden.Core;
using LavaGarden.Items;
using LavaGarden.World;
using NUnit.Framework;
using UnityEngine;

namespace LavaGarden.Tests
{
    public sealed class CoreLogicTests
    {
        private const float Half = 0.26f;

        // A 3 x 3 floor with a blocked tile in the middle of the right column.
        private static bool Floor(Vector2Int c) =>
            c.x >= 0 && c.x <= 2 && c.y >= 0 && c.y <= 2 && c != new Vector2Int(2, 1);

        [Test]
        public void Movement_StopsFlushAgainstABlockedTile()
        {
            Vector2 end = GridCollision.Move(new Vector2(1f, 1f), new Vector2(2f, 0f), Half, 1f, Floor);

            Assert.That(end.x, Is.EqualTo(1.5f - Half).Within(0.01f));
            Assert.That(end.y, Is.EqualTo(1f).Within(0.0001f));
        }

        [Test]
        public void Movement_SlidesAlongTheEdgeWhenMovingDiagonally()
        {
            Vector2 end = GridCollision.Move(new Vector2(1.2f, 1f), new Vector2(0.4f, 0.4f), Half, 1f, Floor);

            Assert.That(end.x, Is.LessThan(1.5f - Half + 0.001f));
            Assert.That(end.y, Is.EqualTo(1.4f).Within(0.001f));
        }

        [Test]
        public void Movement_DoesNotTunnelThroughTilesOnALongFrame()
        {
            Vector2 end = GridCollision.Move(new Vector2(1f, 1f), new Vector2(50f, 0f), Half, 1f, Floor);

            Assert.That(end.x, Is.LessThan(1.5f));
        }

        [Test]
        public void Movement_CannotLeaveTheFloor()
        {
            Vector2 start = Vector2.zero;
            for (int angle = 0; angle < 360; angle += 15)
            {
                var direction = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
                Vector2 end = GridCollision.Move(start, direction * 10f, Half, 1f, Floor);
                Assert.IsTrue(GridCollision.IsAreaWalkable(end, Half, 1f, Floor), $"angle {angle} ended at {end}");
            }
        }

        [Test]
        public void ResourceStore_KeepsSeparateCapacities()
        {
            ResourceDefinition water = Resource();
            ResourceDefinition basalt = Resource();
            var store = new ResourceStore();
            store.SetCapacity(water, 4);
            store.SetCapacity(basalt, 8);
            var changes = new List<ResourceDefinition>();
            store.Changed += changes.Add;

            Assert.AreEqual(8, store.Add(basalt, 20));
            Assert.AreEqual(0, store.Add(basalt, 1));
            Assert.AreEqual(4, store.Add(water, 4), "a full basalt load must not block water");
            Assert.AreEqual(3, store.Remove(water, 3));
            Assert.AreEqual(1, store.Remove(water, 3));
            Assert.AreEqual(0, store.GetAmount(water));
            Assert.AreEqual(4, changes.Count);
        }

        [Test]
        public void Construction_NeverAcceptsMoreThanItNeeds()
        {
            ResourceDefinition basalt = Resource();
            ConstructionProgress progress = Progress(basalt, 2);

            Assert.IsTrue(progress.Reserve(basalt));
            Assert.IsTrue(progress.Reserve(basalt));
            Assert.IsFalse(progress.Reserve(basalt), "units in flight count against the requirement");
            Assert.IsTrue(progress.Commit(basalt));
            Assert.IsTrue(progress.Commit(basalt));
            Assert.IsFalse(progress.Commit(basalt), "nothing is reserved any more");
            Assert.IsTrue(progress.IsComplete);
        }

        [Test]
        public void Construction_PassesThroughThreeStages()
        {
            ResourceDefinition basalt = Resource();
            ConstructionProgress progress = Progress(basalt, 16);
            var stages = new List<ConstructionStage> { progress.Stage };

            for (int i = 0; i < 16; i++)
            {
                progress.Reserve(basalt);
                progress.Commit(basalt);
                if (progress.Stage != stages[stages.Count - 1]) stages.Add(progress.Stage);
                if (i == 6) Assert.AreEqual(ConstructionStage.Foundation, progress.Stage);
                if (i == 7) Assert.AreEqual(ConstructionStage.Frame, progress.Stage);
            }

            CollectionAssert.AreEqual(new[]
            {
                ConstructionStage.Plot, ConstructionStage.Foundation, ConstructionStage.Frame,
                ConstructionStage.Complete
            }, stages);
        }

        private static ResourceDefinition Resource() => ScriptableObject.CreateInstance<ResourceDefinition>();

        private static ConstructionProgress Progress(ResourceDefinition resource, int amount)
        {
            return new ConstructionProgress(new[] { new ResourceAmount(resource, amount) }, 0.5f);
        }
    }
}
