
using UnityEngine;

/// <summary>
/// Hình ảnh viên đạn chỉ chạy phía Client.
///
/// Không có va chạm, không gây damage, không phát
/// gameplay event. Server là nơi duy nhất tạo ZimboProjectile
/// thật và kiểm tra hit.
/// </summary>
[DisallowMultipleComponent]
public sealed class ZimboOnlineCosmeticProjectile : MonoBehaviour
{
    private Transform visualRoot;
    private Quaternion initialLocalRotation;
    private Camera gameplayCamera;
    private Vector3 direction;
    private float speed;
    private float remainingRange;
    private bool initialized;
    private bool visualCaptured;

    /// <summary>
    /// Khởi tạo đường bay chỉ dành cho hiển thị.
    /// Các tham số đến từ sự kiện bắn do Server phát.
    /// </summary>
    public void Initialize(Vector3 travelDirection, float travelSpeed, float range)
    {
        direction = travelDirection;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.000001f)
        {
            ZimboObjectPool.Release(gameObject);
            return;
        }

        direction.Normalize();
        speed = Mathf.Max(0.1f, travelSpeed);
        remainingRange = Mathf.Max(0.1f, range);

        // Chỉ chụp góc gốc lần đầu: khi tái dùng từ pool, visualRoot
        // đã bị billboard xoay nên không được chụp lại.
        if (!visualCaptured)
        {
            SpriteRenderer renderer = GetComponentInChildren<SpriteRenderer>(true);
            visualRoot = renderer ? renderer.transform : null;
            initialLocalRotation = visualRoot
                ? visualRoot.localRotation : Quaternion.identity;
            visualCaptured = true;
        }

        gameplayCamera = Camera.main;
        initialized = true;
        UpdateBillboard();
    }

    private void Update()
    {
        if (!initialized)
            return;

        float step = Mathf.Min(
            speed * Time.deltaTime, remainingRange);

        if (step > 0f)
        {
            transform.position += direction * step;
            remainingRange -= step;
        }

        if (remainingRange <= 0.0001f)
            ZimboObjectPool.Release(gameObject);
    }

    private void LateUpdate()
    {
        if (initialized)
            UpdateBillboard();
    }

    private void UpdateBillboard()
    {
        if (!visualRoot)
            return;

        if (!gameplayCamera)
            gameplayCamera = Camera.main;

        if (!gameplayCamera)
            return;

        float x = Vector3.Dot(
            direction, gameplayCamera.transform.right);
        float y = Vector3.Dot(
            direction, gameplayCamera.transform.up);

        float screenAngle = Mathf.Atan2(y, x) * Mathf.Rad2Deg;

        visualRoot.rotation = gameplayCamera.transform.rotation *
            Quaternion.Euler(0f, 0f, screenAngle) *
            initialLocalRotation;
    }
}
