using UnityEngine;
using UnityEngine.InputSystem;

public class CameraTest : MonoBehaviour
{
    public Transform target;

    public Vector3 offset = new Vector3(0f, 3f, -6f);

    public float mouseSensitivity = 1f;
    public float zoomSensitivity = 2f;

    public float minPitch = -70f;
    public float maxPitch = 60f;

    public float minZoom = 2f;
    public float maxZoom = 15f;

    private float yaw = 0f;
    private float pitch = 20f;
    private float currentZoom;

    private Vector2 mouseInput;
    private float scrollInput;

    void Start()
    {
        currentZoom = offset.magnitude;
    }

    public void OnLook(InputAction.CallbackContext context)
    {
        mouseInput = context.ReadValue<Vector2>();
    }

    public void OnZoom(InputAction.CallbackContext context)
    {
        scrollInput = context.ReadValue<Vector2>().y;
    }

    void LateUpdate()
    {
        yaw += mouseInput.x * mouseSensitivity;
        pitch -= mouseInput.y * mouseSensitivity;
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

        if (scrollInput != 0f)
        {
            currentZoom -= scrollInput * zoomSensitivity;
            currentZoom = Mathf.Clamp(currentZoom, minZoom, maxZoom);
            scrollInput = 0f;
        }

        Vector3 zoomedOffset = offset.normalized * currentZoom;

        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        transform.position = target.position + rotation * zoomedOffset;

        transform.LookAt(target);
    }
}