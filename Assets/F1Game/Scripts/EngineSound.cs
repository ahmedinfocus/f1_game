using UnityEngine;

// ============================================================
// EngineSound = your engine noise, made with MATH (no audio file).
// Unity asks us for sound samples many times a second
// (OnAudioFilterRead). We fill them with a buzzing wave whose
// pitch goes up with the engine rpm.
// ============================================================
[RequireComponent(typeof(AudioSource))]
public class EngineSound : MonoBehaviour
{
    public Car car;                                 // the car we listen to
    [Range(0f, 1f)] public float volume = 0.12f;    // overall loudness

    // "volatile" = safe to share with Unity's audio thread
    volatile float pitch = 40f;   // how many vibrations per second (Hz)
    volatile float loudness;      // current volume

    double phase;                 // where we are inside the wave
    int sampleRate;               // sound samples per second (e.g. 48000)
    readonly System.Random random = new System.Random();

    void Start()
    {
        sampleRate = AudioSettings.outputSampleRate;
        var source = GetComponent<AudioSource>();
        source.clip = AudioClip.Create("silence", sampleRate, 1, sampleRate, false);   // empty clip, we write the sound ourselves
        source.loop = true;
        source.spatialBlend = 0f;                                                      // 2D sound (same in both ears)
        source.Play();
    }

    void OnEnable()
    {
        if (sampleRate > 0) GetComponent<AudioSource>().Play();   // start again after the podium hides the car
    }

    void Update()
    {
        if (car == null) return;
        float rpm = 3500f + 9000f * car.Rpm01;                     // 3500 rpm idle ... 12500 rpm at the limit
        pitch = rpm / 60f * 1.5f;                                  // rpm -> vibrations per second
        loudness = volume * (0.45f + 0.55f * Mathf.Abs(car.throttle));   // louder when you press the gas
    }

    // Unity calls this on the AUDIO thread to ask for sound
    void OnAudioFilterRead(float[] data, int channels)
    {
        if (sampleRate == 0) return;
        float hz = pitch, vol = loudness;

        for (int i = 0; i < data.Length; i += channels)
        {
            phase += hz / sampleRate;                       // move forward in the wave
            if (phase > 1000.0) phase -= 1000.0;            // keep the number small

            float p = (float)(phase % 1.0);                 // 0..1 inside one vibration
            float saw = p * 2f - 1f;                        // buzzy "saw" wave
            float low = Mathf.Sin((float)(phase * 0.5 * 2.0 * System.Math.PI));   // deeper hum
            float noise = (float)random.NextDouble() * 2f - 1f;                    // a bit of roughness

            float sample = (saw * 0.5f + low * 0.4f + noise * 0.1f) * vol;         // mix them
            for (int c = 0; c < channels; c++) data[i + c] = sample;               // same sound in every speaker
        }
    }
}
