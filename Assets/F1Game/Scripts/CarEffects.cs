using UnityEngine;

// ============================================================
// CarEffects = the cool extras on every car:
//   SPARKS : orange sparks when you scrape a wall or hit a car
//   SMOKE  : tyre smoke at a hard launch, a lock-up or a slide
//   DIRT   : brown dust when you drive on the grass
//   TRAILS : thin white light streaks from the rear wing at high speed
// ============================================================
public class CarEffects : MonoBehaviour
{
    Car car;                              // the car we belong to
    ParticleSystem sparks, smoke, dirt;   // particle effects
    TrailRenderer[] trails;               // the 2 wing-tip streaks

    // Shared by all cars (made only once)
    static Material sparkMat, smokeMat, dirtMat, trailMat;

    public void Build(Car c)
    {
        car = c;

        if (sparkMat == null)
        {
            sparkMat = Art.Particle(new Color(6f, 2.2f, 0.5f, 1f), true);          // colour above 1 = glows with bloom
            smokeMat = Art.Particle(new Color(0.85f, 0.85f, 0.88f, 0.45f), false); // see-through grey
            dirtMat  = Art.Particle(new Color(0.35f, 0.26f, 0.15f, 0.8f), false);  // brown
            trailMat = Art.Particle(new Color(1.5f, 1.5f, 1.6f, 0.5f), true);       // soft glowing white
        }

        //                     name          position on car               material  life   speed (min,max)          size (min,max)              gravity max  stretch
        sparks = MakeParticles("Sparks",     Vector3.zero,                 sparkMat, 0.45f, new Vector2(5f, 12f),   new Vector2(0.05f, 0.12f), 1.5f,   200, true);
        smoke  = MakeParticles("Tyre Smoke", new Vector3(0f, 0.3f, -1.5f), smokeMat, 1.8f,  new Vector2(0.5f, 2f),  new Vector2(1.2f, 2.4f),   -0.05f, 300, false);
        dirt   = MakeParticles("Dirt",       new Vector3(0f, 0.2f, -1.6f), dirtMat,  0.8f,  new Vector2(2f, 5f),    new Vector2(0.2f, 0.5f),   1f,     200, false);

        // Smoke puffs grow as they float away
        var grow = smoke.sizeOverLifetime;
        grow.enabled = true;
        grow.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 2.2f));

        // Wing-tip light trails (left and right end of the rear wing)
        trails = new TrailRenderer[2];
        for (int k = 0; k < 2; k++)
        {
            var go = new GameObject("Wing Trail");
            go.transform.SetParent(car.body, false);
            go.transform.localPosition = new Vector3(k == 0 ? -0.72f : 0.72f, 1.2f, -2.5f);
            var trail = go.AddComponent<TrailRenderer>();
            trail.time = 0.3f;                  // how long the streak is (seconds)
            trail.startWidth = 0.06f;
            trail.endWidth = 0f;                // thin to nothing
            trail.minVertexDistance = 0.5f;
            trail.sharedMaterial = trailMat;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trail.emitting = false;             // off until we go fast
            trails[k] = trail;
        }
    }

    // Make one particle effect attached to this car
    ParticleSystem MakeParticles(string name, Vector3 localPos, Material mat, float life, Vector2 speed,
                                 Vector2 size, float gravity, int max, bool stretch)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.Euler(-20f, 180f, 0f);   // shoot backwards and a bit up
        var ps = go.AddComponent<ParticleSystem>();

        var main = ps.main;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);   // each particle lives this long
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y);
        main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
        main.gravityModifier = gravity;                                           // + falls, - floats up
        main.maxParticles = max;
        main.simulationSpace = ParticleSystemSimulationSpace.World;               // particles stay behind when the car moves

        var emission = ps.emission;
        emission.rateOverTime = 0f;          // nothing until Update() says so

        var shape = ps.shape;                // particles come out in a cone
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 30f;
        shape.radius = 0.6f;

        var fade = ps.colorOverLifetime;     // fade out at the end of their life
        fade.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        fade.color = g;

        var look = go.GetComponent<ParticleSystemRenderer>();
        look.sharedMaterial = mat;
        look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        if (stretch)                         // sparks: stretch along their direction = streaks
        {
            look.renderMode = ParticleSystemRenderMode.Stretch;
            look.velocityScale = 0.04f;
            look.lengthScale = 1f;
        }
        ps.Play();
        return ps;
    }

    // Shoot "count" sparks from a point (also used for car-to-car hits)
    public void Sparks(Vector3 at, int count)
    {
        var settings = new ParticleSystem.EmitParams { position = at, applyShapeToPosition = true };
        sparks.Emit(settings, count);
    }

    void Update()
    {
        if (car == null) return;
        float speed = Mathf.Abs(car.speed);

        // Sparks on the side that hit the wall
        if (car.wallHit && speed > 8f)
        {
            Vector3 contact = car.transform.position + car.transform.right * car.wallSide * 0.9f + Vector3.up * 0.3f;
            Sparks(contact, Mathf.CeilToInt(speed * 0.2f));
        }

        // Tyre smoke
        float smokeRate = 0f;
        if (car.canDrive && !car.inPitStop)
        {
            if (car.throttle > 0f && car.speed >= 0f && speed < 15f) smokeRate = 45f * (1f - speed / 15f);  // wheelspin at the start
            if (car.throttle < 0f && speed > 40f) smokeRate = Mathf.Max(smokeRate, 12f);                     // hard braking
            if (Mathf.Abs(car.steer) > 0.8f && speed > 50f) smokeRate = Mathf.Max(smokeRate, 15f);            // sliding in a corner
            smokeRate *= 0.6f + car.tyreWear;                                                                // old tyres smoke more
        }
        var smokeEmission = smoke.emission;
        smokeEmission.rateOverTime = smokeRate;

        // Dirt on the grass
        var dirtEmission = dirt.emission;
        dirtEmission.rateOverTime = car.OffTrack && speed > 8f ? speed * 1.5f : 0f;

        // Light trails above 45 m/s (162 km/h)
        bool fast = speed > 45f;
        foreach (var trail in trails) trail.emitting = fast;
    }
}
