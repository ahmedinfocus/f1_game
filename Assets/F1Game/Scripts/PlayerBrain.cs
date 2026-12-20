// ============================================================
// PlayerBrain = YOU. It just copies the keyboard into the car.
// ============================================================
public class PlayerBrain : CarBrain
{
    public override void Think(Car car)
    {
        car.throttle = GameInput.Throttle();   // W / S
        car.steer    = GameInput.Steer();      // A / D
    }
}
