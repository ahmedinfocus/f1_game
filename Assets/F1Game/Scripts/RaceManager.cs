using System.Collections.Generic;
using UnityEngine;

// ============================================================
// RaceManager = the BOSS of the game. It:
//   1. builds the world, the 4 cars, pit crews and podium   (BuildWorld)
//   2. runs the F1 start: 5 red lights, then lights out     (UpdateStartLights)
//   3. works out who is P1, P2, P3, P4                      (SortPositions)
//   4. stops cars driving through each other                (ResolveCarCollisions)
//   5. starts the podium celebration when you finish        (StartCelebration)
// Everything you see on screen (speed, map, messages) is drawn by RaceHUD.
//
// Want to change drivers, teams, colours or difficulty? Edit "Drivers" below.
// ============================================================
[DefaultExecutionOrder(100)]   // runs after the cars move
public class RaceManager : MonoBehaviour
{
    public static RaceManager Instance;                                      // so any script can find the boss
    public static float RaceTime => Instance != null ? Instance.raceTime : 0f;

    [Header("Race settings")]
    public int totalLaps = 5;

    // ---------- What the race knows (RaceHUD reads these) ----------
    public enum State { Countdown, Racing, Finished }
    [HideInInspector] public State state;              // what's happening now
    [HideInInspector] public float raceTime;           // seconds since the lights went out
    [HideInInspector] public int lightsOn;             // how many start lights are on (0..5)
    [HideInInspector] public float goFlash;            // > 0 while "GO!" is on screen
    [HideInInspector] public Track track;
    [HideInInspector] public List<Car> cars = new List<Car>();
    [HideInInspector] public Car player;
    [HideInInspector] public Bounds mapBounds;         // the area of the track (for the mini-map)
    [HideInInspector] public Podium podium;
    public readonly List<Car> order = new List<Car>(); // cars sorted by position: order[0] = leader

    readonly List<Car> finishers = new List<Car>();    // cars in the order they crossed the finish line
    float countdownTimer, goDelay;
    Renderer[] startLamps;
    Material lampOff, lampOn;
    ChaseCamera chase;
    Camera cam;
    ReflectionProbe probe;

    // ---------- The 4 drivers ----------
    // name / team = shown on screen     paint / accent / nose = car colours
    // skill = AI speed (1 = perfect, 0 = this is YOU)     line = favourite side of the road
    // pitAt = AI pits when tyre wear is above this (0..1)
    struct Driver { public string name, team; public Color paint, accent, nose; public float skill; public float line; public float pitAt; }
    static readonly Driver[] Drivers =
    {
        // Red Bull: dark navy, red stripes, yellow nose
        new Driver { name = "VERSTAPPEN", team = "Red Bull", paint = new Color(0.06f, 0.09f, 0.26f), accent = new Color(0.85f, 0.05f, 0.12f), nose = new Color(1f, 0.8f, 0.05f), skill = 0.965f, line = -2f, pitAt = 0.62f },
        // McLaren: papaya orange with black
        new Driver { name = "NORRIS", team = "McLaren", paint = new Color(1f, 0.47f, 0f), accent = new Color(0.04f, 0.04f, 0.05f), nose = new Color(1f, 0.47f, 0f), skill = 0.955f, line = 2f, pitAt = 0.55f },
        // Mercedes: silver and black with teal
        new Driver { name = "ANTONELLI", team = "Mercedes", paint = new Color(0.62f, 0.64f, 0.68f), accent = new Color(0f, 0.82f, 0.74f), nose = new Color(0.04f, 0.04f, 0.05f), skill = 0.94f, line = -1f, pitAt = 0.68f },
        // Ferrari (YOU): red with white
        new Driver { name = "HAMILTON", team = "Ferrari", paint = new Color(0.86f, 0.02f, 0.03f), accent = new Color(1f, 1f, 1f), nose = new Color(0.86f, 0.02f, 0.03f), skill = 0f, line = 0f },
    };

    // ============================================================
    // SETUP
    // ============================================================
    void Awake()
    {
        Instance = this;
        Application.targetFrameRate = 60;
        BuildWorld();
        gameObject.AddComponent<RaceHUD>();   // the on-screen display
        StartRace();
    }

