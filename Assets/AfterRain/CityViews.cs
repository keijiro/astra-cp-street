using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace AfterRain {

[RequireComponent(typeof(Camera))]
public sealed class CityViews : MonoBehaviour
{
    public enum View { Arcade, Crossing, Terrace, Overlook }

    const double ShotDuration = 5;
    const float FadeDuration = .5f;

    (Vector3 position, float pitch, float yaw, Vector3 travel, float pan) _shot;
    View _nextView;
    double _startTime;
    double _nextCut;
    float _fade;

    public void Show(View view) => Show(view, Time.timeAsDouble);

    void Show(View view, double cutTime)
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
        _startTime = cutTime;
        _nextCut = _startTime + ShotDuration;
        _nextView = view == View.Overlook ? View.Arcade : view + 1;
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

    void Start()
    {
        useGUILayout = false;
        Show(View.Arcade);
    }

    void LateUpdate()
    {
        var now = Time.timeAsDouble;
        if (now >= _nextCut)
        {
            Show(_nextView, _nextCut);
            _fade = 1;
        }
        else
        {
            var remaining = (float)((_nextCut - now) / FadeDuration);
            _fade = Mathf.Max(1 - remaining, Mathf.MoveTowards(_fade, 0, Time.deltaTime / FadeDuration));
        }

        const double period = 20;
        var phase = (now - _startTime) * (2 * System.Math.PI / period);
        ApplyPose((float)System.Math.Sin(phase));
    }

    void OnGUI()
    {
        if (_fade <= 0 || Event.current.type != EventType.Repaint) return;
        var rect = new Rect(0, 0, Screen.width, Screen.height);
        var color = new Color(0, 0, 0, Mathf.SmoothStep(0, 1, _fade));
        GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, color, 0, 0);
    }

    void Select(View view)
    {
        _nextView = view;
        _nextCut = Time.timeAsDouble + (1 - _fade) * FadeDuration;
    }

    void Update()
    {
        var keys = Keyboard.current;
        if (keys == null) return;
        if (keys.digit1Key.wasPressedThisFrame) Select(View.Arcade);
        if (keys.digit2Key.wasPressedThisFrame) Select(View.Crossing);
        if (keys.digit3Key.wasPressedThisFrame) Select(View.Terrace);
        if (keys.digit4Key.wasPressedThisFrame) Select(View.Overlook);
    }
}

} // namespace AfterRain
