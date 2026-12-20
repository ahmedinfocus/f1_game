using UnityEngine;

// ============================================================
// CrowdSound = the roar of the fans, made with MATH.
// Random noise sounds like "shhhh". Smoothing it (a filter)
// turns it into a deep "rrrooaar", and slowly changing the
// volume makes the crowd swell up and down.
// Set "volume" from another script to make it louder.
// ============================================================
[RequireComponent(typeof(AudioSource))]
public class CrowdSound : MonoBehaviour
{
    [Range(0f, 1f)] public float volume;   // 0 = silent, 1 = very loud

    volatile float level;                  // copy of volume for the audio thread
    float smooth1, smooth2;                // the two smoothing filters
    double time;                           // seconds of sound made so far
    int sampleRate;
    readonly System.Random random = new System.Random();

    void Start()
    {
        sampleRate = AudioSettings.outputSampleRate;
        var source = GetComponent<AudioSource>();
        source.clip = AudioClip.Create("silence", sampleRate, 1, sampleRate, false);   // empty clip, we write the sound
        source.loop = true;
        source.spatialBlend = 0f;                                                      // 2D sound
        source.Play();
    }

    void OnEnable()
    {
        if (sampleRate > 0) GetComponent<AudioSource>().Play();   // restart when shown again
    }

    void Update()
    {
        level = volume;
    }

    // Unity calls this on the AUDIO thread to ask for sound
    void OnAudioFilterRead(float[] data, int channels)
    {
        if (sampleRate == 0) return;
        float vol = level;

        for (int i = 0; i < data.Length; i += channels)
        {
            float noise = (float)random.NextDouble() * 2f - 1f;   // random -1..1 = "shhhh"
            smooth1 += (noise - smooth1) * 0.08f;                 // smooth it: hiss -> rumble
            smooth2 += (smooth1 - smooth2) * 0.3f;                // smooth a bit more
            time += 1.0 / sampleRate;

            float swell = 0.7f + 0.3f * Mathf.Sin((float)(time * 1.3)) * Mathf.Sin((float)(time * 0.37));   // slow ups and downs
            float sample = smooth2 * 3f * vol * swell;
            for (int c = 0; c < channels; c++) data[i + c] = sample;
        }
    }
}
