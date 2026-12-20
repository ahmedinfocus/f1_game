using System.Collections.Generic;
using UnityEngine;

// ============================================================
// Podium = the Grand Prix celebration, like real F1!
//
// WHAT'S BUILT (once, at the start of the game):
//   - a podium balcony above the pit garages, looking at the track
//   - 3 drivers, trophies, champagne bottles (hidden until the end)
//   - 170 fans on the track, confetti, fireworks, crowd roar
//
// TIMELINE of the celebration (seconds after it starts):
//   0.0  camera flies in, confetti falls, winner jumps for joy
//   2.5  P3 lifts the bronze trophy
//   4.0  P2 lifts the silver trophy
//   5.5  the WINNER lifts the big gold trophy
//   6.0  fireworks start
//   9.0  champagne spraying!
//
// Local directions of this object: +z = towards the track (the fans),
// x = along the balcony, y = up. The balcony floor is at height "Deck".
// ============================================================
public class Podium : MonoBehaviour
{
    public bool Active { get; private set; }      // is the celebration running?
    public float Time01 => t;                     // seconds since it started (used by the HUD to fade in)

    const float Deck = 4.5f;                      // balcony height in meters
    const float SprayStart = 9f;                  // when the champagne starts

    // Each step: x (sideways), height of the step, z. P2 is on the left as the fans see it, like real F1.
    static readonly Vector3[] Steps =
    {
        new Vector3(0f, 1.1f, 2.4f),     // P1: middle, tallest
        new Vector3(2.6f, 0.75f, 2.4f),  // P2
        new Vector3(-2.6f, 0.45f, 2.4f), // P3
    };
    static readonly float[] TrophyTime = { 5.5f, 4f, 2.5f };   // when P1 / P2 / P3 lift their trophy

    // One driver on the podium
    class Person
    {
        public Transform root, armL, armR;   // body and the two shoulder pivots
        public Material suit, cap;           // recoloured to the team colour
    }

    float t;                                 // celebration clock
    Camera cam;
    GameObject stage;                        // holds everything that is hidden until the celebration
    readonly Person[] drivers = new Person[3];
    readonly Transform[] trophies = new Transform[3];
    readonly ParticleSystem[] sprays = new ParticleSystem[3];
    readonly Transform[] flags = new Transform[6];
    ParticleSystem confetti, fireworks;
    CrowdSound cheer;
    float nextFirework;

    static readonly Color Gold = new Color(1f, 0.75f, 0.25f);
    static readonly Color Silver = new Color(0.8f, 0.82f, 0.88f);
    static readonly Color Bronze = new Color(0.85f, 0.45f, 0.2f);

    // ============================================================
    // BUILD
    // ============================================================
    public void Build(Track track)
    {
        int i = track.Wrap(30);
        transform.position = track.points[i] - track.right[i] * (Track.PitLaneWall + 0.3f);   // on the front of the pit building
        transform.rotation = Quaternion.LookRotation(track.right[i]);                          // facing the track

        BuildBalcony();
        BuildFlags();

        // Everything below is hidden until the race ends
        stage = new GameObject("Celebration");
        stage.transform.SetParent(transform, false);
        BuildDrivers();
        BuildCrowd();
        BuildConfettiAndFireworks();
        cheer = stage.AddComponent<CrowdSound>();
        stage.SetActive(false);
    }

