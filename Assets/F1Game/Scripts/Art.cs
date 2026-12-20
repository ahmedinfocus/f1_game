using UnityEngine;
using UnityEngine.Rendering;

// ============================================================
// Art = makes all the MATERIALS (how a surface looks) and
// TEXTURES (pictures) from code, so the project needs no
// image files at all.
//
//   MATERIALS: Mat, Glow, Textured, Building, Particle
//   TEXTURES : Asphalt, Grass, Checker, Stripes, Windows, Crowd, Circle, SoftDot
// ============================================================
public static class Art
{
    // ==================== MATERIALS ====================

    static Shader lit;   // Unity's standard "lit" shader (reacts to sun and shadows)

    static Shader Lit()
    {
        if (lit == null)
        {
            // Trick: borrow the shader from Unity's default cube, so it always matches the project
            var temp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            lit = temp.GetComponent<Renderer>().sharedMaterial.shader;
            Object.Destroy(temp);
        }
        return lit;
    }

    // A plain coloured material. smooth = shininess (0..1), metal = metallic look (0..1)
    public static Material Mat(Color c, float smooth = 0.4f, float metal = 0f)
    {
        var m = new Material(Lit());
        m.color = c;
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Metallic", metal);
        m.enableInstancing = true;           // lets Unity draw many copies cheaply
        return m;
    }

    // A glowing material (lights, neon). strength above 1 = glows with bloom
    public static Material Glow(Color c, float strength)
    {
        var m = Mat(c * 0.3f, 0.5f);
        m.EnableKeyword("_EMISSION");                        // turn on "light coming out of the surface"
        m.SetColor("_EmissionColor", c * strength);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        return m;
    }

    // A material with a picture on it. tiling = how many times the picture repeats
    public static Material Textured(Texture2D tex, Vector2 tiling, float smooth = 0.2f)
    {
        var m = Mat(Color.white, smooth);
        m.mainTexture = tex;
        m.mainTextureScale = tiling;
        return m;
    }

    // Glass building: shiny, and the lit windows glow at night-ish light
    public static Material Building(Texture2D windows, Color tint, Vector2 tiling, float glow)
    {
        var m = Mat(tint, 0.85f, 0.4f);
        m.mainTexture = windows;
        m.mainTextureScale = tiling;
        m.EnableKeyword("_EMISSION");
        m.SetTexture("_EmissionMap", windows);               // bright pixels in the picture = glowing windows
        m.SetColor("_EmissionColor", Color.white * glow);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        return m;
    }

