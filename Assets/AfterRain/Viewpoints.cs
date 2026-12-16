using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AfterRain {

// The camera remains freely editable. A cut writes the pose only once.
[RequireComponent(typeof(Camera))]
[DisallowMultipleComponent]
public sealed class Viewpoints : MonoBehaviour
{
    [Serializable]
    public struct Shot
    {
        public string name;
        public Vector3 position;
        public Vector3 rotation;
        [Range(15, 110)] public float fieldOfView;

        public Shot(string label, Vector3 p, float pitch, float yaw, float fov)
        {
            name = label;
            position = p;
            rotation = new Vector3(pitch, yaw, 0);
            fieldOfView = fov;
        }
    }

    [field:SerializeField] public Shot[] Shots { get; set; }

    InputActionMap _actions;
    int _current;

    void OnEnable()
    {
        if (Shots == null || Shots.Length == 0) return;
        _actions = new InputActionMap("After Rain");
        for (var i = 0; i < Mathf.Min(Shots.Length, 9); i++)
        {
            var k = i;
            var cut = _actions.AddAction($"Shot {i + 1}", InputActionType.Button);
            cut.AddBinding($"<Keyboard>/{i + 1}");
            cut.performed += _ => Cut(k);
        }
        var next = _actions.AddAction("Next", InputActionType.Button);
        next.AddBinding("<Keyboard>/space");
        next.AddBinding("<Touchscreen>/primaryTouch/press");
        next.AddBinding("<Gamepad>/buttonSouth");
        next.performed += _ => Cut((_current + 1) % Shots.Length);
        _actions.Enable();
    }

    void OnDisable()
    {
        _actions?.Dispose();
        _actions = null;
    }

    public void Cut(int index)
    {
        if (Shots == null || index < 0 || index >= Shots.Length) return;
        var shot = Shots[index];
        transform.SetPositionAndRotation(shot.position, Quaternion.Euler(shot.rotation));
        GetComponent<Camera>().fieldOfView = shot.fieldOfView;
        _current = index;
    }
}

} // namespace AfterRain
