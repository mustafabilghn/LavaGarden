using System;
using System.Collections.Generic;
using System.Linq;
using LavaGarden.Construction;
using LavaGarden.Core;
using LavaGarden.Feedback;
using LavaGarden.Interaction;
using LavaGarden.Items;
using LavaGarden.PlayerControl;
using LavaGarden.UI;
using LavaGarden.World;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using Random = System.Random;

namespace LavaGarden.EditorTools
{
    /// <summary>
    /// Builds every generated asset and the Island_Prototype scene from the layout data.
    /// Safe to run again: data assets keep their values, generated art is updated in place.
    /// </summary>
    public static class IslandSceneBuilder
    {
        public const string ScenePath = EditorAssets.Scenes + "/Island_Prototype.unity";
        internal const string InputActionsPath = "Assets/InputSystem_Actions.inputactions";
        private const float CharacterScale = 0.55f;
        private const float SeaHeight = -0.42f;

        private static readonly string[] DefaultLayout =
        {
            "......LLRL....",
            "....LLLLLLLD..",
            "..RLLLLLLLLLR.",
            "..LLLLDLLLLLL.",
            ".LLLLLLLLLLLL.",
            ".LLLBBLLLLRLL.",
            "TBBBGGBLLLLLL.",
            "TGGGGGGBBLLLD.",
            "GWWGGGGGGBLLR.",
            "GWGGGGGGGGBLL.",
            "GGGGPGGSCCGBR.",
            ".GGGGGGGCCGT..",
            "..UGGGGGGGT...",
            "....UGGUG....."
        };

        private sealed class Art
        {
            public ArtSetup.Materials Materials;
            public Mesh Ground, Lava, Water, Sea, Chunk, Drop, Roof;
            public Mesh[] Basalt;
            public GameObject[] Trees, Bushes, Grass, Rocks, PondStones, DeadTrees;
        }

        [MenuItem("Lava Garden/Rebuild Island Prototype Scene")]
        private static void RebuildFromMenu()
        {
            if (!EditorUtility.DisplayDialog("Rebuild island scene",
                    "Island_Prototype will be regenerated from IslandLayout. Manual changes inside that scene are lost.",
                    "Rebuild", "Cancel")) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Debug.Log(Build());
        }

        /// <summary>Non-interactive entry point. Refuses to discard unsaved work in another scene.</summary>
        public static string Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Stop Play Mode before rebuilding the scene.");

            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene open = SceneManager.GetSceneAt(i);
                if (open.isDirty && open.path != ScenePath)
                    throw new InvalidOperationException($"Scene '{open.name}' has unsaved changes. Save it first.");
            }

            foreach (string folder in new[]
                     {
                         EditorAssets.Data, EditorAssets.Materials, EditorAssets.Meshes, EditorAssets.Textures,
                         EditorAssets.Audio, EditorAssets.Animations, EditorAssets.Prefabs, EditorAssets.Scenes
                     })
                EditorAssets.EnsureFolder(folder);

            // Open the empty scene first: switching scenes unloads unused assets, which would turn
            // references loaded earlier into nulls.
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            ArtSetup.ConfigureImports();

            var sprites = new HudBuilder.Sprites
            {
                Panel = ProceduralMedia.RoundedPanel(),
                Square = ProceduralMedia.Square(),
                Circle = ProceduralMedia.Circle(),
                Water = ProceduralMedia.WaterIcon(),
                Basalt = ProceduralMedia.BasaltIcon(),
                Workshop = ProceduralMedia.WorkshopIcon()
            };
            Sprite softDot = ProceduralMedia.SoftDot();

            ResourceDefinition water = Resource("Water", "water", sprites.Water, "#2EC4C9");
            ResourceDefinition basalt = Resource("Basalt", "basalt", sprites.Basalt, "#4A424F");
            GameBalance balance = Balance(water, basalt);
            BuildingDefinition workshop = Workshop(basalt);
            IslandLayout layout = Layout();
            Validate(layout);

            var art = new Art { Materials = ArtSetup.CreateMaterials(softDot) };
            CreateMeshes(art);
            LoadModels(art);
            AnimatorController animator = ArtSetup.CreateAnimator();

            GameObject chunkPrefab = SimplePrefab("BasaltChunk", art.Chunk, art.Materials.Chunk, Vector3.one);
            GameObject dropPrefab = SimplePrefab("WaterDrop", art.Drop, art.Materials.Drop, new Vector3(1f, 1.35f, 1f));
            GameObject workshopPrefab = WorkshopBuilder.CreatePrefab(art.Materials, art.Roof);

            Parsed map = BuildIsland(layout, art);
            BuildEnvironment(art, map);