    // See-through material for particles (smoke, sparks) and trails.
    // additive = true -> colours ADD up and glow (sparks, fireworks)
    public static Material Particle(Color c, bool additive)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
        m.SetColor("_BaseColor", c);
        m.SetTexture("_BaseMap", SoftDot());                 // soft round blob
        m.SetFloat("_Surface", 1f);                          // 1 = transparent
        m.SetFloat("_Blend", additive ? 2f : 0f);            // 2 = additive, 0 = normal see-through
        m.SetOverrideTag("RenderType", "Transparent");
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
        m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);                           // see-through things don't hide what's behind
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = 3000;                                // draw after solid objects
        return m;
    }

    // ==================== TEXTURES ====================

    // Empty picture of w x h pixels. smoothFilter = blend pixels (true) or sharp squares (false)
    static Texture2D NewTex(int w, int h, bool smoothFilter)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, true);
        t.wrapMode = TextureWrapMode.Repeat;
        t.filterMode = smoothFilter ? FilterMode.Trilinear : FilterMode.Point;
        t.anisoLevel = 8;                                    // stays sharp when seen at a low angle (roads!)
        return t;
    }

    // Dark grey road with little light stones
    public static Texture2D Asphalt()
    {
        var rnd = new System.Random(1);
        var t = NewTex(256, 256, true);
        for (int y = 0; y < 256; y++)
            for (int x = 0; x < 256; x++)
            {
                float grey = 0.16f + (float)rnd.NextDouble() * 0.07f;   // random dark grey
                if (rnd.NextDouble() < 0.01) grey += 0.12f;            // 1% light stones
                t.SetPixel(x, y, new Color(grey, grey, grey * 1.04f));
            }
        t.Apply();                                                     // send the pixels to the graphics card
        return t;
    }

    // Green lawn with mowed stripes
    public static Texture2D Grass()
    {
        var rnd = new System.Random(2);
        var t = NewTex(64, 64, true);
        for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
            {
                float stripe = x < 32 ? 1.0f : 0.85f;                  // left half lighter, right half darker
                float noise = 0.85f + (float)rnd.NextDouble() * 0.3f;  // small random variation
                t.SetPixel(x, y, new Color(0.18f, 0.42f, 0.12f) * stripe * noise);
            }
        t.Apply();
        return t;
    }

    // Black and white chequered flag pattern
    public static Texture2D Checker(int cols, int rows)
    {
        var t = NewTex(cols, rows, false);
        for (int y = 0; y < rows; y++)
            for (int x = 0; x < cols; x++)
                t.SetPixel(x, y, (x + y) % 2 == 0 ? Color.white : new Color(0.05f, 0.05f, 0.05f));
        t.Apply();
        return t;
    }

    // Two colour stripes (used for the walls)
    public static Texture2D Stripes(Color a, Color b)
    {
        var t = NewTex(2, 1, false);
        t.SetPixel(0, 0, a);
        t.SetPixel(1, 0, b);
        t.Apply();
        return t;
    }

    // Building front: 16 x 16 windows, about half of them lit
    public static Texture2D Windows(int seed, Color lit)
    {
        var rnd = new System.Random(seed);
        const int Cells = 16, Px = 8;                                  // 16 windows across, 8 pixels each
        var t = NewTex(Cells * Px, Cells * Px, true);
        Color frame = new Color(0.12f, 0.13f, 0.16f), dark = new Color(0.03f, 0.04f, 0.06f);
        for (int cy = 0; cy < Cells; cy++)
            for (int cx = 0; cx < Cells; cx++)
            {
                bool on = rnd.NextDouble() < 0.45;                     // 45% of windows have the light on
                Color glass = on ? lit * (0.7f + (float)rnd.NextDouble() * 0.3f) : dark;
                for (int y = 0; y < Px; y++)
                    for (int x = 0; x < Px; x++)
                    {
                        bool isFrame = x == 0 || y == 0 || y == Px - 1;   // thin border around each window
                        t.SetPixel(cx * Px + x, cy * Px + y, isFrame ? frame : glass);
                    }
            }
        t.Apply();
        return t;
    }

    // Lots of tiny coloured dots = a crowd seen from far away
    public static Texture2D Crowd()
    {
        var rnd = new System.Random(3);
        var t = NewTex(64, 64, false);
        Color[] shirts = { Color.red, Color.yellow, Color.white, new Color(0.1f, 0.3f, 1f), new Color(1f, 0.5f, 0f), Color.cyan, new Color(0.2f, 0.2f, 0.2f) };
        for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
                t.SetPixel(x, y, shirts[rnd.Next(shirts.Length)] * (0.6f + (float)rnd.NextDouble() * 0.4f));
        t.Apply();
        return t;
    }

    // Round dot with a sharp edge (HUD: start lights, mini-map)
    public static Texture2D Circle()
    {
        const int S = 64;
        var t = new Texture2D(S, S, TextureFormat.RGBA32, false);
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(S / 2f, S / 2f));   // distance from the centre
                float alpha = Mathf.Clamp01((S / 2f - d) / 1.5f);                                          // inside = 1, outside = 0
                t.SetPixel(x, y, new Color(1, 1, 1, alpha));
            }
        t.Apply();
        return t;
    }

    // Round dot that fades out softly (particles). Made once, then reused.
    static Texture2D softDot;
    public static Texture2D SoftDot()
    {
        if (softDot != null) return softDot;
        const int S = 64;
        softDot = new Texture2D(S, S, TextureFormat.RGBA32, false);
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(S / 2f, S / 2f)) / (S / 2f);   // 0 centre, 1 edge
                float alpha = Mathf.Clamp01(1f - d);
                softDot.SetPixel(x, y, new Color(1, 1, 1, alpha * alpha));
            }
        softDot.Apply();
        return softDot;
    }
}
