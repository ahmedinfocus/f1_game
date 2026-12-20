using System.Collections.Generic;
using UnityEngine;

// ============================================================
// CityBuilder = the buildings that make the circuit look cool:
//   Skyline      : ~36 glass skyscrapers with glowing windows
//   ControlTower : race control tower next to the pit exit
//   Hospitality  : 4 team buildings behind the garages (team colours)
//   Bridge       : a glowing bridge over the back straight
// ============================================================
public static class CityBuilder
{
    public static void Build(Transform root, Track track, Bounds trackArea, Color[] teamColors)
    {
        var city = new GameObject("City").transform;
        city.SetParent(root, false);

        Skyline(city, trackArea);
        ControlTower(city, track);
        Hospitality(city, track, teamColors);
        Bridge(city, track);
    }

    // A rounded box STANDING UP: width (x), depth (z), height (y), with its base at "basePos".
    // roundness: 2.3 = round tower, 8 = square-ish
    static Transform StandingBox(Transform parent, string name, float width, float depth, float height, float roundness,
                                 Material mat, Vector3 basePos, bool shadows = true)
    {
        var mesh = MeshKit.RoundBox(width, depth, height, roundness);        // RoundBox is built lying along Z...
        var part = MeshKit.Show(parent, name, mesh, mat, basePos + Vector3.up * height * 0.5f, shadows);
        part.localRotation = Quaternion.Euler(-90f, 0f, 0f);                // ...so tip it up to stand along Y
        return part;
    }

    // ---------- SKYLINE ----------
    static void Skyline(Transform city, Bounds area)
    {
        var rnd = new System.Random(21);   // fixed seed = same city every time

        // 4 facade styles: (window light colour, glass tint)
        var looks = new[]
        {
            (Art.Windows(1, new Color(1f, 0.85f, 0.55f)), new Color(0.45f, 0.55f, 0.7f)),    // warm lights, blue glass
            (Art.Windows(2, new Color(0.7f, 0.85f, 1f)),  new Color(0.3f, 0.4f, 0.55f)),     // cool lights, dark glass
            (Art.Windows(3, new Color(1f, 0.95f, 0.8f)),  new Color(0.6f, 0.62f, 0.65f)),    // white lights, silver glass
            (Art.Windows(4, new Color(0.55f, 1f, 0.95f)), new Color(0.25f, 0.35f, 0.45f)),   // teal lights
        };

        var used = new List<Vector3>();
        int tries = 0;
        while (used.Count < 36 && tries < 2000)
        {
            tries++;
            // First 28 towers behind the grandstands (south), last 8 on the far side (north)
            bool farSide = used.Count >= 28;
            float x = Mathf.Lerp(area.min.x - 250f, area.max.x + 250f, (float)rnd.NextDouble());
            float z = farSide ? area.max.z + Mathf.Lerp(300f, 600f, (float)rnd.NextDouble())
                              : area.min.z - Mathf.Lerp(250f, 650f, (float)rnd.NextDouble());
            Vector3 spot = new Vector3(x, 0f, z);

            // Keep towers at least 60 m apart
            bool tooClose = false;
            foreach (var other in used) if ((other - spot).sqrMagnitude < 60f * 60f) { tooClose = true; break; }
            if (tooClose) continue;
            used.Add(spot);

            float width = Mathf.Lerp(22f, 48f, (float)rnd.NextDouble());
            float depth = Mathf.Lerp(22f, 48f, (float)rnd.NextDouble());
            float middleness = 1f - Mathf.Clamp01(Mathf.Abs(x - area.center.x) / (area.extents.x + 250f));   // 1 = in the middle
            float height = Mathf.Lerp(45f, 120f, (float)rnd.NextDouble()) + middleness * 120f;              // tallest in the middle
            float roundness = rnd.NextDouble() < 0.35 ? 2.3f : 8f;                                          // 35% are round towers
            var look = looks[rnd.Next(looks.Length)];
            float turn = (float)rnd.NextDouble() * 90f;
            Tower(city, spot, width, depth, height, roundness, look.Item1, look.Item2, turn, rnd);
        }
    }

