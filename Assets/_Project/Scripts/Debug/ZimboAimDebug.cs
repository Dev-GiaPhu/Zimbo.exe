
using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public sealed class ZimboAimDebug : MonoBehaviour
{
    [Header("References")]
    public Transform player;
    public Camera gameplayCamera;
    public Animator bodyAnimator;
    public ZimboPlayerMovement playerMovement;
    public WeaponVisualDirection weaponVisual;
    public SpriteRenderer weaponRenderer;

    [Header("Recording - Every Rendered Frame")]
    [Min(1f)]
    public float recordSeconds = 20f;

    public bool showOverlay = true;

    [Header("Optional Console Logging")]
    public bool logEveryFrameToConsole = false;
    public bool logDirectionChanges = true;

    private bool recording;
    private Coroutine recordingCoroutine;

    private float startTime;
    private int sampleCount;

    private string previousFacing = "";
    private string previousSpriteFacing = "";
    private float previousWeaponYaw;
    private bool hasPreviousYaw;

    private string latestReport = "";
    private string latestPath = "";

    private readonly StringBuilder report =
        new StringBuilder(1024 * 1024);

    private static readonly CultureInfo CI =
        CultureInfo.InvariantCulture;

    private readonly WaitForEndOfFrame endOfFrame =
        new WaitForEndOfFrame();

    private void Awake()
    {
        ResolveReferences();
    }

    private void ResolveReferences()
    {
        if (!playerMovement)
        {
            playerMovement =
                GetComponentInParent<ZimboPlayerMovement>();

            if (!playerMovement)
            {
                playerMovement =
                    GetComponentInChildren<ZimboPlayerMovement>(
                        true
                    );
            }
        }

        if (!player && playerMovement)
            player = playerMovement.transform;

        if (!gameplayCamera)
            gameplayCamera = Camera.main;

        if (!bodyAnimator && playerMovement)
            bodyAnimator = playerMovement.BodyAnimator;

        if (!weaponVisual)
        {
            weaponVisual =
                GetComponentInChildren<WeaponVisualDirection>(
                    true
                );

            if (!weaponVisual)
            {
                weaponVisual =
                    GetComponentInParent<WeaponVisualDirection>();
            }
        }

        if (!weaponRenderer && weaponVisual)
        {
            weaponRenderer =
                weaponVisual.GetComponent<SpriteRenderer>();
        }
    }

    private void Update()
    {
        if (Keyboard.current == null)
            return;

        if (Keyboard.current.f8Key.wasPressedThisFrame)
        {
            StartRecording();
        }

        if (Keyboard.current.f9Key.wasPressedThisFrame)
        {
            if (recording)
                FinishRecording();
            else
                CopyLastReport();
        }
    }

    [ContextMenu("Start Aim Recording")]
    public void StartRecording()
    {
        ResolveReferences();

        if (!playerMovement ||
            !weaponVisual ||
            !player ||
            !gameplayCamera ||
            Mouse.current == null)
        {
            Debug.LogError(
                "[ZimboAimDebug] Missing references.",
                this
            );

            return;
        }

        if (recording)
            FinishRecording();

        report.Clear();

        report.AppendLine(
            "ZIMBO.EXE - CONTINUOUS WEAPON AIM DEBUG"
        );

        report.AppendLine(
            "UTC=" + DateTime.UtcNow.ToString("o", CI)
        );

        report.AppendLine(
            "Unity=" + Application.unityVersion
        );

        report.AppendLine(
            "CameraEuler=" +
            Vec3(gameplayCamera.transform.eulerAngles)
        );

        report.AppendLine(
            "CameraPosition=" +
            Vec3(gameplayCamera.transform.position)
        );

        report.AppendLine(
            "Sampling=EVERY RENDERED FRAME"
        );

        report.AppendLine(
            "No fixed sampling interval or direction filtering"
        );

        report.AppendLine();

        report.AppendLine(string.Join(",", new string[]
        {
            "Frame",
            "Seconds",
            "DeltaTime",
            "MouseX",
            "MouseY",
            "MouseWorldX",
            "MouseWorldZ",
            "MouseAimAngle",
            "PlayerAimAngle",
            "AimInputDifference",
            "ExpectedFacing",
            "BodyFacing",
            "WeaponSpriteFacing",
            "BodyFacingChanged",
            "WeaponSpriteFacingChanged",
            "BodyWeaponSpriteMismatch",
            "BodyDesiredYaw",
            "BodyCurrentYaw",
            "WeaponCurrentYaw",
            "WeaponYawDelta",
            "ExpectedCompensationYaw",
            "CompensationError",
            "WorldAimDeviationFromSprite",
            "VisualLocalEuler",
            "VisualWorldEuler",
            "WeaponParentWorldEuler",
            "WeaponLocalEuler",
            "WeaponWorldEuler",
            "WeaponLocalQuaternion",
            "WeaponLocalPosition",
            "WeaponWorldPosition",
            "WeaponRightWorldXZ",
            "WeaponUpWorldXZ",
            "WeaponForwardWorldXZ",
            "RightAxisAimError",
            "UpAxisAimError",
            "ForwardAxisAimError",
            "WeaponBaseRotationX",
            "WeaponBaseRotationY",
            "BodySprite",
            "WeaponSprite",
            "BodyAnimation",
            "BodyAnimationTime",
            "WeaponName"
        }));

        recording = true;
        startTime = Time.unscaledTime;

        sampleCount = 0;
        previousFacing = "";
        previousSpriteFacing = "";
        previousWeaponYaw = 0f;
        hasPreviousYaw = false;

        recordingCoroutine = StartCoroutine(
            RecordEveryFrame()
        );

        Debug.Log(
            "[ZimboAimDebug] START. " +
            "Recording EVERY rendered frame. " +
            "Press F9 to save.",
            this
        );
    }

    private IEnumerator RecordEveryFrame()
    {
        while (recording)
        {
            // Cho tat ca Update, Animator va LateUpdate
            // hoan tat, sau do ghi frame hien tai.
            yield return endOfFrame;

            if (!recording)
                yield break;

            RecordFrame();

            if (Time.unscaledTime - startTime >= recordSeconds)
            {
                FinishRecording();
                yield break;
            }
        }
    }

    private void RecordFrame()
    {
        if (!playerMovement || !weaponVisual)
            return;

        Transform weaponTransform =
            weaponVisual.transform;

        Transform weaponParent =
            weaponTransform.parent;

        Transform visualTransform =
            bodyAnimator && bodyAnimator.transform.parent
                ? bodyAnimator.transform.parent
                : weaponParent;

        Vector2 mouse =
            Mouse.current.position.ReadValue();

        Vector3 mouseWorld = Vector3.zero;
        Vector3 mouseAim = Vector3.zero;

        Ray ray =
            gameplayCamera.ScreenPointToRay(mouse);

        Plane aimPlane = new Plane(
            Vector3.up,
            player.position
        );

        if (aimPlane.Raycast(ray, out float distance))
        {
            mouseWorld = ray.GetPoint(distance);

            mouseAim = mouseWorld - player.position;
            mouseAim.y = 0f;

            mouseAim = FlatNormalized(mouseAim);
        }

        Vector3 playerAim = FlatNormalized(
            playerMovement.AimDirectionWorldXZ
        );

        float mouseAngle = WorldAngle(mouseAim);
        float playerAngle = WorldAngle(playerAim);

        float aimDifference = SignedAngleXZ(
            mouseAim,
            playerAim
        );

        string facing = playerMovement.FacingDirection;

        string expectedFacing =
            GetDirectionFromAim(mouseAim);

        string weaponSprite = "None";
        string spriteFacing = "Unknown";

        if (weaponRenderer && weaponRenderer.sprite)
        {
            weaponSprite = weaponRenderer.sprite.name;
            spriteFacing =
                GetDirectionFromSpriteName(weaponSprite);
        }

        bool facingChanged =
            previousFacing.Length > 0 &&
            previousFacing != facing;

        bool spriteFacingChanged =
            previousSpriteFacing.Length > 0 &&
            previousSpriteFacing != spriteFacing;

        bool spriteMismatch =
            spriteFacing != "Unknown" &&
            facing != spriteFacing;

        float desiredYaw =
            playerMovement.DesiredYawRelativeToSprite;

        float bodyYaw =
            playerMovement.CurrentVisualYaw;

        float weaponYaw =
            weaponVisual.CurrentWeaponYaw;

        float weaponYawDelta = hasPreviousYaw
            ? Mathf.DeltaAngle(
                previousWeaponYaw,
                weaponYaw
            )
            : 0f;

        float expectedCompensation =
            Mathf.DeltaAngle(
                bodyYaw,
                desiredYaw
            );

        float compensationError =
            Mathf.DeltaAngle(
                expectedCompensation,
                weaponYaw
            );

        float spriteCenter =
            GetSpriteCenterAngle(facing);

        float deviation = Mathf.DeltaAngle(
            spriteCenter,
            playerAngle
        );

        Vector3 right =
            FlatNormalized(weaponTransform.right);

        Vector3 up =
            FlatNormalized(weaponTransform.up);

        Vector3 forward =
            FlatNormalized(weaponTransform.forward);

        float rightError = SignedAngleXZ(right, playerAim);
        float upError = SignedAngleXZ(up, playerAim);
        float forwardError = SignedAngleXZ(forward, playerAim);

        float rotationX = 0f;
        float rotationY = facing == "Up" ? 180f : 0f;

        switch (facing)
        {
            case "Up":
                rotationX = -75f;
                break;

            default:
                rotationX = 75f;
                break;
        }

        WeaponData equipped =
            weaponVisual.EquippedWeapon;

        if (equipped &&
            equipped.useCustomWeaponRotationX)
        {
            rotationX =
                equipped.GetWeaponRotationX(facing);
        }

        string weaponName =
            equipped ? equipped.name : "None";

        string bodySprite = "None";
        string bodyAnimation = "None";
        float bodyAnimationTime = 0f;

        if (bodyAnimator)
        {
            SpriteRenderer bodyRenderer =
                bodyAnimator.GetComponent<SpriteRenderer>();

            if (bodyRenderer && bodyRenderer.sprite)
                bodySprite = bodyRenderer.sprite.name;

            if (bodyAnimator.isActiveAndEnabled &&
                bodyAnimator.layerCount > 0)
            {
                AnimatorStateInfo state =
                    bodyAnimator.GetCurrentAnimatorStateInfo(0);

                bodyAnimationTime = state.normalizedTime;

                AnimatorClipInfo[] clips =
                    bodyAnimator.GetCurrentAnimatorClipInfo(0);

                if (clips.Length > 0 && clips[0].clip)
                    bodyAnimation = clips[0].clip.name;
            }
        }

        report.AppendLine(string.Join(",", new string[]
        {
            Time.frameCount.ToString(CI),
            F(Time.unscaledTime - startTime),
            F(Time.unscaledDeltaTime),
            F(mouse.x),
            F(mouse.y),
            F(mouseWorld.x),
            F(mouseWorld.z),
            F(mouseAngle),
            F(playerAngle),
            F(aimDifference),
            Csv(expectedFacing),
            Csv(facing),
            Csv(spriteFacing),
            facingChanged ? "1" : "0",
            spriteFacingChanged ? "1" : "0",
            spriteMismatch ? "1" : "0",
            F(desiredYaw),
            F(bodyYaw),
            F(weaponYaw),
            F(weaponYawDelta),
            F(expectedCompensation),
            F(compensationError),
            F(deviation),
            Csv(Vec3(visualTransform
                ? visualTransform.localEulerAngles
                : Vector3.zero)),
            Csv(Vec3(visualTransform
                ? visualTransform.eulerAngles
                : Vector3.zero)),
            Csv(Vec3(weaponParent
                ? weaponParent.eulerAngles
                : Vector3.zero)),
            Csv(Vec3(weaponTransform.localEulerAngles)),
            Csv(Vec3(weaponTransform.eulerAngles)),
            Csv(Quat(weaponTransform.localRotation)),
            Csv(Vec3(weaponTransform.localPosition)),
            Csv(Vec3(weaponTransform.position)),
            Csv(Vec3(right)),
            Csv(Vec3(up)),
            Csv(Vec3(forward)),
            F(rightError),
            F(upError),
            F(forwardError),
            F(rotationX),
            F(rotationY),
            Csv(bodySprite),
            Csv(weaponSprite),
            Csv(bodyAnimation),
            F(bodyAnimationTime),
            Csv(weaponName)
        }));

        if (logDirectionChanges &&
            (facingChanged || spriteMismatch))
        {
            Debug.Log(
                "[AimDebug] Frame=" + Time.frameCount +
                " | Face=" + facing +
                " | SpriteFace=" + spriteFacing +
                " | MouseAngle=" + F(mouseAngle) +
                " | BodyYaw=" + F(bodyYaw) +
                " | WeaponYaw=" + F(weaponYaw) +
                " | Error=" + F(compensationError),
                this
            );
        }

        if (logEveryFrameToConsole)
        {
            Debug.Log(
                "[AimDebug EVERY FRAME] " +
                "Frame=" + Time.frameCount +
                " | Mouse=" + F(mouseAngle) +
                " | Face=" + facing +
                " | BodyYaw=" + F(bodyYaw) +
                " | WeaponYaw=" + F(weaponYaw) +
                " | Error=" + F(compensationError),
                this
            );
        }

        previousFacing = facing;
        previousSpriteFacing = spriteFacing;
        previousWeaponYaw = weaponYaw;
        hasPreviousYaw = true;

        sampleCount++;
    }

    [ContextMenu("Finish And Save Aim Recording")]
    public void FinishRecording()
    {
        if (!recording)
            return;

        recording = false;

        if (recordingCoroutine != null)
        {
            StopCoroutine(recordingCoroutine);
            recordingCoroutine = null;
        }

        latestReport = report.ToString();

        try
        {
            string directory;

#if UNITY_EDITOR
            directory = Path.Combine(
                Application.dataPath,
                "_Project",
                "DebugLogs"
            );
#else
            directory = Application.persistentDataPath;
#endif

            Directory.CreateDirectory(directory);

            latestPath = Path.Combine(
                directory,
                "Zimbo_AimDebug_" +
                DateTime.Now.ToString("yyyyMMdd_HHmmss") +
                ".csv"
            );

            File.WriteAllText(
                latestPath,
                latestReport,
                new UTF8Encoding(false)
            );

            GUIUtility.systemCopyBuffer = latestReport;

            Debug.Log(
                "[ZimboAimDebug] SAVED " +
                sampleCount +
                " FRAMES (every rendered frame).\n" +
                "File: " + latestPath +
                "\nReport copied to clipboard.",
                this
            );
        }
        catch (Exception exception)
        {
            Debug.LogError(
                "[ZimboAimDebug] Save failed: " +
                exception,
                this
            );
        }
    }

    [ContextMenu("Copy Last Aim Report")]
    public void CopyLastReport()
    {
        if (string.IsNullOrEmpty(latestReport))
        {
            Debug.LogWarning(
                "[ZimboAimDebug] No report yet.",
                this
            );

            return;
        }

        GUIUtility.systemCopyBuffer = latestReport;

        Debug.Log(
            "[ZimboAimDebug] Report copied.",
            this
        );
    }

    private void OnDisable()
    {
        if (recording)
            FinishRecording();
    }

    private void OnGUI()
    {
        if (!ZimboDebugOverlay.Visible)
            return;

        if (!showOverlay ||
            !Application.isPlaying ||
            !playerMovement ||
            !weaponVisual)
            return;

        string facing = playerMovement.FacingDirection;

        string spriteName =
            weaponRenderer && weaponRenderer.sprite
                ? weaponRenderer.sprite.name
                : "None";

        float aimAngle = WorldAngle(
            playerMovement.AimDirectionWorldXZ
        );

        float bodyYaw =
            playerMovement.CurrentVisualYaw;

        float weaponYaw =
            weaponVisual.CurrentWeaponYaw;

        float expectedYaw = Mathf.DeltaAngle(
            bodyYaw,
            playerMovement.DesiredYawRelativeToSprite
        );

        float error = Mathf.DeltaAngle(
            expectedYaw,
            weaponYaw
        );

        string status = recording
            ? "RECORDING EVERY FRAME (" +
              sampleCount + " frames)"
            : "F8 = Record | F9 = Save / Copy";

        string display =
            "ZIMBO AIM DEBUG\n" +
            status + "\n" +
            "Direction: " + facing + "\n" +
            "Aim Angle: " + F(aimAngle) + "\n" +
            "Body Yaw: " + F(bodyYaw) + "\n" +
            "Weapon Yaw: " + F(weaponYaw) + "\n" +
            "Compensation Error: " + F(error) + "\n" +
            "Sprite: " + spriteName;

        GUI.Box(
            new Rect(10, 10, 470, 177),
            display
        );
    }

    private static string GetDirectionFromAim(Vector3 aim)
    {
        if (Mathf.Abs(aim.x) > Mathf.Abs(aim.z))
            return aim.x >= 0f ? "Right" : "Left";

        return aim.z >= 0f ? "Up" : "Down";
    }

    private static string GetDirectionFromSpriteName(
        string spriteName)
    {
        string name = spriteName.ToLowerInvariant();

        if (name.Contains("_side-left_"))
            return "Left";

        if (name.Contains("_side_"))
            return "Right";

        if (name.Contains("_up_"))
            return "Up";

        if (name.Contains("_down_"))
            return "Down";

        return "Unknown";
    }

    private static float GetSpriteCenterAngle(
        string direction)
    {
        switch (direction)
        {
            case "Right": return 0f;
            case "Up": return 90f;
            case "Left": return 180f;
            default: return -90f;
        }
    }

    private static Vector3 FlatNormalized(Vector3 value)
    {
        value.y = 0f;

        return value.sqrMagnitude > 0.000001f
            ? value.normalized
            : Vector3.zero;
    }

    private static float WorldAngle(Vector3 value)
    {
        if (value.sqrMagnitude < 0.000001f)
            return 0f;

        return Mathf.Atan2(
            value.z,
            value.x
        ) * Mathf.Rad2Deg;
    }

    private static float SignedAngleXZ(
        Vector3 from,
        Vector3 to)
    {
        from = FlatNormalized(from);
        to = FlatNormalized(to);

        if (from == Vector3.zero || to == Vector3.zero)
            return 0f;

        return Vector3.SignedAngle(
            from,
            to,
            Vector3.up
        );
    }

    private static string F(float value)
    {
        return value.ToString("F4", CI);
    }

    private static string Vec3(Vector3 value)
    {
        return F(value.x) + ";" +
               F(value.y) + ";" +
               F(value.z);
    }

    private static string Quat(Quaternion value)
    {
        return F(value.x) + ";" +
               F(value.y) + ";" +
               F(value.z) + ";" +
               F(value.w);
    }

    private static string Csv(string value)
    {
        return "\"" +
            (value ?? "").Replace("\"", "\"\"") +
            "\"";
    }
}
