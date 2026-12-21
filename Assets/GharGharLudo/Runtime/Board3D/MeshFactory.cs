using System.Collections.Generic;
using UnityEngine;

namespace GharGharLudo
{
    /// <summary>Simple meshes built in code: frustums for clothing, prisms for the home triangles, and the die.</summary>
    public static class MeshFactory
    {
        sealed class Builder
        {
            public readonly List<Vector3> V = new List<Vector3>();
            public readonly List<Vector2> Uv = new List<Vector2>();
            public readonly List<int> T = new List<int>();

            /// <summary>Adds a triangle wound so that it faces <paramref name="outward"/> (Unity: clockwise seen from the front).</summary>
            public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 outward, Vector2 ua = default, Vector2 ub = default, Vector2 uc = default)
            {
                var n = Cross(b - a, c - a);
                if (Dot(n, outward) < 0) { var t = b; b = c; c = t; var tu = ub; ub = uc; uc = tu; }
                int i = V.Count;
                V.Add(a); V.Add(b); V.Add(c);
                Uv.Add(ua); Uv.Add(ub); Uv.Add(uc);
                T.Add(i); T.Add(i + 1); T.Add(i + 2);
            }

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward)
            {
                Tri(a, b, c, outward);
                Tri(a, c, d, outward);
            }

            public Mesh Build(string name)
            {
                var m = new Mesh { name = name };
                m.SetVertices(V);
                m.SetUVs(0, Uv);
                m.SetTriangles(T, 0);
                m.RecalculateNormals();
                m.RecalculateBounds();
                return m;
            }
        }

        static Vector3 Cross(Vector3 a, Vector3 b) => new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;

        /// <summary>A capped cone frustum standing on y = 0, height h, bottom radius r0, top radius r1. Flat-shaded facets.</summary>
        public static Mesh Frustum(float r0, float r1, float h, int segments = 18)
        {
            var b = new Builder();
            var bottom = new Vector3(0, 0, 0);
            var top = new Vector3(0, h, 0);
            for (int i = 0; i < segments; i++)
            {
                float a0 = i * Mathf.PI * 2f / segments, a1 = (i + 1) * Mathf.PI * 2f / segments;
                var d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0));
                var d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                var p0 = d0 * r0; var p1 = d1 * r0;
                var q0 = d0 * r1 + top; var q1 = d1 * r1 + top;
                var mid = (d0 + d1) * 0.5f;
                b.Quad(p0, p1, q1, q0, mid);
                b.Tri(bottom, p0, p1, Vector3.down);
                b.Tri(top, q0, q1, Vector3.up);
            }
            return b.Build("Frustum");
        }

        /// <summary>A raised triangle (prism) from three points on y = 0 up to height h.</summary>
        public static Mesh Prism(Vector3 a, Vector3 bPt, Vector3 c, float h)
        {
            var b = new Builder();
            var up = new Vector3(0, h, 0);
            var centre = (a + bPt + c) / 3f;
            b.Tri(a + up, bPt + up, c + up, Vector3.up);
            b.Tri(a, bPt, c, Vector3.down);
            Side(b, a, bPt, up, centre);
            Side(b, bPt, c, up, centre);
            Side(b, c, a, up, centre);
            return b.Build("Prism");
        }

        static void Side(Builder b, Vector3 p, Vector3 q, Vector3 up, Vector3 centre)
        {
            var mid = (p + q) * 0.5f;
            b.Quad(p, q, q + up, p + up, mid - centre);
        }

        /// <summary>
        /// A unit die (edge 1) whose faces sample a 3 x 2 atlas: value v uses tile ((v-1) % 3, (v-1) / 3).
        /// Face values: +Y 1, -Y 6, +Z 2, -Z 5, +X 3, -X 4 (opposite faces add to 7).
        /// </summary>
        public static Mesh Die()
        {
            var b = new Builder();
            AddDieFace(b, Vector3.up, Vector3.forward, 1);
            AddDieFace(b, Vector3.down, Vector3.forward, 6);
            AddDieFace(b, Vector3.forward, Vector3.up, 2);
            AddDieFace(b, Vector3.back, Vector3.up, 5);
            AddDieFace(b, Vector3.right, Vector3.up, 3);
            AddDieFace(b, Vector3.left, Vector3.up, 4);
            return b.Build("Die");
        }

        public static Vector3 DieFaceNormal(int value)
        {
            switch (value)
            {
                case 1: return Vector3.up;
                case 6: return Vector3.down;
                case 2: return Vector3.forward;
                case 5: return Vector3.back;
                case 3: return Vector3.right;
                default: return Vector3.left;
            }
        }

        static void AddDieFace(Builder b, Vector3 n, Vector3 u, int value)
        {
            var v = Cross(n, u); // so that Cross(u, v) = n
            var c = n * 0.5f;
            float tx = ((value - 1) % 3) / 3f, ty = ((value - 1) / 3) / 2f;
            Vector2 Uv(float su, float sv) => new Vector2(tx + (su * 0.5f + 0.5f) / 3f, ty + (sv * 0.5f + 0.5f) / 2f);
            var p00 = c - u * 0.5f - v * 0.5f;
            var p01 = c - u * 0.5f + v * 0.5f;
            var p11 = c + u * 0.5f + v * 0.5f;
            var p10 = c + u * 0.5f - v * 0.5f;
            b.Tri(p00, p11, p01, n, Uv(-1, -1), Uv(1, 1), Uv(-1, 1));
            b.Tri(p00, p10, p11, n, Uv(-1, -1), Uv(1, -1), Uv(1, 1));
        }

        /// <summary>A flat square on y = 0 with UVs 0..1 (u along +x, v along +z).</summary>
        public static Mesh Plane(float size)
        {
            var b = new Builder();
            float h = size * 0.5f;
            var p00 = new Vector3(-h, 0, -h); var p10 = new Vector3(h, 0, -h); var p11 = new Vector3(h, 0, h); var p01 = new Vector3(-h, 0, h);
            b.Tri(p00, p11, p10, Vector3.up, new Vector2(0, 0), new Vector2(1, 1), new Vector2(1, 0));
            b.Tri(p00, p01, p11, Vector3.up, new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1));
            return b.Build("Plane");
        }
    }
}
