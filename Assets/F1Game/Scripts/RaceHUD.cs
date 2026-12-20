using UnityEngine;

// ============================================================
// RaceHUD = everything drawn ON the screen (not in the 3D world):
//   top left    : position, lap, lap time, best lap + leaderboard
//   top right   : mini-map
//   bottom right: tyres bar, gear, speed, rev lights
//   middle      : start lights, GO!, pit messages, warnings
//   bottom left : controls help
//   end         : results table, then the podium banner
//
// It uses Unity's simple "OnGUI" system. All positions are for a
// 1920 x 1080 screen and get scaled to your real screen size.
// It only READS from RaceManager; it never changes the race.
// ============================================================
public class RaceHUD : MonoBehaviour
{
    RaceManager race;

    // Text styles (made once, inside OnGUI because Unity requires that)
    GUIStyle small, mid, big, huge, speedText, centre;
    Texture2D dot;

    static readonly Color Gold = new Color(1f, 0.8f, 0.2f);
    static readonly Color Green = new Color(0.2f, 0.9f, 0.3f);

    void Awake()
    {
        race = GetComponent<RaceManager>();
    }

    void OnGUI()
    {
        if (race == null || race.player == null) return;
        MakeStyles();

        // Pretend the screen is always 1080 pixels tall, then scale everything to fit
        float scale = Screen.height / 1080f;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        float W = Screen.width / scale, H = 1080f;

        if (race.podium.Active) { DrawCelebration(W); return; }   // podium screen replaces everything

        DrawPositionPanel();
        DrawLeaderboard();
        DrawSpeedometer(W, H);
        DrawTyres(W, H);
        DrawPitMessages(W);
        DrawMiniMap(W);
        DrawStartLights(W);
        DrawWarnings(W);
        DrawControlsHelp(H);
        if (race.state == RaceManager.State.Finished) DrawResults(W);
    }

    // ==================== TOP LEFT ====================
    void DrawPositionPanel()
    {
        Car you = race.player;
        int position = race.order.IndexOf(you) + 1;
        int lap = Mathf.Clamp(you.lapsDone + 1, 1, race.totalLaps);
        float lapTime = race.state == RaceManager.State.Countdown ? 0f : race.raceTime - you.lapStartTime;

        Box(new Rect(30, 30, 420, 200));
        Text(new Rect(50, 38, 200, 30), "POSITION", small, Gold);
        Text(new Rect(50, 58, 200, 70), $"P{position}/{race.cars.Count}", big, Color.white);
        Text(new Rect(240, 38, 200, 30), "LAP", small, Gold);
        Text(new Rect(240, 58, 200, 70), $"{lap}/{race.totalLaps}", big, Color.white);
        Text(new Rect(330, 38, 120, 30), you.teamName.ToUpper(), small, new Color(1f, 0.4f, 0.4f));
        Text(new Rect(50, 135, 340, 40), "LAP TIME  " + FormatTime(lapTime), mid, Color.white);
        Text(new Rect(50, 175, 340, 40), "BEST         " + FormatTime(you.bestLap), mid, new Color(0.7f, 0.5f, 1f));
    }

    void DrawLeaderboard()
    {
        var order = race.order;
        Box(new Rect(30, 245, 420, 20 + order.Count * 40));

        // Average speed of the leader, used to turn "meters behind" into "seconds behind"
        float leaderPace = race.raceTime > 1f && order.Count > 0 ? Mathf.Max(order[0].progress / race.raceTime, 20f) : 60f;

        for (int k = 0; k < order.Count; k++)
        {
            Car c = order[k];
            float y = 255 + k * 40;
            if (c == race.player) Box(new Rect(30, y - 2, 420, 38), 0.35f);                // highlight your row
            Text(new Rect(45, y, 40, 36), (k + 1).ToString(), mid, Color.white);            // position number
            Bar(new Rect(80, y + 4, 8, 28), c.teamColor);                                    // team colour stripe
            Text(new Rect(100, y, 200, 36), c.driverName, mid, c == race.player ? Gold : Color.white);

            string gap;
            if (c.inPitStop) gap = "IN PIT";
            else if (c.InPitLane) gap = "PIT LANE";
            else if (k == 0) gap = "Leader";
            else if (c.finished) gap = "Finished";
            else gap = $"+{(order[0].progress - c.progress) / leaderPace:0.0}s";
            Text(new Rect(300, y + 4, 140, 36), gap, small, new Color(0.8f, 0.8f, 0.8f));
        }
    }

