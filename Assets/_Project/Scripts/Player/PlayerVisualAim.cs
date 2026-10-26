
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerVisualAim : MonoBehaviour
{
    public Transform player;
    public Camera gameplayCamera;

    [Range(0f, 30f)]
    public float maxRotation = 15f;
    public float smoothSpeed = 12f;
    public bool invertRotation = false;

    private Quaternion initialRotation;

    void Awake()
    {
        initialRotation = transform.localRotation;

        if (!gameplayCamera)
            gameplayCamera = Camera.main;
    }

    void LateUpdate()
    {
        if (!player || !gameplayCamera || Mouse.current == null)
            return;

        Vector2 mouse = Mouse.current.position.ReadValue();
        Vector3 screen = gameplayCamera.WorldToScreenPoint(player.position);
        Vector2 aim = mouse - new Vector2(screen.x, screen.y);

        if (aim.sqrMagnitude < 1f)
            return;

        float angle = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;

        // Hướng cơ sở gần nhất: Right, Up, Left, Down
        float baseAngle = Mathf.Round(angle / 90f) * 90f;
        float difference = Mathf.DeltaAngle(baseAngle, angle);

        // Giảm xoay khi gần ranh giới chuyển sprite
        float fade = Mathf.Clamp01(
            (45f - Mathf.Abs(difference)) / 15f
        );

        float yaw = -difference / 45f * maxRotation * fade;

        if (invertRotation)
            yaw = -yaw;

        Quaternion target = initialRotation *
            Quaternion.Euler(0f, yaw, 0f);

        transform.localRotation = Quaternion.Slerp(
            transform.localRotation,
            target,
            1f - Mathf.Exp(-smoothSpeed * Time.deltaTime)
        );
    }
}
