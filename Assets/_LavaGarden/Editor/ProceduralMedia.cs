using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace LavaGarden.EditorTools
{
    /// <summary>Generates the placeholder icons and sound effects as ordinary project files.</summary>
    internal static class ProceduralMedia
    {
        // ---------------------------------------------------------------- sprites

        public static Sprite RoundedPanel()
        {
            const float radius = 22f;
            return Sprite("ui_panel", 64, p => Mask(RoundedBox(p - new Vector2(32f, 32f), 31f, radius)),
                _ => Color.white, new Vector4(24, 24, 24, 24));
        }

        /// <summary>Plain square for filled bars: a filled image ignores 9-slicing.</summary>
        public static Sprite Square()
        {
            return Sprite("ui_square", 16, _ => 1f, _ => Color.white);
        }

        public static Sprite Circle()
        {
            return Sprite("ui_circle", 128, p => Mask((p - new Vector2(64f, 64f)).magnitude - 62f), _ => Color.white);
        }

        public static Sprite SoftDot()
        {
            return Sprite("fx_soft_dot", 64,
                p => Mathf.SmoothStep(0f, 1f, 1f - Mathf.Clamp01(((p - new Vector2(32f, 32f)).magnitude - 8f) / 23f)),
                _ => Color.white);
        }

        public static Sprite WaterIcon()
        {
            var centre = new Vector2(64f, 48f);
            var tip = new Vector2(64f, 120f);
            var left = new Vector2(31f, 66f);
            var right = new Vector2(97f, 66f);
            Color body = EditorAssets.Hex("#23B4BC");
            Color shine = EditorAssets.Hex("#CFF7F2");
            return Sprite("icon_water", 128,
                p => Mathf.Max(Mask((p - centre).magnitude - 37f), InTriangle(p, tip, right, left) ? 1f : 0f),
                p => (p - new Vector2(48f, 46f)).magnitude < 10f ? shine : body);
        }

        public static Sprite BasaltIcon()
        {
            var shape = new[]
            {
                new Vector2(20, 30), new Vector2(52, 12), new Vector2(102, 24), new Vector2(116, 66),
                new Vector2(84, 108), new Vector2(40, 102), new Vector2(10, 66)
            };
            var facet = new[]
            {
                new Vector2(40, 102), new Vector2(84, 108), new Vector2(76, 66), new Vector2(34, 62)
            };
            Color dark = EditorAssets.Hex("#4A424F");
            Color light = EditorAssets.Hex("#7C7385");
            return Sprite("icon_basalt", 128, p => InPolygon(p, shape) ? 1f : 0f,
                p => InPolygon(p, facet) ? light : dark);
        }

        public static Sprite WorkshopIcon()
        {
            var roof = new[] { new Vector2(8, 66), new Vector2(64, 116), new Vector2(120, 66) };
            var walls = new[] { new Vector2(24, 12), new Vector2(104, 12), new Vector2(104, 66), new Vector2(24, 66) };
            var door = new[] { new Vector2(50, 12), new Vector2(78, 12), new Vector2(78, 48), new Vector2(50, 48) };
            Color roofColor = EditorAssets.Hex("#B0492F");
            Color wood = EditorAssets.Hex("#B9784A");
            Color doorColor = EditorAssets.Hex("#4A2E23");
            return Sprite("icon_workshop", 128, p => InPolygon(p, roof) || InPolygon(p, walls) ? 1f : 0f,
                p => InPolygon(p, door) ? doorColor : InPolygon(p, roof) ? roofColor : wood);
        }

        private static Sprite Sprite(string name, int size, Func<Vector2, float> alpha, Func<Vector2, Color> color,
            Vector4 border = default)
        {
            string path = $"{EditorAssets.Textures}/{name}.png";
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // 3 x 3 samples per pixel for smooth edges.
                    float a = 0f;
                    for (int sy = 0; sy < 3; sy++)
                    {
                        for (int sx = 0; sx < 3; sx++)
                            a += Mathf.Clamp01(alpha(new Vector2(x + (sx + 0.5f) / 3f, y + (sy + 0.5f) / 3f)));
                    }

                    Color c = color(new Vector2(x + 0.5f, y + 0.5f));
                    c.a = a / 9f;
                    pixels[y * size + x] = c;
                }
            }

            texture.SetPixels(pixels);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = border;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return EditorAssets.Load<Sprite>(path);
        }

        private static float Mask(float signedDistance) => signedDistance <= 0f ? 1f : 0f;

        private static float RoundedBox(Vector2 p, float half, float radius)
        {
            var q = new Vector2(Mathf.Abs(p.x) - half + radius, Mathf.Abs(p.y) - half + radius);
            var outside = new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f));
            return outside.magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;
        }

        private static bool InTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            return InPolygon(p, new[] { a, b, c });
        }

        private static bool InPolygon(Vector2 p, Vector2[] polygon)
        {
            bool inside = false;
            for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
            {
                Vector2 a = polygon[i];
                Vector2 b = polygon[j];
                if (a.y > p.y != b.y > p.y && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x) inside = !inside;
            }

            return inside;
        }

        // ---------------------------------------------------------------- audio

        private const int Rate = 22050;

        public static AudioClip FillSound()
        {
            float phase = 0f;
            return Wave("sfx_water_fill", 0.13f, (t, u) =>
            {
                phase += Mathf.Lerp(420f, 880f, u) / Rate;
                return Mathf.Sin(phase * Mathf.PI * 2f) * Mathf.Sin(u * Mathf.PI) * 0.5f;
            });
        }

        public static AudioClip CoolSound()
        {
            var random = new System.Random(11);
            float previous = 0f;
            float smooth = 0f;
            return Wave("sfx_lava_hiss", 0.8f, (t, u) =>
            {
                float noise = (float)random.NextDouble() * 2f - 1f;
                float high = noise - previous;
                previous = noise;
                smooth = Mathf.Lerp(smooth, high, 0.55f);
                float envelope = Mathf.Clamp01(u / 0.04f) * Mathf.Pow(1f - u, 2.2f);
                return smooth * envelope * 0.65f;
            });
        }

        public static AudioClip PickupSound()
        {
            return Wave("sfx_pickup", 0.11f, (t, u) =>
            {
                float f = u < 0.4f ? 660f : 990f;
                float tone = Mathf.Sin(t * f * Mathf.PI * 2f) + 0.3f * Mathf.Sin(t * f * 2f * Mathf.PI * 2f);
                return tone * Mathf.Clamp01(u / 0.05f) * (1f - u) * 0.42f;
            });
        }

        public static AudioClip DeliverSound()
        {
            var random = new System.Random(5);
            float phase = 0f;
            return Wave("sfx_deliver", 0.15f, (t, u) =>
            {
                phase += Mathf.Lerp(330f, 150f, u) / Rate;
                float click = u < 0.08f ? ((float)random.NextDouble() * 2f - 1f) * 0.4f : 0f;
                return (Mathf.Sin(phase * Mathf.PI * 2f) * 0.6f + click) * Mathf.Pow(1f - u, 1.6f);
            });
        }

        public static AudioClip CompleteSound()
        {
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
            return Wave("sfx_complete", 0.85f, (t, u) =>
            {
                float sum = 0f;
                for (int i = 0; i < notes.Length; i++)
                {
                    float local = t - i * 0.11f;
                    if (local < 0f) continue;
                    float envelope = Mathf.Clamp01(local / 0.01f) * Mathf.Exp(-local * 5.5f);
                    sum += Mathf.Sin(local * notes[i] * Mathf.PI * 2f) * envelope;
                }

                return sum * 0.32f * Mathf.Clamp01((1f - u) / 0.1f);
            });
        }

        private static AudioClip Wave(string name, float seconds, Func<float, float, float> sample)
        {
            string path = $"{EditorAssets.Audio}/{name}.wav";
            int count = Mathf.CeilToInt(seconds * Rate);

            using (var stream = new FileStream(path, FileMode.Create))
            using (var writer = new BinaryWriter(stream))
            {
                writer.Write(new[] { 'R', 'I', 'F', 'F' });
                writer.Write(36 + count * 2);
                writer.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
                writer.Write(16);
                writer.Write((short)1);
                writer.Write((short)1);
                writer.Write(Rate);
                writer.Write(Rate * 2);
                writer.Write((short)2);
                writer.Write((short)16);
                writer.Write(new[] { 'd', 'a', 't', 'a' });
                writer.Write(count * 2);
                for (int i = 0; i < count; i++)
                {
                    float value = Mathf.Clamp(sample(i / (float)Rate, i / (float)count), -1f, 1f);
                    writer.Write((short)(value * short.MaxValue));
                }
            }

            AssetDatabase.ImportAsset(path);
            var importer = (AudioImporter)AssetImporter.GetAtPath(path);
            importer.forceToMono = true;
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 0.6f;
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
            return EditorAssets.Load<AudioClip>(path);
        }
    }
}
