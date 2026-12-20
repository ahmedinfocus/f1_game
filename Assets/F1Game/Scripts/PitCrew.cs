using UnityEngine;

// ============================================================
// PitCrew = one team's pit box in the pit lane.
//   - a glowing rectangle on the ground in the team colour
//   - a glowing team sign on the garage wall
//   - 6 mechanics: they wait by the garage, run to the car
//     when it comes in, "work" on it, then step back.
// Local directions of this object: +z = driving direction,
// +x = towards the track, -x = towards the garage.
// ============================================================
public class PitCrew : MonoBehaviour
{
    Car car;                 // the car this crew looks after
    Transform[] mechanics;   // the 6 people
    Vector3[] waitSpot;      // where each one waits (by the garage)
    Vector3[] workSpot;      // where each one stands when the car is in

    const float RunSpeed = 9f;   // how fast the mechanics run (m/s)

    public void Build(Car owner, Track track)
    {
        car = owner;
        int i = track.PitBoxIndex(owner.team);
        transform.position = track.PitBoxPosition(owner.team);           // stand on our box
        transform.rotation = Quaternion.LookRotation(track.forward[i]);  // face the driving direction

        // ---------- The box painted on the ground ----------
        var teamGlow = Art.Glow(owner.teamColor, 1.5f);
        var darkFloor = Art.Mat(new Color(0.12f, 0.12f, 0.13f), 0.3f);
        var white = Art.Mat(Color.white, 0.4f);
        CarFactory.Part(transform, PrimitiveType.Cube, teamGlow, new Vector3(0f, 0.06f, 0f), new Vector3(4.6f, 0.02f, 7.2f));    // glowing outline
        CarFactory.Part(transform, PrimitiveType.Cube, darkFloor, new Vector3(0f, 0.07f, 0f), new Vector3(4.2f, 0.02f, 6.8f));   // dark inside
        CarFactory.Part(transform, PrimitiveType.Cube, white, new Vector3(0f, 0.075f, 2.4f), new Vector3(2.2f, 0.02f, 0.2f));    // stop line
        CarFactory.Part(transform, PrimitiveType.Cube, Art.Glow(owner.teamColor, 4f),
                        new Vector3(-5.7f, 6.5f, 0f), new Vector3(0.2f, 1.2f, 7f));                                         // garage sign

        // ---------- The mechanics ----------
        workSpot = new[]
        {
            new Vector3(-1.6f, 0f, 1.75f),  new Vector3(1.6f, 0f, 1.75f),    // front-left and front-right wheel
            new Vector3(-1.6f, 0f, -1.45f), new Vector3(1.6f, 0f, -1.45f),   // rear-left and rear-right wheel
            new Vector3(0f, 0f, 3.9f),      new Vector3(0f, 0f, -3.2f),      // front jack and rear jack
        };
        waitSpot = new Vector3[workSpot.Length];
        mechanics = new Transform[workSpot.Length];

        var suit = Art.Mat(owner.teamColor * 0.9f, 0.3f);
        var helmet = Art.Mat(Color.white, 0.8f);
        for (int k = 0; k < workSpot.Length; k++)
        {
            waitSpot[k] = new Vector3(-4.2f, 0f, -3f + k * 1.2f);   // in a line next to the garage
            var person = new GameObject("Mechanic").transform;
            person.SetParent(transform, false);
            person.localPosition = waitSpot[k];
            CarFactory.Part(person, PrimitiveType.Capsule, suit, new Vector3(0f, 0.85f, 0f), new Vector3(0.5f, 0.6f, 0.4f));   // body
            CarFactory.Part(person, PrimitiveType.Sphere, helmet, new Vector3(0f, 1.6f, 0f), Vector3.one * 0.34f);            // helmet
            mechanics[k] = person;
        }
    }

    void Update()
    {
        if (car == null) return;

        // Is our car coming in (slow, close, in the pit lane) or already stopped?
        Vector3 toCar = car.transform.position - transform.position;
        toCar.y = 0f;
        bool carComing = car.InPitLane && toCar.magnitude < 40f && car.speed < 25f;
        bool goToWork = car.inPitStop || carComing;

        for (int k = 0; k < mechanics.Length; k++)
        {
            Transform m = mechanics[k];
            Vector3 target = goToWork ? workSpot[k] : waitSpot[k];
            Vector3 p = Vector3.MoveTowards(m.localPosition, target, RunSpeed * Time.deltaTime);   // run towards the target

            float busy = car.inPitStop ? Mathf.Abs(Mathf.Sin(Time.time * 14f + k)) * 0.08f : 0f;   // little bounce while working
            m.localPosition = new Vector3(p.x, busy, p.z);

            // Face the car while working, face the track while waiting
            Vector3 lookAt = goToWork ? Vector3.zero : new Vector3(4f, 0f, waitSpot[k].z);
            Vector3 look = lookAt - m.localPosition;
            look.y = 0f;
            if (look.sqrMagnitude > 0.01f) m.localRotation = Quaternion.LookRotation(look);
        }
    }
}