    void Start()
    {
        if (probe != null) probe.RenderProbe();   // take one "photo" of the world for the shiny reflections
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void BuildWorld()
    {
        var root = new GameObject("F1 World").transform;   // everything goes inside this

        // ---------- The track shape ----------
        track = new GameObject("Track").AddComponent<Track>();
        track.transform.SetParent(root, false);
        track.Build();
        mapBounds = WorldBuilder.TrackBounds(track);

        // ---------- Everything you see ----------
        WorldBuilder.BuildEnvironment(root);                       // sun, sky, fog
        WorldBuilder.BuildGround(root, mapBounds.center);          // grass
        WorldBuilder.BuildTrack(root, track);                      // road, kerbs, walls, pit lane
        startLamps = WorldBuilder.BuildGantry(root, track);        // start gantry + 5 lamps
        WorldBuilder.BuildScenery(root, track);                    // grandstands, pit building, poles, trees
        WorldBuilder.BuildHills(root, mapBounds.center);           // horizon
        var teamColors = new Color[Drivers.Length];
        for (int k = 0; k < Drivers.Length; k++) teamColors[k] = Drivers[k].paint;
        CityBuilder.Build(root, track, mapBounds, teamColors);     // skyscrapers, tower, hospitality, bridge
        lampOff = startLamps[0].sharedMaterial;
        lampOn = Art.Glow(new Color(1f, 0.05f, 0.02f), 10f);       // bright red

        // ---------- The 4 cars ----------
        var carRoot = new GameObject("Cars").transform;
        carRoot.SetParent(root, false);
        for (int k = 0; k < Drivers.Length; k++)
            cars.Add(MakeCar(Drivers[k], k, carRoot));

        // ---------- Podium (hidden until the end) ----------
        podium = new GameObject("Podium").AddComponent<Podium>();
        podium.transform.SetParent(root, false);
        podium.Build(track);

        // ---------- Camera ----------
        cam = Camera.main;                                          // use the scene's camera (keeps its settings)
        if (cam == null)
        {
            cam = new GameObject("Main Camera").AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.gameObject.AddComponent<AudioListener>();
        }
        cam.nearClipPlane = 0.2f;                                   // draw things from 0.2 m...
        cam.farClipPlane = 2500f;                                   // ...up to 2.5 km away
        cam.allowHDR = true;                                        // needed for nice glow
        cam.clearFlags = CameraClearFlags.Skybox;
        chase = cam.GetComponent<ChaseCamera>();
        if (chase == null) chase = cam.gameObject.AddComponent<ChaseCamera>();
        chase.target = player;

        // ---------- Graphics extras ----------
        PostFX.Setup(cam, root);                                    // bloom, colours, speed blur
        var probeGO = new GameObject("Reflections");                // lets shiny cars reflect the world
        probeGO.transform.SetParent(root, false);
        probeGO.transform.position = mapBounds.center + Vector3.up * 8f;
        probe = probeGO.AddComponent<ReflectionProbe>();
        probe.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime;
        probe.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.ViaScripting;   // only when we ask (in Start)
        probe.timeSlicingMode = UnityEngine.Rendering.ReflectionProbeTimeSlicingMode.NoTimeSlicing;
        probe.size = new Vector3(4000f, 800f, 4000f);
        probe.resolution = 128;
    }

    // Build one car with its brain, effects and pit crew
    Car MakeCar(Driver d, int teamNumber, Transform parent)
    {
        Car car = CarFactory.Build(d.name, d.paint, d.accent, d.nose, parent);
        car.teamName = d.team;
        car.track = track;
        car.team = teamNumber;
        car.effects = car.gameObject.AddComponent<CarEffects>();
        car.effects.Build(car);
        new GameObject(d.name + " Pit Box").AddComponent<PitCrew>().Build(car, track);

        // Every car gets an AI brain. For the AI cars it drives the whole race;
        // for you it's only the "autopilot" after you finish.
        var ai = car.gameObject.AddComponent<AIBrain>();
        ai.skill = d.skill > 0f ? d.skill : 0.93f;
        ai.lineOffset = d.line;
        ai.pitWhenWornAt = d.pitAt > 0f ? d.pitAt : 2f;    // 2 = never (your autopilot doesn't pit)
        car.autopilot = ai;

        if (d.skill > 0f)                                  // computer driver
        {
            car.brain = ai;
            car.maxSpeed = 80f;
        }
        else                                               // YOU
        {
            player = car;
            car.isPlayer = true;
            car.brain = car.gameObject.AddComponent<PlayerBrain>();
            car.gameObject.AddComponent<AudioSource>();
            car.gameObject.AddComponent<EngineSound>().car = car;
        }
        return car;
    }

    // ============================================================
    // START, FINISH, CELEBRATE
    // ============================================================
    void StartRace()
    {
        // Coming back from the podium? Put everything back
        if (podium != null && podium.Active) podium.Hide();
        foreach (var c in cars) c.gameObject.SetActive(true);
        if (chase != null) chase.enabled = true;

        state = State.Countdown;
        countdownTimer = 0f; raceTime = 0f; lightsOn = 0; goFlash = 0f;
        goDelay = Random.Range(0.4f, 1.4f);               // lights go out at a random moment, like real F1
        finishers.Clear();

        // Line the cars up on the grid: 2 per row, 8 m between rows
        for (int k = 0; k < cars.Count; k++)
        {
            int gridPoint = track.Wrap(-5 - k * 4);        // 10 m, 18 m, 26 m, 34 m behind the line
            float side = k % 2 == 0 ? -3.5f : 3.5f;        // left, right, left, right
            Vector3 pos = track.points[gridPoint] + track.right[gridPoint] * side + Vector3.up * 0.05f;
            cars[k].PlaceOnGrid(pos, track.forward[gridPoint]);
            cars[k].canDrive = false;                      // wait for the lights
        }
        chase.SnapToTarget();
    }

    // Called by a Car every time it completes a lap
    public void LapCompleted(Car car)
    {
        if (car.finished || car.lapsDone < totalLaps) return;   // not the last lap yet
        car.finished = true;
        car.finishTime = raceTime;
        finishers.Add(car);
        if (car == player) state = State.Finished;              // YOU crossed the line!
    }

    void StartCelebration()
    {
        var top3 = new List<Car>();
        for (int k = 0; k < order.Count && k < 3; k++) top3.Add(order[k]);
        foreach (var c in cars) c.gameObject.SetActive(false);   // cars go away to "parc fermé"
        chase.enabled = false;                                   // the podium takes over the camera
        podium.Celebrate(top3, cam);
    }

    // ============================================================
    // EVERY FRAME
    // ============================================================
    void Update()
    {
        float dt = Time.deltaTime;

        // ---------- Keys ----------
        if (GameInput.RestartPressed) { StartRace(); return; }                              // Enter
        if (GameInput.ResetPressed && state == State.Racing) player.ResetToTrack();          // R
        if (GameInput.PodiumPressed && !podium.Active) { StartCelebration(); return; }       // F9

        // ---------- 4 seconds after you finish: podium time! ----------
        if (state == State.Finished && !podium.Active && raceTime - player.finishTime > 4f) StartCelebration();

        // ---------- Clock and start lights ----------
        if (state == State.Countdown) UpdateStartLights(dt);
        else raceTime += dt;

        goFlash = Mathf.Max(0f, goFlash - dt);
        float speed01 = Mathf.Clamp01(Mathf.Abs(player.speed) / player.maxSpeed);
        PostFX.SetSpeed(podium.Active ? 0f : speed01);                                        // speed blur

        SortPositions();
    }

    // One red light comes on every second. After 5 lights + a random wait: lights out, GO!
    void UpdateStartLights(float dt)
    {
        countdownTimer += dt;
        lightsOn = Mathf.Clamp(Mathf.FloorToInt(countdownTimer), 0, 5);
        if (countdownTimer >= 5f + goDelay)
        {
            lightsOn = 0;
            state = State.Racing;
            raceTime = 0f;
            goFlash = 1.5f;                                          // show "GO!" for 1.5 s
            foreach (var c in cars) { c.canDrive = true; c.lapStartTime = 0f; }
        }
        for (int k = 0; k < startLamps.Length; k++)
            startLamps[k].sharedMaterial = k < lightsOn ? lampOn : lampOff;
    }

    // Who is in front? Finished cars first (in finishing order), then whoever has driven furthest
    void SortPositions()
    {
        order.Clear();
        order.AddRange(cars);
        order.Sort((a, b) =>
        {
            if (a.finished && b.finished) return finishers.IndexOf(a).CompareTo(finishers.IndexOf(b));
            if (a.finished) return -1;
            if (b.finished) return 1;
            return b.progress.CompareTo(a.progress);
        });
    }

    void LateUpdate()
    {
        ResolveCarCollisions();
    }

    // ============================================================
    // CAR-TO-CAR BUMPS
    // Each car is treated as 2 circles (front half + back half).
    // If circles of two cars overlap, push the cars apart.
    // ============================================================
    void ResolveCarCollisions()
    {
        const float Radius = 1.05f;                 // half a car's width
        for (int i = 0; i < cars.Count; i++)
            for (int j = i + 1; j < cars.Count; j++)
            {
                Car a = cars[i], b = cars[j];
                if (!a.gameObject.activeSelf || !b.gameObject.activeSelf) continue;
                if ((a.transform.position - b.transform.position).sqrMagnitude > 49f) continue;   // more than 7 m apart: skip

                bool hit = false;
                foreach (float offsetA in new[] { -1.4f, 1.4f })      // back circle, front circle of car A
                    foreach (float offsetB in new[] { -1.4f, 1.4f })  // ...and of car B
                    {
                        Vector3 pa = a.transform.position + a.Forward * offsetA;
                        Vector3 pb = b.transform.position + b.Forward * offsetB;
                        Vector3 between = pb - pa; between.y = 0f;
                        float distance = between.magnitude;
                        if (distance >= 2f * Radius) continue;                          // not touching
                        if (distance < 0.001f) { between = a.transform.right; distance = 1f; }
                        Vector3 push = between / distance * (2f * Radius - distance) * 0.5f;   // push each car half the overlap
                        a.transform.position -= push;
                        b.transform.position += push;
                        hit = true;
                    }
                if (!hit) continue;

                // The car behind loses speed, the car in front gets a little push
                Car back = a.progress < b.progress ? a : b;
                Car front = back == a ? b : a;
                if (back.speed > front.speed)
                {
                    float average = (back.speed + front.speed) * 0.5f;
                    back.speed = average * 0.97f;
                    front.speed = Mathf.Max(front.speed, average);
                }
                if (Mathf.Abs(a.speed - b.speed) > 3f && a.effects != null)            // a real hit: sparks!
                    a.effects.Sparks((a.transform.position + b.transform.position) * 0.5f + Vector3.up * 0.4f, 12);
                a.impact = Mathf.Max(a.impact, 0.3f);                                   // camera shake
                b.impact = Mathf.Max(b.impact, 0.3f);
            }
    }
}
