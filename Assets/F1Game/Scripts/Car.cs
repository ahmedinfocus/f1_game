using UnityEngine;

// ============================================================
// Car = moves ONE car. It doesn't care who drives it.
// Every frame:
//   1. its "brain" (you or the AI) sets throttle and steer
//   2. the car speeds up / slows down
//   3. the car turns
//   4. the car moves forward
//   5. pit stop check
//   6. walls stop the car leaving the track
//   7. tyres wear out
//   8. laps are counted
//   9. wheels spin, body leans, brake light glows
// It's "arcade" driving (no real wheel physics), so it's easy to tune.
// ============================================================
public class Car : MonoBehaviour
{
    // Turning speed in degrees per second: easy when slow, harder when fast
    public const float TurnSlow = 75f;
    public const float TurnFast = 38f;

    [Header("Who")]
    public string driverName;                    // e.g. "HAMILTON"
    public string teamName;                      // e.g. "Ferrari"
    public Color teamColor;                      // main paint colour
    public bool isPlayer;                        // true = you
    [HideInInspector] public int team;           // team number = which pit box is ours

    [Header("Engine (tweak these!)")]
    public float maxSpeed = 80f;                 // meters per second (80 m/s = 288 km/h)
    public float acceleration = 16f;             // how quickly you gain speed
    public float brakePower = 40f;               // how quickly you lose speed when braking

    [Header("Tyres")]
    [Range(0f, 1f)] public float tyreWear;       // 0 = brand new, 1 = completely worn
    public float tyreWearPerLap = 0.22f;         // how much wear one lap adds

    [Header("Live values")]
    public float speed;                          // meters per second (negative = reversing)
    public float throttle;                       // -1 = full brake ... +1 = full gas
    public float steer;                          // -1 = full left ... +1 = full right
    public bool canDrive;                        // false during the start lights

    [Header("Pit stops")]
    public int pitStops;                         // how many stops so far
    public bool wantsPit;                        // AI: "I'll pit this lap"
    public bool inPitStop;                       // standing in the box right now
    [HideInInspector] public float pitTimer;     // seconds left in this stop
    [HideInInspector] public float pitDuration;  // how long this stop takes in total
    [HideInInspector] public float lastPitEnd = -99f;   // race time when the last stop finished
    bool pitCooldown;                            // true until we drive away from the box (no double stop)

    [HideInInspector] public CarBrain brain;      // who drives during the race
    [HideInInspector] public CarBrain autopilot;  // who drives after you finish (cool-down lap)
    [HideInInspector] public Track track;
    [HideInInspector] public CarEffects effects;

    // ---------- Race information ----------
    [HideInInspector] public float progress;      // meters driven since the start (keeps going up, lap after lap)
    [HideInInspector] public int lapsDone;
    [HideInInspector] public float lapStartTime, lastLap = -1f, bestLap = -1f;   // -1 = no time yet
    [HideInInspector] public bool finished;
    [HideInInspector] public float finishTime;
    [HideInInspector] public int trackIndex;      // closest track point
    [HideInInspector] public float lateral;       // meters from the centre of the road (+ = right, - = left)
    [HideInInspector] public float impact;        // 0..1, makes the camera shake after a crash
    [HideInInspector] public bool wallHit;        // touched a wall this frame (for sparks)
    [HideInInspector] public float wallSide;      // -1 = hit the left wall, +1 = the right wall

    // ---------- Moving parts (filled in by CarFactory) ----------
    [HideInInspector] public Transform body;           // leans in corners
    [HideInInspector] public Transform[] steerPivots;  // front wheels turn left/right
    [HideInInspector] public Transform[] spinners;     // all wheels spin
    [HideInInspector] public Renderer brakeLight;
    [HideInInspector] public Material lightOff, lightOn;

    float heading;                     // which way the car points, in degrees (0 = north / +Z)
    float lastLocal;                   // lap distance last frame (for counting laps)
    float prevLateral;                 // lateral last frame (for the pit wall)
    float visualSteer, visualPitch;    // smoothed values for the animations