    static void Tower(Transform parent, Vector3 pos, float w, float d, float h, float roundness,
                      Texture2D windows, Color tint, float yaw, System.Random rnd)
    {
        float perimeter = 2f * (w + d);
        var glass = Art.Building(windows, tint, new Vector2(perimeter / 56f, h / 56f), 1.6f);   // windows about 3.5 m apart
        var tower = new GameObject("Skyscraper").transform;
        tower.SetParent(parent, false);
        tower.position = pos;
        tower.rotation = Quaternion.Euler(0f, yaw, 0f);

        StandingBox(tower, "Body", w, d, h, roundness, glass, Vector3.zero, false);

        // A random top: 0 = smaller block on top, 1 = glowing crown, 2 = nothing extra
        int style = rnd.Next(3);
        if (style == 0)
            StandingBox(tower, "Top", w * 0.65f, d * 0.65f, h * 0.18f, roundness, glass, new Vector3(0f, h, 0f), false);
        else if (style == 1)
        {
            Color c = Color.HSVToRGB((float)rnd.NextDouble(), 0.6f, 1f);                       // random bright colour
            StandingBox(tower, "Crown", w * 1.02f, d * 1.02f, 2f, roundness, Art.Glow(c, 3f), new Vector3(0f, h - 2f, 0f), false);
        }

        // Antenna with a red warning light on top
        var roof = Art.Mat(new Color(0.15f, 0.16f, 0.2f), 0.6f, 0.5f);
        MeshKit.Show(tower, "Antenna", MeshKit.Tube(new[] { new Vector3(0f, h, 0f), new Vector3(0f, h + 25f, 0f) }, 0.4f, 8), roof, Vector3.zero, false);
        CarFactory.Part(tower, PrimitiveType.Sphere, Art.Glow(new Color(1f, 0.1f, 0.05f), 6f), new Vector3(0f, h + 25f, 0f), Vector3.one * 1.6f);
    }

    // ---------- RACE CONTROL TOWER (tall shaft + glass cab on top) ----------
    static void ControlTower(Transform parent, Track track)
    {
        int i = track.Wrap(Track.PitEnd - 10);                                 // near the pit exit
        var tower = new GameObject("Control Tower").transform;
        tower.SetParent(parent, false);
        tower.position = track.points[i] - track.right[i] * (Track.PitLaneWall + 22f);   // behind the garages
        tower.rotation = Quaternion.LookRotation(track.right[i]);

        var white = Art.Mat(new Color(0.9f, 0.9f, 0.93f), 0.6f, 0.2f);
        var glass = Art.Building(Art.Windows(9, new Color(0.6f, 0.85f, 1f)), new Color(0.3f, 0.45f, 0.6f), new Vector2(3f, 1f), 2.2f);
        var neon = Art.Glow(new Color(0.1f, 0.85f, 1f), 4f);

        //                  name    width  depth  height  round  material  base height
        StandingBox(tower, "Shaft", 7f,    7f,    40f,    2.4f,  white,    Vector3.zero);
        StandingBox(tower, "Ring",  18.4f, 18.4f, 0.4f,   2.4f,  neon,     new Vector3(0f, 39.4f, 0f));
        StandingBox(tower, "Cab",   18f,   18f,   7f,     2.4f,  glass,    new Vector3(0f, 39.5f, 0f));
        StandingBox(tower, "Roof",  21f,   21f,   1.2f,   2.4f,  white,    new Vector3(0f, 46.4f, 0f));
        MeshKit.Show(tower, "Mast", MeshKit.Tube(new[] { new Vector3(0f, 47f, 0f), new Vector3(0f, 60f, 0f) }, 0.3f, 8), white, Vector3.zero);
        CarFactory.Part(tower, PrimitiveType.Sphere, Art.Glow(new Color(1f, 0.1f, 0.05f), 6f), new Vector3(0f, 60f, 0f), Vector3.one * 1.2f);   // red light
    }

    // ---------- TEAM HOSPITALITY (one 2-floor building per team) ----------
    static void Hospitality(Transform parent, Track track, Color[] teamColors)
    {
        for (int k = 0; k < teamColors.Length; k++)
        {
            int i = track.Wrap(-8 + k * 24);                                   // spread along the paddock, 48 m apart
            var b = new GameObject("Team Hospitality").transform;
            b.SetParent(parent, false);
            b.position = track.points[i] - track.right[i] * (Track.PitLaneWall + 22f);
            b.rotation = Quaternion.LookRotation(track.forward[i]);           // long side along the track

            Color c = teamColors[k];
            var paint = Art.Mat(c, 0.8f, 0.3f);
            var glass = Art.Building(Art.Windows(20 + k, new Color(1f, 0.9f, 0.7f)), new Color(0.25f, 0.3f, 0.38f), new Vector2(5f, 1f), 1.8f);
            var stripe = Art.Glow(Color.Lerp(c, Color.white, 0.3f), 3f);
            var roof = Art.Mat(new Color(0.85f, 0.85f, 0.88f), 0.5f);

            //                   name            width  height depth  round  material  centre
            MeshKit.Show(b, "Ground Floor", MeshKit.RoundBox(14f,   4.5f,  40f,   6f), glass,  new Vector3(0f, 2.25f, 0f));
            MeshKit.Show(b, "Upper Floor",  MeshKit.RoundBox(16f,   4.5f,  42f,   6f), paint,  new Vector3(0f, 6.75f, 0f));
            MeshKit.Show(b, "Glow",         MeshKit.RoundBox(16.2f, 0.35f, 42.2f, 6f), stripe, new Vector3(0f, 4.6f, 0f));
            MeshKit.Show(b, "Roof Terrace", MeshKit.RoundBox(15f,   0.4f,  40f,   6f), roof,   new Vector3(0f, 9.2f, 0f));
        }
    }