            // Systems
            Transform systems = new GameObject("Systems").transform;
            ResourceFlyer flyer = BuildFlyer(systems, water, dropPrefab, basalt, chunkPrefab);
            FeedbackPlayer feedback = BuildFeedback(systems, art.Materials);

            // Camera first: the player and the world label refer to it.
            IsometricCameraRig rig = BuildCamera();

            PlayerParts player = BuildPlayer(map, art, balance, water, basalt, animator, rig, flyer);

            WaterSpring spring = BuildSpring(map, art);
            ConstructionSite site = BuildSite(map, art, workshop, workshopPrefab, feedback, rig,
                out ConstructionDeliveryZone zone);

            var pickups = new GameObject("PickupField").AddComponent<PickupField>();
            pickups.transform.SetParent(systems, false);
            EditorAssets.Assign(pickups, ("balance", balance), ("inventory", player.Inventory),
                ("backpack", player.Backpack), ("collector", player.Root), ("flyer", flyer), ("feedback", feedback),
                ("chunkPrefab", chunkPrefab), ("prewarm", map.LavaCount));

            Transform marker = BuildTargetMarker(art.Materials);
            EditorAssets.Assign(player.Cooler, ("balance", balance), ("movement", player.Movement),
                ("inventory", player.Inventory), ("backpack", player.Backpack), ("flyer", flyer),
                ("feedback", feedback), ("pickups", pickups), ("targetMarker", marker));
            EditorAssets.Assign(player.Interactor, ("balance", balance), ("inventory", player.Inventory),
                ("backpack", player.Backpack), ("flyer", flyer), ("feedback", feedback),
                ("interactables", new Object[] { spring, zone }));

            rig.SetTarget(player.Root);
            HudBuilder.Build(balance, player.Inventory, site, sprites);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("Could not save the scene.");
            AddToBuildSettings();
            AssetDatabase.SaveAssets();

            // Reopen from disk and make sure nothing was saved as an empty reference.
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            List<string> missing = FindMissingReferences(scene);
            if (missing.Count > 0)
                throw new InvalidOperationException("Empty references in the scene: " + string.Join(", ", missing));
            map.Grid = scene.GetRootGameObjects().Select(o => o.GetComponent<IslandGrid>()).First(g => g != null);

