using UnityEngine;

// ============================================================
// CarFactory = builds a modern F1 car out of SMOOTH shapes.
// The body is a "loft": a list of rounded slices from the nose
// to the gearbox, with a skin wrapped around them (see MeshKit).
// To reshape the car, change the Slice numbers:
//   new Slice(z, y, halfWidth, halfHeight, roundness)
//   z = front/back (+ is towards the nose), y = height
// All shapes are built once and shared by all 4 cars;
// only the colours (livery) are different per team.
// ============================================================
public static class CarFactory
{
    // Shared shapes (built once, used by all 4 cars)
    static Mesh bodyMesh, podMesh, floorMesh, cockpitMesh, finMesh, intakeMesh, diffuserMesh;   // body parts
    static Mesh frontWingA, frontWingB, rearWingA, rearWingB, endplateFront, endplateRear, haloMesh, pillarMesh;   // wings and halo
    static Mesh tyreFront, tyreRear, rimFront, rimRear, spokeMesh, mirrorStalk;   // wheels and mirrors

    static void BuildShapes()
    {
        if (bodyMesh != null) return;   // already built? reuse them
        bodyMesh = MeshKit.Loft(new[]
        {
            new MeshKit.Slice( 3.30f, 0.27f, 0.06f, 0.05f, 2.2f),   // nose tip (thin and low)
            new MeshKit.Slice( 3.00f, 0.30f, 0.15f, 0.10f, 2.4f),   // nose gets wider...
            new MeshKit.Slice( 2.40f, 0.36f, 0.21f, 0.15f, 2.6f),   // ...and taller
            new MeshKit.Slice( 1.70f, 0.43f, 0.29f, 0.21f, 2.8f),   // front suspension area
            new MeshKit.Slice( 1.00f, 0.49f, 0.37f, 0.26f, 3.0f),   // in front of the driver
            new MeshKit.Slice( 0.40f, 0.52f, 0.42f, 0.28f, 3.0f),   // cockpit (widest part)
            new MeshKit.Slice(-0.15f, 0.62f, 0.40f, 0.38f, 2.8f),   // air box above the driver (tallest part)
            new MeshKit.Slice(-0.70f, 0.62f, 0.33f, 0.34f, 2.6f),   // engine cover
            new MeshKit.Slice(-1.30f, 0.54f, 0.24f, 0.25f, 2.6f),   // engine cover narrows
            new MeshKit.Slice(-1.90f, 0.45f, 0.15f, 0.16f, 2.6f),   // towards the gearbox
            new MeshKit.Slice(-2.30f, 0.40f, 0.07f, 0.08f, 2.4f),   // gearbox (back end)
        }, 32);

        podMesh = MeshKit.Loft(new[]
        {
            new MeshKit.Slice( 0.70f, 0.40f, 0.14f, 0.12f, 3.5f),   // sidepod: front lip
            new MeshKit.Slice( 0.55f, 0.41f, 0.25f, 0.20f, 3.5f),   // air inlet
            new MeshKit.Slice( 0.00f, 0.40f, 0.27f, 0.22f, 3.2f),   // fattest part
            new MeshKit.Slice(-0.70f, 0.35f, 0.22f, 0.17f, 3.0f),   // slopes down...
            new MeshKit.Slice(-1.30f, 0.29f, 0.12f, 0.10f, 2.6f),   // ...towards the rear wheels
            new MeshKit.Slice(-1.65f, 0.27f, 0.03f, 0.04f, 2.4f),   // tail
        }, 24);

        floorMesh = MeshKit.Loft(new[]
        {
            new MeshKit.Slice( 1.40f, 0.10f, 0.30f, 0.02f, 6f),   // floor: narrow at the front
            new MeshKit.Slice( 0.80f, 0.10f, 0.80f, 0.025f, 6f),   // full width
            new MeshKit.Slice(-1.10f, 0.10f, 0.80f, 0.025f, 6f),   // full width
            new MeshKit.Slice(-1.90f, 0.11f, 0.55f, 0.025f, 6f),   // narrower at the back
        }, 24);

        cockpitMesh = MeshKit.Loft(new[]
        {
            new MeshKit.Slice( 0.95f, 0.76f, 0.04f, 0.02f),   // cockpit opening (black oval on top)
            new MeshKit.Slice( 0.80f, 0.785f, 0.19f, 0.035f),
            new MeshKit.Slice( 0.40f, 0.805f, 0.23f, 0.045f),
            new MeshKit.Slice( 0.05f, 0.82f, 0.19f, 0.04f),
            new MeshKit.Slice(-0.08f, 0.83f, 0.04f, 0.02f),
        }, 24);

        intakeMesh = MeshKit.Loft(new[]
        {
            new MeshKit.Slice(-0.05f, 0.93f, 0.10f, 0.08f, 2.4f),   // air intake hole above the helmet
            new MeshKit.Slice(-0.12f, 0.93f, 0.10f, 0.08f, 2.4f),
        }, 20);

        finMesh = MeshKit.Loft(new[]
        {
            new MeshKit.Slice(-0.60f, 0.97f, 0.012f, 0.02f, 2f),   // shark fin on the engine cover
            new MeshKit.Slice(-1.00f, 1.00f, 0.012f, 0.11f, 2f),
            new MeshKit.Slice(-1.60f, 0.93f, 0.012f, 0.14f, 2f),
            new MeshKit.Slice(-2.05f, 0.90f, 0.012f, 0.12f, 2f),
            new MeshKit.Slice(-2.15f, 0.88f, 0.010f, 0.04f, 2f),
        }, 12);

        diffuserMesh = MeshKit.Loft(new[]
        {
            new MeshKit.Slice(-1.90f, 0.16f, 0.55f, 0.05f, 4f),   // diffuser: rises at the back of the floor
            new MeshKit.Slice(-2.35f, 0.24f, 0.55f, 0.10f, 4f),
            new MeshKit.Slice(-2.40f, 0.25f, 0.50f, 0.09f, 4f),
        }, 24);

        frontWingA = MeshKit.Wing(2.00f, 0.42f, 0.10f, 0.06f, -4f);   // front wing main plane (span, chord, thickness, curve, tilt)
        frontWingB = MeshKit.Wing(1.70f, 0.22f, 0.12f, 0.08f, -18f);   // front wing flap (steeper)
        rearWingA = MeshKit.Wing(1.40f, 0.40f, 0.12f, 0.07f, -6f);   // rear wing main plane
        rearWingB = MeshKit.Wing(1.40f, 0.22f, 0.12f, 0.08f, -24f);   // rear wing flap
        endplateFront = Endplate(0.55f, 0.24f);   // plates on the wing ends (length, height)
        endplateRear = Endplate(0.72f, 0.62f);

        haloMesh = MeshKit.Tube(new[]   // halo: safety hoop around the driver's head
        {
            new Vector3(-0.30f, 0.80f, 0.05f), new Vector3(-0.31f, 0.93f, 0.40f), new Vector3(-0.22f, 0.99f, 0.72f),
            new Vector3(0f, 1.01f, 0.86f),
            new Vector3(0.22f, 0.99f, 0.72f), new Vector3(0.31f, 0.93f, 0.40f), new Vector3(0.30f, 0.80f, 0.05f),
        }, 0.035f, 12);
        pillarMesh = MeshKit.Tube(new[] { new Vector3(0f, 1.01f, 0.86f), new Vector3(0f, 0.85f, 1.02f), new Vector3(0f, 0.68f, 1.18f) }, 0.03f, 10);   // halo centre pillar down to the nose

        tyreFront = Tyre(0.34f, 0.38f); tyreRear = Tyre(0.37f, 0.46f);   // front tyres are smaller than the rear ones (radius, width)
        rimFront = Rim(0.38f); rimRear = Rim(0.46f);
        spokeMesh = MeshKit.Tube(new[] { new Vector3(0f, 0.04f, 0f), new Vector3(0f, 0.21f, 0f) }, 0.018f, 8);   // one wheel spoke
        mirrorStalk = MeshKit.Tube(new[] { new Vector3(0.28f, 0.70f, 1.0f), new Vector3(0.45f, 0.80f, 1.0f), new Vector3(0.55f, 0.82f, 1.0f) }, 0.015f, 8);   // arm holding the mirror
    }

