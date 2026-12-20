using System.Collections.Generic;
using UnityEngine;

// ============================================================
// FanCrowd = a group of animated fans.
// Each fan = body + head + 2 arms (1 in 5 also waves a flag).
// excitement (0..1): 0 = standing calmly, 1 = jumping and waving like crazy.
// Used in the grandstands AND for the crowd under the podium.
// ============================================================
public class FanCrowd : MonoBehaviour
{
    public static readonly List<FanCrowd> All = new List<FanCrowd>();   // every crowd in the game
    public float excitement = 0.35f;                                     // 0 = calm, 1 = wild

    // One fan and how they move
    class Fan
    {
        public Transform root, armL, armR;   // the fan and their two arm pivots (shoulders)
        public float baseY;                  // height of their feet when standing
        public float phase;                  // random timing so they don't all move together
        public float speed;                  // how fast they wave
        public float jump;                   // how high they jump
    }
    readonly List<Fan> fans = new List<Fan>();

    // Shared colours for all fans (made once)
    static Material[] shirts, skins;
    static Material flagRed, flagWhite, flagGreen, pole;

    void OnEnable()  { All.Add(this); }      // register this crowd
    void OnDisable() { All.Remove(this); }   // unregister

    // Make EVERY crowd calmer or wilder (used for the podium celebration)
    public static void SetExcitement(float e)
    {
        foreach (var crowd in All) crowd.excitement = e;
    }

    static void MakeMaterials()
    {
        if (shirts != null) return;          // already made
        Color[] shirtColours =
        {
            new Color(0.85f, 0.05f, 0.05f), new Color(0.95f, 0.95f, 0.95f), new Color(0.1f, 0.25f, 0.85f), new Color(1f, 0.5f, 0f),
            new Color(0f, 0.7f, 0.6f), new Color(1f, 0.85f, 0.1f), new Color(0.12f, 0.12f, 0.14f), new Color(0.6f, 0.1f, 0.6f),
        };
        shirts = new Material[shirtColours.Length];
        for (int i = 0; i < shirtColours.Length; i++) shirts[i] = Art.Mat(shirtColours[i], 0.25f);
        skins = new[]
        {
            Art.Mat(new Color(0.95f, 0.78f, 0.62f), 0.3f),   // light
            Art.Mat(new Color(0.76f, 0.55f, 0.38f), 0.3f),   // medium
            Art.Mat(new Color(0.45f, 0.3f, 0.2f), 0.3f),     // dark
        };
        flagRed = Art.Mat(new Color(0.85f, 0.05f, 0.05f), 0.2f);
        flagWhite = Art.Mat(Color.white, 0.2f);
        flagGreen = Art.Mat(new Color(0.1f, 0.55f, 0.2f), 0.2f);
        pole = Art.Mat(new Color(0.3f, 0.3f, 0.3f), 0.5f, 0.5f);
    }

    // Add one fan. localPos = where their feet are, yaw = which way they look (degrees)
    public void AddFan(Vector3 localPos, float yaw, System.Random rnd)
    {
        MakeMaterials();
        var shirt = shirts[rnd.Next(shirts.Length)];     // random shirt colour
        var skin = skins[rnd.Next(skins.Length)];        // random skin colour
        float size = 0.9f + (float)rnd.NextDouble() * 0.2f;   // some taller, some shorter

        var root = new GameObject("Fan").transform;
        root.SetParent(transform, false);
        root.localPosition = localPos;
        root.localRotation = Quaternion.Euler(0f, yaw, 0f);
        root.localScale = Vector3.one * size;
        CarFactory.Part(root, PrimitiveType.Capsule, shirt, new Vector3(0f, 0.85f, 0f), new Vector3(0.45f, 0.6f, 0.32f));   // body
        CarFactory.Part(root, PrimitiveType.Sphere, skin, new Vector3(0f, 1.65f, 0f), Vector3.one * 0.27f);                 // head

        var fan = new Fan
        {
            root = root,
            baseY = localPos.y,
            phase = (float)rnd.NextDouble() * 10f,
            speed = 5f + (float)rnd.NextDouble() * 4f,
            jump = 0.4f + (float)rnd.NextDouble() * 0.6f,
        };
        fan.armL = MakeArm(root, -0.27f, shirt);
        fan.armR = MakeArm(root, 0.27f, shirt);

        // 1 in 5 fans holds a flag in the right hand
        if (rnd.Next(5) == 0)
        {
            var flagMat = rnd.Next(3) switch { 0 => flagRed, 1 => flagWhite, _ => flagGreen };
            CarFactory.Part(fan.armR, PrimitiveType.Cylinder, pole, new Vector3(0f, -0.9f, 0f), new Vector3(0.03f, 0.55f, 0.03f));   // stick
            CarFactory.Part(fan.armR, PrimitiveType.Cube, flagMat, new Vector3(0.35f, -1.25f, 0f), new Vector3(0.7f, 0.45f, 0.02f)); // flag
        }
        fans.Add(fan);
    }

    // An arm = a pivot at the shoulder with a capsule hanging down from it
    Transform MakeArm(Transform root, float x, Material m)
    {
        var shoulder = new GameObject("Arm").transform;
        shoulder.SetParent(root, false);
        shoulder.localPosition = new Vector3(x, 1.38f, 0f);
        CarFactory.Part(shoulder, PrimitiveType.Capsule, m, new Vector3(0f, -0.28f, 0f), new Vector3(0.12f, 0.28f, 0.12f));
        return shoulder;   // rotate this to lift the arm
    }

    void Update()
    {
        float time = Time.time, e = excitement;
        foreach (var f in fans)
        {
            // Jump: only the positive half of a sine wave (feet never go below the floor)
            float hop = Mathf.Max(0f, Mathf.Sin(time * f.speed * 0.5f + f.phase)) * 0.35f * e * f.jump;
            var p = f.root.localPosition;
            f.root.localPosition = new Vector3(p.x, f.baseY + hop, p.z);

            // Arms: calm = by their sides (15 degrees), excited = up in the air (150 degrees) and waving
            float wave = Mathf.Sin(time * f.speed + f.phase);
            float raise = Mathf.Lerp(15f, 150f, e);
            f.armR.localRotation = Quaternion.Euler(0f, 0f, raise + wave * 30f * e);
            f.armL.localRotation = Quaternion.Euler(0f, 0f, -(raise - wave * 30f * e));
        }
    }
}