            return $"Built {ScenePath}: {map.Grid.AllTiles().Count()} tiles, {map.LavaCount} lava, " +
                   $"{map.Grid.CountTiles(TileType.Grass)} grass, {map.Grid.CountTiles(TileType.Basalt)} basalt, " +
                   $"{map.Water.Count} spring tiles.";
        }

        // ---------------------------------------------------------------- data

        private static ResourceDefinition Resource(string name, string id, Sprite icon, string color)
        {
            ResourceDefinition asset = EditorAssets.GetOrCreateData<ResourceDefinition>(name, so =>
            {
                so.FindProperty("id").stringValue = id;
                so.FindProperty("displayName").stringValue = name;
                so.FindProperty("color").colorValue = EditorAssets.Hex(color);
            });
            EditorAssets.Assign(asset, ("icon", icon));
            return asset;
        }

        private static GameBalance Balance(ResourceDefinition water, ResourceDefinition basalt)
        {
            return EditorAssets.GetOrCreateData<GameBalance>("GameBalance", so =>
            {
                so.FindProperty("water").objectReferenceValue = water;
                so.FindProperty("basalt").objectReferenceValue = basalt;
                SerializedProperty list = so.FindProperty("startingCapacities");
                list.arraySize = 2;
                SetAmount(list.GetArrayElementAtIndex(0), water, 4);
                SetAmount(list.GetArrayElementAtIndex(1), basalt, 8);
            });
        }

        private static BuildingDefinition Workshop(ResourceDefinition basalt)
        {
            return EditorAssets.GetOrCreateData<BuildingDefinition>("Workshop", so =>
            {
                so.FindProperty("displayName").stringValue = "Workshop";
                SerializedProperty list = so.FindProperty("costs");
                list.arraySize = 1;
                SetAmount(list.GetArrayElementAtIndex(0), basalt, 16);
            });
        }

        private static void SetAmount(SerializedProperty property, ResourceDefinition resource, int amount)
        {
            property.FindPropertyRelative("resource").objectReferenceValue = resource;
            property.FindPropertyRelative("amount").intValue = amount;
        }

        private static IslandLayout Layout()
        {
            return EditorAssets.GetOrCreateData<IslandLayout>("IslandLayout", so =>
            {
                SerializedProperty rows = so.FindProperty("rows");
                rows.arraySize = DefaultLayout.Length;
                for (int i = 0; i < DefaultLayout.Length; i++)
                    rows.GetArrayElementAtIndex(i).stringValue = DefaultLayout[i];
            });
        }

        private static void Validate(IslandLayout layout)
        {
            if (layout.rows.Length == 0) throw new InvalidOperationException("The island layout is empty.");
            string all = string.Concat(layout.rows);
            if (layout.rows.Any(r => r.Length != layout.rows[0].Length))
                throw new InvalidOperationException("All layout rows must have the same length.");
            string unknown = new string(all.Where(c => ".LBGWTURDPSC".IndexOf(c) < 0).Distinct().ToArray());
            if (unknown.Length > 0) throw new InvalidOperationException($"Unknown layout symbols: {unknown}");
            if (all.Count(c => c == 'P') != 1) throw new InvalidOperationException("Exactly one 'P' is required.");
            if (all.Count(c => c == 'S') != 1) throw new InvalidOperationException("Exactly one 'S' is required.");
            if (all.Count(c => c == 'C') != 4) throw new InvalidOperationException("Exactly four 'C' tiles are required.");
            if (all.Count(c => c == 'W') < 1) throw new InvalidOperationException("At least one 'W' is required.");
        }

        // ---------------------------------------------------------------- art

        private static void CreateMeshes(Art art)
        {
            art.Ground = EditorAssets.SaveMesh(ProceduralMeshes.GroundTile(), "TileGround");
            art.Basalt = Enumerable.Range(0, 3)
                .Select(i => EditorAssets.SaveMesh(ProceduralMeshes.BasaltTile(21 + i), $"TileBasalt{i}"))
                .ToArray();
            art.Lava = EditorAssets.SaveMesh(ProceduralMeshes.LavaTile(), "TileLava");
            art.Water = EditorAssets.SaveMesh(ProceduralMeshes.Grid(1f, 4), "WaterTile");
            art.Sea = EditorAssets.SaveMesh(ProceduralMeshes.Grid(70f, 48), "SeaPlane");
            art.Chunk = EditorAssets.SaveMesh(ProceduralMeshes.Chunk(9, 0.15f, 0.28f), "BasaltChunk");
            art.Drop = EditorAssets.SaveMesh(ProceduralMeshes.Chunk(2, 0.08f, 0f), "WaterDrop");
            art.Roof = EditorAssets.SaveMesh(ProceduralMeshes.GableRoof(1.7f, 1.78f, 0.64f), "WorkshopRoof");
        }

        private static void LoadModels(Art art)
        {
            GameObject Model(string name) =>
                EditorAssets.Load<GameObject>($"{EditorAssets.ForestModels}/{name}_Color1.fbx");

            art.Trees = new[] { Model("Tree_1_A"), Model("Tree_3_A"), Model("Tree_4_A"), Model("Tree_2_B") };
            art.Bushes = new[] { Model("Bush_4_B"), Model("Bush_1_A") };
            art.Grass = new[] { Model("Grass_1_A"), Model("Grass_1_C") };
            art.Rocks = new[] { Model("Rock_1_E"), Model("Rock_3_A"), Model("Rock_3_F") };
            art.PondStones = new[] { Model("Rock_1_A"), Model("Rock_2_A") };
            art.DeadTrees = new[] { Model("Tree_Bare_1_A"), Model("Tree_Bare_2_B") };
        }

        private static GameObject SimplePrefab(string name, Mesh mesh, Material material, Vector3 scale)
        {
            var root = new GameObject(name);
            GameObject visual = Primitives.Mesh(root.transform, "Mesh", Vector3.zero, scale, mesh, material);
            Primitives.NoShadows(visual);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{EditorAssets.Prefabs}/{name}.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject Prop(GameObject model, Transform parent, Vector3 position, float scale, float yaw,
            Material material, bool shadows = true)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model, parent);
            instance.transform.localPosition = position;
            instance.transform.localRotation = Quaternion.Euler(0f, yaw, 0f) * model.transform.localRotation;
            instance.transform.localScale = model.transform.localScale * scale;
            foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>())
                renderer.sharedMaterial = material;
            if (!shadows) Primitives.NoShadows(instance);
            SetStatic(instance);
            return instance;
        }

        private static void SetStatic(GameObject root)
        {
            foreach (Transform item in root.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(item.gameObject, StaticEditorFlags.BatchingStatic);
        }

        // ---------------------------------------------------------------- island

        private sealed class Parsed
        {
            public IslandGrid Grid;
            public Vector2Int Start, Delivery;
            public Vector3 PlotCentre;
            public readonly List<Vector2Int> Water = new List<Vector2Int>();
            public int LavaCount;
        }

        private static Parsed BuildIsland(IslandLayout layout, Art art)
        {
            ArtSetup.Materials m = art.Materials;
            int height = layout.rows.Length;
            int width = layout.rows[0].Length;
            var random = new Random(layout.decorationSeed);

            var gridObject = new GameObject("Island");
            var grid = gridObject.AddComponent<IslandGrid>();
            Transform tilesRoot = Child(gridObject.transform, "Tiles");
            Transform propsRoot = Child(gridObject.transform, "Props");

            var tiles = new Tile[width * height];
            var map = new Parsed { Grid = grid };
            Vector3 plotSum = Vector3.zero;
            int treeIndex = 0;

            for (int y = 0; y < height; y++)
            {
                string row = layout.rows[height - 1 - y];
                for (int x = 0; x < width; x++)
                {
                    char symbol = row[x];
                    if (symbol == '.') continue;

                    var cell = new Vector2Int(x, y);
                    var position = new Vector3(x, 0f, y);
                    TileType type = symbol == 'L' ? TileType.Lava
                        : symbol == 'W' ? TileType.Water
                        : symbol == 'B' || symbol == 'R' || symbol == 'D' ? TileType.Basalt
                        : TileType.Grass;
                    bool blocked = "TURDC".IndexOf(symbol) >= 0;

                    var tileObject = new GameObject($"Tile_{x}_{y}_{type}");
                    tileObject.transform.SetParent(tilesRoot, false);
                    tileObject.transform.localPosition = position;
                    var tile = tileObject.AddComponent<Tile>();
                    tiles[y * width + x] = tile;

                    Mesh basaltMesh = art.Basalt[random.Next(art.Basalt.Length)];
                    float turn = 90f * random.Next(4);

                    switch (type)
                    {
                        case TileType.Lava:
                        {
                            GameObject lava = Primitives.Mesh(tileObject.transform, "Lava", Vector3.zero, Vector3.one,
                                art.Lava, m.Lava, m.LavaRock);
                            Primitives.NoShadows(lava, false);
                            GameObject cooled = Primitives.Mesh(tileObject.transform, "Basalt", Vector3.zero,
                                Vector3.one, basaltMesh, m.Basalt, m.BasaltDark);
                            cooled.transform.localRotation = Quaternion.Euler(0f, turn, 0f);
                            cooled.SetActive(false);
                            tile.Configure(cell, type, blocked, lava, cooled, lava.GetComponent<Renderer>());
                            map.LavaCount++;
                            break;
                        }
                        case TileType.Basalt:
                        {
                            GameObject rock = Primitives.Mesh(tileObject.transform, "Basalt", Vector3.zero,
                                Vector3.one, basaltMesh, m.Basalt, m.BasaltDark);
                            rock.transform.localRotation = Quaternion.Euler(0f, turn, 0f);
                            SetStatic(rock);
                            tile.Configure(cell, type, blocked, null, rock);
                            break;
                        }
                        case TileType.Water:
                        {
                            GameObject bed = Primitives.Mesh(tileObject.transform, "Bed",
                                new Vector3(0f, -0.22f, 0f), new Vector3(1f, 0.62f, 1f), art.Ground, m.Stone, m.Soil);
                            SetStatic(bed);
                            GameObject surface = Primitives.Mesh(tileObject.transform, "Water",
                                new Vector3(0f, -0.07f, 0f), Vector3.one, art.Water, m.Water);
                            Primitives.NoShadows(surface, false);
                            tile.Configure(cell, type, blocked);
                            map.Water.Add(cell);
                            break;
                        }
                        default:
                        {
                            GameObject ground = Primitives.Mesh(tileObject.transform, "Ground", Vector3.zero,
                                Vector3.one, art.Ground, m.Grass, m.Soil);
                            SetStatic(ground);
                            tile.Configure(cell, type, blocked);
                            break;
                        }
                    }

                    switch (symbol)
                    {
                        case 'P':
                            map.Start = cell;
                            break;
                        case 'S':
                            map.Delivery = cell;
                            break;
                        case 'C':
                            plotSum += position;
                            break;
                        case 'T':
                        {
                            int index = treeIndex++ % art.Trees.Length;
                            float scale = index >= 2 ? 0.38f : 0.5f;
                            Prop(art.Trees[index], propsRoot, position, scale, random.Next(360), m.Forest);
                            break;
                        }
                        case 'U':
                        {
                            int index = random.Next(2);
                            Prop(art.Bushes[index], propsRoot, position, index == 0 ? 0.82f : 2.3f, random.Next(360),
                                m.Forest);
                            break;
                        }
                        case 'R':
                            Prop(art.Rocks[random.Next(art.Rocks.Length)], propsRoot, position,
                                Between(random, 0.7f, 0.9f), random.Next(360), m.ForestBasalt);
                            break;
                        case 'D':
                            Prop(art.DeadTrees[random.Next(art.DeadTrees.Length)], propsRoot, position,
                                Between(random, 0.42f, 0.52f), random.Next(360), m.Forest);
                            break;
                        case 'G':
                        {
                            if (random.NextDouble() > 0.42) break;
                            var offset = new Vector3(Between(random, -0.32f, 0.32f), 0f,
                                Between(random, -0.32f, 0.32f));
                            Prop(art.Grass[random.Next(art.Grass.Length)], propsRoot, position + offset,
                                Between(random, 0.46f, 0.62f), random.Next(360), m.Forest, false);
                            break;
                        }
                    }
                }
            }

            grid.Configure(width, height, 1f, tiles);
            map.PlotCentre = plotSum / 4f;

            // Pond stones along the outer corners of the spring.
            foreach (Vector2Int cell in map.Water)
            {
                foreach (Vector2Int side in new[] { Vector2Int.up, Vector2Int.left, Vector2Int.right, Vector2Int.down })
                {
                    if (map.Water.Contains(cell + side)) continue;
                    var offset = new Vector3(side.x, 0f, side.y) * 0.47f;
                    var along = new Vector3(side.y, 0f, side.x) * Between(random, -0.3f, 0.3f);
                    Prop(art.PondStones[random.Next(art.PondStones.Length)], propsRoot,
                        new Vector3(cell.x, -0.03f, cell.y) + offset + along, Between(random, 0.4f, 0.58f),
                        random.Next(360), m.Forest);
                }
            }

            return map;
        }

        private static void BuildEnvironment(Art art, Parsed map)
        {
            Transform root = new GameObject("Environment").transform;
            var centre = new Vector3((map.Grid.Width - 1) * 0.5f, 0f, (map.Grid.Height - 1) * 0.5f);

            GameObject sea = Primitives.Mesh(root, "Sea", centre + Vector3.up * SeaHeight, Vector3.one, art.Sea,
                art.Materials.Sea);
            Primitives.NoShadows(sea, false);

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.transform.SetParent(root, false);
            sun.transform.rotation = Quaternion.Euler(48f, 18f, 0f);
            sun.type = LightType.Directional;
            sun.color = EditorAssets.Hex("#FFEBD1");
            sun.intensity = 1.2f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.55f;

            RenderSettings.skybox = null;
            RenderSettings.sun = sun;
            RenderSettings.fog = false;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = EditorAssets.Hex("#BCD3F2");
            RenderSettings.ambientEquatorColor = EditorAssets.Hex("#B59E91");
            RenderSettings.ambientGroundColor = EditorAssets.Hex("#5A4846");
        }

        // ---------------------------------------------------------------- systems

        private static ResourceFlyer BuildFlyer(Transform parent, ResourceDefinition water, GameObject drop,
            ResourceDefinition basalt, GameObject chunk)
        {
            var flyer = new GameObject("ResourceFlyer").AddComponent<ResourceFlyer>();
            flyer.transform.SetParent(parent, false);

            var serialized = new SerializedObject(flyer);
            SerializedProperty list = serialized.FindProperty("prefabs");
            list.arraySize = 2;
            SetEntry(list.GetArrayElementAtIndex(0), water, drop, 10);
            SetEntry(list.GetArrayElementAtIndex(1), basalt, chunk, 24);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return flyer;
        }

        private static void SetEntry(SerializedProperty entry, ResourceDefinition resource, GameObject prefab,
            int prewarm)
        {
            entry.FindPropertyRelative("resource").objectReferenceValue = resource;
            entry.FindPropertyRelative("prefab").objectReferenceValue = prefab;
            entry.FindPropertyRelative("prewarm").intValue = prewarm;
        }

        private static FeedbackPlayer BuildFeedback(Transform parent, ArtSetup.Materials m)
        {
            var feedback = new GameObject("Feedback").AddComponent<FeedbackPlayer>();
            feedback.transform.SetParent(parent, false);

            var voices = new Object[6];
            for (int i = 0; i < voices.Length; i++)
            {
                var source = new GameObject($"Voice{i}").AddComponent<AudioSource>();
                source.transform.SetParent(feedback.transform, false);
                source.playOnAwake = false;
                source.spatialBlend = 0f;
                voices[i] = source;
            }

            ParticleSystem steam = Particles(feedback.transform, "Steam", m.Particle, new Color(1f, 0.98f, 0.95f, 0.75f),
                new Vector2(0.8f, 1.5f), new Vector2(0.35f, 0.9f), new Vector2(0.22f, 0.46f), -0.03f, 18f, 0.34f, 200);
            ParticleSystem splash = Particles(feedback.transform, "Splash", m.Particle, EditorAssets.Hex("#7BEBF0"),
                new Vector2(0.3f, 0.55f), new Vector2(1f, 2f), new Vector2(0.07f, 0.13f), 1.4f, 48f, 0.18f, 120);
            ParticleSystem dust = Particles(feedback.transform, "Dust", m.Particle, new Color(0.86f, 0.74f, 0.6f, 0.8f),
                new Vector2(0.45f, 0.9f), new Vector2(0.5f, 1.3f), new Vector2(0.14f, 0.32f), 0.25f, 70f, 0.7f, 150);
            ParticleSystem sparkle = Particles(feedback.transform, "Sparkle", m.Particle,
                EditorAssets.Hex("#FFE680"), new Vector2(0.35f, 0.8f), new Vector2(0.8f, 2.1f),
                new Vector2(0.06f, 0.12f), 0.6f, 55f, 0.25f, 150);

            EditorAssets.Assign(feedback, ("voices", voices),
                ("fillClip", ProceduralMedia.FillSound()), ("coolClip", ProceduralMedia.CoolSound()),
                ("pickupClip", ProceduralMedia.PickupSound()), ("deliverClip", ProceduralMedia.DeliverSound()),
                ("completeClip", ProceduralMedia.CompleteSound()),
                ("steam", steam), ("splash", splash), ("dust", dust), ("sparkle", sparkle));
            return feedback;
        }

        private static ParticleSystem Particles(Transform parent, string name, Material material, Color color,
            Vector2 lifetime, Vector2 speed, Vector2 size, float gravity, float angle, float radius, int maximum,
            float rate = 0f)
        {
            var item = new GameObject(name);
            item.transform.SetParent(parent, false);
            var system = item.AddComponent<ParticleSystem>();

            ParticleSystem.MainModule main = system.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime.x, lifetime.y);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y);
            main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
            main.startColor = color;
            main.gravityModifier = gravity;
            main.maxParticles = maximum;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = rate;

            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = angle;
            shape.radius = radius;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            ParticleSystem.ColorOverLifetimeModule fade = system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f),
                    new GradientAlphaKey(0.7f, 0.6f), new GradientAlphaKey(0f, 1f)
                });
            fade.color = gradient;

            ParticleSystem.SizeOverLifetimeModule grow = system.sizeOverLifetime;
            grow.enabled = true;
            grow.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.65f, 1f, 1.35f));

            var renderer = item.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return system;
        }

        private static IsometricCameraRig BuildCamera()
        {
            var item = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = item.AddComponent<Camera>();
            camera.fieldOfView = 30f;
            camera.nearClipPlane = 1f;
            camera.farClipPlane = 90f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = EditorAssets.Hex("#115E73");
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            item.AddComponent<AudioListener>();
            return item.AddComponent<IsometricCameraRig>();
        }

        // ---------------------------------------------------------------- player

        private sealed class PlayerParts
        {
            public Transform Root;
            public PlayerMovement Movement;
            public PlayerInventory Inventory;
            public BackpackVisual Backpack;
            public PlayerInteractor Interactor;
            public LavaCooler Cooler;
        }

        private static PlayerParts BuildPlayer(Parsed map, Art art, GameBalance balance, ResourceDefinition water,
            ResourceDefinition basalt, AnimatorController controller, IsometricCameraRig rig, ResourceFlyer flyer)
        {
            var root = new GameObject("Player");
            root.transform.position = map.Grid.CellToWorld(map.Start);

            var input = root.AddComponent<PlayerInputReader>();
            var inventory = root.AddComponent<PlayerInventory>();
            var movement = root.AddComponent<PlayerMovement>();
            var animatorDriver = root.AddComponent<PlayerAnimator>();
            var backpack = root.AddComponent<BackpackVisual>();
            var interactor = root.AddComponent<PlayerInteractor>();
            var cooler = root.AddComponent<LavaCooler>();

            var modelAsset = EditorAssets.Load<GameObject>(EditorAssets.RogueModel);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset, root.transform);
            model.name = "Model";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one * CharacterScale;
            foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
                renderer.sharedMaterial = art.Materials.Rogue;

            // The cape would hide the carried stack. The pack ships weapons as separate files, none are imported.
            Transform cape = model.transform.Find("Rogue_Cape");
            if (cape == null) throw new InvalidOperationException("Rogue_Cape not found in the character model.");
            cape.gameObject.SetActive(false);

            Animator animator = model.GetComponent<Animator>();
            if (animator == null) animator = model.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;

            Transform chest = Bone(model, "Rig_Medium/root/hips/spine/chest");
            Transform hips = Bone(model, "Rig_Medium/root/hips");

            // Back frame and stack. Built in world space while the model faces +Z, then parented to the bones.
            var anchor = new GameObject("BackpackAnchor").transform;
            anchor.position = chest.position + new Vector3(0f, -0.1f, -0.3f);
            var stack = Child(anchor, "Stack");
            Primitives.Box(anchor, "FrameBoard", new Vector3(0f, -0.1f, 0f), new Vector3(0.42f, 0.05f, 0.22f),
                art.Materials.WoodDark);
            foreach (float side in new[] { -0.22f, 0.22f })
            {
                Primitives.Box(anchor, "FrameStick", new Vector3(side, 0.13f, 0.06f), new Vector3(0.035f, 0.5f, 0.035f),
                    art.Materials.Wood);
            }

            var pieces = new Object[16];
            for (int i = 0; i < pieces.Length; i++)
            {
                int column = i % 2;
                int level = i / 2;
                var position = new Vector3(column == 0 ? -0.1f : 0.1f, -0.01f + level * 0.14f, -0.02f);
                GameObject piece = Primitives.Mesh(stack, $"Piece{i:00}", position, Vector3.one * 0.72f, art.Chunk,
                    art.Materials.Chunk);
                piece.transform.localRotation = Quaternion.Euler(i * 37f, i * 71f, i * 13f);
                piece.SetActive(false);
                pieces[i] = piece.transform;
            }

            anchor.SetParent(chest, true);

            // Water tank on the right hip: its blue column shows the fill level.
            var bucket = new GameObject("WaterTank").transform;
            bucket.position = hips.position + new Vector3(0.34f, -0.04f, -0.02f);
            Primitives.Cylinder(bucket, "Base", new Vector3(0f, -0.02f, 0f), 0.24f, 0.05f, art.Materials.WoodDark);
            Transform level0 = Child(bucket, "WaterLevel");
            Primitives.Cylinder(level0, "Water", new Vector3(0f, 0.13f, 0f), 0.18f, 0.26f, art.Materials.Drop);
            Primitives.Cylinder(bucket, "Lid", new Vector3(0f, 0.28f, 0f), 0.22f, 0.04f, art.Materials.WoodDark);
            foreach (float side in new[] { -0.1f, 0.1f })
            {
                Primitives.Box(bucket, "Strut", new Vector3(side, 0.13f, 0f), new Vector3(0.025f, 0.28f, 0.025f),
                    art.Materials.Wood);
            }

            level0.gameObject.SetActive(false);
            bucket.SetParent(hips, true);

            // Face the camera at the start.
            model.transform.localRotation = Quaternion.Euler(0f, 200f, 0f);

            var move = AssetDatabase.LoadAllAssetsAtPath(InputActionsPath).OfType<InputActionReference>()
                .FirstOrDefault(r => r.name == "Player/Move");
            if (move == null) throw new InvalidOperationException("Input action 'Player/Move' not found.");

            EditorAssets.Assign(input, ("moveAction", move));
            EditorAssets.Assign(inventory, ("balance", balance));
            EditorAssets.Assign(movement, ("balance", balance), ("grid", map.Grid), ("cameraRig", rig),
                ("model", model.transform));
            EditorAssets.Assign(animatorDriver, ("movement", movement), ("animator", animator));
            EditorAssets.Assign(backpack, ("inventory", inventory), ("movement", movement),
                ("stackedResource", basalt), ("waterResource", water), ("stackRoot", stack), ("pieces", pieces),
                ("waterLevel", level0));

            return new PlayerParts
            {
                Root = root.transform,
                Movement = movement,
                Inventory = inventory,
                Backpack = backpack,
                Interactor = interactor,
                Cooler = cooler
            };
        }

        private static Transform Bone(GameObject model, string path)
        {
            Transform bone = model.transform.Find(path);
            if (bone == null) throw new InvalidOperationException($"Bone not found: {path}");
            return bone;
        }

        // ---------------------------------------------------------------- interactables

        private static WaterSpring BuildSpring(Parsed map, Art art)
        {
            var root = new GameObject("WaterSpring");
            Vector3 centre = Vector3.zero;
            foreach (Vector2Int cell in map.Water) centre += map.Grid.CellToWorld(cell);
            centre /= map.Water.Count;
            root.transform.position = centre;

            ParticleSystem bubbles = Particles(root.transform, "Bubbles", art.Materials.Particle,
                new Color(0.85f, 1f, 1f, 0.9f), new Vector2(0.5f, 1f), new Vector2(0.25f, 0.6f),
                new Vector2(0.07f, 0.15f), -0.05f, 12f, 0.55f, 60, 14f);
            bubbles.transform.localPosition = new Vector3(0f, -0.04f, 0f);

            var spring = root.AddComponent<WaterSpring>();
            spring.Configure(map.Grid, map.Water.ToArray(), bubbles);
            return spring;
        }

        private static ConstructionSite BuildSite(Parsed map, Art art, BuildingDefinition definition,
            GameObject prefab, FeedbackPlayer feedback, IsometricCameraRig rig, out ConstructionDeliveryZone zone)
        {
            var root = new GameObject("WorkshopSite");
            root.transform.position = map.PlotCentre;
            var building = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform);
            building.transform.localPosition = Vector3.zero;

            Transform drop = Child(root.transform, "DropPoint");
            drop.localPosition = new Vector3(0f, 0.55f, 0f);

            var site = root.AddComponent<ConstructionSite>();
            EditorAssets.Assign(site, ("definition", definition), ("visual", building.GetComponent<BuildingVisual>()),
                ("feedback", feedback), ("dropPoint", drop));

            var label = new GameObject("ProgressLabel").AddComponent<TextMeshPro>();
            label.transform.SetParent(root.transform, false);
            label.transform.localPosition = new Vector3(0f, 1.75f, 0f);
            label.rectTransform.sizeDelta = new Vector2(3f, 1f);
            label.font = TMP_Settings.defaultFontAsset;
            label.text = "0/16";
            label.fontSize = 5.5f;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.color = EditorAssets.Hex("#FFF4DC");
            label.fontSharedMaterial = ArtSetup.OutlinedText(label.font);

            // The label component lives on the site so it can hide the text object when finished.
            var worldLabel = label.gameObject.AddComponent<SiteWorldLabel>();
            EditorAssets.Assign(worldLabel, ("site", site), ("label", label),
                ("viewCamera", rig.GetComponent<Camera>()));

            var zoneObject = new GameObject("DeliverySquare");
            zoneObject.transform.position = map.Grid.CellToWorld(map.Delivery);
            Transform square = Child(zoneObject.transform, "Marker");
            for (int side = 0; side < 4; side++)
            {
                Transform edge = Child(square, $"Edge{side}");
                edge.localRotation = Quaternion.Euler(0f, side * 90f, 0f);
                foreach (float offset in new[] { -0.28f, 0.28f })
                {
                    GameObject dash = Primitives.Box(edge, "Dash", new Vector3(offset, 0.025f, 0.43f),
                        new Vector3(0.3f, 0.03f, 0.08f), art.Materials.Marker);
                    Primitives.NoShadows(dash, false);
                }
            }

            GameObject hint = Primitives.Mesh(square, "Icon", new Vector3(0f, 0.04f, 0f), new Vector3(1.2f, 0.2f, 1.2f),
                art.Chunk, art.Materials.Marker);
            Primitives.NoShadows(hint, false);

            zone = zoneObject.AddComponent<ConstructionDeliveryZone>();
            zone.Configure(site, square);
            return site;
        }

        private static Transform BuildTargetMarker(ArtSetup.Materials m)
        {
            var root = new GameObject("PourTargetMarker");
            for (int side = 0; side < 4; side++)
            {
                Transform edge = Child(root.transform, $"Edge{side}");
                edge.localRotation = Quaternion.Euler(0f, side * 90f, 0f);
                GameObject bar = Primitives.Box(edge, "Bar", new Vector3(0f, 0f, 0.46f), new Vector3(0.98f, 0.035f, 0.06f),
                    m.Marker);
                Primitives.NoShadows(bar, false);
            }

            root.SetActive(false);
            return root.transform;
        }

        // ---------------------------------------------------------------- checks

        /// <summary>
        /// Every object reference on a game component (and in the game's data assets) must be filled.
        /// Tiles and the grid are skipped: land tiles have no lava visual and sea cells have no tile.
        /// </summary>
        public static List<string> FindMissingReferences(Scene scene)
        {
            var targets = new List<Object>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                targets.AddRange(root.GetComponentsInChildren<MonoBehaviour>(true)
                    .Where(c => c.GetType().Namespace != null && c.GetType().Namespace.StartsWith("LavaGarden"))
                    .Where(c => !(c is Tile) && !(c is IslandGrid)));
            }

            targets.AddRange(AssetDatabase.FindAssets("t:ScriptableObject", new[] { EditorAssets.Data })
                .Select(guid => AssetDatabase.LoadAssetAtPath<ScriptableObject>(AssetDatabase.GUIDToAssetPath(guid))));

            var missing = new List<string>();
            foreach (Object target in targets)
            {
                SerializedProperty property = new SerializedObject(target).GetIterator();
                while (property.Next(true))
                {
                    if (property.propertyType != SerializedPropertyType.ObjectReference) continue;
                    if (property.name.StartsWith("m_")) continue;
                    if (property.objectReferenceValue == null)
                        missing.Add($"{target.name}/{target.GetType().Name}.{property.propertyPath}");
                }
            }

            return missing;
        }

        // ---------------------------------------------------------------- misc

        private static void AddToBuildSettings()
        {
            // Island first; other scenes stay in the list but are left out of the build.
            var scenes = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(ScenePath, true) };
            scenes.AddRange(EditorBuildSettings.scenes.Where(s => s.path != ScenePath)
                .Select(s => new EditorBuildSettingsScene(s.path, false)));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static Transform Child(Transform parent, string name)
        {
            var item = new GameObject(name).transform;
            item.SetParent(parent, false);
            return item;
        }

        private static float Between(Random random, float min, float max)
        {
            return min + (float)random.NextDouble() * (max - min);
        }
    }
}
