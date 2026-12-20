using System.Collections.Generic;
using UnityEngine;

// ============================================================
// Track = the SHAPE of the circuit (no graphics here).
// How it works:
//   1. We list 16 corner points (seen from above).
//   2. We draw a smooth curve through them.
//   3. We cut that curve into points every 2 meters.
// Cars and AI use these points to know where the road is.
// Want a different circuit? Just move the points in "Corners"!
// ============================================================
public class Track : MonoBehaviour
{
    public const float Step = 2f;       // meters between two centre-line points
    public float width = 16f;           // road width in meters
    public float wallOffset = 14f;      // meters from the centre of the road to the wall

    // Filled in by Build(). Index 0 = the start/finish line.
    [HideInInspector] public Vector3[] points;   // the centre line of the road
    [HideInInspector] public Vector3[] forward;  // which way the road goes at each point
    [HideInInspector] public Vector3[] right;    // the direction to the right side of the road
    [HideInInspector] public float[] dist;       // meters from the start line
    [HideInInspector] public float length;       // meters in one lap
    [HideInInspector] public float[] wallLeft;   // centre -> left wall (bigger next to the pit lane)
    [HideInInspector] public float[] wallRight;  // centre -> right wall

    // ---------- PIT LANE (on the left of the start/finish straight) ----------
    // These numbers count track points from the start line (1 point = 2 m, negative = before the line)
    public const int PitStart = -40, PitEnd = 100;          // where the pit lane begins / ends
    public const int PitWallStart = -25, PitWallEnd = 85;   // the concrete wall between track and pits
    public const float PitWallSide = -11f;                  // that wall is 11 m LEFT of the centre line
    public const float PitLaneSide = -16.5f;                // middle of the pit lane (where the boxes are)
    public const float PitLaneWall = 22f;                   // the garages are 22 m left of the centre
    public const float PitSpeed = 22.2f;                    // pit speed limit: 22.2 m/s = 80 km/h

    public int Count => points.Length;   // how many points the track has

    const float Scale = 1.6f;            // make the whole circuit 1.6x bigger

    // The circuit seen from above (x, z) in meters, before scaling. Point 1 = start line.
    static readonly Vector2[] Corners =
    {
        new Vector2(-90, 0),   new Vector2(0, 0),     new Vector2(150, 0),   new Vector2(260, 20),
        new Vector2(320, 90),  new Vector2(300, 170), new Vector2(220, 200), new Vector2(170, 260),
        new Vector2(200, 330), new Vector2(150, 400), new Vector2(40, 410),  new Vector2(-60, 360),
        new Vector2(-80, 270), new Vector2(-20, 210), new Vector2(-90, 140), new Vector2(-140, 60),
    };

    // Corner number i as a 3D point (wraps around, so -1 = the last corner)
    Vector3 Corner(int i)
    {
        int n = Corners.Length;
        Vector2 c = Corners[((i % n) + n) % n] * Scale;
        return new Vector3(c.x, 0f, c.y);
    }

