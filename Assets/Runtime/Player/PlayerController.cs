using System;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float rotationSpeed = 12f;
    
    private CharacterController controller;
    private HealthComponent health;
    private float fallSpeed;

    public float SpeedMultiplier { get; set; } = 1f;

    public void ResetFallSpeed() => fallSpeed = 0f;
    
    [SerializeField] private PlayerInputHandler inputHandler;
    [SerializeField] private CameraController cameraController;

    public bool CanMove { get; set; } = true;
    
    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        health = GetComponent<HealthComponent>();
        
        if (inputHandler == null)
        {
            Debug.LogError("PlayerInputHandler is not assigned", this);
        }
    }
    
    private void OnEnable()
    {
        if (health != null)
            health.OnDeath += HandleDeath;
    }

    private void OnDisable()
    {
        if (health != null)
            health.OnDeath -= HandleDeath;
    }

    private void HandleDeath()
    {
        CanMove = false;
    }
    
    private void Update()
    {
        if (!CanMove)
            return;
        
        if (inputHandler == null || cameraController == null || cameraController.Pivot == null)
            return;
        
        Vector2 moveInput = inputHandler.Move;
        
        Transform cameraPivot = cameraController.Pivot;
        
        Vector3 forward = cameraPivot.forward;
        Vector3 right = cameraPivot.right;
        
        forward.y = 0f;
        right.y = 0f;
        
        forward.Normalize();
        right.Normalize();
        
        Vector3 direction =
            forward * moveInput.y + right * moveInput.x;

        if (direction.sqrMagnitude > 0.01f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction);
            
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }
        
        fallSpeed = controller.isGrounded ? -2f : Mathf.Max(-35f, fallSpeed + Physics.gravity.y * Time.deltaTime);
        Vector3 velocity = Vector3.ClampMagnitude(direction, 1f) * (moveSpeed * SpeedMultiplier);
        velocity.y = fallSpeed;
        controller.Move(velocity * Time.deltaTime);
    }
}