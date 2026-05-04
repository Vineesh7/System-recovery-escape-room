using UnityEngine;

/// <summary>
/// First-person camera controller for desktop testing without a VR headset.
///
/// Controls:
///   Right-click + drag  — look around
///   W/A/S/D             — walk (horizontal plane, ignores Y)
///   Q / E               — move up / down
///   Shift               — double speed
/// </summary>
public class DesktopCameraController : MonoBehaviour
{
    [SerializeField] float _moveSpeed  = 3.5f;
    [SerializeField] float _lookSpeed  = 120f;  // degrees per second per axis

    float _yaw, _pitch;

    void Start()
    {
        _yaw   = transform.eulerAngles.y;
        _pitch = transform.eulerAngles.x;
    }

    void Update()
    {
        // ── Look (right-mouse drag) ───────────────────────────────────────────
        if (Input.GetMouseButton(1))
        {
            _yaw   += Input.GetAxis("Mouse X") * _lookSpeed * Time.deltaTime;
            _pitch -= Input.GetAxis("Mouse Y") * _lookSpeed * Time.deltaTime;
            _pitch  = Mathf.Clamp(_pitch, -80f, 80f);
            transform.rotation = Quaternion.Euler(_pitch, _yaw, 0f);
        }

        // ── Move (WASD + QE, stays on horizontal plane for W/S/A/D) ─────────
        float speed  = _moveSpeed * (Input.GetKey(KeyCode.LeftShift) ? 2f : 1f);
        float h      = Input.GetAxis("Horizontal");
        float v      = Input.GetAxis("Vertical");
        float up     = (Input.GetKey(KeyCode.E) ? 1f : 0f) - (Input.GetKey(KeyCode.Q) ? 1f : 0f);

        Vector3 fwd   = new Vector3(transform.forward.x, 0f, transform.forward.z).normalized;
        Vector3 right = new Vector3(transform.right.x,   0f, transform.right.z).normalized;
        transform.position += (fwd * v + right * h + Vector3.up * up) * (speed * Time.deltaTime);
    }
}
