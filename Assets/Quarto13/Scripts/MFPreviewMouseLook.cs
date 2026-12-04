using UnityEngine;
#if UNITY_EDITOR
using UnityEngine.InputSystem;
#endif

public sealed class MFPreviewMouseLook : MonoBehaviour
{
#if UNITY_EDITOR
    private const float DegreesPerPixel = .16f;
    private bool looking;

    private void Update()
    {
        var mouse = Mouse.current;
        if (mouse == null || !Application.isFocused || !mouse.rightButton.isPressed ||
            Keyboard.current?.escapeKey.wasPressedThisFrame == true)
        {
            ReleaseCursor();
            return;
        }

        if (!looking)
        {
            if (!mouse.rightButton.wasPressedThisFrame) return;
            looking = true;
            Cursor.lockState = CursorLockMode.Locked;
            return;
        }

        Vector2 delta = mouse.delta.ReadValue() * DegreesPerPixel;
        Vector3 angles = transform.localEulerAngles;
        float pitch = Mathf.Clamp(Mathf.DeltaAngle(0f, angles.x) - delta.y, -80f, 80f);
        transform.localRotation = Quaternion.Euler(pitch, angles.y + delta.x, 0f);
    }

    private void OnDisable() => ReleaseCursor();
    private void OnApplicationFocus(bool focused)
    {
        if (!focused) ReleaseCursor();
    }

    private void ReleaseCursor()
    {
        if (!looking) return;
        looking = false;
        Cursor.lockState = CursorLockMode.None;
    }
#endif
}
