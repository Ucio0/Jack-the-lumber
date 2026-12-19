using UnityEngine;

// First-person controller: WASD, mouse look, left click swings at what you aim at.
[RequireComponent(typeof(CharacterController))]
public class Player : MonoBehaviour
{
    public Camera cam; float pitch, vy, cooldown; CharacterController cc;
    const float Reach = 3.6f;

    void Start() { cc = GetComponent<CharacterController>(); Cursor.lockState = CursorLockMode.Locked; }

    void Update()
    {
        if (UI.Open) { Cursor.lockState = CursorLockMode.None; return; }
        Cursor.lockState = CursorLockMode.Locked;
        transform.Rotate(0, Input.GetAxis("Mouse X") * 2f, 0);
        pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * 2f, -80f, 80f);
        cam.transform.localEulerAngles = new Vector3(pitch, 0, 0);

        var g = GameState.I;
        float sp = g.WalkSpeed * (Input.GetKey(KeyCode.LeftShift) ? 1.5f : 1f);
        var mv = (transform.right * Input.GetAxisRaw("Horizontal") + transform.forward * Input.GetAxisRaw("Vertical")).normalized * sp;
        vy = cc.isGrounded ? (Input.GetKeyDown(KeyCode.Space) ? 6f : -1f) : vy - 18f * Time.deltaTime;
        cc.Move((mv + Vector3.up * vy) * Time.deltaTime);

        cooldown -= Time.deltaTime;
        if (Input.GetMouseButton(0) && cooldown <= 0)
        {
            cooldown = g.SwingTime;
            RaycastHit h;
            if (Physics.Raycast(cam.transform.position, cam.transform.forward, out h, Reach))
            {
                var r = h.collider.GetComponentInParent<Resource>();
                if (r != null && r.rock == g.mine) r.Hit(g.Damage);
            }
        }
    }
}