    void BuildBalcony()
    {
        var white = Art.Mat(new Color(0.93f, 0.93f, 0.96f), 0.6f, 0.1f);
        var dark = Art.Mat(new Color(0.06f, 0.06f, 0.08f), 0.7f, 0.3f);
        var metal = Art.Mat(new Color(0.7f, 0.7f, 0.75f), 0.85f, 0.9f);

        // Floor, glowing edge, railing, two support columns
        MeshKit.Show(transform, "Balcony", MeshKit.RoundBox(18f, 0.5f, 5.2f), white, new Vector3(0f, Deck - 0.25f, 2.6f));
        CarFactory.Part(transform, PrimitiveType.Cube, Art.Glow(Gold, 3f), new Vector3(0f, Deck - 0.25f, 5.21f), new Vector3(18f, 0.12f, 0.04f));
        MeshKit.Show(transform, "Railing", MeshKit.Tube(new[] { new Vector3(-9f, Deck + 1f, 5f), new Vector3(9f, Deck + 1f, 5f) }, 0.04f), metal, Vector3.zero);
        for (int k = 0; k <= 6; k++)                                    // 7 railing posts, 3 m apart
            MeshKit.Show(transform, "Post", MeshKit.Tube(new[] { new Vector3(-9f + k * 3f, Deck, 5f), new Vector3(-9f + k * 3f, Deck + 1f, 5f) }, 0.03f), metal, Vector3.zero);
        MeshKit.Show(transform, "Support", MeshKit.RoundBox(0.6f, Deck, 0.6f), white, new Vector3(-8f, Deck * 0.5f, 4.6f));
        MeshKit.Show(transform, "Support", MeshKit.RoundBox(0.6f, Deck, 0.6f), white, new Vector3(8f, Deck * 0.5f, 4.6f));

        // The 3 steps with gold / silver / bronze glowing fronts
        Color[] medal = { Gold, Silver, Bronze };
        for (int k = 0; k < 3; k++)
        {
            Vector3 s = Steps[k];
            MeshKit.Show(transform, "Step " + (k + 1), MeshKit.RoundBox(2.4f, s.y, 2.2f), white, new Vector3(s.x, Deck + s.y * 0.5f, s.z));
            CarFactory.Part(transform, PrimitiveType.Cube, Art.Glow(medal[k], 2.5f), new Vector3(s.x, Deck + s.y * 0.5f, s.z + 1.11f), new Vector3(1.6f, s.y * 0.5f, 0.03f));
        }

        // Backdrop on the building: dark wall, chequered banner, red and gold glowing strips
        CarFactory.Part(transform, PrimitiveType.Cube, dark, new Vector3(0f, Deck + 3.2f, 0.2f), new Vector3(18f, 6.2f, 0.3f));
        CarFactory.Part(transform, PrimitiveType.Cube, Art.Textured(Art.Checker(32, 2), Vector2.one, 0.4f), new Vector3(0f, Deck + 5.7f, 0.38f), new Vector3(18f, 1f, 0.05f));
        CarFactory.Part(transform, PrimitiveType.Cube, Art.Glow(new Color(1f, 0.1f, 0.1f), 3f), new Vector3(0f, Deck + 0.6f, 0.38f), new Vector3(18f, 0.12f, 0.05f));
        CarFactory.Part(transform, PrimitiveType.Cube, Art.Glow(Gold, 2.5f), new Vector3(0f, Deck + 4.6f, 0.38f), new Vector3(6f, 0.5f, 0.05f));
    }

    // 6 flag poles (3 each side) with red, white and chequered flags
    void BuildFlags()
    {
        var metal = Art.Mat(new Color(0.7f, 0.7f, 0.75f), 0.85f, 0.9f);
        Material[] flagMats = { Art.Mat(new Color(0.85f, 0.05f, 0.05f), 0.3f), Art.Mat(Color.white, 0.3f), Art.Textured(Art.Checker(8, 6), Vector2.one, 0.3f) };
        for (int k = 0; k < 6; k++)
        {
            float x = (k < 3 ? -1f : 1f) * (10.5f + (k % 3) * 1.6f);   // left group and right group
            MeshKit.Show(transform, "Flag Pole", MeshKit.Tube(new[] { new Vector3(x, 0f, 4f), new Vector3(x, 12f, 4f) }, 0.07f), metal, Vector3.zero);
            var pivot = new GameObject("Flag").transform;               // the flag swings around this point
            pivot.SetParent(transform, false);
            pivot.localPosition = new Vector3(x, 11.2f, 4f);
            CarFactory.Part(pivot, PrimitiveType.Cube, flagMats[k % 3], new Vector3(0.9f, 0f, 0f), new Vector3(1.8f, 1.2f, 0.03f));
            flags[k] = pivot;
        }
    }

