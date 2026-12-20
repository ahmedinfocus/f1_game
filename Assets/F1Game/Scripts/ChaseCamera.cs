using UnityEngine;

// ============================================================
// ChaseCamera = the camera that follows your car.
// Press C to switch between 3 views:
//   0 = close behind the car
//   1 = further behind and higher
//   2 = on-board camera (on top of the car)
// Extras: the view gets wider at high speed, and shakes when you crash.
// ============================================================
[DefaultExecutionOrder(200)]            // run AFTER the cars move, so the camera never lags a frame
public class ChaseCamera : MonoBehaviour
{
    public Car target;                  // the car to follow (set by RaceManager)

    // Where the camera sits for each view: (left/right, up, forward/back) from the car
    static readonly Vector3[] Views =
    {
        new Vector3(0f, 2.4f, -7f),     // 0: close chase
        new Vector3(0f, 4f, -12f),      // 1: far chase
        new Vector3(0f, 1.35f, -0.15f), // 2: on-board
    };

    const float TurnSmoothness = 6f;    // how fast the camera swings behind the car (bigger = stiffer)
    const float NormalFov = 60f;        // field of view when stopped
    const float FastFov = 78f;          // field of view at top speed (feels faster)

    int view;                           // which of the Views we use now
    float yaw;                          // camera's own direction (follows the car smoothly)
    Camera cam;

    void Awake()
    {
        cam = GetComponent<Camera>();
    }

    // Point the camera straight behind the car (used at the race start)
    public void SnapToTarget()
    {
        if (target != null) yaw = target.transform.eulerAngles.y;
    }

    void LateUpdate()
    {
        if (target == null) return;
        if (GameInput.CameraPressed) view = (view + 1) % Views.Length;   // C key: next view (0 -> 1 -> 2 -> 0)

        Transform car = target.transform;
        float speed01 = Mathf.Clamp01(Mathf.Abs(target.speed) / target.maxSpeed);   // 0 = stopped, 1 = top speed

        if (view == 2)
        {
            // On-board: glued to the car
            transform.position = car.TransformPoint(Views[2]);
            transform.rotation = car.rotation;
        }
        else
        {
            // Chase: turn smoothly behind the car so it doesn't feel stiff
            yaw = Mathf.LerpAngle(yaw, car.eulerAngles.y, TurnSmoothness * Time.deltaTime);
            Quaternion behind = Quaternion.Euler(0f, yaw, 0f);
            transform.position = car.position + behind * Views[view];                        // sit behind the car
            transform.LookAt(car.position + behind * Vector3.forward * 5f + Vector3.up * 1f);  // look a bit ahead of it
        }

        // Crash shake
        if (target.impact > 0f)
            transform.position += Random.insideUnitSphere * target.impact * 0.25f;

        // Wider view when going fast
        if (cam != null)
            cam.fieldOfView = Mathf.Lerp(NormalFov, FastFov, speed01);
    }
}
