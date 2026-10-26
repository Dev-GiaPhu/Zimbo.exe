
using System;
using System.Text;
using System.Reflection;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;

public class ZimboAimDebug : MonoBehaviour
{
    [Header("References")]
    public Transform player;
    public Transform visual;
    public Camera gameplayCamera;
    public Animator bodyAnimator;

    [Header("Recording")]
    public float duration = 8f;
    public float samplesPerSecond = 20f;

    private bool recording;
    private float startTime;
    private float nextSampleTime;

    private Quaternion baseRotation;
    private StringBuilder report = new StringBuilder();

    private float previousAimAngle;
    private float previousYaw;
    private string previousDirection;

    private bool firstSample;

    private Component movementScript;
    private Type movementType;

    private const BindingFlags FLAGS =
        BindingFlags.Instance |
        BindingFlags.NonPublic |
        BindingFlags.Public;

    void Awake()
    {
        if (!visual)
            visual = transform;

        if (!player)
            player = transform.root;

        if (!gameplayCamera)
            gameplayCamera = Camera.main;

        if (!bodyAnimator)
            bodyAnimator = GetComponentInChildren<Animator>(true);  

        baseRotation = visual.localRotation;

        if (player)
        {
            movementScript =
                player.GetComponent("ZimboPlayerMovement");

            if (movementScript)
                movementType = movementScript.GetType();
        }
    }

    void Update()
    {
        if (Keyboard.current == null)
            return;

        if (Keyboard.current.f8Key.wasPressedThisFrame)
            BeginRecording();

        if (Keyboard.current.f9Key.wasPressedThisFrame)
            CopyReport();
    }

    void LateUpdate()
    {
        if (!recording)
            return;

        float elapsed = Time.unscaledTime - startTime;

        if (elapsed >= duration)
        {
            recording = false;

            Debug.Log(
                "[AIM DEBUG] Hoan tat. Nhan F9 de copy."
            );

            return;
        }

        if (Time.unscaledTime < nextSampleTime)
            return;

        nextSampleTime =
            Time.unscaledTime +
            1f / Mathf.Max(samplesPerSecond, 1f);

        Capture(elapsed);
    }

    void BeginRecording()
    {
        report.Clear();

        recording = true;
        firstSample = true;

        startTime = Time.unscaledTime;
        nextSampleTime = startTime;

        // Lấy lại góc cơ sở mỗi lần ghi
        if (visual)
        {
            float internalYaw =
                ReadFloat("currentVisualYaw", float.NaN);

            if (!float.IsNaN(internalYaw))
            {
                baseRotation =
                    visual.localRotation *
                    Quaternion.Inverse(
                        Quaternion.Euler(0f, internalYaw, 0f)
                    );
            }
        }

        report.AppendLine("ZIMBO.EXE - AIM DEBUG V2");
        report.AppendLine(
            "UTC=" + DateTime.UtcNow.ToString("O")
        );

        report.AppendLine(
            "Unity=" + Application.unityVersion
        );

        if (gameplayCamera)
        {
            report.AppendLine(
                "CameraEuler=" +
                gameplayCamera.transform.eulerAngles
            );

            report.AppendLine(
                "Perspective=" +
                !gameplayCamera.orthographic
            );
        }

        report.AppendLine(
            "VisualBaseEuler=" +
            baseRotation.eulerAngles
        );

        report.AppendLine(
            "MaxVisualYaw=" +
            ReadFloat("maxVisualYaw", 8f)
        );

        report.AppendLine(
            "InvertYaw=" +
            ReadBool("invertVisualYaw", false)
        );

        report.AppendLine(
            "TurnSmoothness=" +
            ReadFloat("turnSmoothness", 12f)
        );

        report.AppendLine();

        report.AppendLine(
            "time,screenAngle,worldAngle," +
            "aimStep,expectedDirection,actualDirection," +
            "directionChanged,deltaFromSprite," +
            "expectedTargetYaw,actualYaw,yawStep," +
            "internalYaw,internalDirection," +
            "visualEulerX,visualEulerY,visualEulerZ," +
            "animState,transition"
        );

        Debug.Log(
            "[AIM DEBUG] Dang ghi. " +
            "Re chuot mot vong quanh Player."
        );
    }

