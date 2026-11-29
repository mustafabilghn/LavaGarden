using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace LavaGarden.EditorTools
{
    /// <summary>Import settings for the KayKit files, URP materials and the character animator.</summary>
    internal static class ArtSetup
    {
        public sealed class Materials
        {
            public Material Grass, Soil, Basalt, BasaltDark, LavaRock, Lava, Water, Sea;
            public Material Wood, WoodDark, Stone, Roof, Cream, WindowGlow;
            public Material Forest, ForestBasalt, Rogue, Chunk, Drop, Marker, Particle;
        }

        // ---------------------------------------------------------------- imports

        public static void ConfigureImports()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { EditorAssets.ForestModels }))
            {
                ConfigureModel(AssetDatabase.GUIDToAssetPath(guid), importer =>
                {
                    importer.animationType = ModelImporterAnimationType.None;
                    importer.importAnimation = false;
                });
            }

            ConfigureModel(EditorAssets.RogueModel, importer =>
            {
                importer.animationType = ModelImporterAnimationType.Generic;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.importAnimation = false;
            });

            ConfigureClip(EditorAssets.GeneralAnimations, "Idle_A");
            ConfigureClip(EditorAssets.MovementAnimations, "Walking_A");

            ConfigureTexture(EditorAssets.ForestTexture, 256);
            ConfigureTexture(EditorAssets.RogueTexture, 512);
        }

        private static void ConfigureModel(string path, System.Action<ModelImporter> configure)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importBlendShapes = false;
            importer.isReadable = false;
            configure(importer);
            importer.SaveAndReimport();
        }

        /// <summary>Imports exactly one looping clip from an animation file.</summary>
        private static void ConfigureClip(string path, string clipName)
        {
            ConfigureModel(path, importer =>
            {
                importer.animationType = ModelImporterAnimationType.Generic;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.importAnimation = true;
                ModelImporterClipAnimation clip = importer.defaultClipAnimations.First(c => c.name == clipName);
                clip.loopTime = true;
                clip.loopPose = false;
                importer.clipAnimations = new[] { clip };
            });
        }

        private static void ConfigureTexture(string path, int maxSize)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.maxTextureSize = maxSize;
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        // ---------------------------------------------------------------- materials

        public static Materials CreateMaterials(Sprite softDot)
        {
            var forest = EditorAssets.Load<Texture2D>(EditorAssets.ForestTexture);
            var rogue = EditorAssets.Load<Texture2D>(EditorAssets.RogueTexture);

            var m = new Materials
            {
                Grass = Lit("Grass", "#6CC24A"),
                Soil = Lit("Soil", "#8A5A3C"),
                Basalt = Lit("Basalt", "#4A424F"),
                BasaltDark = Lit("BasaltDark", "#2B2730"),
                LavaRock = Lit("LavaRock", "#5E1612"),
                Wood = Lit("Wood", "#B9784A"),
                WoodDark = Lit("WoodDark", "#7A4A2E"),
                Stone = Lit("Stone", "#6B6570"),
                Roof = Lit("Roof", "#B0492F"),
                Cream = Lit("Cream", "#FFF4DC"),
                Forest = Lit("ForestAtlas", "#FFFFFF", forest),
                // The rocks only use the grey part of the atlas, so tinting it gives basalt.
                ForestBasalt = Lit("ForestAtlasBasalt", "#6A5E72", forest),
                Rogue = Lit("Rogue", "#FFFFFF", rogue),
                Chunk = Lit("BasaltChunk", "#8C8199"),
                WindowGlow = Unlit("WindowGlow", "#FFD27A"),
                Drop = Unlit("WaterDrop", "#5FE0E4"),
                Marker = Unlit("TargetMarker", "#FFF4DC"),
                Particle = Particle("Particle", softDot.texture)
            };

            m.Lava = Custom("Lava", "LavaGarden/Lava");
            m.Water = Custom("SpringWater", "LavaGarden/Water");
            m.Sea = Custom("Sea", "LavaGarden/Water");
            m.Sea.SetColor("_DeepColor", EditorAssets.Hex("#115E73"));
            m.Sea.SetColor("_ShallowColor", EditorAssets.Hex("#1B8FA6"));
            m.Sea.SetFloat("_Scale", 0.8f);
            m.Sea.SetFloat("_Speed", 0.16f);
            m.Sea.SetFloat("_Foam", 0.35f);
            m.Sea.SetFloat("_Wave", 0.04f);
            EditorUtility.SetDirty(m.Sea);
            return m;
        }

        private static Material GetOrCreate(string name, string shaderName)
        {
            Shader shader = Shader.Find(shaderName);
            if (shader == null) throw new System.InvalidOperationException($"Shader not found: {shaderName}");

            string path = $"{EditorAssets.Materials}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            else
            {
                material.shader = shader;
            }

            return material;
        }

        private static Material Custom(string name, string shader)
        {
            Material material = GetOrCreate(name, shader);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material Lit(string name, string hex, Texture texture = null)
        {
            Material material = GetOrCreate(name, "Universal Render Pipeline/Simple Lit");
            material.SetColor("_BaseColor", EditorAssets.Hex(hex));
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_SpecColor", Color.black);
            material.SetFloat("_Smoothness", 0f);
            material.SetFloat("_SpecularHighlights", 0f);
            material.DisableKeyword("_SPECULAR_COLOR");
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material Unlit(string name, string hex)
        {
            Material material = GetOrCreate(name, "Universal Render Pipeline/Unlit");
            material.SetColor("_BaseColor", EditorAssets.Hex(hex));
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material Particle(string name, Texture texture)
        {
            Material material = GetOrCreate(name, "Universal Render Pipeline/Particles/Unlit");
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetShaderPassEnabled("DepthOnly", false);
            material.SetShaderPassEnabled("SHADOWCASTER", false);
            material.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>A saved TextMesh Pro material preset with a dark outline, for labels over the 3D scene.</summary>
        public static Material OutlinedText(TMPro.TMP_FontAsset font)
        {
            string path = $"{EditorAssets.Materials}/TextOutlined.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(font.material);
                AssetDatabase.CreateAsset(material, path);
            }
            else
            {
                material.CopyPropertiesFromMaterial(font.material);
            }

            material.EnableKeyword("OUTLINE_ON");
            material.SetFloat(TMPro.ShaderUtilities.ID_OutlineWidth, 0.22f);
            material.SetColor(TMPro.ShaderUtilities.ID_OutlineColor, EditorAssets.Hex("#4A2E23"));
            material.SetFloat(TMPro.ShaderUtilities.ID_FaceDilate, 0.1f);
            EditorUtility.SetDirty(material);
            return material;
        }

        // ---------------------------------------------------------------- animation

        public static AnimatorController CreateAnimator()
        {
            string path = $"{EditorAssets.Animations}/Player.controller";
            AnimationClip idle = Clip(EditorAssets.GeneralAnimations, "Idle_A");
            AnimationClip walk = Clip(EditorAssets.MovementAnimations, "Walking_A");

            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (existing != null) AssetDatabase.DeleteAsset(path);

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter(new AnimatorControllerParameter
            {
                name = "WalkRate",
                type = AnimatorControllerParameterType.Float,
                defaultFloat = 1f
            });

            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            AnimatorState idleState = machine.AddState("Idle");
            idleState.motion = idle;
            AnimatorState walkState = machine.AddState("Walk");
            walkState.motion = walk;
            walkState.speedParameterActive = true;
            walkState.speedParameter = "WalkRate";
            machine.defaultState = idleState;

            Link(idleState, walkState, AnimatorConditionMode.Greater, 0.12f);
            Link(walkState, idleState, AnimatorConditionMode.Less, 0.08f);
            return controller;
        }

        private static void Link(AnimatorState from, AnimatorState to, AnimatorConditionMode mode, float threshold)
        {
            AnimatorStateTransition transition = from.AddTransition(to);
            transition.hasExitTime = false;
            transition.duration = 0.12f;
            transition.AddCondition(mode, threshold, "Speed");
        }

        private static AnimationClip Clip(string path, string name)
        {
            AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                .FirstOrDefault(c => c.name == name);
            if (clip == null) throw new System.InvalidOperationException($"Clip {name} not found in {path}");
            return clip;
        }
    }
}