    // 3 drivers, each with a trophy (right hand) and a champagne bottle (left hand)
    void BuildDrivers()
    {
        var skin = Art.Mat(new Color(0.9f, 0.72f, 0.56f), 0.3f);
        var trophyMats = new[] { Art.Mat(Gold, 0.92f, 1f), Art.Mat(Silver, 0.92f, 1f), Art.Mat(Bronze, 0.9f, 1f) };
        var glass = Art.Mat(new Color(0.05f, 0.18f, 0.08f), 0.97f, 0.4f);        // dark green bottle
        var foil = Art.Mat(Gold, 0.9f, 1f);                                      // gold bottle neck
        var champagne = Art.Particle(new Color(1.25f, 1.15f, 0.85f, 0.6f), false);

        for (int k = 0; k < 3; k++)
        {
            var p = MakeDriver(stage.transform, skin);
            p.root.localPosition = new Vector3(Steps[k].x, Deck + Steps[k].y, Steps[k].z);   // standing on their step
            drivers[k] = p;

            // Trophy in the right hand (the winner's is bigger)
            var trophy = new GameObject("Trophy").transform;
            trophy.SetParent(p.armR, false);
            trophy.localPosition = new Vector3(0f, -0.62f, 0f);                    // at the hand
            trophy.localScale = Vector3.one * (k == 0 ? 1.5f : 1.15f);
            MeshKit.Show(trophy, "Cup", TrophyMesh(), trophyMats[k], Vector3.zero).localRotation = Quaternion.Euler(0f, 0f, 90f);   // stand the lathe shape up
            MeshKit.Show(trophy, "Handle", MeshKit.Tube(new[] { new Vector3(0.12f, 0.29f, 0f), new Vector3(0.21f, 0.26f, 0f), new Vector3(0.2f, 0.18f, 0f), new Vector3(0.08f, 0.17f, 0f) }, 0.012f), trophyMats[k], Vector3.zero);
            MeshKit.Show(trophy, "Handle", MeshKit.Tube(new[] { new Vector3(-0.12f, 0.29f, 0f), new Vector3(-0.21f, 0.26f, 0f), new Vector3(-0.2f, 0.18f, 0f), new Vector3(-0.08f, 0.17f, 0f) }, 0.012f), trophyMats[k], Vector3.zero);
            trophies[k] = trophy;

            // Champagne bottle in the left hand, pointing along the arm
            var bottle = new GameObject("Champagne").transform;
            bottle.SetParent(p.armL, false);
            bottle.localPosition = new Vector3(0f, -0.58f, 0f);
            bottle.localRotation = Quaternion.Euler(0f, 0f, -90f);
            MeshKit.Show(bottle, "Glass", BottleMesh(), glass, Vector3.zero);
            MeshKit.Show(bottle, "Foil", MeshKit.Lathe(new[] { new Vector2(0.24f, 0.01f), new Vector2(0.24f, 0.034f), new Vector2(0.34f, 0.02f), new Vector2(0.34f, 0.01f) }, 16), foil, Vector3.zero);

            //                          parent  name     position at the bottle tip   material   life  speed                  size                      gravity max  stretch rate
            sprays[k] = MakeParticles(bottle, "Spray", new Vector3(0.36f, 0f, 0f),    champagne, 1.3f, new Vector2(8f, 13f),  new Vector2(0.08f, 0.2f), 1f,     600, true,   0f);
        }
    }

    // A simple person: 2 legs, body, head, cap, 2 arms
    Person MakeDriver(Transform parent, Material skin)
    {
        var p = new Person { suit = Art.Mat(Color.red, 0.35f), cap = Art.Mat(Color.red, 0.35f) };   // colours are set in Celebrate()
        p.root = new GameObject("Driver").transform;
        p.root.SetParent(parent, false);
        CarFactory.Part(p.root, PrimitiveType.Capsule, p.suit, new Vector3(-0.11f, 0.45f, 0f), new Vector3(0.17f, 0.45f, 0.17f));   // left leg
        CarFactory.Part(p.root, PrimitiveType.Capsule, p.suit, new Vector3(0.11f, 0.45f, 0f), new Vector3(0.17f, 0.45f, 0.17f));    // right leg
        CarFactory.Part(p.root, PrimitiveType.Capsule, p.suit, new Vector3(0f, 1.15f, 0f), new Vector3(0.45f, 0.42f, 0.28f));       // body
        CarFactory.Part(p.root, PrimitiveType.Sphere, skin, new Vector3(0f, 1.68f, 0f), Vector3.one * 0.25f);                      // head
        CarFactory.Part(p.root, PrimitiveType.Sphere, p.cap, new Vector3(0f, 1.76f, 0f), new Vector3(0.27f, 0.13f, 0.27f));         // cap
        CarFactory.Part(p.root, PrimitiveType.Cube, p.cap, new Vector3(0f, 1.73f, 0.15f), new Vector3(0.2f, 0.02f, 0.14f));         // cap peak
        p.armL = MakeArm(p.root, -0.29f, p.suit);
        p.armR = MakeArm(p.root, 0.29f, p.suit);
        return p;
    }

