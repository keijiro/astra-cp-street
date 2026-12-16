using UnityEngine;
using UnityEngine.InputSystem;

namespace AfterRain {

[RequireComponent(typeof(Camera))]
public sealed class CityViews : MonoBehaviour
{
    public enum View { Arcade, Crossing, Terrace, Overlook }

    public void Show(View view)
    {
        var (position, pitch, yaw, lens) = view switch
        {
            View.Crossing => (new Vector3(1.15f, 15.57f, .45f), 24f, -3.4f, 54f),
            View.Terrace => (new Vector3(35, 14.37f, 2), -5.7f, 1.8f, 54f),
            View.Overlook => (new Vector3(17, 10.39f, 1.56f), -8.6f, 14f, 54f),
            _ => (new Vector3(.78f, 1.08f, 0), -10f, -9f, 56f)
        };
        transform.SetPositionAndRotation(position, Quaternion.Euler(pitch, yaw, 0));
        GetComponent<Camera>().fieldOfView = lens;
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
