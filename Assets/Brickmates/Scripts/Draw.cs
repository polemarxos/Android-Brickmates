using System.Collections.Generic;
using UnityEngine;

namespace Brickmates
{
    /// <summary>
    /// Collects the shapes of one frame into a single mesh drawn with the Shape shader (one draw call,
    /// drawn in the order the shapes were added).
    /// </summary>
    public class Draw
    {
        public const int SRect = 0, SEllipse = 1, SHeart = 2, SEgg = 3, SStar = 4;

        readonly List<Vector3> v = new List<Vector3>(4096);
        readonly List<Color> c = new List<Color>(4096);
        readonly List<Vector4> u0 = new List<Vector4>(4096), u1 = new List<Vector4>(4096), u2 = new List<Vector4>(4096), u3 = new List<Vector4>(4096);
        readonly List<int> idx = new List<int>(6144);
        readonly Mesh mesh;
        readonly Material mat;

        public Draw()
        {
            mesh = new Mesh { name = "Shapes" };
            mesh.MarkDynamic();
            var sh = Resources.Load<Shader>("Shape");
            if (sh == null) sh = Shader.Find("Brickmates/Shape");
            mat = new Material(sh);
        }

        public void Clear()
        {
            v.Clear(); c.Clear(); u0.Clear(); u1.Clear(); u2.Clear(); u3.Clear(); idx.Clear();
        }

        /// <summary>Adds one shape. half = half size in world units, rot in degrees.</summary>
        public void Shape(Vector2 center, Vector2 half, Color fill, int shape = SRect, float radius = 0f,
            float border = 0f, float glow = 0f, Pat pat = Pat.None, float patScale = 0.3f, Color c2 = default, float rot = 0f)
        {
            float pad = glow + 0.04f + Mathf.Max(half.x, half.y) * 0.02f;
            Vector2 e = half + new Vector2(pad, pad);
            float cs = 1f, sn = 0f;
            if (rot != 0f) { float a = rot * Mathf.Deg2Rad; cs = Mathf.Cos(a); sn = Mathf.Sin(a); }
            int b = v.Count;
            for (int k = 0; k < 4; k++)
            {
                float lx = (k == 0 || k == 3) ? -e.x : e.x;
                float ly = (k < 2) ? -e.y : e.y;
                v.Add(new Vector3(center.x + lx * cs - ly * sn, center.y + lx * sn + ly * cs, 0f));
                c.Add(fill);
                u0.Add(new Vector4(lx, ly, half.x, half.y));
                u1.Add(new Vector4(radius, shape, border, glow));
                u2.Add(new Vector4((int)pat, patScale, 0f, 0f));
                u3.Add(new Vector4(c2.r, c2.g, c2.b, c2.a));
            }
            idx.Add(b); idx.Add(b + 2); idx.Add(b + 1);
            idx.Add(b); idx.Add(b + 3); idx.Add(b + 2);
        }

        public void Rect(Vector2 center, Vector2 half, Color fill, float radius = 0f) => Shape(center, half, fill, SRect, radius);
        public void Circle(Vector2 center, float r, Color fill) => Shape(center, new Vector2(r, r), fill, SRect, r);

        /// <summary>A thin line from a to b.</summary>
        public void Line(Vector2 a, Vector2 b, float w, Color col)
        {
            var d = b - a;
            float len = d.magnitude;
            if (len < 1e-4f) return;
            Shape((a + b) * 0.5f, new Vector2(len * 0.5f, w * 0.5f), col, SRect, w * 0.5f, rot: Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
        }

        public void Submit(Camera cam)
        {
            mesh.Clear();
            if (v.Count == 0) return;
            mesh.indexFormat = v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(v);
            mesh.SetColors(c);
            mesh.SetUVs(0, u0);
            mesh.SetUVs(1, u1);
            mesh.SetUVs(2, u2);
            mesh.SetUVs(3, u3);
            mesh.SetTriangles(idx, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(1000f, 1000f, 10f));
            Graphics.DrawMesh(mesh, Matrix4x4.identity, mat, 0, cam);
        }
    }
}
