using UnityEngine;

// ============================================================
// CarBrain = "who is driving this car".
// A brain only decides two things every frame:
//   car.throttle (-1 brake ... +1 gas) and car.steer (-1 left ... +1 right)
// The Car script then does the actual moving.
// Two kinds of brain exist: PlayerBrain (you) and AIBrain (computer).
// ============================================================
public abstract class CarBrain : MonoBehaviour
{
    public abstract void Think(Car car);   // called by the car once per frame
}
