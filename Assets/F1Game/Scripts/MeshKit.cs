using System.Collections.Generic;
using UnityEngine;

// ============================================================
// MeshKit = makes SMOOTH, curved 3D shapes from code
// (instead of Lego-like cubes). A "mesh" is a 3D shape made of
// many small triangles.
//
//   Loft     = line up rounded "slices" and wrap a skin around them (car body)
//   RoundBox = a box with soft rounded edges (buildings, podium)
//   Wing     = a real wing cross-section (airfoil), like on a plane
//   Lathe    = spin a side outline around an axis (tyres, trophies, bottles)
//   Tube     = a round pipe along a path (halo, suspension arms)
//   Show     = put a finished shape into the world
// ============================================================
public static class MeshKit
{
    // One slice of a loft. Think of cutting a car like a loaf of bread:
    //   z = where along the car (+ = towards the nose), y = height, x = sideways
    //   w / h = half width / half height
    //   p = roundness: 2 = oval, 4 = rounded box, 8 = almost square
    public struct Slice
    {
        public float z, x, y, w, h, p;
        public Slice(float z, float y, float w, float h, float p = 2.6f, float x = 0f)
        { this.z = z; this.y = y; this.w = w; this.h = h; this.p = p; this.x = x; }
    }

    // ---------- LOFT: wrap a skin around a list of slices ----------
    public static Mesh Loft(Slice[] slices, int res = 28)   // res = points around each slice (more = smoother)
    {
        var rings = new List<Vector3[]>();
        var centers = new List<Vector3>();
        foreach (var s in slices)
        {
            var ring = new Vector3[res];
            for (int j = 0; j < res; j++)
            {
                float a = -Mathf.PI * 0.5f + 2f * Mathf.PI * j / res;   // go around the slice (start at the bottom)
                float c = Mathf.Cos(a), sn = Mathf.Sin(a);
                // "Superellipse": an oval that gets more square as p goes up
                float px = s.w * Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 2f / s.p);
                float py = s.h * Mathf.Sign(sn) * Mathf.Pow(Mathf.Abs(sn), 2f / s.p);
                ring[j] = new Vector3(s.x + px, s.y + py, s.z);
            }
            rings.Add(ring);
            centers.Add(new Vector3(s.x, s.y, s.z));
        }
        return FromRings(rings, centers, true);
    }

    // ---------- ROUNDBOX: a box with soft edges, centred on (0,0,0) ----------
    // Built along Z, so: width = x size, height = y size, depth = z size
    public static Mesh RoundBox(float width, float height, float depth, float power = 8f)
    {
        return Loft(new[]
        {
            new Slice(depth * 0.5f, 0f, width * 0.5f, height * 0.5f, power),    // front face
            new Slice(depth * 0.48f, 0f, width * 0.5f, height * 0.5f, power),
            new Slice(-depth * 0.48f, 0f, width * 0.5f, height * 0.5f, power),
            new Slice(-depth * 0.5f, 0f, width * 0.5f, height * 0.5f, power),   // back face
        }, 32);
    }

    // ---------- WING: across the X axis ----------
    // span = width, chord = front-to-back size, thickness, camber = how curved, angleDeg = tilt
    public static Mesh Wing(float span, float chord, float thickness, float camber, float angleDeg, int res = 24)
    {
        // 1) The wing's side outline: top surface front->back, then bottom surface back->front
        var outline = new List<Vector2>();   // (z, y)
        for (int i = 0; i <= res / 2; i++)
        {
            float s = 0.5f - 0.5f * Mathf.Cos(Mathf.PI * i / (res / 2));   // more points near the edges
            outline.Add(Airfoil(s, chord, thickness, camber, true));
        }
        for (int i = res / 2 - 1; i > 0; i--)
        {
            float s = 0.5f - 0.5f * Mathf.Cos(Mathf.PI * i / (res / 2));
            outline.Add(Airfoil(s, chord, thickness, camber, false));
        }

        // 2) Copy that outline to the left end and the right end, and join them
        Quaternion tilt = Quaternion.Euler(angleDeg, 0f, 0f);
        var rings = new List<Vector3[]>();
        var centers = new List<Vector3>();
        foreach (float x in new[] { -span * 0.5f, span * 0.5f })
        {
            var ring = new Vector3[outline.Count];
            for (int j = 0; j < outline.Count; j++)
                ring[j] = tilt * new Vector3(0f, outline[j].y, outline[j].x) + new Vector3(x, 0f, 0f);
            rings.Add(ring);
            centers.Add(tilt * new Vector3(0f, camber * chord * 0.5f, 0f) + new Vector3(x, 0f, 0f));
        }
        return FromRings(rings, centers, true);
    }

    // The classic "NACA" wing shape formula. s = 0 (front edge) .. 1 (back edge)
    static Vector2 Airfoil(float s, float chord, float t, float camber, bool upper)
    {
        float thick = 5f * t * chord * (0.2969f * Mathf.Sqrt(s) - 0.126f * s - 0.3516f * s * s + 0.2843f * s * s * s - 0.1015f * s * s * s * s);
        float curve = camber * chord * 4f * s * (1f - s);
        return new Vector2(chord * 0.5f - s * chord, upper ? curve + thick : curve - thick);
    }

    // ---------- LATHE: spin an outline around the X axis ----------
    // profile = closed outline of (distance along X, radius) points
    public static Mesh Lathe(Vector2[] profile, int segments = 36)
    {
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
        int n = profile.Length;

        Vector2 middle = Vector2.zero;                    // centre of the outline (to know "inside")
        foreach (var p in profile) middle += p;
        middle /= n;

        // Points: every outline point, copied around the circle
        for (int i = 0; i < n; i++)
            for (int j = 0; j < segments; j++)
            {
                float a = 2f * Mathf.PI * j / segments;
                v.Add(new Vector3(profile[i].x, profile[i].y * Mathf.Cos(a), profile[i].y * Mathf.Sin(a)));
                uv.Add(new Vector2((float)j / segments, (float)i / n));
            }

        // Triangles: join each outline point to the next one, all the way around
        for (int i = 0; i < n; i++)
        {
            int i2 = (i + 1) % n;
            for (int j = 0; j < segments; j++)
            {
                int j2 = (j + 1) % segments;
                int a = i * segments + j, b = i * segments + j2, c = i2 * segments + j, d = i2 * segments + j2;
                float ang = 2f * Mathf.PI * (j + 0.5f) / segments;
                Vector3 inside = new Vector3(middle.x, middle.y * Mathf.Cos(ang), middle.y * Mathf.Sin(ang));
                Vector3 mid = (v[a] + v[b] + v[c] + v[d]) * 0.25f;
                Tri(v, tri, a, c, d, mid - inside);        // two triangles = one little square
                Tri(v, tri, a, d, b, mid - inside);
            }
        }
        return Build(v, uv, tri);
    }

    // ---------- TUBE: a round pipe through some points ----------
    public static Mesh Tube(Vector3[] path, float radius, int res = 12)
    {
        var rings = new List<Vector3[]>();
        var centers = new List<Vector3>();
        for (int i = 0; i < path.Length; i++)
        {
            Vector3 along = (path[Mathf.Min(i + 1, path.Length - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;  // pipe direction here
            Vector3 side1 = Vector3.Cross(along, Mathf.Abs(Vector3.Dot(along, Vector3.up)) > 0.9f ? Vector3.right : Vector3.up).normalized;
            Vector3 side2 = Vector3.Cross(along, side1);                                                       // 2 directions across the pipe
            var ring = new Vector3[res];
            for (int j = 0; j < res; j++)
            {
                float a = 2f * Mathf.PI * j / res;
                ring[j] = path[i] + (side1 * Mathf.Cos(a) + side2 * Mathf.Sin(a)) * radius;   // circle around the path
            }
            rings.Add(ring);
            centers.Add(path[i]);
        }
        return FromRings(rings, centers, true);
    }

    // ---------- Shared helper: join rings of points into one smooth surface (+ caps on the ends) ----------
    static Mesh FromRings(List<Vector3[]> rings, List<Vector3> centers, bool caps)
    {
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
        int n = rings[0].Length, m = rings.Count;                    // n = points per ring, m = number of rings

        for (int k = 0; k < m; k++)
            for (int j = 0; j < n; j++)
            {
                v.Add(rings[k][j]);
                uv.Add(new Vector2((float)j / n, m > 1 ? (float)k / (m - 1) : 0f));   // u = around, v = along
            }

        for (int k = 0; k < m - 1; k++)                               // join ring k to ring k+1
            for (int j = 0; j < n; j++)
            {
                int j2 = (j + 1) % n;
                int a = k * n + j, b = k * n + j2, c = (k + 1) * n + j, d = (k + 1) * n + j2;
                Vector3 mid = (v[a] + v[b] + v[c] + v[d]) * 0.25f;
                Vector3 cen = (centers[k] + centers[k + 1]) * 0.5f;
                Tri(v, tri, a, c, d, mid - cen);
                Tri(v, tri, a, d, b, mid - cen);
            }

        if (caps && m > 1)                                            // close both ends with a flat "lid"
        {
            for (int e = 0; e < 2; e++)
            {
                int k = e == 0 ? 0 : m - 1;
                Vector3 outward = e == 0 ? centers[0] - centers[1] : centers[m - 1] - centers[m - 2];
                int start = v.Count;
                v.Add(centers[k]); uv.Add(new Vector2(0.5f, e));     // centre of the lid
                for (int j = 0; j < n; j++) { v.Add(rings[k][j]); uv.Add(new Vector2((float)j / n, e)); }
                for (int j = 0; j < n; j++)
                    Tri(v, tri, start, start + 1 + j, start + 1 + (j + 1) % n, outward);   // pizza slices
            }
        }
        return Build(v, uv, tri);
    }

    // Add one triangle, flipped if needed so its front side faces "outward"
    // (Unity only draws the front side of a triangle)
    static void Tri(List<Vector3> v, List<int> tri, int a, int b, int c, Vector3 outward)
    {
        Vector3 facing = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
        if (Vector3.Dot(facing, outward) < 0f) { int t = b; b = c; c = t; }   // wrong way? swap two corners
        tri.Add(a); tri.Add(b); tri.Add(c);
    }

    // Turn our lists of points and triangles into a real Unity Mesh
    static Mesh Build(List<Vector3> v, List<Vector2> uv, List<int> tri)
    {
        var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };   // UInt32 = allows lots of points
        mesh.SetVertices(v);
        mesh.SetUVs(0, uv);
        mesh.SetTriangles(tri, 0);
        mesh.RecalculateNormals();    // smooth lighting
        mesh.RecalculateBounds();
        mesh.RecalculateTangents();
        return mesh;
    }

    // ---------- SHOW: put a shape into the world ----------
    public static Transform Show(Transform parent, string name, Mesh mesh, Material mat, Vector3 pos, bool shadows = true)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;          // the shape
        var r = go.AddComponent<MeshRenderer>();                  // draws the shape
        r.sharedMaterial = mat;                                   // how it looks
        r.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
        return go.transform;
    }
}
