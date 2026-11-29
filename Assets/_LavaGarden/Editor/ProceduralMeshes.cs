using System.Collections.Generic;
using UnityEngine;

namespace LavaGarden.EditorTools
{
    /// <summary>Flat-shaded low-poly meshes for the things no asset pack covers.</summary>
    internal static class ProceduralMeshes
    {
        public const float TileBottom = -0.6f;
        public const float LavaHeight = -0.08f;

        private sealed class Builder
        {
            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<List<int>> submeshes = new List<List<int>>();

            public Builder(int submeshCount)
            {
                for (int i = 0; i < submeshCount; i++) submeshes.Add(new List<int>());
            }

            // Corners clockwise as seen from the front.
            public void Triangle(int submesh, Vector3 a, Vector3 b, Vector3 c)
            {
                int start = vertices.Count;
                vertices.Add(a);
                vertices.Add(b);
                vertices.Add(c);
                submeshes[submesh].Add(start);
                submeshes[submesh].Add(start + 1);
                submeshes[submesh].Add(start + 2);
            }

            public void Quad(int submesh, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                Triangle(submesh, a, b, c);
                Triangle(submesh, a, c, d);
            }

            public Mesh Build()
            {
                var mesh = new Mesh();
                mesh.SetVertices(vertices);
                mesh.subMeshCount = submeshes.Count;
                for (int i = 0; i < submeshes.Count; i++) mesh.SetTriangles(submeshes[i], i);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                return mesh;
            }
        }

        private static void Sides(Builder builder, int submesh, float half, float top)
        {
            var nw = new Vector3(-half, top, half);
            var ne = new Vector3(half, top, half);
            var se = new Vector3(half, top, -half);
            var sw = new Vector3(-half, top, -half);
            Vector3 drop = Vector3.up * (TileBottom - top);

            builder.Quad(submesh, sw, se, se + drop, sw + drop);
            builder.Quad(submesh, se, ne, ne + drop, se + drop);
            builder.Quad(submesh, ne, nw, nw + drop, ne + drop);
            builder.Quad(submesh, nw, sw, sw + drop, nw + drop);
        }

        /// <summary>Square tile with a softened top edge. Submesh 0: top, submesh 1: sides.</summary>
        public static Mesh GroundTile()
        {
            var builder = new Builder(2);
            const float half = 0.5f;
            const float inner = 0.455f;
            const float rim = -0.045f;

            var a = new Vector3(-inner, 0f, inner);
            var b = new Vector3(inner, 0f, inner);
            var c = new Vector3(inner, 0f, -inner);
            var d = new Vector3(-inner, 0f, -inner);
            var e = new Vector3(-half, rim, half);
            var f = new Vector3(half, rim, half);
            var g = new Vector3(half, rim, -half);
            var h = new Vector3(-half, rim, -half);

            builder.Quad(0, a, b, c, d);
            builder.Quad(0, e, f, b, a);
            builder.Quad(0, b, f, g, c);
            builder.Quad(0, d, c, g, h);
            builder.Quad(0, e, a, d, h);
            Sides(builder, 1, half, rim);
            return builder.Build();
        }

        /// <summary>Cracked, faceted rock top. Submesh 0: top, submesh 1: sides.</summary>
        public static Mesh BasaltTile(int seed)
        {
            var random = new System.Random(seed);
            var builder = new Builder(2);
            const int cells = 3;
            const float half = 0.5f;
            const float rim = -0.055f;
            var points = new Vector3[cells + 1, cells + 1];

            for (int z = 0; z <= cells; z++)
            {
                for (int x = 0; x <= cells; x++)
                {
                    bool edge = x == 0 || z == 0 || x == cells || z == cells;
                    float px = -half + x / (float)cells;
                    float pz = -half + z / (float)cells;
                    float py = rim;
                    if (!edge)
                    {
                        px += Range(random, -0.09f, 0.09f);
                        pz += Range(random, -0.09f, 0.09f);
                        py = Range(random, -0.025f, 0.035f);
                    }

                    points[x, z] = new Vector3(px, py, pz);
                }
            }

            for (int z = 0; z < cells; z++)
            {
                for (int x = 0; x < cells; x++)
                {
                    Vector3 sw = points[x, z];
                    Vector3 se = points[x + 1, z];
                    Vector3 nw = points[x, z + 1];
                    Vector3 ne = points[x + 1, z + 1];
                    if (random.Next(2) == 0)
                    {
                        builder.Triangle(0, sw, nw, ne);
                        builder.Triangle(0, sw, ne, se);
                    }
                    else
                    {
                        builder.Triangle(0, sw, nw, se);
                        builder.Triangle(0, nw, ne, se);
                    }
                }
            }

            Sides(builder, 1, half, rim);
            return builder.Build();
        }

