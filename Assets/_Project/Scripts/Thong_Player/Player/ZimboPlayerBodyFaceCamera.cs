
using UnityEngine;

[DisallowMultipleComponent]
[DefaultExecutionOrder(1200)]
public class ZimboPlayerBodyFaceCamera : MonoBehaviour
{
    [Header("1. Tham chiếu")]

    [Tooltip(
        "Camera dùng để hiển thị Body 2.5D.\n" +
        "Để trống sẽ tự sử dụng Camera.main."
    )]
    [SerializeField]
    private Camera gameplayCamera;

    [Tooltip(
        "Script điều khiển Player và hướng ngắm chuột.\n" +
        "Để trống sẽ tự tìm trên object cha."
    )]
    [SerializeField]
    private ZimboPlayerMovement playerMovement;

    [Header("2. Face Camera")]

    [Tooltip(
        "Bật để Body hướng về Camera.\n" +
        "Không xoay Weapon, MuzzlePoint hay Player."
    )]
    [SerializeField]
    private bool faceCamera = true;

    [Tooltip(
        "Giữ góc xoay Y theo hướng ngắm chuột.\n" +
        "Góc được lấy từ ZimboPlayerMovement."
    )]
    [SerializeField]
    private bool usePlayerAimYaw = true;

    [Header("3. Giới hạn góc nghiêng Camera - Trục X")]

    [Tooltip(
        "Góc nghiêng X thấp nhất của Body " +
        "khi hướng theo Camera.\n" +
        "Không ảnh hưởng góc xoay Y theo chuột."
    )]
    [Range(-90f, 90f)]
    [SerializeField]
    private float minCameraPitchX = -90f;

    [Tooltip(
        "Góc nghiêng X cao nhất của Body " +
        "khi hướng theo Camera.\n" +
        "Ví dụ: 20 độ sẽ giới hạn độ nghiêng " +
        "của Body ở mức 20 độ."
    )]
    [Range(-90f, 90f)]
    [SerializeField]
    private float maxCameraPitchX = 90f;

    [Header("4. Smooth Body")]

    [Tooltip(
        "Bật để Body xoay chậm hơn Weapon.\n" +
        "Weapon vẫn bám chuột tức thì."
    )]
    [SerializeField]
    private bool smoothBodyRotation = true;

    [Tooltip(
        "Thời gian làm mượt góc Y của Body.\n" +
        "0.08: phản hồi nhanh.\n" +
        "0.12: cân bằng.\n" +
        "0.20: độ trễ rõ hơn."
    )]
    [Range(0.02f, 0.4f)]
    [SerializeField]
    private float bodySmoothTime = 0.12f;

    private Quaternion initialLocalRotation;

    private float currentBodyYaw;
    private float yawVelocity;

    private bool rotationCaptured;
    private bool yawInitialized;

    private void Awake()
    {
        initialLocalRotation = transform.localRotation;
        rotationCaptured = true;

        FindReferences();
    }

    private void OnEnable()
    {
        yawInitialized = false;
        yawVelocity = 0f;
    }

    private void FindReferences()
    {
        if (!gameplayCamera)
        {
            gameplayCamera = Camera.main;
        }

        if (!playerMovement)
        {
            playerMovement =
                GetComponentInParent<ZimboPlayerMovement>();
        }
    }

    private void LateUpdate()
    {
        if (!faceCamera)
        {
            transform.localRotation =
                initialLocalRotation;

            yawInitialized = false;
            yawVelocity = 0f;
            return;
        }

        FindReferences();

        if (!gameplayCamera)
            return;

        float targetYaw = 0f;

        if (usePlayerAimYaw && playerMovement)
        {
            targetYaw =
                playerMovement.CurrentVisualYaw;
        }

        if (!yawInitialized)
        {
            currentBodyYaw = targetYaw;
            yawVelocity = 0f;
            yawInitialized = true;
        }
        else if (smoothBodyRotation)
        {
            currentBodyYaw =
                Mathf.SmoothDampAngle(
                    currentBodyYaw,
                    targetYaw,
                    ref yawVelocity,
                    Mathf.Max(
                        0.02f,
                        bodySmoothTime
                    ),
                    Mathf.Infinity,
                    Time.deltaTime
                );
        }
        else
        {
            currentBodyYaw = targetYaw;
            yawVelocity = 0f;
        }

        // Giới hạn duy nhất góc nghiêng X
        // của phần Face Camera.
        Quaternion cameraRotation =
            GetLimitedCameraRotation();

        // Góc Y theo chuột vẫn giữ nguyên logic.
        Quaternion bodyYaw =
            Quaternion.Euler(
                0f,
                currentBodyYaw,
                0f
            );

        // Chỉ xoay Body.
        // Weapon và Visual không bị chỉnh.
        transform.rotation =
            cameraRotation *
            bodyYaw *
            initialLocalRotation;
    }

    private Quaternion GetLimitedCameraRotation()
    {
        Quaternion originalRotation =
            gameplayCamera.transform.rotation;

        // Chuyển góc X từ 0..360 về -180..180.
        float cameraPitchX =
            Mathf.DeltaAngle(
                0f,
                gameplayCamera.transform.eulerAngles.x
            );

        float minimum =
            Mathf.Min(
                minCameraPitchX,
                maxCameraPitchX
            );

        float maximum =
            Mathf.Max(
                minCameraPitchX,
                maxCameraPitchX
            );

        float limitedPitchX =
            Mathf.Clamp(
                cameraPitchX,
                minimum,
                maximum
            );

        // Chỉ điều chỉnh pitch quanh trục X
        // trong không gian local của Camera.
        //
        // Không giới hạn hoặc thay đổi riêng
        // yaw Y và roll Z của Camera.
        float pitchDifference =
            limitedPitchX - cameraPitchX;

        return originalRotation *
            Quaternion.AngleAxis(
                pitchDifference,
                Vector3.right
            );
    }

    private void OnDisable()
    {
        if (rotationCaptured)
        {
            transform.localRotation =
                initialLocalRotation;
        }

        yawInitialized = false;
        yawVelocity = 0f;
    }
}