    static Transform MakeArm(Transform root, float x, Material m)
    {
        var shoulder = new GameObject("Arm").transform;
        shoulder.SetParent(root, false);
        shoulder.localPosition = new Vector3(x, 1.42f, 0f);
        CarFactory.Part(shoulder, PrimitiveType.Capsule, m, new Vector3(0f, -0.29f, 0f), new Vector3(0.13f, 0.3f, 0.13f));   // arm hangs down
        return shoulder;   // rotate this to raise the arm
    }

    // 170 fans standing on the track below the podium, all looking up at it
    void BuildCrowd()
    {
        var crowd = new GameObject("Podium Crowd").AddComponent<FanCrowd>();
        crowd.transform.SetParent(stage.transform, false);
        var rnd = new System.Random(5);
        Vector3 podiumCentre = new Vector3(0f, 0f, 2.4f);
        for (int k = 0; k < 170; k++)
        {
            // 25 fans in the pit lane (close), the rest on the track (further away, wider area)
            float z = k < 25 ? 6.5f + (float)rnd.NextDouble() * 3.5f : 13f + (float)rnd.NextDouble() * 21f;
            float x = ((float)rnd.NextDouble() * 2f - 1f) * (8f + (z - 6f) * 0.7f);
            Vector3 pos = new Vector3(x, 0.05f, z);
            Vector3 toPodium = podiumCentre - pos;
            float yaw = Mathf.Atan2(toPodium.x, toPodium.z) * Mathf.Rad2Deg + ((float)rnd.NextDouble() - 0.5f) * 30f;   // look at the podium (roughly)
            crowd.AddFan(pos, yaw, rnd);
        }
    }

    void BuildConfettiAndFireworks()
    {
        // Confetti: small coloured squares falling slowly over a 50 x 30 m area
        var confettiMat = Art.Particle(Color.white, false);
        confettiMat.SetTexture("_BaseMap", Texture2D.whiteTexture);   // squares, not soft dots
        confettiMat.mainTexture = Texture2D.whiteTexture;
        confetti = MakeParticles(stage.transform, "Confetti", new Vector3(0f, 20f, 18f), confettiMat, 7f, new Vector2(0.3f, 1.2f), new Vector2(0.12f, 0.22f), 0.08f, 3000, false, 140f);
        var shape = confetti.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(50f, 1f, 30f);

        var colours = new Gradient();                                  // each piece gets a random colour from this list
        colours.SetKeys(new[]
        {
            new GradientColorKey(new Color(1f, 0.2f, 0.2f), 0f), new GradientColorKey(new Color(1f, 0.85f, 0.2f), 0.25f),
            new GradientColorKey(Color.white, 0.5f), new GradientColorKey(new Color(0.2f, 0.5f, 1f), 0.75f), new GradientColorKey(new Color(0.2f, 1f, 0.5f), 1f),
        }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        var main = confetti.main;
        main.startColor = new ParticleSystem.MinMaxGradient(colours) { mode = ParticleSystemGradientMode.RandomColor };
        var spin = confetti.rotationOverLifetime;                     // confetti tumbles as it falls
        spin.enabled = true;
        spin.z = new ParticleSystem.MinMaxCurve(-4f, 4f);

        // Fireworks: nothing comes out by itself, Update() fires bursts
        fireworks = MakeParticles(stage.transform, "Fireworks", Vector3.zero, Art.Particle(new Color(3f, 3f, 3f, 1f), true), 1.8f, Vector2.zero, new Vector2(0.4f, 0.6f), 0.35f, 4000, false, 0f);
    }

    // ---------- Shapes (made once) ----------
    static Mesh trophyMesh, bottleMesh;

    static Mesh TrophyMesh()   // a cup: base, thin stem, wide bowl (outline spun around)
    {
        if (trophyMesh == null)
            trophyMesh = MeshKit.Lathe(new[]
            {
                new Vector2(0f, 0.01f), new Vector2(0f, 0.09f), new Vector2(0.03f, 0.09f), new Vector2(0.04f, 0.03f), new Vector2(0.16f, 0.025f),
                new Vector2(0.19f, 0.05f), new Vector2(0.24f, 0.11f), new Vector2(0.34f, 0.13f), new Vector2(0.345f, 0.11f), new Vector2(0.26f, 0.08f), new Vector2(0.2f, 0.01f),
            }, 32);
        return trophyMesh;
    }

    static Mesh BottleMesh()   // a bottle: round body, shoulder, thin neck
    {
        if (bottleMesh == null)
            bottleMesh = MeshKit.Lathe(new[]
            {
                new Vector2(0f, 0.01f), new Vector2(0f, 0.045f), new Vector2(0.02f, 0.05f), new Vector2(0.2f, 0.05f),
                new Vector2(0.25f, 0.03f), new Vector2(0.29f, 0.016f), new Vector2(0.33f, 0.018f), new Vector2(0.33f, 0.01f),
            }, 20);
        return bottleMesh;
    }

    // A particle effect (same idea as in CarEffects). rate = particles per second
    static ParticleSystem MakeParticles(Transform parent, string name, Vector3 localPos, Material mat, float life, Vector2 speed,
                                        Vector2 size, float gravity, int max, bool stretch, float rate)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        var ps = go.AddComponent<ParticleSystem>();

        var main = ps.main;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y);
        main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
        main.gravityModifier = gravity;
        main.maxParticles = max;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = ps.emission;
        emission.rateOverTime = rate;