    // ---------- Handy shortcuts ----------
    public Vector3 Forward => Quaternion.Euler(0f, heading, 0f) * Vector3.forward;                     // direction the car points
    public bool InPitLane => track.InPitZone(trackIndex) && lateral < Track.PitWallSide + 0.5f;        // are we in the pit lane?
    public bool OffTrack => Mathf.Abs(lateral) > track.width * 0.5f + 0.8f                             // beyond the road edge...
                            && !(track.InPitZone(trackIndex) && lateral < 0f);                         // ...but the pit area doesn't count

    // ---------- Put the car on its starting spot ----------
    public void PlaceOnGrid(Vector3 pos, Vector3 dir)
    {
        transform.position = pos;
        heading = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;   // direction -> angle
        transform.rotation = Quaternion.Euler(0f, heading, 0f);
        speed = 0f; throttle = 0f; steer = 0f; impact = 0f;

        trackIndex = track.Nearest(pos, -1);
        lateral = prevLateral = Vector3.Dot(pos - track.points[trackIndex], track.right[trackIndex]);
        lastLocal = track.LocalDistance(pos, trackIndex);
        progress = lastLocal > track.length * 0.5f ? lastLocal - track.length : lastLocal;   // behind the line = negative

        lapsDone = 0; lapStartTime = 0f; lastLap = -1f; bestLap = -1f;
        finished = false; finishTime = 0f;
        tyreWear = 0f; pitStops = 0; wantsPit = false; inPitStop = false; pitCooldown = false; lastPitEnd = -99f;
    }

    // ---------- R key: put the car back in the middle of the road ----------
    public void ResetToTrack()
    {
        if (inPitStop) return;
        transform.position = track.points[trackIndex] + Vector3.up * 0.05f;
        Vector3 f = track.forward[trackIndex];
        heading = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;   // face along the road
        speed = 0f;
        lateral = prevLateral = 0f;
    }

