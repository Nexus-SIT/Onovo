using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Devour
{
    /// <summary>
    /// Procedural geometry. Every UV is in METRES (u = distance around/across, v = distance along),
    /// so the glyph grid has the same glyph size on every object, and glyphs follow the surface
    /// (e.g. the straw hat's glyphs run from rim to apex like in the reference).
    /// Vertex colour alpha is the wind weight (0 rigid .. 1 fully swaying).
    /// </summary>
    public class MeshBuilder
    {
        public readonly List<Vector3> V = new List<Vector3>();
        public readonly List<Vector3> N = new List<Vector3>();
        public readonly List<Vector2> UV = new List<Vector2>();
        public readonly List<Color> C = new List<Color>();
        public readonly List<int> T = new List<int>();
        public Color color = new Color(1, 1, 1, 0);

        public int Vert(Vector3 p, Vector3 n, Vector2 uv)
        {
            V.Add(p); N.Add(n); UV.Add(uv); C.Add(color);
            return V.Count - 1;
        }

        public void Tri(int a, int b, int c) { T.Add(a); T.Add(b); T.Add(c); }
        public void Quad(int a, int b, int c, int d) { Tri(a, b, c); Tri(a, c, d); }

        public Mesh ToMesh(string name, bool recalcNormals = false)
        {
            var m = new Mesh { name = name };
            if (V.Count > 65000) m.indexFormat = IndexFormat.UInt32;
            m.SetVertices(V);
            m.SetUVs(0, UV);
            m.SetColors(C);
            m.SetTriangles(T, 0);
            if (recalcNormals) m.RecalculateNormals(); else m.SetNormals(N);
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Append another builder transformed by a matrix.</summary>
        public void Append(MeshBuilder o, Matrix4x4 mtx)
        {
            int baseIdx = V.Count;
            for (int i = 0; i < o.V.Count; i++)
            {
                V.Add(mtx.MultiplyPoint3x4(o.V[i]));
                N.Add(mtx.MultiplyVector(o.N[i]).normalized);
                UV.Add(o.UV[i]);
                C.Add(o.C[i]);
            }
            foreach (int t in o.T) T.Add(baseIdx + t);
        }

        // ------------------------------------------------------------------ primitives

        /// <summary>Tapered tube along +Y from y0 to y1. Optional caps. Radii can be elliptical via xzScale.</summary>
        public void Tube(float r0, float r1, float y0, float y1, int seg, bool capBottom, bool capTop, Vector2 xzScale = default, float uvOffsetV = 0)
        {
            if (xzScale == default) xzScale = Vector2.one;
            int rings = 2;
            float h = y1 - y0;
            float slope = (r0 - r1) / Mathf.Max(h, 0.0001f);
            int start = V.Count;
            float circ = Mathf.PI * (r0 + r1);
            for (int r = 0; r < rings; r++)
            {
                float t = r / (float)(rings - 1);
                float rad = Mathf.Lerp(r0, r1, t);
                float y = Mathf.Lerp(y0, y1, t);
                for (int s = 0; s <= seg; s++)
                {
                    float a = s / (float)seg * Mathf.PI * 2f;
                    var dir = new Vector3(Mathf.Cos(a) * xzScale.x, 0, Mathf.Sin(a) * xzScale.y);
                    var n = new Vector3(Mathf.Cos(a) / xzScale.x, slope, Mathf.Sin(a) / xzScale.y).normalized;
                    Vert(new Vector3(dir.x * rad, y, dir.z * rad), n, new Vector2(s / (float)seg * circ, uvOffsetV + t * Mathf.Sqrt(h * h + (r0 - r1) * (r0 - r1))));
                }
            }
            for (int s = 0; s < seg; s++)
            {
                int a = start + s, b = start + s + 1, c = start + seg + 1 + s + 1, d = start + seg + 1 + s;
                Quad(a, d, c, b);
            }
            if (capBottom && r0 > 0.0001f) Disc(r0, y0, seg, false, xzScale);
            if (capTop && r1 > 0.0001f) Disc(r1, y1, seg, true, xzScale);
        }

        public void Disc(float r, float y, int seg, bool up, Vector2 xzScale = default)
        {
            if (xzScale == default) xzScale = Vector2.one;
            var n = up ? Vector3.up : Vector3.down;
            int c = Vert(new Vector3(0, y, 0), n, Vector2.zero);
            int start = V.Count;
            for (int s = 0; s <= seg; s++)
            {
                float a = s / (float)seg * Mathf.PI * 2f;
                var p = new Vector3(Mathf.Cos(a) * r * xzScale.x, y, Mathf.Sin(a) * r * xzScale.y);
                Vert(p, n, new Vector2(p.x, p.z));
            }
            for (int s = 0; s < seg; s++)
            {
                if (up) Tri(c, start + s + 1, start + s); else Tri(c, start + s, start + s + 1);
            }
        }

        /// <summary>Wide conical hat (the reference's straw kasa). Glyphs radiate rim -> apex.</summary>
        public void Hat(float radius, float height, int seg)
        {
            Tube(radius, 0.001f, 0, height, seg, false, false);
            var under = new MeshBuilder { color = color };
            under.Tube(radius, 0.001f, -0.005f, height * 0.6f, seg, false, false);
            Flip(under);
            Append(under, Matrix4x4.identity);
        }

        /// <summary>Reverse winding and normals (inside faces).</summary>
        public static void Flip(MeshBuilder b)
        {
            for (int i = 0; i < b.T.Count; i += 3) { int t = b.T[i]; b.T[i] = b.T[i + 1]; b.T[i + 1] = t; }
            for (int i = 0; i < b.N.Count; i++) b.N[i] = -b.N[i];
        }

        /// <summary>UV sphere / ellipsoid centred at c.</summary>
        public void Ellipsoid(Vector3 c, Vector3 radii, int seg, int rings)
        {
            int start = V.Count;
            float circ = Mathf.PI * (radii.x + radii.z);
            float merid = Mathf.PI * radii.y;
            for (int r = 0; r <= rings; r++)
            {
                float v = r / (float)rings;
                float phi = v * Mathf.PI;
                for (int s = 0; s <= seg; s++)
                {
                    float u = s / (float)seg;
                    float th = u * Mathf.PI * 2f;
                    var unit = new Vector3(Mathf.Sin(phi) * Mathf.Cos(th), -Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(th));
                    var p = c + Vector3.Scale(unit, radii);
                    var n = new Vector3(unit.x / radii.x, unit.y / radii.y, unit.z / radii.z).normalized;
                    Vert(p, n, new Vector2(u * circ, v * merid));
                }
            }
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < seg; s++)
                {
                    int a = start + r * (seg + 1) + s;
                    int b = a + seg + 1;
                    Quad(a, b, b + 1, a + 1);
                }
        }

        public void Box(Vector3 c, Vector3 size)
        {
            Vector3 h = size * 0.5f;
            void Face(Vector3 n, Vector3 u, Vector3 v, float su, float sv)
            {
                Vector3 o = c + Vector3.Scale(n, h);
                int a = Vert(o - u * su * 0.5f - v * sv * 0.5f, n, new Vector2(0, 0));
                int b = Vert(o + u * su * 0.5f - v * sv * 0.5f, n, new Vector2(su, 0));
                int cc = Vert(o + u * su * 0.5f + v * sv * 0.5f, n, new Vector2(su, sv));
                int d = Vert(o - u * su * 0.5f + v * sv * 0.5f, n, new Vector2(0, sv));
                Quad(a, d, cc, b);
            }
            Face(Vector3.forward, Vector3.left, Vector3.up, size.x, size.y);
            Face(Vector3.back, Vector3.right, Vector3.up, size.x, size.y);
            Face(Vector3.right, Vector3.forward, Vector3.up, size.z, size.y);
            Face(Vector3.left, Vector3.back, Vector3.up, size.z, size.y);
            Face(Vector3.up, Vector3.right, Vector3.forward, size.x, size.z);
            Face(Vector3.down, Vector3.left, Vector3.forward, size.x, size.z);
        }

        /// <summary>Gabled roof prism.</summary>
        public void Roof(Vector3 c, float width, float depth, float height, float overhang)
        {
            float w = width * 0.5f + overhang, d = depth * 0.5f + overhang;
            var top0 = c + new Vector3(0, height, -d);
            var top1 = c + new Vector3(0, height, d);
            var l0 = c + new Vector3(-w, 0, -d); var l1 = c + new Vector3(-w, 0, d);
            var r0 = c + new Vector3(w, 0, -d); var r1 = c + new Vector3(w, 0, d);
            float slant = Vector3.Distance(l0, top0);
            var nl = Vector3.Cross(l1 - l0, top0 - l0).normalized; if (nl.y < 0) nl = -nl;
            var nr = Vector3.Cross(top0 - r0, r1 - r0).normalized; if (nr.y < 0) nr = -nr;
            Quad(Vert(l0, nl, new Vector2(0, 0)), Vert(top0, nl, new Vector2(0, slant)), Vert(top1, nl, new Vector2(d * 2, slant)), Vert(l1, nl, new Vector2(d * 2, 0)));
            Quad(Vert(r1, nr, new Vector2(0, 0)), Vert(top1, nr, new Vector2(0, slant)), Vert(top0, nr, new Vector2(d * 2, slant)), Vert(r0, nr, new Vector2(d * 2, 0)));
            // gable ends
            Tri(Vert(l0, Vector3.back, new Vector2(0, 0)), Vert(r0, Vector3.back, new Vector2(w * 2, 0)), Vert(top0, Vector3.back, new Vector2(w, height)));
            Tri(Vert(r1, Vector3.forward, new Vector2(0, 0)), Vert(l1, Vector3.forward, new Vector2(w * 2, 0)), Vert(top1, Vector3.forward, new Vector2(w, height)));
        }

        /// <summary>Single curved grass blade / leaf card. Wind weight rises with height.</summary>
        public void Blade(Vector3 root, float height, float width, float bend, float yaw, Color bottom, Color top)
        {
            var rot = Quaternion.Euler(0, yaw, 0);
            int seg = 3;
            int start = V.Count;
            var n = rot * Vector3.back;
            for (int i = 0; i <= seg; i++)
            {
                float t = i / (float)seg;
                float w = width * (1f - t * 0.9f) * 0.5f;
                var off = rot * new Vector3(0, t * height, bend * t * t);
                var side = rot * Vector3.right * w;
                color = Color.Lerp(bottom, top, t); color.a = t;
                Vert(root + off - side, n, new Vector2(0, t * height));
                Vert(root + off + side, n, new Vector2(width, t * height));
            }
            for (int i = 0; i < seg; i++)
            {
                int a = start + i * 2;
                Quad(a, a + 2, a + 3, a + 1);
            }
            color = new Color(1, 1, 1, 0);
        }

        /// <summary>Noisy rock from a subdivided octahedron.</summary>
        public void Rock(Vector3 c, Vector3 size, int seed)
        {
            var rnd = new System.Random(seed);
            var sub = new MeshBuilder();
            sub.Ellipsoid(Vector3.zero, Vector3.one, 9, 6);
            for (int i = 0; i < sub.V.Count; i++)
            {
                var p = sub.V[i];
                float k = 0.75f + 0.45f * Mathf.PerlinNoise(p.x * 1.7f + seed, p.z * 1.7f + p.y * 1.3f);
                var q = Vector3.Scale(p * k, size);
                if (q.y < -size.y * 0.3f) q.y = -size.y * 0.3f;
                sub.V[i] = q;
            }
            float facet = (float)rnd.NextDouble() * 360f;
            var mesh = sub; // normals recalculated by caller when needed
            Append(mesh, Matrix4x4.TRS(c, Quaternion.Euler(0, facet, 0), Vector3.one));
        }

        /// <summary>A flat ribbon following a polyline (rivers). u across (metres), v along (metres).</summary>
        public void Ribbon(IList<Vector3> path, IList<float> widths, Vector3 up)
        {
            int start = V.Count;
            float along = 0;
            for (int i = 0; i < path.Count; i++)
            {
                Vector3 fwd = (i < path.Count - 1 ? path[i + 1] - path[i] : path[i] - path[i - 1]).normalized;
                Vector3 side = Vector3.Cross(up, fwd).normalized;
                if (i > 0) along += Vector3.Distance(path[i], path[i - 1]);
                float w = widths[i];
                Vector3 n = Vector3.Cross(fwd, side).normalized;
                if (Vector3.Dot(n, up) < 0) n = -n;
                Vert(path[i] - side * w * 0.5f, n, new Vector2(0, along));
                Vert(path[i] + side * w * 0.5f, n, new Vector2(w, along));
            }
            for (int i = 0; i < path.Count - 1; i++)
            {
                int a = start + i * 2;
                Quad(a, a + 2, a + 3, a + 1);
            }
        }
    }
}
