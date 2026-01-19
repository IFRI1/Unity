using UnityEngine;

public class CameraController : MonoBehaviour
{
    public Transform target;
    public float mouseSensitivity = 150f;
    public float distance = 3f;
    public float minPitch = -40f;
    public float maxPitch = 70f;

    private float yaw;
    private float pitch;

    private void Start()
    {
        if (target == null && transform.parent != null)
        {
            target = transform.parent;
        }

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void LateUpdate()
    {
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity * Time.deltaTime;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity * Time.deltaTime;

        yaw += mouseX;
        pitch -= mouseY;
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 offset = rotation * new Vector3(0f, 0f, -distance);

        transform.position = target.position + Vector3.up * 1.5f + offset;
        transform.rotation = rotation;
    }
}
