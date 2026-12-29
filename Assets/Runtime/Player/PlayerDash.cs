using System;
using System.Collections;
using UnityEngine;

public class PlayerDash : MonoBehaviour
{
    [Header("Dash Settings")]
    [SerializeField, Min(0.5f)] private float dashDistance = 4f;
    [SerializeField, Min(1f)] private float dashSpeed = 20f;
    [SerializeField, Min(0f)] private float dashCooldown = 1f;

    [Header("References")]
    [SerializeField] private PlayerInputHandler inputHandler;
    [SerializeField] private CameraController cameraController;

    private CharacterController controller;
    private PlayerController playerController;
    private HealthComponent health;
    private Evolvir.PlayerStamina stamina;

    public bool IsDashing => isDashing;
    public bool Ready => canDash && !isDashing;

    public void BindStamina(Evolvir.PlayerStamina source) => stamina = source;
    
    private bool isDashing;
    private bool canDash = true;

    public bool AbilityUnlocked { get; set; } = true;

    public void ResetAfterRestore()
    {
        StopAllCoroutines();
        isDashing = false;
        canDash = true;
        playerController.CanMove = true;
    }

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        playerController = GetComponent<PlayerController>();
        health = GetComponent<HealthComponent>();
        stamina = GetComponent<Evolvir.PlayerStamina>();
        canDash = true;
        
        if (inputHandler == null)
            Debug.LogError("PlayerInputHandler is not assigned!", this);
        
        if (cameraController == null)
            Debug.LogError("PlayerCameraController is not assigned!", this);
    }

    private void OnEnable()
    {
        if (inputHandler != null)
            inputHandler.OnDash += Dash;

        health.OnDeath += HandleDeath;
    }

    private void OnDisable()
    {
        if (inputHandler != null)
            inputHandler.OnDash -= Dash;

        health.OnDeath -= HandleDeath;
    }

    private void Dash()
    {
        if (health.IsDead || !AbilityUnlocked || Time.timeScale == 0f || cameraController == null || cameraController.Pivot == null)
            return;
        
        if (!Ready || (stamina != null && !stamina.TryDash()))
            return;
        
        StartCoroutine(DashRoutine());
    }

    private IEnumerator DashRoutine()
    {
        isDashing = true;
        canDash = false;
        
        playerController.CanMove = false;

        Transform pivot = cameraController.Pivot;
        Vector2 move = inputHandler.Move;
        Vector3 direction = move.sqrMagnitude >= 0.04f ? pivot.forward * move.y + pivot.right * move.x : transform.forward;
        Vector3 dashDirection = Vector3.ProjectOnPlane(direction, Vector3.up).normalized;
        transform.rotation = Quaternion.LookRotation(dashDirection);

        float dashDuration = dashDistance / dashSpeed;
        
        float elapsedTime = 0f;

        while (elapsedTime < dashDuration)
        {
            float step = Mathf.Min(dashDuration - elapsedTime, Time.deltaTime);
            controller.Move(dashDirection * (dashSpeed * step));
            elapsedTime += step;

            yield return null;
        }
        
        if (!health.IsDead)
            playerController.CanMove = true;
        
        isDashing = false;
        
        yield return new WaitForSeconds(dashCooldown);
        
        canDash = true;
    }
    
    private void HandleDeath()
    {
        StopAllCoroutines();
        isDashing = false;
        canDash = false;
        playerController.CanMove = false;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        
        Gizmos.DrawLine(
            transform.position,
            transform.position + transform.forward * dashDistance);
    }
}
