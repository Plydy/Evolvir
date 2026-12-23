using System;
using UnityEngine;

public class CameraRotation : MonoBehaviour
{
    [Header("Rotation Settings")]
    [SerializeField] private float rotationSpeed = 180f;
    [SerializeField] private PlayerInputHandler inputHandler;
    
    private CameraController cameraController;

    private float currentYaw;

    private void Awake()
    {
        cameraController = GetComponent<CameraController>();
        if (cameraController != null && cameraController.Pivot != null)
            currentYaw = cameraController.Pivot.eulerAngles.y;
    }

    private void Update()
    {
        if (cameraController == null ||
            cameraController.Pivot == null ||
            inputHandler == null)
            return;
        
        float yaw = inputHandler.ConsumeTouchYaw();
        if (inputHandler.CameraRotate)
            yaw += inputHandler.Look.x * rotationSpeed * Time.deltaTime;
        if (Time.timeScale == 0f || Mathf.Approximately(yaw, 0f))
            return;

        currentYaw += yaw;

        cameraController.Pivot.rotation =
            Quaternion.Euler(0f, currentYaw, 0f);
    }
}