    // Thin rounded plate standing up (wing end plates)
    static Mesh Endplate(float length, float height)
    {
        return MeshKit.Loft(new[]
        {
            new MeshKit.Slice(length * 0.5f, 0f, 0.02f, height * 0.5f, 6f),
            new MeshKit.Slice(length * 0.45f, 0f, 0.02f, height * 0.5f, 6f),
            new MeshKit.Slice(-length * 0.45f, 0f, 0.02f, height * 0.5f, 6f),
            new MeshKit.Slice(-length * 0.5f, 0f, 0.02f, height * 0.5f, 6f),
        }, 16);
    }

    // Tyre: rounded side profile spun around the axle (X axis)
    static Mesh Tyre(float radius, float width)
    {
        float w = width * 0.5f, rim = 0.23f, round = 0.07f;   // half width, rim radius, how round the shoulders are
        var p = new System.Collections.Generic.List<Vector2>();   // the tyre's outline seen from the side: (across, radius)
        p.Add(new Vector2(-w * 0.92f, rim));
        p.Add(new Vector2(-w, rim + 0.03f));
        for (int i = 0; i <= 5; i++)   // left rounded edge
        {
            float a = Mathf.PI * (1f - 0.5f * i / 5f);
            p.Add(new Vector2(-w + round + Mathf.Cos(a) * round, radius - round + Mathf.Sin(a) * round));
        }
        for (int i = 0; i <= 5; i++)   // right rounded edge
        {
            float a = Mathf.PI * (0.5f - 0.5f * i / 5f);
            p.Add(new Vector2(w - round + Mathf.Cos(a) * round, radius - round + Mathf.Sin(a) * round));
        }
        p.Add(new Vector2(w, rim + 0.03f));
        p.Add(new Vector2(w * 0.92f, rim));
        return MeshKit.Lathe(p.ToArray(), 40);
    }

