using UnityEngine;

/// <summary>
/// Controla um jogador local. Não usa Photon — funciona no mesmo teclado.
///   Jogador 1 : W/A/S/D  +  Espaço (pulo)  +  Shift Esq (dash)
///   Jogador 2 : Setas     +  Shift Dir (pulo) +  Ctrl Dir (dash)
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class PlayerController : MonoBehaviour
{
    public int playerID = 1;          // 1 ou 2
    public float speed    = 7f;
    public float jumpForce = 6f;
    public float dashForce = 14f;
    public float dashCooldown = 1.2f;

    private Rigidbody _rb;
    private bool _grounded;
    private float _dashTimer;
    private bool _active;

    // Teclas Player 1
    private static readonly KeyCode P1_UP    = KeyCode.W;
    private static readonly KeyCode P1_DOWN  = KeyCode.S;
    private static readonly KeyCode P1_LEFT  = KeyCode.A;
    private static readonly KeyCode P1_RIGHT = KeyCode.D;
    private static readonly KeyCode P1_JUMP  = KeyCode.Space;
    private static readonly KeyCode P1_DASH  = KeyCode.LeftShift;

    // Teclas Player 2
    private static readonly KeyCode P2_UP    = KeyCode.UpArrow;
    private static readonly KeyCode P2_DOWN  = KeyCode.DownArrow;
    private static readonly KeyCode P2_LEFT  = KeyCode.LeftArrow;
    private static readonly KeyCode P2_RIGHT = KeyCode.RightArrow;
    private static readonly KeyCode P2_JUMP  = KeyCode.RightShift;
    private static readonly KeyCode P2_DASH  = KeyCode.RightControl;

    void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _rb.constraints = RigidbodyConstraints.FreezeRotation;
        _rb.mass = 1f;
        _rb.drag = 2f;
    }

    public void Activate(bool on)
    {
        _active = on;
        if (!on) _rb.velocity = Vector3.zero;
    }

    void Update()
    {
        if (!_active) return;

        _dashTimer -= Time.deltaTime;
        ChecaChao();

        // Pulo
        bool jumpPressed = playerID == 1
            ? Input.GetKeyDown(P1_JUMP)
            : Input.GetKeyDown(P2_JUMP);

        if (jumpPressed && _grounded)
            _rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);

        // Dash
        bool dashPressed = playerID == 1
            ? Input.GetKeyDown(P1_DASH)
            : Input.GetKeyDown(P2_DASH);

        if (dashPressed && _dashTimer <= 0f)
        {
            Vector3 dir = GetInputDirection();
            if (dir == Vector3.zero) dir = transform.forward;
            _rb.AddForce(dir.normalized * dashForce, ForceMode.Impulse);
            _dashTimer = dashCooldown;
        }
    }

    void FixedUpdate()
    {
        if (!_active) return;

        Vector3 dir = GetInputDirection();
        Vector3 targetVel = dir * speed;
        Vector3 vel = _rb.velocity;

        // Mantém velocidade vertical (gravidade/pulo)
        _rb.velocity = new Vector3(targetVel.x, vel.y, targetVel.z);
    }

    Vector3 GetInputDirection()
    {
        float x = 0f, z = 0f;

        if (playerID == 1)
        {
            if (Input.GetKey(P1_RIGHT)) x += 1f;
            if (Input.GetKey(P1_LEFT))  x -= 1f;
            if (Input.GetKey(P1_UP))    z += 1f;
            if (Input.GetKey(P1_DOWN))  z -= 1f;
        }
        else
        {
            if (Input.GetKey(P2_RIGHT)) x += 1f;
            if (Input.GetKey(P2_LEFT))  x -= 1f;
            if (Input.GetKey(P2_UP))    z += 1f;
            if (Input.GetKey(P2_DOWN))  z -= 1f;
        }

        return new Vector3(x, 0f, z);
    }

    void ChecaChao()
    {
        _grounded = Physics.Raycast(transform.position, Vector3.down, 0.6f);
    }
}