    void Capture(float elapsed)
    {
        if (!player ||
            !visual ||
            !gameplayCamera ||
            Mouse.current == null)
        {
            return;
        }

        Vector2 mouse =
            Mouse.current.position.ReadValue();

        Vector3 playerScreen =
            gameplayCamera.WorldToScreenPoint(
                player.position
            );

        Vector2 screenOffset =
            mouse -
            new Vector2(
                playerScreen.x,
                playerScreen.y
            );

        float screenAngle =
            Mathf.Atan2(
                screenOffset.y,
                screenOffset.x
            ) * Mathf.Rad2Deg;

        Ray ray =
            gameplayCamera.ScreenPointToRay(mouse);

        Plane ground = new Plane(
            Vector3.up,
            player.position
        );

        if (!ground.Raycast(ray, out float distance))
            return;

        Vector3 hit = ray.GetPoint(distance);

        Vector2 aim = new Vector2(
            hit.x - player.position.x,
            hit.z - player.position.z
        );

        if (aim.sqrMagnitude < 0.0001f)
            return;

        float worldAngle =
            Mathf.Atan2(
                aim.y,
                aim.x
            ) * Mathf.Rad2Deg;

        string expectedDirection =
            GetDirection(aim);

        string actualDirection =
            GetAnimatorDirection();

        string animationName =
            GetAnimatorStateName();

        bool directionChanged =
            !firstSample &&
            actualDirection != previousDirection;

        float baseAngle = actualDirection switch
        {
            "Right" => 0f,
            "Up" => 90f,
            "Left" => 180f,
            "Down" => -90f,
            _ => 0f
        };

        float delta =
            Mathf.DeltaAngle(
                baseAngle,
                worldAngle
            );

        float maxYaw =
            ReadFloat("maxVisualYaw", 8f);

        bool invert =
            ReadBool("invertVisualYaw", false);

        float expectedYaw =
            -delta / 45f * maxYaw;

        if (invert)
            expectedYaw = -expectedYaw;

        Quaternion localDifference =
            Quaternion.Inverse(baseRotation) *
            visual.localRotation;

        float actualYaw =
            Mathf.DeltaAngle(
                0f,
                localDifference.eulerAngles.y
            );

        float aimStep = firstSample
            ? 0f
            : Mathf.DeltaAngle(
                previousAimAngle,
                worldAngle
            );

        float yawStep = firstSample
            ? 0f
            : Mathf.DeltaAngle(
                previousYaw,
                actualYaw
            );

        float internalYaw =
            ReadFloat(
                "currentVisualYaw",
                float.NaN
            );

        string internalDirection =
            ReadString(
                "lastDirection",
                "N/A"
            );

        Vector3 euler =
            visual.localEulerAngles;

        bool transitioning =
            bodyAnimator &&
            bodyAnimator.IsInTransition(0);

        string line = string.Join(
            ",",
            new string[]
            {
                F(elapsed),
                F(screenAngle),
                F(worldAngle),
                F(aimStep),
                expectedDirection,
                actualDirection,
                directionChanged ? "YES" : "NO",
                F(delta),
                F(expectedYaw),
                F(actualYaw),
                F(yawStep),
                F(internalYaw),
                internalDirection,
                F(euler.x),
                F(euler.y),
                F(euler.z),
                animationName,
                transitioning ? "YES" : "NO"
            }
        );

        report.AppendLine(line);

        if (directionChanged)
        {
            Debug.Log(
                "[AIM DEBUG] Sprite changed: " +
                previousDirection +
                " -> " +
                actualDirection +
                " | MouseAngle=" +
                F(worldAngle) +
                " | VisualYaw=" +
                F(actualYaw)
            );
        }

        previousAimAngle = worldAngle;
        previousYaw = actualYaw;
        previousDirection = actualDirection;

        firstSample = false;
    }

    string GetDirection(Vector2 aim)
    {
        if (Mathf.Abs(aim.x) > Mathf.Abs(aim.y))
            return aim.x > 0f ? "Right" : "Left";

        return aim.y > 0f ? "Up" : "Down";
    }

    string GetAnimatorDirection()
    {
        if (!bodyAnimator)
            return "Unknown";

        var state =
            bodyAnimator.GetCurrentAnimatorStateInfo(0);

        if (
            state.IsName("Idle_Up") ||
            state.IsName("Run_Up")
        )
            return "Up";

        if (
            state.IsName("Idle_Down") ||
            state.IsName("Run_Down")
        )
            return "Down";

        if (
            state.IsName("Idle_Left") ||
            state.IsName("Run_Left")
        )
            return "Left";

        if (
            state.IsName("Idle_Right") ||
            state.IsName("Run_Right")
        )
            return "Right";

        return "Unknown";
    }

    string GetAnimatorStateName()
    {
        if (!bodyAnimator)
            return "None";

        var clips =
            bodyAnimator.GetCurrentAnimatorClipInfo(0);

        if (clips.Length > 0 && clips[0].clip)
            return clips[0].clip.name;

        return "Unknown";
    }

    object ReadField(string fieldName)
    {
        if (movementType == null || movementScript == null)
            return null;

        FieldInfo field =
            movementType.GetField(
                fieldName,
                FLAGS
            );

        return field != null
            ? field.GetValue(movementScript)
            : null;
    }

    float ReadFloat(string name, float fallback)
    {
        object value = ReadField(name);

        return value is float f
            ? f
            : fallback;
    }

    bool ReadBool(string name, bool fallback)
    {
        object value = ReadField(name);

        return value is bool b
            ? b
            : fallback;
    }

    string ReadString(string name, string fallback)
    {
        return ReadField(name) as string ?? fallback;
    }

    string F(float value)
    {
        return value.ToString(
            "F3",
            CultureInfo.InvariantCulture
        );
    }

    void CopyReport()
    {
        recording = false;

        if (report.Length == 0)
        {
            Debug.LogWarning(
                "[AIM DEBUG] Chua co du lieu. " +
                "Nhan F8 truoc."
            );
            return;
        }

        GUIUtility.systemCopyBuffer =
            report.ToString();

        Debug.Log(
            "[AIM DEBUG] Da copy bao cao. " +
            "Dan Ctrl+V vao ChatGPT."
        );
    }
}
