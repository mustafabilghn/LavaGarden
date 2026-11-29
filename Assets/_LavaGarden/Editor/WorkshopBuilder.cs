using LavaGarden.Construction;
using UnityEditor;
using UnityEngine;

namespace LavaGarden.EditorTools
{
    /// <summary>The placeholder workshop: plot marker, foundation, timber frame and finished hut on a 2 x 2 plot.</summary>
    internal static class WorkshopBuilder
    {
        public static GameObject CreatePrefab(ArtSetup.Materials m, Mesh roofMesh)
        {
            var root = new GameObject("Workshop");
            var visual = root.AddComponent<BuildingVisual>();

            Transform plot = Group(root.transform, "Plot");
            Transform foundation = Group(root.transform, "Foundation");
            Transform frame = Group(root.transform, "Frame");
            Transform finished = Group(root.transform, "Finished");

            BuildPlot(plot, m);
            BuildFoundation(foundation, m);
            BuildFrame(frame, m);
            BuildFinished(finished, m, roofMesh);

            visual.Configure(plot.gameObject, foundation.gameObject, frame.gameObject, finished.gameObject);
            foundation.gameObject.SetActive(false);
            frame.gameObject.SetActive(false);
            finished.gameObject.SetActive(false);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{EditorAssets.Prefabs}/Workshop.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void BuildPlot(Transform parent, ArtSetup.Materials m)
        {
            Primitives.Box(parent, "Dirt", new Vector3(0f, 0.015f, 0f), new Vector3(1.72f, 0.03f, 1.72f), m.Soil);

            foreach (int x in new[] { -1, 1 })
            {
                foreach (int z in new[] { -1, 1 })
                {
                    Primitives.Box(parent, "Stake", new Vector3(0.82f * x, 0.2f, 0.82f * z),
                        new Vector3(0.1f, 0.4f, 0.1f), m.WoodDark);
                }

                Primitives.Box(parent, "RopeX", new Vector3(0f, 0.3f, 0.82f * x),
                    new Vector3(1.64f, 0.025f, 0.025f), m.Cream);
                Primitives.Box(parent, "RopeZ", new Vector3(0.82f * x, 0.3f, 0f),
                    new Vector3(0.025f, 0.025f, 1.64f), m.Cream);
            }
        }

        private static void BuildFoundation(Transform parent, ArtSetup.Materials m)
        {
            Primitives.Box(parent, "Slab", new Vector3(0f, 0.05f, 0f), new Vector3(1.66f, 0.1f, 1.66f), m.BasaltDark);

            var random = new System.Random(3);
            for (int i = 0; i < 5; i++)
            {
                float along = -0.66f + i * 0.33f;
                Block(parent, m, random, new Vector3(along, 0.12f, -0.76f), false);
                Block(parent, m, random, new Vector3(along, 0.12f, 0.76f), false);
                if (i == 0 || i == 4) continue;
                Block(parent, m, random, new Vector3(-0.76f, 0.12f, along), true);
                Block(parent, m, random, new Vector3(0.76f, 0.12f, along), true);
            }

            Primitives.Box(parent, "Floor", new Vector3(0f, 0.125f, 0f), new Vector3(1.34f, 0.05f, 1.34f), m.WoodDark);
        }

        private static void Block(Transform parent, ArtSetup.Materials m, System.Random random, Vector3 position,
            bool alongZ)
        {
            float height = 0.16f + (float)random.NextDouble() * 0.07f;
            var size = alongZ ? new Vector3(0.2f, height, 0.3f) : new Vector3(0.3f, height, 0.2f);
            Primitives.Box(parent, "Block", position, size, random.Next(2) == 0 ? m.Stone : m.Basalt);
        }

        private static void BuildFrame(Transform parent, ArtSetup.Materials m)
        {
            const float side = 0.64f;
            const float eaves = 1.15f;
            const float ridge = 1.7f;

            foreach (float x in new[] { -side, 0f, side })
            {
                foreach (float z in new[] { -side, side })
                {
                    Primitives.Box(parent, "Post", new Vector3(x, 0.65f, z), new Vector3(0.1f, 1.02f, 0.1f), m.Wood);
                }

                // Two rafters meeting at the ridge.
                foreach (int direction in new[] { -1, 1 })
                {
                    var low = new Vector3(x, eaves, direction * 0.76f);
                    var high = new Vector3(x, ridge, 0f);
                    Primitives.Beam(parent, "Rafter", low, high, 0.09f, m.Wood);
                }
            }

            foreach (float offset in new[] { -side, side })
            {
                Primitives.Box(parent, "BeamX", new Vector3(0f, eaves, offset), new Vector3(1.42f, 0.1f, 0.1f),
                    m.WoodDark);
                Primitives.Box(parent, "BeamZ", new Vector3(offset, eaves, 0f), new Vector3(0.1f, 0.1f, 1.42f),
                    m.WoodDark);
            }

            Primitives.Box(parent, "Ridge", new Vector3(0f, ridge, 0f), new Vector3(1.46f, 0.1f, 0.1f), m.WoodDark);
        }

        private static void BuildFinished(Transform parent, ArtSetup.Materials m, Mesh roofMesh)
        {
            Primitives.Box(parent, "Walls", new Vector3(0f, 0.65f, 0f), new Vector3(1.34f, 1.02f, 1.34f), m.Wood);

            foreach (float x in new[] { -0.67f, 0.67f })
            {
                foreach (float z in new[] { -0.67f, 0.67f })
                {
                    Primitives.Box(parent, "Corner", new Vector3(x, 0.65f, z), new Vector3(0.13f, 1.06f, 0.13f),
                        m.WoodDark);
                }
            }

            // West face looks at the delivery square, south face at the camera.
            Primitives.Box(parent, "Door", new Vector3(-0.69f, 0.48f, -0.16f), new Vector3(0.06f, 0.68f, 0.42f),
                m.WoodDark);
            Primitives.Box(parent, "Knob", new Vector3(-0.73f, 0.48f, -0.04f), Vector3.one * 0.06f, m.Cream);
            Window(parent, m, new Vector3(-0.69f, 0.74f, 0.36f), new Vector3(0.05f, 0.26f, 0.26f));
            Window(parent, m, new Vector3(-0.2f, 0.7f, -0.69f), new Vector3(0.3f, 0.28f, 0.05f));
            Window(parent, m, new Vector3(0.28f, 0.7f, -0.69f), new Vector3(0.3f, 0.28f, 0.05f));

            Primitives.Mesh(parent, "Roof", new Vector3(0f, 1.14f, 0f), Vector3.one, roofMesh, m.Roof, m.WoodDark);
            Primitives.Box(parent, "RidgeCap", new Vector3(0f, 1.79f, 0f), new Vector3(1.78f, 0.08f, 0.1f),
                m.WoodDark);
            Primitives.Box(parent, "Chimney", new Vector3(0.38f, 1.7f, 0.34f), new Vector3(0.22f, 0.52f, 0.22f),
                m.Stone);
            Primitives.Box(parent, "ChimneyCap", new Vector3(0.38f, 1.98f, 0.34f), new Vector3(0.28f, 0.07f, 0.28f),
                m.BasaltDark);
            Primitives.Box(parent, "Step", new Vector3(-0.8f, 0.07f, -0.16f), new Vector3(0.26f, 0.14f, 0.56f),
                m.Stone);
        }

        private static void Window(Transform parent, ArtSetup.Materials m, Vector3 position, Vector3 size)
        {
            Vector3 frame = size + new Vector3(0.06f, 0.06f, 0.06f);
            if (size.x < size.z) frame.x = size.x * 0.7f;
            else frame.z = size.z * 0.7f;
            Primitives.Box(parent, "WindowFrame", position, frame, m.WoodDark);
            Primitives.Box(parent, "WindowGlass", position, size, m.WindowGlow);
        }

        private static Transform Group(Transform parent, string name)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent, false);
            return group;
        }
    }
}