    // ==================== BOTTOM RIGHT ====================
    void DrawSpeedometer(float W, float H)
    {
        Car you = race.player;
        Rect panel = new Rect(W - 360, H - 210, 330, 180);
        Box(panel);

        int gear = you.Gear;
        Text(new Rect(panel.x + 20, panel.y + 10, 100, 30), "GEAR", small, Gold);
        Text(new Rect(panel.x + 20, panel.y + 30, 100, 80), gear < 0 ? "R" : gear.ToString(), big, Color.white);

        float kmh = Mathf.Abs(you.speed) * 3.6f;                                             // m/s -> km/h
        Text(new Rect(panel.x, panel.y, panel.width - 20, 115), Mathf.RoundToInt(kmh).ToString(), speedText, Color.white);
        Text(new Rect(panel.x + panel.width - 90, panel.y + 112, 80, 30), "KM/H", small, Gold);

        // 14 rev lights: green, then yellow, then red (like a real F1 steering wheel)
        int lit = Mathf.RoundToInt(you.Rpm01 * 14);
        for (int k = 0; k < 14; k++)
        {
            Color c = k < 8 ? Green : k < 11 ? new Color(1f, 0.8f, 0.1f) : new Color(1f, 0.1f, 0.1f);
            if (k >= lit) c = new Color(0.25f, 0.25f, 0.25f);                              // not lit = grey
            Bar(new Rect(panel.x + 20 + k * 21.5f, panel.y + 148, 17, 16), c);
        }
    }

    void DrawTyres(float W, float H)
    {
        Car you = race.player;
        Rect panel = new Rect(W - 360, H - 290, 330, 70);
        Box(panel);

        float life = 1f - you.tyreWear;                                                      // 1 = new, 0 = dead
        Color colour = life > 0.6f ? Green : life > 0.35f ? new Color(1f, 0.8f, 0.1f) : new Color(1f, 0.15f, 0.1f);
        Text(new Rect(panel.x + 20, panel.y + 6, 200, 30), "TYRES", small, Gold);
        Text(new Rect(panel.x + 110, panel.y + 6, 200, 30), $"{Mathf.RoundToInt(life * 100f)}%", small, colour);
        Text(new Rect(panel.x + 190, panel.y + 6, 140, 30), $"PIT STOPS {you.pitStops}", small, Color.white);
        Box(new Rect(panel.x + 20, panel.y + 40, 290, 16), 0.6f);                            // empty bar
        Bar(new Rect(panel.x + 20, panel.y + 40, 290 * life, 16), colour);                   // filled part
    }

    // ==================== MIDDLE OF THE SCREEN ====================
    void DrawPitMessages(float W)
    {
        Car you = race.player;
        bool racing = race.state == RaceManager.State.Racing;

        if (you.inPitStop)                                                                    // progress bar while the crew works
        {
            Rect panel = new Rect(W / 2 - 220, 330, 440, 110);
            Box(panel, 0.7f);
            Text(new Rect(panel.x, panel.y + 8, panel.width, 50), "PIT STOP", new GUIStyle(centre) { fontSize = 42 }, Gold);
            float done = 1f - Mathf.Clamp01(you.pitTimer / you.pitDuration);
            Box(new Rect(panel.x + 30, panel.y + 70, panel.width - 60, 20), 0.6f);
            Bar(new Rect(panel.x + 30, panel.y + 70, (panel.width - 60) * done, 20), Green);
        }
        else if (race.raceTime - you.lastPitEnd < 3f)                                         // just left the box
            Text(new Rect(0, 330, W, 50), "FRESH TYRES!  GO GO GO!", new GUIStyle(centre) { fontSize = 40 }, new Color(0.3f, 1f, 0.4f));
        else if (you.InPitLane && racing)
            Text(new Rect(0, 330, W, 50), "PIT LANE  -  80 km/h limit  -  stop in your RED box", centre, new Color(1f, 0.8f, 0.2f));
        else if (racing && you.tyreWear > 0.6f && you.lapsDone < race.totalLaps - 1 && Mathf.Repeat(Time.time, 1f) < 0.65f)   // blinking
            Text(new Rect(0, 330, W, 50), "BOX BOX!  Tyres are worn  -  pit lane is on the LEFT of the start straight", centre, new Color(1f, 0.35f, 0.2f));
    }