    public void Build()
    {
        // ---------- 1) Smooth curve through the corners (20 small steps between each pair) ----------
        var smooth = new List<Vector3>();
        int n = Corners.Length;
        for (int i = 0; i < n; i++)
        {
            Vector3 p0 = Corner(i - 1), p1 = Corner(i), p2 = Corner(i + 1), p3 = Corner(i + 2);
            for (int s = 0; s < 20; s++) smooth.Add(CatmullRom(p0, p1, p2, p3, s / 20f));
        }

        // ---------- 2) Re-cut the curve so the points are exactly 2 m apart ----------
        var even = new List<Vector3> { smooth[0] };
        float need = Step;                                    // distance still needed until the next point
        for (int i = 0; i < smooth.Count; i++)
        {
            Vector3 a = smooth[i], b = smooth[(i + 1) % smooth.Count];
            float seg = Vector3.Distance(a, b), used = 0f;    // this little piece of curve
            while (seg - used >= need)                        // a new point fits on this piece
            {
                used += need;
                even.Add(Vector3.Lerp(a, b, used / seg));
                need = Step;
            }
            need -= seg - used;                               // carry the leftover to the next piece
        }
        if (Vector3.Distance(even[even.Count - 1], even[0]) < Step * 0.5f) even.RemoveAt(even.Count - 1);   // no double point at the end

        // ---------- 3) Make point 0 the start / finish line ----------
        Vector3 start = Corner(1);
        int startIdx = 0; float best = float.MaxValue;
        for (int i = 0; i < even.Count; i++)
        {
            float d = (even[i] - start).sqrMagnitude;
            if (d < best) { best = d; startIdx = i; }         // closest point to corner 1
        }
        int count = even.Count;
        points = new Vector3[count];
        for (int i = 0; i < count; i++) points[i] = even[(i + startIdx) % count];   // rotate the list

        // ---------- 4) Direction, right side and distance at every point ----------
        forward = new Vector3[count];
        right = new Vector3[count];
        dist = new float[count];
        for (int i = 0; i < count; i++)
        {
            Vector3 f = points[(i + 1) % count] - points[(i - 1 + count) % count];   // next point - previous point
            f.y = 0f;
            forward[i] = f.normalized;
            right[i] = Vector3.Cross(Vector3.up, forward[i]);                         // 90 degrees to the right
            if (i > 0) dist[i] = dist[i - 1] + Vector3.Distance(points[i - 1], points[i]);
        }
        length = dist[count - 1] + Vector3.Distance(points[count - 1], points[0]);

        // ---------- 5) Walls: the left wall moves out on the main straight to make room for the pit lane ----------
        wallLeft = new float[count];
        wallRight = new float[count];
        for (int i = 0; i < count; i++)
        {
            wallRight[i] = wallOffset;
            int r = PitRel(i);
            float open = 0f;                                                       // 0 = normal wall, 1 = fully moved out
            if (r >= PitStart && r <= PitEnd) open = Mathf.Clamp01(Mathf.Min(r - PitStart, PitEnd - r) / 12f);   // smooth over 12 points
            wallLeft[i] = Mathf.Lerp(wallOffset, PitLaneWall, open);
        }
    }

    // ---------- Pit lane helpers ----------
    public int PitRel(int i) { int r = Wrap(i); if (r > Count / 2) r -= Count; return r; }                // point i counted from the start line (- = before)
    public bool InPitZone(int i) { int r = PitRel(i); return r >= PitStart && r <= PitEnd; }              // is point i next to the pit lane?
    public bool HasPitWall(int i) { int r = PitRel(i); return r >= PitWallStart && r <= PitWallEnd; }     // is there a pit wall at point i?
    public int PitBoxIndex(int team) => Wrap(20 + team * 8);                                              // each team's box: 8 points (16 m) apart
    public Vector3 PitBoxPosition(int team) { int i = PitBoxIndex(team); return points[i] + right[i] * PitLaneSide; }

    // Smooth curve maths (Catmull-Rom): a point between p1 and p2, t = 0..1
    static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float t2 = t * t, t3 = t2 * t;
        return 0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
    }

    // Which centre-line point is closest to "pos"?
    // hint = the point the car was near last frame (we only search around it = fast). -1 = search all.
    public int Nearest(Vector3 pos, int hint)
    {
        int n = Count, bestI = 0;
        float bestD = float.MaxValue;
        if (hint < 0)
        {
            for (int i = 0; i < n; i++)                      // check every point
            {
                float d = (points[i] - pos).sqrMagnitude;
                if (d < bestD) { bestD = d; bestI = i; }
            }
        }
        else
        {
            for (int k = -40; k <= 40; k++)                  // only check 40 points before/after the hint
            {
                int i = ((hint + k) % n + n) % n;
                float d = (points[i] - pos).sqrMagnitude;
                if (d < bestD) { bestD = d; bestI = i; }
            }
        }
        return bestI;
    }

    // How many meters into the lap "pos" is (0 .. length)
    public float LocalDistance(Vector3 pos, int i)
    {
        float d = dist[i] + Vector3.Dot(pos - points[i], forward[i]);
        if (d < 0f) d += length;
        if (d >= length) d -= length;
        return d;
    }

    // Keep an index inside 0..Count-1 (so Count+5 becomes 5, and -1 becomes Count-1)
    public int Wrap(int i) => ((i % Count) + Count) % Count;
}
