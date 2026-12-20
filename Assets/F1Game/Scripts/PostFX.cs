using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// ============================================================
// PostFX = "camera filters" that make the game look like a movie.
//   Bloom          -> bright things glow (neon, lights, sparks)
//   Tonemapping    -> film-like colours
//   Color boost    -> a bit brighter, more contrast, more colour
//   Vignette       -> slightly darker screen corners
//   Speed effects  -> motion blur + colour fringes that grow with speed
// ============================================================
public static class PostFX
{
    // We keep these so SetSpeed() can change them every frame
    static MotionBlur blur;
    static ChromaticAberration colourFringe;
    static Vignette vignette;

    public static void Setup(Camera cam, Transform root)
    {
        // ---------- Camera settings ----------
        var camData = cam.GetComponent<UniversalAdditionalCameraData>();
        if (camData == null) camData = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
        camData.renderPostProcessing = true;                                            // turn filters on
        camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;      // smooth jagged edges
        camData.antialiasingQuality = AntialiasingQuality.High;

        // ---------- Shadows: sharper and further away ----------
        if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
        {
            urp.shadowDistance = 160f;      // draw shadows up to 160 m away
            urp.shadowCascadeCount = 4;     // 4 levels of detail = sharper close shadows
        }

        // ---------- Replace the template's filters with ours ----------
        var templateVolume = GameObject.Find("Global Volume");
        if (templateVolume != null) templateVolume.SetActive(false);

        var go = new GameObject("F1 Post FX");
        go.transform.SetParent(root, false);
        var volume = go.AddComponent<Volume>();
        volume.isGlobal = true;                                        // applies everywhere
        volume.priority = 10f;
        var profile = ScriptableObject.CreateInstance<VolumeProfile>(); // the list of filters
        volume.sharedProfile = profile;

        // ---------- The filters ----------
        var bloom = profile.Add<Bloom>(true);
        bloom.intensity.Override(0.9f);      // how strong the glow is
        bloom.threshold.Override(1.0f);      // only VERY bright things glow
        bloom.scatter.Override(0.7f);        // how far the glow spreads

        var tonemap = profile.Add<Tonemapping>(true);
        tonemap.mode.Override(TonemappingMode.ACES);   // the "film" colour look

        var colour = profile.Add<ColorAdjustments>(true);
        colour.postExposure.Override(0.35f); // a bit brighter
        colour.contrast.Override(14f);       // darker darks, brighter brights
        colour.saturation.Override(18f);     // more colourful

        var whiteBalance = profile.Add<WhiteBalance>(true);
        whiteBalance.temperature.Override(6f);   // slightly warm (sunset feel)

        vignette = profile.Add<Vignette>(true);
        vignette.intensity.Override(0.25f);
        vignette.smoothness.Override(0.45f);

        blur = profile.Add<MotionBlur>(true);
        blur.quality.Override(MotionBlurQuality.Low);   // "Low" keeps the laptop fast
        blur.intensity.Override(0f);                    // starts off, SetSpeed() turns it up

        colourFringe = profile.Add<ChromaticAberration>(true);
        colourFringe.intensity.Override(0f);
    }

    // Called every frame: speed01 = 0 (stopped) ... 1 (top speed)
    public static void SetSpeed(float speed01)
    {
        if (blur == null) return;                                  // Setup() not done yet
        float fast = speed01 * speed01;                            // squared = only kicks in at high speed
        blur.intensity.value = 0.35f * fast;
        colourFringe.intensity.value = 0.03f + 0.3f * fast;
        vignette.intensity.value = 0.25f + 0.1f * speed01;
    }
}
