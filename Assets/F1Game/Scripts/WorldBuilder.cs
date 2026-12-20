using System.Collections.Generic;
using UnityEngine;

// ============================================================
// WorldBuilder = builds everything you SEE around the cars:
//   BuildEnvironment : sun, sky, fog
//   BuildGround      : the big grass field
//   BuildTrack       : road, white lines, kerbs, walls, pit lane, start line
//   BuildGantry      : the start gantry with the 5 red lights
//   BuildScenery     : grandstands (with fans), pit building, light poles, trees
//   BuildHills       : hills on the horizon
//
// Most track pieces are "ribbons": long flat strips that follow the
// track. "a" and "b" say where the strip starts and ends across the
// road, in meters from the centre line (- = left, + = right).
// ============================================================
public static class WorldBuilder
{
    static readonly Color Neon = new Color(0.1f, 0.85f, 1f);   // the cyan glow used on walls and the gantry

    // ==================== SKY, SUN, FOG ====================
    public static void BuildEnvironment(Transform root)
    {
        var templateSun = GameObject.Find("Directional Light");   // the scene's default sun: we use our own
        if (templateSun != null) templateSun.SetActive(false);

        // The sun: low and golden = evening light with long shadows
        var sunGO = new GameObject("Sun");
        sunGO.transform.SetParent(root, false);
        sunGO.transform.rotation = Quaternion.Euler(22f, -60f, 0f);   // 22 degrees above the horizon
        var sun = sunGO.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.82f, 0.62f);                        // golden
        sun.intensity = 1.6f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.85f;
        RenderSettings.sun = sun;

        // The sky: Unity's built-in "procedural" sky (no picture needed)
        var skyShader = Shader.Find("Skybox/Procedural");
        if (skyShader != null)
        {
            var sky = new Material(skyShader);
            sky.SetFloat("_SunSize", 0.06f);
            sky.SetFloat("_AtmosphereThickness", 1.35f);                // thicker = more orange sunset
            sky.SetColor("_SkyTint", new Color(0.5f, 0.55f, 0.75f));
            sky.SetColor("_GroundColor", new Color(0.35f, 0.3f, 0.28f));
            sky.SetFloat("_Exposure", 1.25f);
            RenderSettings.skybox = sky;
        }

