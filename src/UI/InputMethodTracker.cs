using Godot;

namespace MedievalCardGame.UI;

public enum InputMethodKind
{
    Pointer,
    Touch,
    Keyboard,
    Gamepad,
}

public static class InputMethodTracker
{
    private const ulong EmulatedMouseSuppressionMilliseconds = 400;
    private const float JoyAxisActivationThreshold = 0.35f;

    private static ulong _lastTouchTimestamp;
    private static int _activeGamepadDevice = -1;
    private static bool _initialized;

    public static event Action<InputMethodKind>? Changed;

    public static InputMethodKind Current { get; private set; } = InputMethodKind.Keyboard;

    public static void Initialize()
    {
        if (_initialized)
        {
            return;
        }

        _initialized = true;
        Godot.Collections.Array<int> connectedGamepads = Input.GetConnectedJoypads();
        if (connectedGamepads.Count > 0)
        {
            _activeGamepadDevice = connectedGamepads[0];
        }

        Current = OS.HasFeature("mobile")
            ? InputMethodKind.Touch
            : connectedGamepads.Count > 0
                ? InputMethodKind.Gamepad
                : InputMethodKind.Keyboard;
        Input.JoyConnectionChanged += (device, connected) =>
            OnJoyConnectionChanged((int)device, connected);
    }

    public static void Observe(InputEvent inputEvent)
    {
        Initialize();
        switch (inputEvent)
        {
            case InputEventScreenTouch { Pressed: true }:
            case InputEventScreenDrag:
                _lastTouchTimestamp = Time.GetTicksMsec();
                SetCurrent(InputMethodKind.Touch);
                break;

            case InputEventMouseButton { Pressed: true }:
            case InputEventMouseMotion mouseMotion when mouseMotion.ButtonMask != default:
                ulong now = Time.GetTicksMsec();
                if (_lastTouchTimestamp == 0
                    || now - _lastTouchTimestamp >= EmulatedMouseSuppressionMilliseconds)
                {
                    SetCurrent(InputMethodKind.Pointer);
                }

                break;

            case InputEventKey { Pressed: true, Echo: false }:
                SetCurrent(InputMethodKind.Keyboard);
                break;

            case InputEventJoypadButton { Pressed: true }:
                _activeGamepadDevice = inputEvent.Device;
                SetCurrent(InputMethodKind.Gamepad);
                break;

            case InputEventJoypadMotion joyMotion
                when Mathf.Abs(joyMotion.AxisValue) >= JoyAxisActivationThreshold:
                _activeGamepadDevice = joyMotion.Device;
                SetCurrent(InputMethodKind.Gamepad);
                break;
        }
    }

    private static void OnJoyConnectionChanged(int device, bool connected)
    {
        if (connected)
        {
            _activeGamepadDevice = device;
            SetCurrent(InputMethodKind.Gamepad);
            return;
        }

        if (Current != InputMethodKind.Gamepad || device != _activeGamepadDevice)
        {
            return;
        }

        Godot.Collections.Array<int> connectedGamepads = Input.GetConnectedJoypads();
        if (connectedGamepads.Count > 0)
        {
            _activeGamepadDevice = connectedGamepads[0];
            return;
        }

        _activeGamepadDevice = -1;
        SetCurrent(OS.HasFeature("mobile")
            ? InputMethodKind.Touch
            : InputMethodKind.Keyboard);
    }

    private static void SetCurrent(InputMethodKind inputMethod)
    {
        if (Current == inputMethod)
        {
            return;
        }

        Current = inputMethod;
        Changed?.Invoke(inputMethod);
    }
}
