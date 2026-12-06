using System.Collections.Generic;
using UnityEngine;

namespace NTO.Radiation
{
    public static class ProceduralMeshes
    {
        public const float DosimeterRadius = 0.4f;

        sealed class Builder
        {
            readonly List<Vector3> v = new List<Vector3>();
            readonly List<Vector3> n = new List<Vector3>();
            readonly List<Vector2> uv = new List<Vector2>();
            readonly List<int> t = new List<int>();

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
                int i = v.Count;
                v.Add(a); v.Add(b); v.Add(c); v.Add(d);
                n.Add(normal); n.Add(normal); n.Add(normal); n.Add(normal);
                uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(0, 1)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(1, 0));
                t.Add(i); t.Add(i + 1); t.Add(i + 2);
                t.Add(i); t.Add(i + 2); t.Add(i + 3);
            }

            public void Tri(Vector3 a, Vector3 b, Vector3 c)
            {
                Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
                int i = v.Count;
                v.Add(a); v.Add(b); v.Add(c);
                n.Add(normal); n.Add(normal); n.Add(normal);
                uv.Add(Vector2.zero); uv.Add(Vector2.up); uv.Add(Vector2.one);
                t.Add(i); t.Add(i + 1); t.Add(i + 2);
            }

            public void BoxFaces(Vector3 center, Vector3 size, Quaternion rot)
            {
                Vector3 h = size * 0.5f;
                Vector3 P(float x, float y, float z) => center + rot * new Vector3(x * h.x, y * h.y, z * h.z);
                Quad(P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), P(-1, -1, 1));
                Quad(P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), P(1, -1, -1));
                Quad(P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1));
                Quad(P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), P(-1, -1, -1));
                Quad(P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1));
                Quad(P(-1, -1, 1), P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1));
            }

            public void Column(Vector3 baseCenter, float radius, float height, int sides, float rotOffset = 0f)
            {
                for (int i = 0; i < sides; i++)
                {
                    float a0 = rotOffset + 2f * Mathf.PI * i / sides;
                    float a1 = rotOffset + 2f * Mathf.PI * (i + 1) / sides;
                    Vector3 p0 = baseCenter + new Vector3(Mathf.Cos(a0) * radius, 0f, Mathf.Sin(a0) * radius);
                    Vector3 p1 = baseCenter + new Vector3(Mathf.Cos(a1) * radius, 0f, Mathf.Sin(a1) * radius);
                    Vector3 up = Vector3.up * height;
                    Quad(p1, p1 + up, p0 + up, p0);
                    Tri(baseCenter + up, p0 + up, p1 + up);
                    Tri(baseCenter, p1, p0);
                }
            }

            public Mesh Build(string name)
            {
                var m = new Mesh { name = name };
                if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                m.SetVertices(v);
                m.SetNormals(n);
                m.SetUVs(0, uv);
                m.SetTriangles(t, 0);
                m.RecalculateBounds();
                m.RecalculateTangents();
                return m;
            }
        }

        static void AddBox(Builder b, Vector3 c, Vector3 s) => b.BoxFaces(c, s, Quaternion.identity);
        static void AddBox(Builder b, Vector3 c, Vector3 s, Quaternion r) => b.BoxFaces(c, s, r);

        public static Mesh CreateQuad(string name)
        {
            var m = new Mesh { name = name };
            m.vertices = new[]
            {
                new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f),
                new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f),
            };
            m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            m.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        public static Mesh CreateBox(Vector3 size, string name = "Box")
        {
            var b = new Builder();
            AddBox(b, Vector3.zero, size);
            return b.Build(name);
        }

        public static Mesh CreateConcreteBlock(float width, float height, float thickness)
        {
            var b = new Builder();
            AddBox(b, Vector3.zero, new Vector3(width, height, thickness));
            float lip = Mathf.Min(0.06f, thickness * 0.25f);
            AddBox(b, new Vector3(0f, -height * 0.5f + 0.06f, 0f), new Vector3(width + 0.08f, 0.12f, thickness + lip * 2f));
            AddBox(b, new Vector3(0f, height * 0.5f - 0.03f, 0f), new Vector3(width + 0.04f, 0.06f, thickness + lip));
            return b.Build("ConcreteBlock");
        }

        public static Mesh CreateMirrorPlate(float w = 1.1f, float h = 1.2f)
        {
            var b = new Builder();
            AddBox(b, Vector3.zero, new Vector3(w, h, 0.05f));
            float f = 0.06f;
            AddBox(b, new Vector3(0f, h * 0.5f + f * 0.5f, 0f), new Vector3(w + 2 * f, f, 0.09f));
            AddBox(b, new Vector3(0f, -h * 0.5f - f * 0.5f, 0f), new Vector3(w + 2 * f, f, 0.09f));
            AddBox(b, new Vector3(w * 0.5f + f * 0.5f, 0f, 0f), new Vector3(f, h, 0.09f));
            AddBox(b, new Vector3(-w * 0.5f - f * 0.5f, 0f, 0f), new Vector3(f, h, 0.09f));
            return b.Build("MirrorPlate");
        }

        public static Mesh CreateMirrorStand(float toHeight)
        {
            var b = new Builder();
            b.Column(Vector3.zero, 0.22f, 0.05f, 8);
            b.Column(Vector3.zero, 0.04f, toHeight, 6);
            return b.Build("MirrorStand");
        }

        public static Mesh CreateSphere(float radius, int segments, int rings, string name)
        {
            var b = new Builder();
            Vector3 P(int r, int s)
            {
                float phi = Mathf.PI * r / rings;
                float theta = 2f * Mathf.PI * s / segments;
                return new Vector3(Mathf.Sin(phi) * Mathf.Cos(theta), Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(theta)) * radius;
            }
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < segments; s++)
                {
                    Vector3 a = P(r, s), bb = P(r, s + 1), c = P(r + 1, s + 1), d = P(r + 1, s);
                    if (r == 0) b.Tri(a, bb, c);
                    else if (r == rings - 1) b.Tri(a, bb, d);
                    else b.Quad(a, bb, c, d);
                }
            return b.Build(name);
        }

        public static Mesh CreateDosimeterSphere() => CreateSphere(DosimeterRadius, 14, 9, "DosimeterSphere");

        public static Mesh CreateParticleSphere(int segments = 8, int rings = 5)
        {
            var m = new Mesh { name = "ParticleSphere" };
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var tris = new List<int>();
            for (int r = 0; r <= rings; r++)
            {
                float phi = Mathf.PI * r / rings;
                for (int s = 0; s <= segments; s++)
                {
                    float theta = 2f * Mathf.PI * s / segments;
                    Vector3 dir = new Vector3(
                        Mathf.Sin(phi) * Mathf.Cos(theta),
                        Mathf.Cos(phi),
                        Mathf.Sin(phi) * Mathf.Sin(theta));
                    verts.Add(dir * 0.5f);
                    norms.Add(dir);
                }
            }
            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < segments; s++)
                {
                    int a = r * (segments + 1) + s;
                    int b = a + 1;
                    int c = a + segments + 1;
                    int d = c + 1;
                    tris.Add(a); tris.Add(b); tris.Add(c);
                    tris.Add(b); tris.Add(d); tris.Add(c);
                }
            }
            m.SetVertices(verts);
            m.SetNormals(norms);
            m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            return m;
        }

        public static Mesh CreateGraphiteRod(float radius = 0.3f, float height = 1.8f)
        {
            var b = new Builder();
            b.Column(Vector3.zero, radius * 1.4f, 0.08f, 8);
            b.Column(new Vector3(0f, 0.08f, 0f), radius, height - 0.08f, 8);
            for (int i = 1; i <= 3; i++)
                b.Column(new Vector3(0f, 0.08f + (height - 0.2f) * i / 4f, 0f), radius * 1.08f, 0.05f, 8);
            return b.Build("GraphiteRod");
        }

        public static Mesh CreateMagnetBody(float gapCenter = 1.2f, float poleSize = 1.6f, float gap = 1.6f)
        {
            var b = new Builder();
            float pole = 0.25f;
            float bottomTop = gapCenter - gap * 0.5f;
            float topBottom = gapCenter + gap * 0.5f;
            AddBox(b, new Vector3(-poleSize * 0.3f, 0.06f, 0f), new Vector3(poleSize * 1.4f, 0.12f, poleSize * 0.9f));
            AddBox(b, new Vector3(0f, bottomTop - pole * 0.5f, 0f), new Vector3(poleSize, pole, poleSize));
            AddBox(b, new Vector3(0f, (bottomTop - pole) * 0.5f + 0.06f, 0f), new Vector3(0.3f, Mathf.Max(0.01f, bottomTop - pole - 0.12f), 0.3f));
            AddBox(b, new Vector3(0f, topBottom + pole * 0.5f, 0f), new Vector3(poleSize, pole, poleSize));
            float colX = -poleSize * 0.5f - 0.2f;
            AddBox(b, new Vector3(colX, (topBottom + pole) * 0.5f, 0f), new Vector3(0.3f, topBottom + pole, poleSize * 0.8f));
            AddBox(b, new Vector3((colX + 0f) * 0.5f, topBottom + pole * 0.5f, 0f), new Vector3(-colX, pole * 0.8f, poleSize * 0.6f));
            return b.Build("MagnetBody");
        }

        public static Mesh CreateEmitterBody()
        {
            var b = new Builder();
            AddBox(b, Vector3.zero, new Vector3(0.6f, 0.6f, 0.6f));
            AddBox(b, new Vector3(0f, 0f, 0.45f), new Vector3(0.28f, 0.28f, 0.3f));
            AddBox(b, new Vector3(0f, 0f, 0.62f), new Vector3(0.36f, 0.36f, 0.06f));
            AddBox(b, new Vector3(0f, 0.36f, -0.1f), new Vector3(0.4f, 0.12f, 0.3f));
            return b.Build("EmitterBody");
        }

        public static Mesh CreateEmitterPedestal(float height)
        {
            var b = new Builder();
            b.Column(Vector3.zero, 0.45f, 0.1f, 8, Mathf.PI / 8f);
            b.Column(new Vector3(0f, 0.1f, 0f), 0.14f, Mathf.Max(0.05f, height - 0.1f), 8, Mathf.PI / 8f);
            return b.Build("EmitterPedestal");
        }

        public static Mesh CreateFloor(float halfSize = 15f, float cell = 2f)
        {
            var b = new Builder();
            AddBox(b, new Vector3(0f, -0.05f, 0f), new Vector3(halfSize * 2f, 0.1f, halfSize * 2f));
            int lines = Mathf.FloorToInt(halfSize / cell);
            for (int i = -lines; i <= lines; i++)
            {
                AddBox(b, new Vector3(i * cell, 0.002f, 0f), new Vector3(0.03f, 0.004f, halfSize * 2f));
                AddBox(b, new Vector3(0f, 0.002f, i * cell), new Vector3(halfSize * 2f, 0.004f, 0.03f));
            }
            return b.Build("LabFloor");
        }

        public static Mesh CreateArrow()
        {
            var b = new Builder();
            AddBox(b, new Vector3(0f, 0f, -0.15f), new Vector3(0.06f, 0.06f, 0.7f));
            Vector3 tip = new Vector3(0f, 0f, 0.5f);
            float s = 0.16f, z = 0.2f;
            Vector3 a = new Vector3(-s, -s, z), bb = new Vector3(s, -s, z), c = new Vector3(s, s, z), d = new Vector3(-s, s, z);
            b.Tri(a, bb, tip); b.Tri(bb, c, tip); b.Tri(c, d, tip); b.Tri(d, a, tip);
            b.Quad(a, d, c, bb);
            return b.Build("FieldArrow");
        }
    }
}
