using System.Collections.Generic;
using BeeGame.Core;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace BeeGame
{
    /// <summary>
    /// Player controls for flying a bee.
    /// Phone: left thumb = steering stick (left/right turn, up/down speed),
    ///        right thumb = climb slider (drag up/down), bottom-right button = take off / land.
    /// Editor/keyboard: W/S speed, A/D turn, Space climb, Left Shift or C descend, F take off / land.
    /// The mouse acts like one finger in the editor.
    /// Works with both the new Input System and the old Input Manager.
    /// </summary>
    public sealed class BeeInput : MonoBehaviour
    {
        [Tooltip("Stick radius as a fraction of screen height.")]
        [Range(0.05f, 0.3f)] public float stickRadius = 0.12f;
        public bool startFlying;

        public FlightInput Current => _current;
        public bool WantsToFly => _wantsToFly;

        private FlightInput _current;
        private bool _wantsToFly;

        private enum Role { Stick, Climb, Button }

        private struct Pointer
        {
            public int Id;
            public Vector2 Position; // screen pixels, origin bottom-left
        }

        private sealed class Tracked
        {
            public Role Role;
            public Vector2 Origin;
            public Vector2 Position;
            public bool Seen;
        }

        private readonly Dictionary<int, Tracked> _tracked = new Dictionary<int, Tracked>();
        private readonly List<Pointer> _pointers = new List<Pointer>();
        private readonly List<int> _toRemove = new List<int>();
        private Vector2 _stick;
        private float _climb;

        private void Awake()
        {
            _wantsToFly = startFlying;
        }

        public void SetWantsToFly(bool value) => _wantsToFly = value;

        private Rect ButtonRect
        {
            get
            {
                float s = Screen.height * 0.14f;
                float m = Screen.height * 0.04f;
                return new Rect(Screen.width - s - m, m, s, s); // screen space, bottom-left origin
            }
        }

        private void Update()
        {
            ReadPointers();
            UpdateTouchControls();

            Vector2 keys = Vector2.zero;
            float keyClimb = 0f;
            bool toggle = false;
            ReadKeyboard(ref keys, ref keyClimb, ref toggle);
            if (toggle) _wantsToFly = !_wantsToFly;

            Vector2 stick = _stick.sqrMagnitude >= keys.sqrMagnitude ? _stick : keys;
            float climb = Mathf.Abs(_climb) >= Mathf.Abs(keyClimb) ? _climb : keyClimb;

            _current = new FlightInput
            {
                Turn = Mathf.Clamp(stick.x, -1f, 1f),
                Throttle = Mathf.Clamp(stick.y, -1f, 1f),
                Climb = Mathf.Clamp(climb, -1f, 1f),
                WantsToFly = _wantsToFly
            };
        }

        private void ReadPointers()
        {
            _pointers.Clear();
            bool anyTouch = false;
#if ENABLE_INPUT_SYSTEM
            if (Touchscreen.current != null)
            {
                foreach (var t in Touchscreen.current.touches)
                {
                    if (!t.press.isPressed) continue;
                    anyTouch = true;
                    _pointers.Add(new Pointer { Id = t.touchId.ReadValue(), Position = t.position.ReadValue() });
                }
            }
            if (!anyTouch && Mouse.current != null && Mouse.current.leftButton.isPressed)
                _pointers.Add(new Pointer { Id = -1, Position = Mouse.current.position.ReadValue() });
#else
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) continue;
                anyTouch = true;
                _pointers.Add(new Pointer { Id = t.fingerId, Position = t.position });
            }
            if (!anyTouch && Input.GetMouseButton(0))
                _pointers.Add(new Pointer { Id = -1, Position = Input.mousePosition });
#endif
        }

        private void UpdateTouchControls()
        {
            foreach (var kv in _tracked) kv.Value.Seen = false;

            foreach (Pointer p in _pointers)
            {
                if (!_tracked.TryGetValue(p.Id, out Tracked tr))
                {
                    Role role;
                    if (ButtonRect.Contains(p.Position))
                    {
                        role = Role.Button;
                        _wantsToFly = !_wantsToFly;
                    }
                    else role = p.Position.x < Screen.width * 0.5f ? Role.Stick : Role.Climb;

                    tr = new Tracked { Role = role, Origin = p.Position };
                    _tracked[p.Id] = tr;
                }
                tr.Position = p.Position;
                tr.Seen = true;
            }

            _toRemove.Clear();
            foreach (var kv in _tracked)
                if (!kv.Value.Seen) _toRemove.Add(kv.Key);
            foreach (int id in _toRemove) _tracked.Remove(id);

            float radius = Mathf.Max(1f, Screen.height * stickRadius);
            _stick = Vector2.zero;
            _climb = 0f;
            foreach (var kv in _tracked)
            {
                Tracked tr = kv.Value;
                Vector2 d = (tr.Position - tr.Origin) / radius;
                if (tr.Role == Role.Stick) _stick = Vector2.ClampMagnitude(d, 1f);
                else if (tr.Role == Role.Climb) _climb = Mathf.Clamp(d.y, -1f, 1f);
            }
        }

        private static void ReadKeyboard(ref Vector2 move, ref float climb, ref bool toggle)
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard k = Keyboard.current;
            if (k == null) return;
            if (k.wKey.isPressed || k.upArrowKey.isPressed) move.y += 1f;
            if (k.sKey.isPressed || k.downArrowKey.isPressed) move.y -= 1f;
            if (k.dKey.isPressed || k.rightArrowKey.isPressed) move.x += 1f;
            if (k.aKey.isPressed || k.leftArrowKey.isPressed) move.x -= 1f;
            if (k.spaceKey.isPressed) climb += 1f;
            if (k.leftShiftKey.isPressed || k.cKey.isPressed) climb -= 1f;
            toggle = k.fKey.wasPressedThisFrame;
#else
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) move.y += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) move.y -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) move.x += 1f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) move.x -= 1f;
            if (Input.GetKey(KeyCode.Space)) climb += 1f;
            if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.C)) climb -= 1f;
            toggle = Input.GetKeyDown(KeyCode.F);
#endif
        }

        // --- Simple on-screen controls (prototype visuals, no Canvas setup needed) -------
        private void OnGUI()
        {
            float h = Screen.height;
            Rect b = ButtonRect;
            Rect guiButton = new Rect(b.x, h - b.y - b.height, b.width, b.height);
            GUI.Box(guiButton, _wantsToFly ? "LAND" : "FLY");

            float radius = h * stickRadius;
            foreach (var kv in _tracked)
            {
                Tracked tr = kv.Value;
                if (tr.Role == Role.Button) continue;
                Vector2 o = new Vector2(tr.Origin.x, h - tr.Origin.y);
                if (tr.Role == Role.Stick)
                {
                    GUI.Box(new Rect(o.x - radius, o.y - radius, radius * 2f, radius * 2f), GUIContent.none);
                    Vector2 knob = o + new Vector2(_stick.x, -_stick.y) * radius;
                    GUI.Box(new Rect(knob.x - radius * 0.3f, knob.y - radius * 0.3f, radius * 0.6f, radius * 0.6f), GUIContent.none);
                }
                else
                {
                    GUI.Box(new Rect(o.x - radius * 0.2f, o.y - radius, radius * 0.4f, radius * 2f), GUIContent.none);
                    float ky = o.y - _climb * radius;
                    GUI.Box(new Rect(o.x - radius * 0.3f, ky - radius * 0.15f, radius * 0.6f, radius * 0.3f), GUIContent.none);
                }
            }
        }
    }
}