        // Soft light from all around (blue from above, warm from the sides, dark from below)
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.5f, 0.56f, 0.72f);
        RenderSettings.ambientEquatorColor = new Color(0.62f, 0.5f, 0.42f);
        RenderSettings.ambientGroundColor = new Color(0.18f, 0.2f, 0.14f);
        RenderSettings.defaultReflectionMode = UnityEngine.Rendering.DefaultReflectionMode.Skybox;   // shiny things reflect the sky

        // Fog: far things fade into a warm haze (makes the world feel big)
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogDensity = 0.0011f;
        RenderSettings.fogColor = new Color(0.86f, 0.68f, 0.55f);
    }

    // ==================== GROUND ====================
    public static void BuildGround(Transform root, Vector3 centre)
    {
        var grass = GameObject.CreatePrimitive(PrimitiveType.Plane);   // a Unity plane is 10 x 10 m
        Object.Destroy(grass.GetComponent<Collider>());
        grass.name = "Grass";
        grass.transform.SetParent(root, false);
        grass.transform.position = new Vector3(centre.x, 0f, centre.z);
        grass.transform.localScale = new Vector3(400f, 1f, 400f);       // x400 = 4 km x 4 km
        grass.GetComponent<Renderer>().sharedMaterial = Art.Textured(Art.Grass(), new Vector2(200f, 200f), 0.1f);   // texture repeats every 20 m
    }

    // ==================== TRACK: road, lines, kerbs, walls, pit lane ====================
    public static void BuildTrack(Transform root, Track t)
    {
        float half = t.width * 0.5f;   // 8 m = centre to road edge
        int n = t.Count;

        // ---------- Road and white edge lines ----------
        //      name     where    from         to           height  material                                            only at   texture repeat
        Ribbon("Road",   root, t, -half,        half,        0.05f,  Art.Textured(Art.Asphalt(), Vector2.one, 0.35f),   null,     0.1f);
        var white = Art.Mat(new Color(0.95f, 0.95f, 0.95f), 0.3f);
        Ribbon("Line L", root, t, -half + 0.3f, -half + 0.6f, 0.07f, white,                                               null,     0.1f);
        Ribbon("Line R", root, t, half - 0.6f,  half - 0.3f,  0.07f, white,                                               null,     0.1f);

        // ---------- Kerbs: red/white blocks, only in corners ----------
        bool[] corner = new bool[n];
        for (int i = 0; i < n; i++)
            corner[i] = Vector3.Angle(t.forward[t.Wrap(i - 6)], t.forward[t.Wrap(i + 6)]) > 8f;   // road turns more than 8 degrees here
        var red = Art.Mat(new Color(0.85f, 0.05f, 0.05f), 0.4f);
        System.Func<int, bool> redPart = i => corner[i] && (i / 2) % 2 == 0;     // every other 4 m block is red...
        System.Func<int, bool> whitePart = i => corner[i] && (i / 2) % 2 == 1;   // ...and the rest is white
        Ribbon("Kerb Red L",   root, t, -half - 1.6f, -half,        0.08f, red,   redPart,   0.1f);
        Ribbon("Kerb White L", root, t, -half - 1.6f, -half,        0.08f, white, whitePart, 0.1f);
        Ribbon("Kerb Red R",   root, t, half,         half + 1.6f,  0.08f, red,   redPart,   0.1f);
        Ribbon("Kerb White R", root, t, half,         half + 1.6f,  0.08f, white, whitePart, 0.1f);

        // ---------- Run-off areas: light asphalt between the kerb and the wall, in corners ----------
        var runoff = Art.Textured(Art.Asphalt(), Vector2.one, 0.2f);
        runoff.color = new Color(1.3f, 1.3f, 1.35f);                             // lighter than the road
        Ribbon("Runoff L", root, t, -t.wallOffset, -half - 1.6f, 0.03f, runoff, i => corner[i], 0.1f);
        Ribbon("Runoff R", root, t, half + 1.6f,   t.wallOffset, 0.03f, runoff, i => corner[i], 0.1f);

        // ---------- Walls: red/white stripes with a neon strip on top ----------
        var wallMat = Art.Textured(Art.Stripes(new Color(0.9f, 0.1f, 0.1f), Color.white), Vector2.one, 0.3f);
        var neon = Art.Glow(Neon, 4f);
        Wall("Wall L", root, t, i => -t.wallLeft[i], 1.1f, 0.5f, wallMat, neon);   // left wall moves out at the pit lane
        Wall("Wall R", root, t, i => t.wallRight[i], 1.1f, 0.5f, wallMat, neon);

        // ---------- Pit lane ----------
        var pitAsphalt = Art.Textured(Art.Asphalt(), Vector2.one, 0.3f);
        pitAsphalt.color = new Color(1.25f, 1.25f, 1.3f);
        Ribbon("Pit Lane", root, t, i => -t.wallLeft[i], i => -half, 0.04f, pitAsphalt, t.InPitZone, 0.1f);   // fills the space up to the garages

        System.Func<int, bool> entryExit = i => t.InPitZone(i) && !t.HasPitWall(i) && (i / 2) % 2 == 0;      // dashed line where there's no wall
        Ribbon("Pit Line", root, t, Track.PitWallSide - 0.15f, Track.PitWallSide + 0.15f, 0.06f, white, entryExit, 0.1f);

        var yellow = Art.Glow(new Color(1f, 0.8f, 0.1f), 1.2f);                                                // speed limit starts/ends here
        int limitA = t.Wrap(Track.PitWallStart), limitB = t.Wrap(Track.PitWallEnd);
        Ribbon("Pit Limit", root, t, i => -t.wallLeft[i] + 0.5f, i => Track.PitWallSide - 0.3f, 0.065f, yellow, i => i == limitA || i == limitB, 0.1f);

        var concrete = Art.Textured(Art.Stripes(new Color(0.85f, 0.85f, 0.88f), new Color(0.1f, 0.35f, 0.9f)), Vector2.one, 0.4f);
        Wall("Pit Wall", root, t, i => Track.PitWallSide, 1.0f, 0.5f, concrete, Art.Glow(new Color(1f, 0.25f, 0.1f), 4f), t.HasPitWall);

        // ---------- Chequered start / finish line (only at point 0) ----------
        var checker = Art.Textured(Art.Checker(16, 2), Vector2.one, 0.3f);
        Ribbon("Start Line", root, t, -half, half, 0.09f, checker, i => i == 0, 0.5f);

        // ---------- 4 white grid boxes behind the line (2 per row, left/right) ----------
        for (int k = 0; k < 4; k++)
        {
            int gi = t.Wrap(-5 - k * 4);                       // 10 m, 18 m, 26 m, 34 m behind the line
            float side = k % 2 == 0 ? -3.5f : 3.5f;
            Ribbon("Grid " + k, root, t, side - 1.5f, side + 1.5f, 0.09f, white, i => i == gi, 0.1f);
        }
    }

    // ---------- Ribbon: a flat strip following the track, from "a" to "b" meters across ----------
    // include = which track points get a piece (null = all of them)
    static void Ribbon(string name, Transform root, Track t, float a, float b, float y, Material mat,
                       System.Func<int, bool> include, float vScale)
    {
        Ribbon(name, root, t, i => a, i => b, y, mat, include, vScale);   // same width everywhere
    }

    // Same, but "a" and "b" can change along the track (used for the pit lane)
    static void Ribbon(string name, Transform root, Track t, System.Func<int, float> a, System.Func<int, float> b, float y,
                       Material mat, System.Func<int, bool> include, float vScale)
    {
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
        int n = t.Count;
        for (int i = 0; i < n; i++)
        {
            if (include != null && !include(i)) continue;
            int j = (i + 1) % n;                                                   // next point
            Vector3 up = Vector3.up * y;
            Vector3 ai = t.points[i] + t.right[i] * a(i) + up, bi = t.points[i] + t.right[i] * b(i) + up;   // 4 corners of
            Vector3 aj = t.points[j] + t.right[j] * a(j) + up, bj = t.points[j] + t.right[j] * b(j) + up;   // this little piece
            float v0 = t.dist[i] * vScale, v1 = (j == 0 ? t.length : t.dist[j]) * vScale;                  // texture position
            Quad(v, uv, tri, ai, aj, bj, bi, new Vector2(0, v0), new Vector2(0, v1), new Vector2(1, v1), new Vector2(1, v0));
        }
        MakeMesh(name, root, v, uv, tri, mat, false);
    }

    // ---------- Wall: a barrier (seen from both sides) plus a glowing strip on top ----------
    static void Wall(string name, Transform root, Track t, System.Func<int, float> offsetAt, float height, float thick,
                     Material mat, Material neon, System.Func<int, bool> include = null)
    {
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
        int n = t.Count;
        for (int i = 0; i < n; i++)
        {
            if (include != null && !include(i)) continue;
            int j = (i + 1) % n;
            float oi = offsetAt(i), oj = offsetAt(j);
            float u0 = t.dist[i] / 6f, u1 = (j == 0 ? t.length : t.dist[j]) / 6f;   // stripes repeat every 6 m
            foreach (float side in new[] { -thick * 0.5f, thick * 0.5f })          // the two faces of the wall
            {
                Vector3 pi = t.points[i] + t.right[i] * (oi + side);
                Vector3 pj = t.points[j] + t.right[j] * (oj + side);
                Vector3 h = Vector3.up * height;
                Quad(v, uv, tri, pi, pi + h, pj + h, pj, new Vector2(u0, 0), new Vector2(u0, 1), new Vector2(u1, 1), new Vector2(u1, 0));   // front
                Quad(v, uv, tri, pj, pj + h, pi + h, pi, new Vector2(u1, 0), new Vector2(u1, 1), new Vector2(u0, 1), new Vector2(u0, 0));   // back
            }
        }
        MakeMesh(name, root, v, uv, tri, mat, true);
        Ribbon(name + " Neon", root, t, i => offsetAt(i) - thick * 0.5f, i => offsetAt(i) + thick * 0.5f, height + 0.01f, neon, include, 0.1f);
    }

    // Add a 4-corner piece (2 triangles)
    static void Quad(List<Vector3> v, List<Vector2> uv, List<int> tri,
                     Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
    {
        int s = v.Count;
        v.Add(a); v.Add(b); v.Add(c); v.Add(d);
        uv.Add(ua); uv.Add(ub); uv.Add(uc); uv.Add(ud);
        tri.Add(s); tri.Add(s + 1); tri.Add(s + 2);   // triangle 1
        tri.Add(s); tri.Add(s + 2); tri.Add(s + 3);   // triangle 2
    }

    // Turn the points and triangles into an object in the world
    static void MakeMesh(string name, Transform root, List<Vector3> v, List<Vector2> uv, List<int> tri, Material mat, bool shadows)
    {
        var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.SetVertices(v);
        mesh.SetUVs(0, uv);
        mesh.SetTriangles(tri, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        var go = new GameObject(name);
        go.transform.SetParent(root, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    // ==================== START GANTRY with the 5 red start lights ====================
    // Returns the 5 lamps so RaceManager can switch them on and off
    public static Renderer[] BuildGantry(Transform root, Track t)
    {
        float leftSide = -(t.wallLeft[0] - 0.4f), rightSide = t.wallRight[0] + 0.6f;   // where the 2 legs stand
        float mid = (leftSide + rightSide) * 0.5f, span = (rightSide - leftSide) * 0.5f;
        var metal = Art.Mat(new Color(0.15f, 0.15f, 0.18f), 0.7f, 0.8f);

        var g = new GameObject("Start Gantry").transform;
        g.SetParent(root, false);
        g.position = t.points[0];                                  // on the start line
        g.rotation = Quaternion.LookRotation(t.forward[0]);        // local +x = across the track

        CarFactory.Part(g, PrimitiveType.Cube, metal, new Vector3(leftSide, 4f, 0), new Vector3(0.8f, 8f, 0.8f));                 // left leg
        CarFactory.Part(g, PrimitiveType.Cube, metal, new Vector3(rightSide, 4f, 0), new Vector3(0.8f, 8f, 0.8f));                // right leg
        CarFactory.Part(g, PrimitiveType.Cube, metal, new Vector3(mid, 7.6f, 0), new Vector3(span * 2f, 1.6f, 0.8f));             // beam
        CarFactory.Part(g, PrimitiveType.Cube, Art.Glow(Neon, 3f), new Vector3(mid, 6.75f, 0), new Vector3(span * 2f, 0.1f, 0.85f));   // neon underneath
        CarFactory.Part(g, PrimitiveType.Cube, Art.Mat(new Color(0.02f, 0.02f, 0.02f), 0.6f), new Vector3(0, 7.6f, -0.45f), new Vector3(9f, 1.4f, 0.1f));   // black light panel

        var lamps = new Renderer[5];
        var off = Art.Mat(new Color(0.12f, 0.02f, 0.02f), 0.8f);                                    // dark red = light off
        for (int k = 0; k < 5; k++)
        {
            var lamp = CarFactory.Part(g, PrimitiveType.Sphere, off, new Vector3((k - 2) * 1.6f, 7.6f, -0.55f), Vector3.one * 0.9f);   // 1.6 m apart, facing the grid
            lamps[k] = lamp.GetComponent<Renderer>();
        }
        return lamps;
    }

    // ==================== SCENERY ====================
    public static void BuildScenery(Transform root, Track t)
    {
        Grandstands(root, t);
        PitBuilding(root, t);
        LightPoles(root, t);
        Trees(root, t);
    }

    // 5 grandstands on the outside of the main straight, full of animated fans
    static void Grandstands(Transform root, Track t)
    {
        var crowd = Art.Textured(Art.Crowd(), new Vector2(20f, 1f), 0.1f);
        var concrete = Art.Mat(new Color(0.55f, 0.55f, 0.58f), 0.2f);
        var roof = Art.Mat(new Color(0.9f, 0.9f, 0.92f), 0.6f, 0.4f);

        for (int s = 0; s < 5; s++)
        {
            int i = t.Wrap(-40 + s * 16);                                       // one every 32 m
            var stand = new GameObject("Grandstand").transform;
            stand.SetParent(root, false);
            stand.position = t.points[i] + t.right[i] * (t.wallOffset + 6f);    // 6 m behind the right wall
            stand.rotation = Quaternion.LookRotation(t.forward[i]);             // local +x = away from the track

            for (int k = 0; k < 7; k++)                                         // 7 steps, each higher and further back
            {
                float stepHeight = 0.9f + k * 1.1f;
                CarFactory.Part(stand, PrimitiveType.Cube, crowd, new Vector3(k * 1.4f, stepHeight * 0.5f, 0f), new Vector3(1.4f, stepHeight, 30f));
            }
            CarFactory.Part(stand, PrimitiveType.Cube, roof, new Vector3(4.5f, 9.5f, 0f), new Vector3(12f, 0.3f, 31f));                     // roof
            CarFactory.Part(stand, PrimitiveType.Cube, concrete, new Vector3(10f, 4.8f, -14f), new Vector3(0.4f, 9.6f, 0.4f));              // roof posts
            CarFactory.Part(stand, PrimitiveType.Cube, concrete, new Vector3(10f, 4.8f, 14f), new Vector3(0.4f, 9.6f, 0.4f));
            CarFactory.Part(stand, PrimitiveType.Cube, Art.Glow(new Color(1f, 0.3f, 0.1f), 3f), new Vector3(-1f, 9.3f, 0f), new Vector3(0.2f, 0.2f, 31f));   // orange light strip

            // 6 animated fans on each of steps 1..6, looking at the track
            var fans = stand.gameObject.AddComponent<FanCrowd>();
            var fanRandom = new System.Random(100 + s);
            for (int k = 1; k < 7; k++)
                for (int f = 0; f < 6; f++)
                {
                    float along = -14f + (float)fanRandom.NextDouble() * 28f;     // random spot along the stand
                    fans.AddFan(new Vector3(k * 1.4f - 0.2f, 0.9f + k * 1.1f, along), -90f, fanRandom);
                }
        }
    }

    // The long white building with the garages, behind the pit lane
    static void PitBuilding(Transform root, Track t)
    {
        int i = t.Wrap(30);
        var pit = new GameObject("Pit Building").transform;
        pit.SetParent(root, false);
        pit.position = t.points[i] - t.right[i] * (Track.PitLaneWall + 0.3f + 4.5f);   // front wall touches the pit lane
        pit.rotation = Quaternion.LookRotation(t.forward[i]);
        CarFactory.Part(pit, PrimitiveType.Cube, Art.Mat(new Color(0.85f, 0.86f, 0.9f), 0.5f, 0.2f), new Vector3(0, 4f, 0), new Vector3(9f, 8f, 190f));       // building
        CarFactory.Part(pit, PrimitiveType.Cube, Art.Glow(new Color(0.3f, 0.6f, 1f), 2.5f), new Vector3(4.55f, 7.4f, 0), new Vector3(0.1f, 0.5f, 186f));      // blue light strip
        CarFactory.Part(pit, PrimitiveType.Cube, Art.Mat(new Color(0.06f, 0.06f, 0.08f), 0.8f), new Vector3(4.55f, 2.6f, 0), new Vector3(0.1f, 4.6f, 186f));  // dark open garages
        CarFactory.Part(pit, PrimitiveType.Cube, Art.Mat(new Color(0.2f, 0.2f, 0.22f), 0.6f, 0.5f), new Vector3(1f, 8.3f, 0), new Vector3(11f, 0.6f, 192f)); // roof
    }

    // A light pole every 90 m, switching sides each time
    static void LightPoles(Transform root, Track t)
    {
        var pole = Art.Mat(new Color(0.3f, 0.3f, 0.33f), 0.6f, 0.7f);
        var lamp = Art.Glow(new Color(1f, 0.85f, 0.6f), 6f);
        for (int i = 0, k = 0; i < t.Count; i += 45, k++)
        {
            float side = k % 2 == 0 ? 1f : -1f;                                     // +1 right, -1 left
            if (side < 0f && t.InPitZone(i)) continue;                             // not in the pit lane
            float wall = side > 0f ? t.wallRight[i] : t.wallLeft[i];
            var post = new GameObject("Light Pole").transform;
            post.SetParent(root, false);
            post.position = t.points[i] + t.right[i] * side * (wall + 2.5f);       // 2.5 m behind the wall
            post.rotation = Quaternion.LookRotation(-t.right[i] * side);           // arm points over the track
            CarFactory.Part(post, PrimitiveType.Cylinder, pole, new Vector3(0, 5f, 0), new Vector3(0.25f, 5f, 0.25f));   // 10 m pole
            CarFactory.Part(post, PrimitiveType.Cube, pole, new Vector3(0, 10f, 1f), new Vector3(0.2f, 0.2f, 2.2f));     // arm
            CarFactory.Part(post, PrimitiveType.Cube, lamp, new Vector3(0, 9.85f, 1.9f), new Vector3(0.6f, 0.15f, 1f));  // glowing lamp
        }
    }

    // 220 trees scattered around, but not too close to the track or the paddock
    static void Trees(Transform root, Track t)
    {
        var trunk = Art.Mat(new Color(0.3f, 0.2f, 0.12f), 0.1f);
        var leavesA = Art.Mat(new Color(0.09f, 0.24f, 0.1f), 0.2f);    // dark green
        var leavesB = Art.Mat(new Color(0.16f, 0.32f, 0.11f), 0.2f);   // lighter green
        Bounds area = TrackBounds(t);
        var rnd = new System.Random(7);
        var up = Quaternion.Euler(0f, 0f, 90f);                          // Lathe shapes lie along X: this stands them up

        int placed = 0, tries = 0;
        while (placed < 220 && tries < 3000)
        {
            tries++;
            float x = Mathf.Lerp(area.min.x - 150f, area.max.x + 150f, (float)rnd.NextDouble());
            float z = Mathf.Lerp(area.min.z - 150f, area.max.z + 150f, (float)rnd.NextDouble());
            Vector3 p = new Vector3(x, 0f, z);
            int near = t.Nearest(p, -1);
            float keepAway = t.wallOffset + (t.InPitZone(near) ? 70f : 22f);   // further away near the paddock buildings
            if ((t.points[near] - p).magnitude < keepAway) continue;

            var tree = new GameObject("Tree").transform;
            tree.SetParent(root, false);
            tree.position = p;
            tree.localScale = Vector3.one * (0.8f + (float)rnd.NextDouble() * 0.8f);   // random size
            tree.rotation = Quaternion.Euler(0f, (float)rnd.NextDouble() * 360f, 0f);   // random turn

            if (placed % 3 != 0)
            {
                // Pine tree (2 out of 3): trunk + 3 stacked cones
                MeshKit.Show(tree, "Trunk", TrunkMesh(), trunk, Vector3.zero).localRotation = up;
                MeshKit.Show(tree, "Leaves", ConeMesh(2.7f, 3.6f), leavesA, new Vector3(0, 1.8f, 0)).localRotation = up;
                MeshKit.Show(tree, "Leaves", ConeMesh(2.1f, 3.0f), leavesB, new Vector3(0, 3.4f, 0)).localRotation = up;
                MeshKit.Show(tree, "Leaves", ConeMesh(1.4f, 2.6f), leavesA, new Vector3(0, 4.9f, 0)).localRotation = up;
            }
            else
            {
                // Round tree (1 out of 3): trunk + a cluster of 4 blobs
                MeshKit.Show(tree, "Trunk", TrunkMesh(), trunk, Vector3.zero).localRotation = up;
                CarFactory.Part(tree, PrimitiveType.Sphere, leavesB, new Vector3(0, 4.2f, 0), new Vector3(4.2f, 3.6f, 4.2f));
                CarFactory.Part(tree, PrimitiveType.Sphere, leavesA, new Vector3(1.2f, 4.8f, 0.6f), new Vector3(2.8f, 2.6f, 2.8f));
                CarFactory.Part(tree, PrimitiveType.Sphere, leavesA, new Vector3(-1.0f, 5.0f, -0.7f), new Vector3(2.6f, 2.4f, 2.6f));
                CarFactory.Part(tree, PrimitiveType.Sphere, leavesB, new Vector3(0.2f, 5.8f, 0.1f), new Vector3(2.4f, 2.2f, 2.4f));
            }
            placed++;
        }
    }

    // Tree shapes are made once and shared by every tree
    static Mesh trunkMesh;
    static readonly Dictionary<float, Mesh> cones = new Dictionary<float, Mesh>();

    static Mesh TrunkMesh()
    {
        if (trunkMesh == null)   // a 3.2 m tall trunk, thinner at the top
            trunkMesh = MeshKit.Lathe(new[] { new Vector2(0f, 0.05f), new Vector2(0f, 0.28f), new Vector2(3.2f, 0.16f), new Vector2(3.2f, 0.05f) }, 10);
        return trunkMesh;
    }

    static Mesh ConeMesh(float radius, float height)
    {
        if (!cones.TryGetValue(radius, out Mesh m))   // not made yet? make it and remember it
        {
            m = MeshKit.Lathe(new[] { new Vector2(0f, 0.05f), new Vector2(0f, radius), new Vector2(height * 0.12f, radius * 0.97f), new Vector2(height, 0.03f) }, 14);
            cones[radius] = m;
        }
        return m;
    }

    // ==================== HILLS on the horizon ====================
    // 36 huge squashed spheres in a ring 1.2 - 1.7 km away; the fog makes them look far
    public static void BuildHills(Transform root, Vector3 centre)
    {
        var rnd = new System.Random(11);
        var hillA = Art.Mat(new Color(0.2f, 0.3f, 0.22f), 0.05f);
        var hillB = Art.Mat(new Color(0.26f, 0.32f, 0.3f), 0.05f);
        for (int k = 0; k < 36; k++)
        {
            float angle = k / 36f * Mathf.PI * 2f + (float)rnd.NextDouble() * 0.1f;   // all the way around
            float distance = 1200f + (float)rnd.NextDouble() * 500f;
            float width = 250f + (float)rnd.NextDouble() * 350f, height = 90f + (float)rnd.NextDouble() * 200f;
            Vector3 pos = new Vector3(centre.x + Mathf.Cos(angle) * distance, -height * 0.25f, centre.z + Mathf.Sin(angle) * distance);   // a bit sunk into the ground
            var hill = CarFactory.Part(root, PrimitiveType.Sphere, k % 2 == 0 ? hillA : hillB, pos, new Vector3(width, height, width));
            hill.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    // A box around the whole track (used for the mini-map, trees, city)
    public static Bounds TrackBounds(Track t)
    {
        var b = new Bounds(t.points[0], Vector3.zero);
        foreach (var p in t.points) b.Encapsulate(p);
        return b;
    }
}