    // Wheel rim: a shallow dish
    static Mesh Rim(float width)
    {
        float w = width * 0.5f;
        return MeshKit.Lathe(new[]
        {
            new Vector2(-w * 0.95f, 0.05f), new Vector2(-w * 0.95f, 0.17f), new Vector2(-w * 0.98f, 0.235f),
            new Vector2(w * 0.98f, 0.235f), new Vector2(w * 0.95f, 0.17f), new Vector2(w * 0.95f, 0.05f),
        }, 32);
    }

    // Paint scheme: main colour + accent nose, centre stripe and side stripes
    static Texture2D Livery(Color paint, Color accent, Color nose)
    {
        const int S = 128;
        var t = new Texture2D(S, S, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 8 };   // 128 x 128 picture wrapped around the body
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float u = (x + 0.5f) / S, v = (y + 0.5f) / S;   // u = around the body (0.5 = top), v = nose (0) -> back (1)
                Color c = paint;
                if (v < 0.12f) c = nose;                                                 // nose tip
                if (Mathf.Abs(u - 0.5f) < 0.035f && v < 0.55f) c = accent;               // centre stripe
                if ((Mathf.Abs(u - 0.3f) < 0.03f || Mathf.Abs(u - 0.7f) < 0.03f) && v > 0.35f && v < 0.9f) c = accent; // side stripes
                if (u < 0.12f || u > 0.88f) c = new Color(0.05f, 0.05f, 0.06f);         // carbon underside
                t.SetPixel(x, y, c);
            }
        t.Apply();
        return t;
    }

    public static Car Build(string driverName, Color paintColor, Color accentColor, Color noseColor, Transform parent)
    {
        BuildShapes();
        var root = new GameObject(driverName);
        root.transform.SetParent(parent, false);
        var car = root.AddComponent<Car>();
        car.driverName = driverName;
        car.teamColor = paintColor;

        var livery = Art.Mat(Color.white, 0.9f, 0.35f);   // body paint uses the livery picture
        livery.mainTexture = Livery(paintColor, accentColor, noseColor);
        var paint  = Art.Mat(paintColor, 0.9f, 0.35f);   // shiny main colour
        var accent = Art.Mat(accentColor, 0.85f, 0.3f);   // stripes and wing flaps
        var carbon = Art.Mat(new Color(0.04f, 0.04f, 0.05f), 0.75f, 0.3f);   // black carbon fibre
        var tyre   = Art.Mat(new Color(0.03f, 0.03f, 0.03f), 0.25f);   // black rubber
        var rim    = Art.Mat(new Color(0.12f, 0.12f, 0.13f), 0.85f, 0.9f);   // dark metal
        var helmet = Art.Mat(Color.white, 0.95f, 0.1f);
        var visor  = Art.Mat(new Color(0.02f, 0.02f, 0.05f), 0.98f, 0.6f);   // dark glass

        var body = new GameObject("Body").transform;     // separate so it can lean in corners
        body.SetParent(root.transform, false);
        car.body = body;

        MeshKit.Show(body, "Chassis", bodyMesh, livery, Vector3.zero);   // main body with the livery
        MeshKit.Show(body, "Sidepod L", podMesh, paint, new Vector3(-0.55f, 0f, 0f));   // same sidepod shape, moved left...
        MeshKit.Show(body, "Sidepod R", podMesh, paint, new Vector3(0.55f, 0f, 0f));   // ...and right
        MeshKit.Show(body, "Floor", floorMesh, carbon, Vector3.zero);
        MeshKit.Show(body, "Diffuser", diffuserMesh, carbon, Vector3.zero);
        MeshKit.Show(body, "Cockpit", cockpitMesh, carbon, Vector3.zero);
        MeshKit.Show(body, "Air Intake", intakeMesh, carbon, Vector3.zero);
        MeshKit.Show(body, "Fin", finMesh, paint, Vector3.zero);
        MeshKit.Show(body, "Halo", haloMesh, carbon, Vector3.zero);
        MeshKit.Show(body, "Halo Pillar", pillarMesh, carbon, Vector3.zero);
        MeshKit.Show(body, "Mirror Stalk R", mirrorStalk, carbon, Vector3.zero);
        MeshKit.Show(body, "Mirror Stalk L", mirrorStalk, carbon, Vector3.zero).localScale = new Vector3(-1f, 1f, 1f);   // scale -1 = mirror image for the left side
        Part(body, PrimitiveType.Sphere, paint, new Vector3(0.58f, 0.83f, 1.0f), new Vector3(0.17f, 0.08f, 0.06f));   // right mirror
        Part(body, PrimitiveType.Sphere, paint, new Vector3(-0.58f, 0.83f, 1.0f), new Vector3(0.17f, 0.08f, 0.06f));   // left mirror

        // Driver
        Part(body, PrimitiveType.Sphere, helmet, new Vector3(0f, 0.9f, 0.38f), new Vector3(0.3f, 0.3f, 0.33f));   // helmet
        Part(body, PrimitiveType.Sphere, visor, new Vector3(0f, 0.91f, 0.47f), new Vector3(0.24f, 0.09f, 0.18f));   // visor
        Part(body, PrimitiveType.Sphere, accent, new Vector3(0f, 1.02f, 0.36f), new Vector3(0.08f, 0.05f, 0.25f));   // helmet stripe

        // Front wing (two elements + end plates)
        MeshKit.Show(body, "Front Wing", frontWingA, carbon, new Vector3(0f, 0.11f, 3.12f));
        MeshKit.Show(body, "Front Flap", frontWingB, accent, new Vector3(0f, 0.2f, 2.9f));
        MeshKit.Show(body, "Endplate FL", endplateFront, paint, new Vector3(-1.0f, 0.2f, 3.0f));
        MeshKit.Show(body, "Endplate FR", endplateFront, paint, new Vector3(1.0f, 0.2f, 3.0f));
        MeshKit.Show(body, "Nose Pylon", MeshKit.Tube(new[] { new Vector3(0f, 0.24f, 3.1f), new Vector3(0f, 0.13f, 3.12f) }, 0.04f, 8), carbon, Vector3.zero);

        // Rear wing (main plane + flap + end plates + pylon)
        MeshKit.Show(body, "Rear Wing", rearWingA, carbon, new Vector3(0f, 0.98f, -2.2f));
        MeshKit.Show(body, "Rear Flap", rearWingB, accent, new Vector3(0f, 1.1f, -2.4f));
        MeshKit.Show(body, "Endplate RL", endplateRear, paint, new Vector3(-0.72f, 0.95f, -2.25f));
        MeshKit.Show(body, "Endplate RR", endplateRear, paint, new Vector3(0.72f, 0.95f, -2.25f));
        MeshKit.Show(body, "Wing Pylon", MeshKit.Tube(new[] { new Vector3(0f, 0.42f, -2.2f), new Vector3(0f, 0.95f, -2.25f) }, 0.035f, 8), carbon, Vector3.zero);

        // Suspension arms
        foreach (float side in new[] { -1f, 1f })   // left side (-1) and right side (+1)
        {
            MeshKit.Show(body, "Arm", MeshKit.Tube(new[] { new Vector3(side * 0.25f, 0.46f, 1.85f), new Vector3(side * 0.82f, 0.42f, 1.75f) }, 0.018f, 8), carbon, Vector3.zero);
            MeshKit.Show(body, "Arm", MeshKit.Tube(new[] { new Vector3(side * 0.25f, 0.30f, 1.60f), new Vector3(side * 0.82f, 0.28f, 1.75f) }, 0.018f, 8), carbon, Vector3.zero);
            MeshKit.Show(body, "Arm", MeshKit.Tube(new[] { new Vector3(side * 0.20f, 0.45f, -1.30f), new Vector3(side * 0.72f, 0.44f, -1.45f) }, 0.018f, 8), carbon, Vector3.zero);
            MeshKit.Show(body, "Arm", MeshKit.Tube(new[] { new Vector3(side * 0.20f, 0.28f, -1.55f), new Vector3(side * 0.72f, 0.28f, -1.45f) }, 0.018f, 8), carbon, Vector3.zero);
        }

        // Red rain light at the back (glows when braking)
        car.lightOff = Art.Glow(new Color(1f, 0.05f, 0.05f), 0.6f);
        car.lightOn  = Art.Glow(new Color(1f, 0.05f, 0.05f), 8f);
        car.brakeLight = Part(body, PrimitiveType.Sphere, car.lightOff, new Vector3(0f, 0.42f, -2.42f), new Vector3(0.16f, 0.07f, 0.05f)).GetComponent<Renderer>();

        // Wheels: front ones can steer, all of them spin
        Transform s1, s2, s3, s4;   // the 4 spinning parts
        var fl = Wheel(root.transform, new Vector3(-0.95f, 0.34f, 1.75f), tyreFront, rimFront, tyre, rim, accent, out s1);   // front left
        var fr = Wheel(root.transform, new Vector3(0.95f, 0.34f, 1.75f), tyreFront, rimFront, tyre, rim, accent, out s2);   // front right
        Wheel(root.transform, new Vector3(-0.92f, 0.37f, -1.45f), tyreRear, rimRear, tyre, rim, accent, out s3);   // rear left
        Wheel(root.transform, new Vector3(0.92f, 0.37f, -1.45f), tyreRear, rimRear, tyre, rim, accent, out s4);   // rear right
        car.steerPivots = new[] { fl, fr };
        car.spinners = new[] { s1, s2, s3, s4 };

        return car;
    }

    static Transform Wheel(Transform parent, Vector3 pos, Mesh tyreMesh, Mesh rimMesh,
                           Material tyre, Material rim, Material spoke, out Transform spin)
    {
        var steerPivot = new GameObject("Wheel").transform;   // turns left/right (front wheels)
        steerPivot.SetParent(parent, false);
        steerPivot.localPosition = pos;

        spin = new GameObject("Spin").transform;   // rolls forward (all wheels)
        spin.SetParent(steerPivot, false);

        MeshKit.Show(spin, "Tyre", tyreMesh, tyre, Vector3.zero);
        MeshKit.Show(spin, "Rim", rimMesh, rim, Vector3.zero);
        float face = pos.x > 0f ? 0.2f : -0.2f;                      // spokes on the outside face
        for (int k = 0; k < 5; k++)
        {
            var s = MeshKit.Show(spin, "Spoke", spokeMesh, spoke, new Vector3(face, 0f, 0f), false);
            s.localRotation = Quaternion.Euler(k * 72f, 0f, 0f);   // 5 spokes, 72 degrees apart
        }
        return steerPivot;
    }

    public static Transform Part(Transform parent, PrimitiveType type, Material mat, Vector3 pos, Vector3 scale)
    {
        var g = GameObject.CreatePrimitive(type);   // Unity's built-in cube / sphere / capsule / cylinder
        Object.Destroy(g.GetComponent<Collider>());   // we do our own collisions
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localScale = scale;   // size in meters
        g.GetComponent<Renderer>().sharedMaterial = mat;
        return g.transform;
    }
}
