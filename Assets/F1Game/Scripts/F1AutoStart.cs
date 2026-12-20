using UnityEngine;

// ============================================================
// F1AutoStart = the starting point of the whole game.
// When you press Play, Unity runs Launch() automatically,
// which creates the RaceManager. The RaceManager then builds
// the track, cars, buildings... everything. That's why the
// scene in Unity can stay empty.
// ============================================================
public static class F1AutoStart
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]   // "run me after the scene loads"
    static void Launch()
    {
        if (RaceManager.Instance != null) return;                    // already running? don't make a second one
        new GameObject("F1 Race Manager").AddComponent<RaceManager>(); // create the boss of the game
    }
}
