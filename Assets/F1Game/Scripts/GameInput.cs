using UnityEngine.InputSystem;   // Unity's keyboard / gamepad system

// ============================================================
// GameInput = the ONLY script that reads the keyboard.
// Every other script asks GameInput "is gas pressed?" etc.
// Want different keys? Change them here and only here.
// ============================================================
public static class GameInput
{
    // ---------- Keys you HOLD (true every frame while held) ----------
    public static bool Gas   => Held(Key.W) || Held(Key.UpArrow);     // accelerate
    public static bool Brake => Held(Key.S) || Held(Key.DownArrow);   // brake, or reverse when stopped
    public static bool Left  => Held(Key.A) || Held(Key.LeftArrow);   // steer left
    public static bool Right => Held(Key.D) || Held(Key.RightArrow);  // steer right

    // ---------- Keys you TAP (true only on the frame you press them) ----------
    public static bool ResetPressed   => Tapped(Key.R);                               // put car back on track
    public static bool CameraPressed  => Tapped(Key.C);                               // change camera
    public static bool RestartPressed => Tapped(Key.Enter) || Tapped(Key.NumpadEnter); // restart race
    public static bool PodiumPressed  => Tapped(Key.F9);                              // jump to podium (testing)

    // ---------- Turn keys into numbers for the car ----------
    public static float Throttle() => (Gas ? 1f : 0f) - (Brake ? 1f : 0f);   // +1 = gas, -1 = brake, 0 = nothing
    public static float Steer()    => (Right ? 1f : 0f) - (Left ? 1f : 0f);  // -1 = left, +1 = right, 0 = straight

    // ---------- Helpers ----------
    static bool Held(Key k)
    {
        var keyboard = Keyboard.current;                // the keyboard plugged in (null if none)
        return keyboard != null && keyboard[k].isPressed;
    }

    static bool Tapped(Key k)
    {
        var keyboard = Keyboard.current;
        return keyboard != null && keyboard[k].wasPressedThisFrame;
    }
}