    // ============================================================
    // EVERY FRAME
    // ============================================================
    void Update()
    {
        float dt = Time.deltaTime;                 // seconds since last frame
        if (dt <= 0f || track == null) return;     // paused, or not set up yet
        wallHit = false;

        // 1) Brain decides throttle and steer
        CarBrain driver = finished ? autopilot : brain;
        if (canDrive && !inPitStop && driver != null) driver.Think(this);
        else { throttle = 0f; steer = 0f; }

        // 2) + 3) Speed and steering
        UpdateSpeed(dt);
        UpdateSteering(dt);

        // 4) Move forward
        Vector3 pos = transform.position + Forward * speed * dt;
        pos.y = 0.05f;                             // always on the ground

        // 5) Pit stop
        UpdatePitStop(ref pos, dt);

        // 6) Walls
        KeepInsideWalls(ref pos, dt);
        transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, heading, 0f));

        // 7) + 8) Tyres and laps
        WearTyres(dt);
        CountLaps(pos);

        // 9) Animations
        UpdateVisuals(dt);
    }

    // ---------- 2) Gas, brake, reverse ----------
    void UpdateSpeed(float dt)
    {
        // Worn tyres and grass make the car slower
        float top = OffTrack ? maxSpeed * 0.45f : maxSpeed * (1f - 0.08f * tyreWear);   // grass = less than half speed
        if (InPitLane) top = Mathf.Min(top, Track.PitSpeed);                            // pit lane speed limiter
        float accel = acceleration * (1f - 0.15f * tyreWear);

        if (throttle > 0f)                                         // pressing GAS
        {
            if (speed < 0f) speed += brakePower * throttle * dt;                       // stop reversing first
            else speed += accel * throttle * (1f - 0.6f * speed / top) * dt;          // gain speed (slower near the top)
        }
        else if (throttle < 0f)                                    // pressing BRAKE
        {
            if (speed > 0f) speed += brakePower * throttle * dt;                       // braking
            else speed += accel * 0.5f * throttle * dt;                                // reversing (half power)
        }
        else speed = Mathf.MoveTowards(speed, 0f, 4f * dt);        // nothing pressed: roll to a stop slowly

        if (speed > top) speed = Mathf.MoveTowards(speed, top, 25f * dt);   // too fast (e.g. hit the grass): slow down
        speed = Mathf.Max(speed, -12f);                                     // max reverse speed
    }

    // ---------- 3) Turning ----------
    void UpdateSteering(float dt)
    {
        float grip = 1f - 0.25f * tyreWear;                                                   // worn tyres turn less
        float turnRate = Mathf.Lerp(TurnSlow, TurnFast, Mathf.Abs(speed) / maxSpeed) * grip;  // harder to turn when fast
        float rolling = Mathf.Clamp01(Mathf.Abs(speed) / 6f);                                 // can't turn when standing still
        heading += steer * turnRate * rolling * Mathf.Sign(speed) * dt;                       // Sign: reversing turns the other way
    }

    // ---------- 6) Walls and the pit wall ----------
    void KeepInsideWalls(ref Vector3 pos, float dt)
    {
        trackIndex = track.Nearest(pos, trackIndex);
        Vector3 r = track.right[trackIndex];
        lateral = Vector3.Dot(pos - track.points[trackIndex], r);   // how far left/right of the centre we are

        // Allowed range: between the two walls (1.3 m = half the car's width)
        float allowed = Mathf.Clamp(lateral, -(track.wallLeft[trackIndex] - 1.3f), track.wallRight[trackIndex] - 1.3f);

        // The pit wall: you can't jump between the track and the pit lane
        if (track.HasPitWall(trackIndex))
        {
            float w = Track.PitWallSide;
            if (prevLateral >= w) allowed = Mathf.Max(allowed, w + 1.2f);   // we were on the track side
            else allowed = Mathf.Min(allowed, w - 1.2f);                    // we were on the pit side
        }

        if (!Mathf.Approximately(allowed, lateral))   // we went through a wall: push back
        {
            float over = lateral - allowed;
            pos -= r * over;
            lateral = allowed;
            HitWall(over, dt);
        }
        prevLateral = lateral;
    }

    void HitWall(float over, float dt)
    {
        Vector3 along = track.forward[trackIndex];
        if (Vector3.Dot(Forward, along) < 0f) along = -along;                       // going backwards? use the other direction
        float alongAngle = Mathf.Atan2(along.x, along.z) * Mathf.Rad2Deg;
        heading = Mathf.MoveTowardsAngle(heading, alongAngle, 150f * dt);           // slide along the wall
        speed *= 1f - Mathf.Clamp01(2.5f * dt + Mathf.Abs(over) * 0.05f);           // lose speed (harder hit = more)
        impact = Mathf.Max(impact, Mathf.Clamp01(Mathf.Abs(speed) / 40f));         // camera shake
        wallHit = true;                                                             // CarEffects makes sparks
        wallSide = Mathf.Sign(over);
    }

    // ---------- 7) Tyre wear ----------
    void WearTyres(float dt)
    {
        if (!canDrive || inPitStop) return;
        float speed01 = Mathf.Clamp01(Mathf.Abs(speed) / maxSpeed);
        float cornering = 1f + 1.2f * Mathf.Abs(steer) * speed01;      // fast corners wear more
        float grass = OffTrack ? 2f : 1f;                              // grass wears twice as fast
        float metersThisFrame = Mathf.Abs(speed) * dt;
        tyreWear = Mathf.Min(1f, tyreWear + metersThisFrame / track.length * tyreWearPerLap * cornering * grass);
    }

    // ---------- 8) Lap counting ----------
    void CountLaps(Vector3 pos)
    {
        float local = track.LocalDistance(pos, trackIndex);   // meters into the current lap
        float moved = local - lastLocal;
        if (moved > track.length * 0.5f) moved -= track.length;          // crossed the line backwards
        else if (moved < -track.length * 0.5f) moved += track.length;    // crossed the line forwards
        progress += moved;
        lastLocal = local;

        int laps = Mathf.FloorToInt(progress / track.length);
        if (laps > lapsDone && canDrive)                      // we just completed a lap!
        {
            lapsDone = laps;
            float now = RaceManager.RaceTime;
            lastLap = now - lapStartTime;
            lapStartTime = now;
            if (bestLap < 0f || lastLap < bestLap) bestLap = lastLap;
            if (RaceManager.Instance != null) RaceManager.Instance.LapCompleted(this);
        }
    }

    // ---------- 5) Pit stop: stop inside your box -> new tyres ----------
    void UpdatePitStop(ref Vector3 pos, float dt)
    {
        Vector3 box = track.PitBoxPosition(team);
        Vector3 flat = pos - box; flat.y = 0f;
        float distToBox = flat.magnitude;

        if (inPitStop)                                        // the crew is working
        {
            speed = 0f;
            pos = Vector3.MoveTowards(pos, new Vector3(box.x, pos.y, box.z), 4f * dt);          // slide into the exact spot
            Vector3 f = track.forward[track.PitBoxIndex(team)];
            heading = Mathf.MoveTowardsAngle(heading, Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg, 90f * dt);  // straighten up
            pitTimer -= dt;
            if (pitTimer <= 0f)                               // done!
            {
                inPitStop = false;
                tyreWear = 0f;                                // fresh tyres
                pitStops++;
                wantsPit = false;
                pitCooldown = true;
                lastPitEnd = RaceManager.RaceTime;
            }
        }
        else if (canDrive && !finished && !pitCooldown && distToBox < 3.5f && Mathf.Abs(speed) < 10f)
        {
            inPitStop = true;                                 // close to the box and slow: start the stop
            pitDuration = pitTimer = Random.Range(2.2f, 3.0f);
            speed = 0f;
        }

        if (pitCooldown && distToBox > 10f) pitCooldown = false;   // we've driven away
    }

    // ---------- 9) Animations ----------
    void UpdateVisuals(float dt)
    {
        impact = Mathf.MoveTowards(impact, 0f, dt * 2f);              // shake fades away
        visualSteer = Mathf.Lerp(visualSteer, steer, 10f * dt);       // smooth steering animation
        float speed01 = Mathf.Clamp01(Mathf.Abs(speed) / maxSpeed);

        if (steerPivots != null)                                      // front wheels turn up to 25 degrees
            foreach (var p in steerPivots) p.localRotation = Quaternion.Euler(0f, visualSteer * 25f, 0f);

        if (spinners != null)                                         // wheels spin (0.35 m = wheel radius)
        {
            float degrees = speed / 0.35f * Mathf.Rad2Deg * dt;
            foreach (var s in spinners) s.Rotate(degrees, 0f, 0f, Space.Self);
        }

        if (body != null)
        {
            float lift = inPitStop ? 0.12f : 0f;                      // lifted on the jacks in a pit stop
            body.localPosition = Vector3.Lerp(body.localPosition, new Vector3(0f, lift, 0f), 8f * dt);
            visualPitch = Mathf.Lerp(visualPitch, -throttle * 1.2f, 4f * dt);                       // nose up on gas, down on brake
            body.localRotation = Quaternion.Euler(visualPitch, 0f, -visualSteer * speed01 * 2.5f);  // lean in corners
        }

        if (brakeLight != null)                                       // red light: braking, waiting, or in the pit lane
        {
            bool braking = throttle < 0f && speed > 1f;
            brakeLight.sharedMaterial = braking || !canDrive || InPitLane ? lightOn : lightOff;
        }
    }

    // ---------- Dashboard values ----------
    public int Gear   // 1..8 (or -1 = reverse)
    {
        get
        {
            if (speed < -0.5f) return -1;
            float step = maxSpeed / 8f;                                         // each gear covers 1/8 of top speed
            return Mathf.Clamp(1 + Mathf.FloorToInt(Mathf.Abs(speed) / step), 1, 8);
        }
    }

    public float Rpm01   // engine revs: 0.3 at the start of a gear ... 1.0 at the end
    {
        get
        {
            float step = maxSpeed / 8f;
            float inGear = Mathf.Abs(speed) - (Gear - 1) * step;
            if (Gear < 0) inGear = Mathf.Abs(speed);
            return Mathf.Clamp01(0.3f + 0.7f * inGear / step);
        }
    }
}