    // ---------- BRIDGE over the straightest part of the back half of the track ----------
    static void Bridge(Transform parent, Track track)
    {
        // Find the straightest spot (smallest change in direction over 60 m)
        int best = 0; float bestTurn = float.MaxValue;
        for (int i = track.Count / 3; i < track.Count * 2 / 3; i++)
        {
            float turn = Vector3.Angle(track.forward[track.Wrap(i - 15)], track.forward[track.Wrap(i + 15)]);
            if (turn < bestTurn) { bestTurn = turn; best = i; }
        }

        float left = track.wallLeft[best] + 3f, right = track.wallRight[best] + 3f;   // pillars 3 m outside the walls
        float span = left + right;
        var b = new GameObject("Bridge").transform;
        b.SetParent(parent, false);
        b.position = track.points[best] + track.right[best] * ((right - left) * 0.5f);   // centred between the pillars
        b.rotation = Quaternion.LookRotation(track.forward[best]);                       // local +x = across the track

        var white = Art.Mat(new Color(0.92f, 0.92f, 0.95f), 0.6f, 0.2f);
        var dark = Art.Mat(new Color(0.06f, 0.06f, 0.08f), 0.8f, 0.3f);
        var check = Art.Textured(Art.Checker(32, 2), Vector2.one, 0.4f);
        var neon = Art.Glow(new Color(0.1f, 0.85f, 1f), 4f);

        StandingBox(b, "Pillar L", 2.5f, 3f, 9f, 4f, white, new Vector3(-span * 0.5f, 0f, 0f));
        StandingBox(b, "Pillar R", 2.5f, 3f, 9f, 4f, white, new Vector3(span * 0.5f, 0f, 0f));
        MeshKit.Show(b, "Deck",         MeshKit.RoundBox(span + 4f,   2.6f, 5f,   6f), white, new Vector3(0f, 10f, 0f));     // the walkway
        MeshKit.Show(b, "Screen Front", MeshKit.RoundBox(span * 0.7f, 2f,   0.2f, 6f), dark,  new Vector3(0f, 10f, -2.6f));
        MeshKit.Show(b, "Screen Back",  MeshKit.RoundBox(span * 0.7f, 2f,   0.2f, 6f), dark,  new Vector3(0f, 10f, 2.6f));
        MeshKit.Show(b, "Banner Front", MeshKit.RoundBox(span * 0.68f, 1.3f, 0.1f, 6f), check, new Vector3(0f, 10f, -2.75f)); // chequered banners
        MeshKit.Show(b, "Banner Back",  MeshKit.RoundBox(span * 0.68f, 1.3f, 0.1f, 6f), check, new Vector3(0f, 10f, 2.75f));
        MeshKit.Show(b, "Neon",         MeshKit.RoundBox(span + 4f,   0.2f, 5.1f, 6f), neon,  new Vector3(0f, 8.65f, 0f));    // glowing underside
        MeshKit.Show(b, "Arch", MeshKit.Tube(ArchPoints(span * 0.5f + 2f, 11.3f, 6f), 0.3f, 10), white, Vector3.zero);
    }

    // Points along an arch (a parabola): from -halfSpan to +halfSpan, "rise" meters high in the middle
    static Vector3[] ArchPoints(float halfSpan, float y, float rise)
    {
        var pts = new Vector3[17];
        for (int k = 0; k <= 16; k++)
        {
            float u = k / 16f * 2f - 1f;                                   // -1 .. +1
            pts[k] = new Vector3(u * halfSpan, y + rise * (1f - u * u), 0f);
        }
        return pts;
    }
}
