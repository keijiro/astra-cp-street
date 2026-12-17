using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace AfterRain {

[RequireComponent(typeof(Camera))]
public sealed class CityViews : MonoBehaviour
{
    public enum View { Arcade, Crossing, Terrace, Overlook }

    (Vector3 position, float pitch, float yaw, Vector3 travel, float pan) _shot;
    double _startTime;

    public void Show(View view)
    {
        // Half travel in world space and a slight counter-pan in degrees.
        _shot = view switch
        {
            View.Crossing => (new Vector3(1.15f, 15.57f, .45f), 24f, -3.4f,
                              new Vector3(.48f, 0, 0), -1.2f),
            View.Terrace => (new Vector3(35, 14.37f, 2), -5.7f, 1.8f,
                             new Vector3(-.38f, 0, 0), .55f),
            View.Overlook => (new Vector3(17, 10.39f, 1.56f), -8.6f, 14f,
                              new Vector3(.24f, .08f, .18f), -.9f),
            _ => (new Vector3(.78f, 1.08f, 0), -10f, -9f,
                  new Vector3(-.1f, 0, .42f), .35f)
        };
        _startTime = Time.timeAsDouble;
        var cam = GetComponent<Camera>();
        cam.fieldOfView = view == View.Arcade ? 56 : 54;
        cam.GetUniversalAdditionalCameraData().resetHistory = true;
        ApplyPose(0);
    }

    void ApplyPose(float offset)
    {
        var position = _shot.position + _shot.travel * offset;
        var rotation = Quaternion.Euler(_shot.pitch, _shot.yaw + _shot.pan * offset, 0);
        transform.SetPositionAndRotation(position, rotation);
    }

    void Start() => Show(View.Arcade);

    void LateUpdate()
    {
        const double period = 20;
        var phase = (Time.timeAsDouble - _startTime) * (2 * System.Math.PI / period);
        ApplyPose((float)System.Math.Sin(phase));
    }

    void Update()
    {
        var keys = Keyboard.current;
        if (keys == null) return;
        if (keys.digit1Key.wasPressedThisFrame) Show(View.Arcade);
        if (keys.digit2Key.wasPressedThisFrame) Show(View.Crossing);
        if (keys.digit3Key.wasPressedThisFrame) Show(View.Terrace);
        if (keys.digit4Key.wasPressedThisFrame) Show(View.Overlook);
    }
}

} // namespace AfterRain
