using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInputHandler : MonoBehaviour
{
    // Detect the running player, not the editor's selected build target.
    public static bool TouchOnly => Application.platform == RuntimePlatform.Android;

    private Vector2 desktopMove;
    private Vector2 touchMove;
    private float touchYaw;
    private bool touchSprint;
    private bool desktopSprint;

    public bool Sprint => desktopSprint || touchSprint;

    public Vector2 Move => touchMove.sqrMagnitude > 0f ? touchMove : desktopMove;
    public Vector2 Look { get; private set; }
    public float Zoom { get; private set; }
    
    public bool CameraRotate { get; private set; }
    public event System.Action OnDash;

    private PlayerInputActions input;
    
    private void Awake()
    {
        if (TouchOnly)
            return;

        input = new PlayerInputActions();
        
        BindInputActions();
    }

    private void BindInputActions()
    {
        BindMovement();
        BindLook();
        BindCamera();
        BindDash();
        input.Player.Sprint.performed += _ => desktopSprint = true;
        input.Player.Sprint.canceled += _ => desktopSprint = false;
        BindZoom();
    }

    private void BindMovement()
    {
        input.Player.Move.performed += ctx => desktopMove = ctx.ReadValue<Vector2>();
        input.Player.Move.canceled += _ => desktopMove = Vector2.zero;
    }

    private void BindLook()
    {
        input.Player.Look.performed += ctx => Look = ctx.ReadValue<Vector2>();
        input.Player.Look.canceled += _ => Look = Vector2.zero;
    }

    private void BindCamera()
    {
        input.Player.CameraRotate.performed += _ => CameraRotate = true;
        input.Player.CameraRotate.canceled += _ => CameraRotate = false;
    }

    private void BindZoom()
    {
        input.Player.Zoom.performed += ctx =>
        {
            Zoom = ctx.ReadValue<float>();
        };
        
        input.Player.Zoom.canceled += _ =>
        {
            Zoom = 0f;
        };
    }

    private void BindDash()
    {
        input.Player.Dash.performed += _ =>
        {
            OnDash?.Invoke();
        };
    }

    public void SetTouchMove(Vector2 value) => touchMove = Vector2.ClampMagnitude(value, 1f);

    public void SetTouchSprint(bool value) => touchSprint = value;

    public void AddTouchYaw(float value) => touchYaw += value;

    public float ConsumeTouchYaw()
    {
        float value = touchYaw;
        touchYaw = 0f;
        return value;
    }

    public void RequestDash()
    {
        if (isActiveAndEnabled && Time.timeScale > 0f)
            OnDash?.Invoke();
    }

    private void OnDestroy() => input?.Dispose();

    private void OnEnable()
    {
        input?.Enable();
    }

    private void OnDisable()
    {
        input?.Disable();
        touchSprint = false;
        desktopSprint = false;
        touchMove = Vector2.zero;
        touchYaw = 0f;
    }
}
