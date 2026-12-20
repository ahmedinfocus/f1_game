using UnityEngine;

// ============================================================
// AIBrain = a computer driver. Every frame it does 4 things:
//   1. PIT PLAN : tyres worn? -> plan a pit stop this lap
//   2. STEER    : aim at a point a little further down the track
//   3. SPEED    : look 140 m ahead for corners and brake in time
//   4. OVERTAKE : if a slower car is right in front, move to the side
// "skill" = how close to the perfect speed it drives (0.9 = easy, 1.0 = hard)
// ============================================================
public class AIBrain : CarBrain
{
    public float skill = 0.95f;          // 1 = perfect driver
    public float lineOffset;             // favourite side of the road in meters (- left, + right)
    public float pitWhenWornAt = 0.6f;   // pit when tyre wear is above this (0..1)

    const float PitDecideDistance = 25;  // decide to pit at least 25 points (50 m) before the pit entry
    const int LookAheadPoints = 70;      // how far to check for corners (70 points = 140 m)

    float wobbleSeed;                    // makes each AI weave a bit differently

    void Awake()
    {
        wobbleSeed = Random.value * 100f;
    }

    public override void Think(Car car)
    {
        Track track = car.track;
        float speed = Mathf.Max(car.speed, 0f);
        int fromStart = track.PitRel(car.trackIndex);              // where we are compared to the start line (in points)
        int boxPoint = track.PitRel(track.PitBoxIndex(car.team));  // where our pit box is

        // ---------- 1. PIT PLAN ----------
        var race = RaceManager.Instance;
        bool farFromPits = fromStart < Track.PitStart - PitDecideDistance || fromStart > Track.PitEnd;
        bool tyresWorn = car.tyreWear > pitWhenWornAt;
        bool notLastLap = race != null && car.lapsDone < race.totalLaps - 1;
        if (!car.wantsPit && car.pitStops == 0 && tyresWorn && farFromPits && notLastLap)
            car.wantsPit = true;                                                             // "box this lap!"

        bool goingToBox = car.wantsPit && fromStart >= Track.PitStart - PitDecideDistance && fromStart <= boxPoint + 2;
        bool inPitLane = car.lateral < Track.PitWallSide && track.InPitZone(car.trackIndex);

        // ---------- 2. STEER ----------
        float lookMeters = 12f + speed * 0.45f;                                            // look further when fast
        int ahead = track.Wrap(car.trackIndex + Mathf.RoundToInt(lookMeters / Track.Step));

        float side;                                                                        // where across the road to aim
        if (goingToBox || (inPitLane && fromStart < Track.PitWallEnd))
        {
            side = Mathf.Max(Track.PitLaneSide, -(track.wallLeft[ahead] - 2f));            // aim for the pit lane
        }
        else
        {
            float wobble = Mathf.Sin(Time.time * 0.3f + wobbleSeed) * 1.5f;                // slow weave, looks human
            side = lineOffset + wobble + OvertakeShift(car);
            float edge = track.width * 0.5f - 2f;
            side = Mathf.Clamp(side, -edge, edge);                                         // stay on the road
        }

        Vector3 aimPoint = track.points[ahead] + track.right[ahead] * side;
        float angle = Vector3.SignedAngle(car.Forward, aimPoint - car.transform.position, Vector3.up);  // + = target is to the right
        car.steer = Mathf.Clamp(angle / 15f, -1f, 1f);                                     // 15 degrees off = full lock

        // ---------- 3. SPEED ----------
        // For every point ahead: "how fast can I be going NOW and still brake in time for it?"
        float safeSpeed = car.maxSpeed;
        for (int k = 0; k < LookAheadPoints; k += 2)
        {
            int i = track.Wrap(car.trackIndex + k);
            int iFromStart = track.PitRel(i);

            float limit = CornerSpeed(car, track, i);                                      // max speed for the bend at i
            bool pitLaneAhead = iFromStart >= Track.PitStart && iFromStart <= Track.PitWallEnd;
            if (goingToBox && iFromStart >= Track.PitStart && iFromStart < boxPoint)
                limit = Mathf.Min(limit, Track.PitSpeed * 0.95f);                          // pit speed limit
            if (goingToBox && (iFromStart == boxPoint || iFromStart == boxPoint + 1))
                limit = 0f;                                                                // stop in the box
            if (!goingToBox && inPitLane && pitLaneAhead)
                limit = Mathf.Min(limit, Track.PitSpeed * 0.95f);                          // leaving the pits

            float distance = k * Track.Step;
            float canDoNow = Mathf.Sqrt(limit * limit + 2f * car.brakePower * 0.7f * distance);   // physics: v² = u² + 2·a·d
            if (canDoNow < safeSpeed) safeSpeed = canDoNow;
        }
        if (!goingToBox && !inPitLane) safeSpeed *= skill;                                 // worse drivers go a bit slower

        if (speed < safeSpeed - 1f) car.throttle = 1f;        // too slow -> full gas
        else if (speed > safeSpeed + 2f) car.throttle = -1f;  // too fast -> brake
        else car.throttle = 0.3f;                             // about right -> hold speed
    }

    // Fastest speed for the bend that starts at point i
    static float CornerSpeed(Car car, Track track, int i)
    {
        const int span = 8;                                                          // look at 8 points = 16 m of road
        float bend = Vector3.Angle(track.forward[i], track.forward[track.Wrap(i + span)]) * Mathf.Deg2Rad;
        if (bend < 0.01f) return car.maxSpeed;                                       // straight road

        float radius = span * Track.Step / bend;                                     // how tight the bend is
        float a = Car.TurnSlow * Mathf.Deg2Rad;
        float b = (Car.TurnSlow - Car.TurnFast) * Mathf.Deg2Rad;
        float speed = radius * a / (1f + radius * b / car.maxSpeed);                 // speed where our turning circle = the bend
        float grip = 1f - 0.25f * car.tyreWear;                                      // worn tyres = slower corners
        return Mathf.Min(speed * 0.92f * grip, car.maxSpeed);                        // 0.92 = small safety margin
    }

    // If a slower car is right in front, return a sideways shift to go around it
    float OvertakeShift(Car car)
    {
        var race = RaceManager.Instance;
        if (race == null) return 0f;

        foreach (var other in race.cars)
        {
            if (other == car || other.InPitLane) continue;
            Vector3 toOther = other.transform.position - car.transform.position;
            float ahead = Vector3.Dot(toOther, car.Forward);           // meters in front of us
            float sideways = Vector3.Dot(toOther, car.transform.right); // meters to our right
            bool blocking = ahead > 0f && ahead < 16f && Mathf.Abs(sideways) < 3f && other.speed < car.speed + 2f;
            if (blocking)
                return other.lateral > car.lateral ? -5f : 5f;         // go to the other side
        }
        return 0f;
    }
}