    void DrawStartLights(float W)
    {
        if (race.state == RaceManager.State.Countdown)
        {
            Box(new Rect(W / 2 - 250, 60, 500, 120));
            for (int k = 0; k < 5; k++)
            {
                Color lamp = k < race.lightsOn ? new Color(1f, 0.1f, 0.05f) : new Color(0.2f, 0.05f, 0.05f);   // on = bright red
                Dot(new Vector2(W / 2 - 180 + k * 90, 120), 70, lamp);
            }
            Text(new Rect(0, 190, W, 40), "Get ready... go when the lights go OUT!", centre, Color.white);
        }
        if (race.goFlash > 0f)
            Text(new Rect(0, 80, W, 160), "GO!", huge, new Color(0.2f, 1f, 0.3f, Mathf.Clamp01(race.goFlash)));   // fades out
    }

    void DrawWarnings(float W)
    {
        Car you = race.player;
        if (race.state != RaceManager.State.Racing) return;

        bool backwards = you.speed > 5f && Vector3.Dot(you.Forward, race.track.forward[you.trackIndex]) < -0.3f;
        if (backwards)
            Text(new Rect(0, 260, W, 60), "WRONG WAY!  (press R)", centre, new Color(1f, 0.2f, 0.2f));
        else if (you.OffTrack)
            Text(new Rect(0, 260, W, 60), "OFF TRACK", centre, new Color(1f, 0.6f, 0.1f));

        bool finalLapJustStarted = you.lapsDone == race.totalLaps - 1 && race.raceTime - you.lapStartTime < 3f && you.lapsDone > 0;
        if (finalLapJustStarted)
            Text(new Rect(0, 200, W, 60), "FINAL LAP!", centre, Gold);
    }

    // ==================== TOP RIGHT: MINI-MAP ====================
    void DrawMiniMap(float W)
    {
        Rect map = new Rect(W - 300, 30, 270, 270);
        Box(map);
        Track track = race.track;
        Bounds area = race.mapBounds;
        float mapScale = (map.width - 40) / Mathf.Max(area.size.x, area.size.z);   // meters -> pixels

        // Turn a world position into a point on the map (north = up)
        System.Func<Vector3, Vector2> toMap = p => new Vector2(
            map.center.x + (p.x - area.center.x) * mapScale,
            map.center.y - (p.z - area.center.z) * mapScale);

        for (int i = 0; i < track.Count; i += 3) Dot(toMap(track.points[i]), 6, new Color(1, 1, 1, 0.6f));   // the track
        for (int i = 0; i < track.Count; i += 3)                                                               // the pit lane (orange)
            if (track.HasPitWall(i)) Dot(toMap(track.points[i] + track.right[i] * Track.PitLaneSide), 5, new Color(1f, 0.7f, 0.1f, 0.8f));
        Dot(toMap(track.PitBoxPosition(race.player.team)), 10, race.player.teamColor);                        // your pit box
        Dot(toMap(track.points[0]), 12, Gold);                                                                 // start line
        foreach (var c in race.cars) if (c != race.player) Dot(toMap(c.transform.position), 14, c.teamColor);  // other cars
        Dot(toMap(race.player.transform.position), 20, Color.white);                                          // you (with a white ring)
        Dot(toMap(race.player.transform.position), 14, race.player.teamColor);
    }

    // ==================== BOTTOM LEFT ====================
    void DrawControlsHelp(float H)
    {
        Box(new Rect(30, H - 60, 1000, 36), 0.4f);
        Text(new Rect(45, H - 56, 760, 30), "W gas   S brake   A/D steer   R reset car   C camera   Enter restart   |   Pit: stop in your box", small, new Color(1, 1, 1, 0.9f));
    }

    // ==================== END OF THE RACE ====================
    void DrawResults(float W)
    {
        var order = race.order;
        Rect panel = new Rect(W / 2 - 380, 300, 760, 380);
        Box(panel, 0.8f);

        int position = order.IndexOf(race.player) + 1;
        string title = position == 1 ? "YOU WIN!" : $"YOU FINISHED P{position}";
        Text(new Rect(panel.x, panel.y + 15, panel.width, 60), title, new GUIStyle(centre) { fontSize = 46 }, position == 1 ? Gold : Color.white);
        Text(new Rect(panel.x + 40, panel.y + 95, 600, 30), "POS    DRIVER          TIME              BEST LAP        STOPS", small, Gold);

        for (int k = 0; k < order.Count; k++)
        {
            Car c = order[k];
            float y = panel.y + 130 + k * 44;
            string time = c.finished ? FormatTime(c.finishTime) : "racing...";
            Text(new Rect(panel.x + 45, y, 60, 40), (k + 1).ToString(), mid, Color.white);
            Text(new Rect(panel.x + 100, y, 200, 40), c.driverName, mid, c == race.player ? Gold : c.teamColor);
            Text(new Rect(panel.x + 290, y, 200, 40), time, mid, Color.white);
            Text(new Rect(panel.x + 470, y, 200, 40), FormatTime(c.bestLap), mid, Color.white);
            Text(new Rect(panel.x + 660, y, 80, 40), c.pitStops.ToString(), mid, Color.white);
        }
        Text(new Rect(panel.x, panel.y + panel.height - 55, panel.width, 40), "Press ENTER to race again", centre, new Color(0.6f, 1f, 0.6f));
    }