        /// <summary>Subdivided lava surface (the shader ripples it). Submesh 0: surface, submesh 1: sides.</summary>
        public static Mesh LavaTile()
        {
            var builder = new Builder(2);
            const int cells = 4;
            const float half = 0.5f;

            for (int z = 0; z < cells; z++)
            {
                for (int x = 0; x < cells; x++)
                {
                    float x0 = -half + x / (float)cells;
                    float x1 = -half + (x + 1) / (float)cells;
                    float z0 = -half + z / (float)cells;
                    float z1 = -half + (z + 1) / (float)cells;
                    builder.Quad(0, new Vector3(x0, LavaHeight, z1), new Vector3(x1, LavaHeight, z1),
                        new Vector3(x1, LavaHeight, z0), new Vector3(x0, LavaHeight, z0));
                }
            }

            Sides(builder, 1, half, LavaHeight - 0.02f);
            return builder.Build();
        }

        /// <summary>Flat subdivided square facing up, centred on the origin.</summary>
        public static Mesh Grid(float size, int cells)
        {
            var builder = new Builder(1);
            float step = size / cells;
            float half = size * 0.5f;

            for (int z = 0; z < cells; z++)
            {
                for (int x = 0; x < cells; x++)
                {
                    float x0 = -half + x * step;
                    float z0 = -half + z * step;
                    builder.Quad(0, new Vector3(x0, 0f, z0 + step), new Vector3(x0 + step, 0f, z0 + step),
                        new Vector3(x0 + step, 0f, z0), new Vector3(x0, 0f, z0));
                }
            }

            return builder.Build();
        }

        /// <summary>A lumpy icosahedron used for loose basalt pieces.</summary>
        public static Mesh Chunk(int seed, float radius, float roughness)
        {
            var random = new System.Random(seed);
            float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
            var points = new[]
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1)
            };

            for (int i = 0; i < points.Length; i++)
            {
                points[i] = points[i].normalized * (radius * (1f + Range(random, -roughness, roughness)));
            }

            int[] faces =
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1
            };

            var builder = new Builder(1);
            for (int i = 0; i < faces.Length; i += 3)
            {
                builder.Triangle(0, points[faces[i]], points[faces[i + 1]], points[faces[i + 2]]);
            }

            return builder.Build();
        }

        /// <summary>Gable roof with the ridge along X. Submesh 0: slopes, submesh 1: gable ends.</summary>
        public static Mesh GableRoof(float length, float depth, float rise)
        {
            var builder = new Builder(2);
            float x = length * 0.5f;
            float z = depth * 0.5f;

            var frontLeft = new Vector3(-x, 0f, -z);
            var frontRight = new Vector3(x, 0f, -z);
            var backLeft = new Vector3(-x, 0f, z);
            var backRight = new Vector3(x, 0f, z);
            var ridgeLeft = new Vector3(-x, rise, 0f);
            var ridgeRight = new Vector3(x, rise, 0f);

            builder.Quad(0, ridgeLeft, ridgeRight, frontRight, frontLeft);
            builder.Quad(0, ridgeRight, ridgeLeft, backLeft, backRight);
            builder.Triangle(1, ridgeLeft, frontLeft, backLeft);
            builder.Triangle(1, ridgeRight, backRight, frontRight);
            // Underside, visible from low angles.
            builder.Quad(0, frontLeft, frontRight, backRight, backLeft);
            return builder.Build();
        }

        private static float Range(System.Random random, float min, float max)
        {
            return min + (float)random.NextDouble() * (max - min);
        }
    }
}