        var shape = ps.shape;                     // narrow cone (like a jet of champagne)
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 9f;
        shape.radius = 0.02f;

        var fade = ps.colorOverLifetime;          // stay visible, then fade at the end
        fade.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
        fade.color = g;

        var look = go.GetComponent<ParticleSystemRenderer>();
        look.sharedMaterial = mat;
        look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        if (stretch)
        {
            look.renderMode = ParticleSystemRenderMode.Stretch;
            look.velocityScale = 0.05f;
            look.lengthScale = 1.5f;
        }
        ps.Play();
        return ps;
    }

    // ============================================================
    // START / STOP (called by RaceManager)
    // ============================================================
    public void Celebrate(List<Car> top3, Camera camera)
    {
        cam = camera;
        t = 0f;
        nextFirework = 6f;
        Active = true;
        stage.SetActive(true);
        for (int k = 0; k < 3; k++)
        {
            bool hasDriver = k < top3.Count;
            drivers[k].root.gameObject.SetActive(hasDriver);
            if (!hasDriver) continue;
            drivers[k].suit.color = top3[k].teamColor;                                   // team-coloured race suit
            drivers[k].cap.color = Color.Lerp(top3[k].teamColor, Color.white, 0.35f);    // slightly lighter cap
            trophies[k].gameObject.SetActive(false);                                     // trophies appear later
        }
        confetti.Clear();
        confetti.Play();
        FanCrowd.SetExcitement(1f);                                                      // everyone goes wild
    }

    public void Hide()
    {
        Active = false;
        stage.SetActive(false);
        FanCrowd.SetExcitement(0.35f);                                                   // back to calm
    }

    // ============================================================
    // EVERY FRAME
    // ============================================================
    void Update()
    {
        // Flags always wave (even during the race)
        float time = Time.time;
        for (int k = 0; k < flags.Length; k++)
            flags[k].localRotation = Quaternion.Euler(0f, 20f * Mathf.Sin(time * 2f + k), 4f * Mathf.Sin(time * 3.3f + k));

        if (!Active) return;
        t += Time.deltaTime;
        cheer.volume = Mathf.Clamp01(t * 0.5f) * 0.35f;   // crowd roar fades in over 2 seconds

        for (int k = 0; k < 3; k++)
            if (drivers[k].root.gameObject.activeSelf) AnimateDriver(k);

        LaunchFireworks();
    }

    void AnimateDriver(int k)
    {
        var p = drivers[k];
        Vector3 toCrowd = transform.forward;
        bool spraying = t > SprayStart;

        // ---------- Right arm: lift the trophy ----------
        float lift = Mathf.SmoothStep(0f, 1f, (t - TrophyTime[k]) / 0.8f);                // 0 -> 1 over 0.8 s
        if (t > TrophyTime[k] - 0.2f) trophies[k].gameObject.SetActive(true);              // trophy appears in the hand
        float rightUp = spraying ? Mathf.Lerp(lift, 0.35f, Mathf.Clamp01((t - SprayStart) / 0.6f)) : lift;   // lower it a bit when spraying
        float shake = lift > 0.99f && !spraying ? Mathf.Sin(t * 5f + k) * 8f : 0f;         // shake the trophy in celebration
        p.armR.localRotation = Quaternion.Euler(-25f * rightUp, 0f, 10f + 160f * rightUp + shake);
        trophies[k].rotation = Quaternion.LookRotation(toCrowd);                           // keep the cup upright

        // ---------- Left arm: wave, then spray champagne ----------
        Vector3 sprayDir;
        if (!spraying)
        {
            p.armL.localRotation = Quaternion.Euler(0f, 0f, -(100f + Mathf.Sin(t * 6f + k) * 30f));   // waving at the fans
            sprayDir = Vector3.up;
        }
        else
        {
            float sweep = Mathf.Sin((t - SprayStart) * 1.6f + k * 2f);                                // swing left and right
            p.armL.localRotation = Quaternion.Euler(-60f - 15f * Mathf.Sin(t * 3f + k), 0f, -30f + sweep * 25f);
            sprayDir = (toCrowd * 1.2f + Vector3.up * 0.9f + transform.right * sweep * 0.9f).normalized; // over the crowd
        }
        sprays[k].transform.rotation = Quaternion.LookRotation(sprayDir);
        var emission = sprays[k].emission;
        bool bottleNotEmpty = Mathf.Repeat(t - SprayStart, 10f) < 6.5f;                   // spray 6.5 s, pause 3.5 s, repeat
        emission.rateOverTime = spraying && bottleNotEmpty ? 220f : 0f;

        // ---------- The winner jumps for joy at the start ----------
        float hop = k == 0 && t < 3f ? Mathf.Abs(Mathf.Sin(t * 7f)) * 0.25f : 0f;
        p.root.localPosition = new Vector3(Steps[k].x, Deck + Steps[k].y + hop, Steps[k].z);
    }

    void LaunchFireworks()
    {
        if (t <= nextFirework) return;
        nextFirework = t + Random.Range(0.35f, 0.9f);                                     // next one soon

        // A random spot in the sky above the track
        Vector3 at = transform.TransformPoint(new Vector3(Random.Range(-35f, 35f), Random.Range(28f, 45f), Random.Range(5f, 40f)));
        Color colour = Color.HSVToRGB(Random.value, 0.8f, 1f);                            // random bright colour
        for (int n = 0; n < 90; n++)                                                       // 90 sparks flying out in all directions
        {
            var spark = new ParticleSystem.EmitParams
            {
                position = at,
                velocity = Random.onUnitSphere * Random.Range(10f, 14f),
                startColor = colour,
                startLifetime = Random.Range(1.2f, 1.9f),
            };
            fireworks.Emit(spark, 1);
        }
    }

    // ============================================================
    // CINEMATIC CAMERA: starts far and high, then slowly circles the podium
    // ============================================================
    void LateUpdate()
    {
        if (!Active || cam == null) return;
        float intro = Mathf.SmoothStep(0f, 1f, t / 5f);                                   // 0 -> 1 during the first 5 s
        float angle = Mathf.Sin(t * 0.12f) * 35f;                                          // swing left/right slowly
        float distance = Mathf.Lerp(45f, 15f + Mathf.Sin(t * 0.09f) * 5f, intro);         // fly in from 45 m to about 15 m
        float height = Mathf.Lerp(14f, 4f + Mathf.Sin(t * 0.07f + 1f) * 2.5f, intro);     // come down from 14 m
        Vector3 centre = new Vector3(0f, 0f, 2.4f);
        Vector3 camLocal = centre + Quaternion.Euler(0f, angle, 0f) * new Vector3(0f, height, distance);
        cam.transform.position = transform.TransformPoint(camLocal);
        cam.transform.LookAt(transform.TransformPoint(centre + Vector3.up * (Deck + 1.8f)));   // look at the drivers
        cam.fieldOfView = Mathf.Lerp(60f, 45f, intro);                                     // zoom in a little
    }
}