    // Podium screen: winner banner at the top, top 3 at the bottom
    void DrawCelebration(float W)
    {
        var order = race.order;
        float fade = Mathf.Clamp01((race.podium.Time01 - 1f) / 1.5f);   // fades in after 1 second
        Color white = new Color(1f, 1f, 1f, fade);
        Color gold = new Color(Gold.r, Gold.g, Gold.b, fade);

        Box(new Rect(W / 2 - 460, 30, 920, 150), 0.6f * fade);
        Text(new Rect(0, 40, W, 40), "GRAND PRIX WINNER", centre, gold);
        Text(new Rect(0, 80, W, 90), order[0].driverName, new GUIStyle(centre) { fontSize = 80 }, white);

        string[] place = { "1st", "2nd", "3rd" };
        for (int k = 0; k < 3 && k < order.Count; k++)
        {
            Car c = order[k];
            float x = W / 2 - 480 + k * 330;
            Box(new Rect(x, 850, 300, 90), 0.6f * fade);
            Bar(new Rect(x, 850, 10, 90), new Color(c.teamColor.r, c.teamColor.g, c.teamColor.b, fade));
            Text(new Rect(x + 25, 856, 100, 40), place[k], mid, gold);
            Text(new Rect(x + 25, 890, 270, 44), c.driverName, new GUIStyle(mid) { fontSize = 32 }, white);
            Text(new Rect(x + 150, 860, 140, 30), c.teamName, small, white);
        }

        int position = order.IndexOf(race.player) + 1;
        if (position > 3) Text(new Rect(0, 800, W, 40), $"You finished P{position}", centre, white);
        Text(new Rect(0, 1000, W, 40), "Press ENTER to race again", centre, new Color(0.6f, 1f, 0.6f, fade));
    }

    // ==================== DRAWING HELPERS ====================
    void MakeStyles()
    {
        if (small != null) return;                                                          // already made
        dot = Art.Circle();
        small = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold };
        mid = new GUIStyle(small) { fontSize = 26 };
        big = new GUIStyle(small) { fontSize = 54 };
        huge = new GUIStyle(small) { fontSize = 120, alignment = TextAnchor.MiddleCenter };
        speedText = new GUIStyle(small) { fontSize = 86, alignment = TextAnchor.LowerRight };
        centre = new GUIStyle(small) { fontSize = 30, alignment = TextAnchor.MiddleCenter };
        foreach (var s in new[] { small, mid, big, huge, speedText, centre }) s.normal.textColor = Color.white;
    }

    // See-through black panel
    static void Box(Rect r, float alpha = 0.55f)
    {
        Bar(r, new Color(0f, 0f, 0f, alpha));
    }

    // Solid coloured rectangle
    static void Bar(Rect r, Color c)
    {
        var old = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = old;
    }

    // Text with a small dark shadow behind it (easier to read)
    static void Text(Rect r, string s, GUIStyle style, Color c)
    {
        var old = GUI.color;
        GUI.color = new Color(0, 0, 0, c.a * 0.8f);
        GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), s, style);   // shadow
        GUI.color = c;
        GUI.Label(r, s, style);                                                // text
        GUI.color = old;
    }

    // Round dot (start lights, mini-map)
    void Dot(Vector2 at, float size, Color c)
    {
        var old = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(new Rect(at.x - size / 2, at.y - size / 2, size, size), dot);
        GUI.color = old;
    }

    // 83.456 seconds -> "1:23.456"   (negative = no time yet)
    static string FormatTime(float t) => t < 0f ? "--:--.---" : $"{(int)(t / 60f)}:{t % 60f:00.000}";
}
