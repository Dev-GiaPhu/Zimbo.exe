
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HUD HP: Slider trượt mượt, rung tịnh tiến khi mất HP,
/// nháy sáng khi damage, và vệt sáng quét khi hồi HP.
/// Tất cả màu sắc và độ mạnh chỉnh được trong Inspector.
/// Không sửa ZimboPlayerHealth hoặc Sprite nguồn.
/// </summary>
[DisallowMultipleComponent]
public class ZimboPlayerHealthHUD : MonoBehaviour
{
    [Header("1. Tham chiếu UI")]

    [Tooltip("ZimboPlayerHealth trên Player. Bỏ trống để tự tìm.")]
    [SerializeField] private ZimboPlayerHealth playerHealth;

    [Tooltip("Component Slider của thanh máu, không phải Image Fill.")]
    [SerializeField] private Slider healthSlider;

    [Tooltip("TextMeshProUGUI hiển thị HP hiện tại / HP tối đa.")]
    [SerializeField] private TextMeshProUGUI healthNumbers;

    [Tooltip("Image Fill của Slider. Tự lấy từ Slider.fillRect nếu trống.")]
    [SerializeField] private Image healthFillGraphic;

    [Tooltip("RectTransform rung khi mất HP. Nên gán HealthSlider hoặc HPShakeRoot. Không xoay nên phù hợp UI Bottom Left.")]
    [SerializeField] private RectTransform shakeTarget;

    [Header("2. Màu Fill bình thường")]

    [Tooltip("Tắt: giữ màu Image Fill hiện tại. Bật: sử dụng Normal Fill Color.")]
    [SerializeField] private bool overrideNormalFillColor = false;

    [Tooltip("Màu Fill cơ bản khi bật Override Normal Fill Color. Kênh A là độ trong suốt.")]
    [SerializeField] private Color normalFillColor = Color.white;

    [Header("3. Thanh máu trượt mượt")]

    [Tooltip("Bật/tắt chuyển động tăng giảm Fill. HP thật và chữ cập nhật ngay.")]
    [SerializeField] private bool enableSmoothSlider = true;

    [Tooltip("Thời gian trượt mặc định (giây thực). 0 = thay đổi ngay.")]
    [Min(0f)]
    [SerializeField] private float sliderSmoothTime = 0.6f;

    [Tooltip("Bật để dùng thời gian trượt riêng cho Damage và Heal.")]
    [SerializeField] private bool useSeparateSliderDurations = false;

    [Tooltip("Thời gian trượt khi HP giảm, tính bằng giây thực.")]
    [Min(0f)]
    [SerializeField] private float damageSlideDuration = 0.45f;

    [Tooltip("Thời gian trượt khi HP tăng, tính bằng giây thực.")]
    [Min(0f)]
    [SerializeField] private float healSlideDuration = 0.65f;

    [Tooltip("Đường cong tốc độ trượt. Trục X là thời gian 0..1, trục Y là tiến độ 0..1.")]
    [SerializeField] private AnimationCurve sliderEaseCurve =
        AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("4. Rung khi mất HP - Không xoay")]

    [Tooltip("Bật/tắt rung khi mất HP. Chỉ thay vị trí, không xoay hoặc đổi Pivot.")]
    [SerializeField] private bool enableDamageShake = true;

    [Tooltip("Biên độ rung ngang (đơn vị UI). 5-8 dễ quan sát.")]
    [Min(0f)]
    [SerializeField] private float damageShakeAmplitude = 6f;

    [Tooltip("Thời gian rung tính bằng giây thực.")]
    [Min(0f)]
    [SerializeField] private float damageShakeDuration = 0.32f;

    [Tooltip("Số dao động mỗi giây. Khoảng 16-22 thường rõ.")]
    [Min(0f)]
    [SerializeField] private float damageShakeFrequency = 18f;

    [Tooltip("Tỷ lệ rung dọc so với ngang. 0 = chỉ rung ngang, 0.15 = rung dọc nhẹ.")]
    [Range(0f, 1f)]
    [SerializeField] private float damageShakeVerticalRatio = 0.15f;

    [Tooltip("Cách biên độ rung giảm theo thời gian. 1 = giảm đều, 2 = giảm nhanh hơn.")]
    [Range(0.1f, 5f)]
    [SerializeField] private float damageShakeFadePower = 2f;

    [Header("5. Damage - Nháy sáng")]

    [Tooltip("Bật/tắt hiệu ứng nháy khi HP giảm.")]
    [SerializeField] private bool enableDamageFlash = true;

    [Tooltip("Tổng thời gian nháy Damage, tính bằng giây thực.")]
    [Min(0f)]
    [SerializeField] private float damageFlashDuration = 0.42f;

    [Tooltip("Cường độ nháy Damage từ 0..1. Còn nhân với Alpha của Damage Flash Color.")]
    [Range(0f, 1f)]
    [SerializeField] private float damageFlashIntensity = 1f;

    [Tooltip("Màu nháy khi Damage. Mặc định trắng, có thể chỉnh cả Alpha.")]
    [SerializeField] private Color damageFlashColor = Color.white;

    [Tooltip("Số nhịp nháy sáng sau mỗi lần nhận Damage.")]
    [Range(1, 5)]
    [SerializeField] private int damageFlashCount = 2;

    [Tooltip("Độ giảm nháy theo thời gian. 1 = thông thường, số lớn làm phần đầu rõ hơn.")]
    [Range(0.1f, 4f)]
    [SerializeField] private float damageFlashFadePower = 1f;

    [Tooltip("Bật lớp tối ngắn giữa các nhịp để nháy trắng vẫn rõ khi Fill gốc màu trắng.")]
    [SerializeField] private bool enableDamagePreDim = true;

    [Tooltip("Màu lớp tối xen giữa các nhịp Damage.")]
    [SerializeField] private Color damageDimColor =
        new Color(0.04f, 0.05f, 0.08f, 1f);

    [Tooltip("Độ đậm lớp tối từ 0..1. Còn nhân với Alpha của Damage Dim Color.")]
    [Range(0f, 1f)]
    [SerializeField] private float damageDimOpacity = 0.65f;

    [Header("6. Heal - Ánh sáng và vệt quét")]

    [Tooltip("Bật/tắt toàn bộ hiệu ứng hình ảnh khi hồi HP.")]
    [SerializeField] private bool enableHealEffect = true;

    [Tooltip("Thời gian ánh sáng Heal và vệt quét, tính bằng giây thực.")]
    [Min(0f)]
    [SerializeField] private float healFlashDuration = 0.75f;

    [Tooltip("Cường độ chung của Heal từ 0..1. Nhân với các Opacity bên dưới.")]
    [Range(0f, 1f)]
    [SerializeField] private float healFlashIntensity = 0.9f;

    [Tooltip("Màu phủ nhẹ trên toàn bộ phần Fill khi Heal. Có thể chỉnh Alpha.")]
    [SerializeField] private Color healWashColor =
        new Color(0.48f, 1f, 0.65f, 1f);

    [Tooltip("Độ đậm tối đa của lớp sáng nền Heal từ 0..1.")]
    [Range(0f, 1f)]
    [SerializeField] private float healWashOpacity = 0.38f;

    [Tooltip("Màu vệt sáng quét ngang khi Heal. Có thể chỉnh Alpha.")]
    [SerializeField] private Color healSweepColor =
        new Color(0.80f, 1f, 0.78f, 1f);

    [Tooltip("Độ đậm tối đa của vệt sáng quét từ 0..1.")]
    [Range(0f, 1f)]
    [SerializeField] private float healSweepOpacity = 1f;

    [Tooltip("Bề rộng vệt sáng so với chiều rộng Fill. 0.3 = 30%.")]
    [Range(0.05f, 0.8f)]
    [SerializeField] private float healSweepWidth = 0.3f;

    [Tooltip("Độ mềm của vệt sáng. 0.5 = trải rộng; 1.5 = vừa; 4 = sáng tập trung hơn.")]
    [Range(0.2f, 5f)]
    [SerializeField] private float healSweepSoftness = 1.5f;

    [Tooltip("Bật: vệt sáng bắt đầu và kết thúc chậm. Tắt: di chuyển đều.")]
    [SerializeField] private bool healSweepEaseInOut = false;

    [Header("7. Debug và tự tìm Player")]

    [Tooltip("Ghi Console khi HUD nhận được thay đổi HP.")]
    [SerializeField] private bool logVisualEffects = false;

    [Tooltip("Chu kỳ tự tìm Player Health khi chưa có tham chiếu (giây thực).")]
    [Min(0.1f)]
    [SerializeField] private float searchInterval = 0.5f;

    // HP và chuyển động Slider
    private bool initialized;
    private float observedHp;
    private float observedMaxHp = 1f;
    private float displayedFraction;
    private float fromFraction;
    private float toFraction;
    private float transitionClock;
    private float transitionDuration;
    private bool transitioning;
    private float findClock;

    // Rung tịnh tiến
    private bool shaking;
    private float shakeClock;
    private Vector2 shakeOriginalPosition;

    // Các lớp hiệu ứng
    private RectTransform fxRoot;
    private Image damageDimImage;
    private Image damageWhiteImage;
    private Image healWashImage;
    private Image healSweepImage;

    private Sprite solidSprite;
    private Sprite gradientSprite;
    private Texture2D gradientTexture;
    private float appliedSoftness = -1f;

    private float damageClock = -1f;
    private float healClock = -1f;

    private Color originalFillTint;
    private Image originalFillImage;

    private bool previewActive;
    private float previewClock;

    private ZimboWorldSaveSystem worldSave;

    private void Awake()
    {
        SetupUI();
    }

    private void OnEnable()
    {
        SetupUI();
        ConnectWorldSave();
        SnapToRealHealth();
    }

    private void Start()
    {
        if (!healthSlider)
            Debug.LogError(
                "[Zimbo HP HUD] Không tìm thấy Slider.", this);
        else if (!healthSlider.fillRect)
            Debug.LogError(
                "[Zimbo HP HUD] Slider chưa gán Fill Rect.", this);

        if (!healthFillGraphic)
            Debug.LogError(
                "[Zimbo HP HUD] Không tìm thấy Image Fill.", this);
    }

    private void SetupUI()
    {
        if (!healthSlider)
            healthSlider = GetComponentInChildren<Slider>(true);

        if (!healthNumbers)
            healthNumbers =
                GetComponentInChildren<TextMeshProUGUI>(true);

        if (!healthSlider)
            return;

        healthSlider.minValue = 0f;
        healthSlider.maxValue = 1f;
        healthSlider.wholeNumbers = false;
        healthSlider.interactable = false;
        healthSlider.transition =
            Selectable.Transition.None;

        if (!healthSlider.fillRect)
        {
            RectTransform[] children =
                healthSlider.GetComponentsInChildren
                    <RectTransform>(true);

            foreach (RectTransform rect in children)
            {
                if (rect.name == "Fill" &&
                    rect.GetComponent<Image>())
                {
                    healthSlider.fillRect = rect;
                    break;
                }
            }
        }

        if (healthSlider.fillRect)
        {
            Image fillImage =
                healthSlider.fillRect.GetComponent<Image>();

            if (fillImage)
                healthFillGraphic = fillImage;
        }

        if (!shakeTarget)
        {
            shakeTarget =
                healthSlider.transform as RectTransform;
        }

        if (healthFillGraphic &&
            originalFillImage != healthFillGraphic)
        {
            originalFillImage = healthFillGraphic;
            originalFillTint = healthFillGraphic.color;
        }

        if (healthFillGraphic && Application.isPlaying)
            CreateEffectObjects();
    }

    private void CreateEffectObjects()
    {
        if (fxRoot || !healthFillGraphic)
            return;

        GameObject root = new GameObject(
            "ZimboHpFxRoot",
            typeof(RectTransform),
            typeof(RectMask2D)
        );

        fxRoot = root.GetComponent<RectTransform>();
        fxRoot.SetParent(healthFillGraphic.transform, false);

        fxRoot.anchorMin = Vector2.zero;
        fxRoot.anchorMax = Vector2.one;
        fxRoot.offsetMin = Vector2.zero;
        fxRoot.offsetMax = Vector2.zero;
        fxRoot.localScale = Vector3.one;
        fxRoot.SetAsLastSibling();

        CreateFxSprites();

        damageDimImage = CreateOverlay(
            "DamagePreDim", solidSprite);

        damageWhiteImage = CreateOverlay(
            "DamageWhiteFlash", solidSprite);

        healWashImage = CreateOverlay(
            "HealSoftGlow", solidSprite);

        healSweepImage = CreateOverlay(
            "HealMovingSweep", gradientSprite);

        RectTransform sweep =
            healSweepImage.rectTransform;

        sweep.anchorMin = new Vector2(0f, 0f);
        sweep.anchorMax = new Vector2(0f, 1f);
        sweep.pivot = new Vector2(0.5f, 0.5f);
        sweep.sizeDelta = new Vector2(20f, 0f);
        sweep.anchoredPosition =
            new Vector2(-20f, 0f);

        ClearOverlays();
    }

    private void CreateFxSprites()
    {
        Texture2D white = Texture2D.whiteTexture;

        solidSprite = Sprite.Create(
            white,
            new Rect(0f, 0f, white.width, white.height),
            new Vector2(0.5f, 0.5f),
            100f
        );

        gradientTexture = new Texture2D(
            64,
            2,
            TextureFormat.RGBA32,
            false
        );

        gradientTexture.filterMode = FilterMode.Bilinear;
        gradientTexture.wrapMode = TextureWrapMode.Clamp;

        RebuildGradientTexture();

        gradientSprite = Sprite.Create(
            gradientTexture,
            new Rect(0f, 0f, 64f, 2f),
            new Vector2(0.5f, 0.5f),
            100f
        );
    }

    private void RebuildGradientTexture()
    {
        if (!gradientTexture)
            return;

        float exponent = Mathf.Clamp(
            healSweepSoftness, 0.2f, 5f);

        Color[] pixels = new Color[64 * 2];

        for (int x = 0; x < 64; x++)
        {
            float u = (x + 0.5f) / 64f;
            float edge = Mathf.Abs(u - 0.5f) * 2f;

            float alpha = Mathf.Pow(
                Mathf.Clamp01(1f - edge),
                exponent
            );

            for (int y = 0; y < 2; y++)
            {
                pixels[y * 64 + x] =
                    new Color(1f, 1f, 1f, alpha);
            }
        }

        gradientTexture.SetPixels(pixels);
        gradientTexture.Apply();

        appliedSoftness = exponent;
    }

    private Image CreateOverlay(string name, Sprite sprite)
    {
        GameObject obj = new GameObject(
            name,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image)
        );

        obj.transform.SetParent(fxRoot, false);

        RectTransform rect =
            obj.GetComponent<RectTransform>();

        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;

        Image image = obj.GetComponent<Image>();

        image.sprite = sprite;
        image.type = Image.Type.Simple;
        image.raycastTarget = false;
        image.maskable = true;

        image.color = new Color(1f, 1f, 1f, 0f);

        return image;
    }

    private void ConnectWorldSave()
    {
        ZimboWorldSaveSystem current =
            ZimboWorldSaveSystem.Instance;

        if (current == worldSave)
            return;

        if (worldSave)
            worldSave.WorldLoaded -= OnWorldLoaded;

        worldSave = current;

        if (worldSave)
            worldSave.WorldLoaded += OnWorldLoaded;
    }

    private void OnWorldLoaded()
    {
        StopEffects();
        SnapToRealHealth();
    }

    private void SnapToRealHealth()
    {
        if (!playerHealth)
            playerHealth =
                FindFirstObjectByType<ZimboPlayerHealth>();

        if (!playerHealth || !playerHealth.IsInitialized)
        {
            initialized = false;

            if (healthSlider)
                healthSlider.SetValueWithoutNotify(0f);

            if (healthNumbers)
                healthNumbers.text = "-- / --";

            return;
        }

        observedMaxHp = Mathf.Max(
            1f, playerHealth.MaxHealth);

        observedHp = Mathf.Clamp(
            playerHealth.CurrentHealth,
            0f,
            observedMaxHp
        );

        displayedFraction = observedHp / observedMaxHp;
        fromFraction = displayedFraction;
        toFraction = displayedFraction;

        transitionClock = 0f;
        transitioning = false;
        initialized = true;
        previewActive = false;

        if (healthSlider)
            healthSlider.SetValueWithoutNotify(displayedFraction);

        UpdateNumbers();
    }

    private void Update()
    {
        if (!playerHealth)
        {
            findClock += Time.unscaledDeltaTime;

            if (findClock >= Mathf.Max(0.1f, searchInterval))
            {
                findClock = 0f;
                playerHealth =
                    FindFirstObjectByType<ZimboPlayerHealth>();
            }
        }

        if (!worldSave)
            ConnectWorldSave();

        if (previewActive)
        {
            previewClock -= Time.unscaledDeltaTime;

            if (previewClock <= 0f)
            {
                previewActive = false;

                if (playerHealth && playerHealth.IsInitialized)
                {
                    observedMaxHp = Mathf.Max(
                        1f, playerHealth.MaxHealth);

                    observedHp = Mathf.Clamp(
                        playerHealth.CurrentHealth,
                        0f,
                        observedMaxHp
                    );

                    BeginSliderTransition(
                        observedHp / observedMaxHp,
                        observedHp -
                            displayedFraction * observedMaxHp
                    );

                    UpdateNumbers();
                }
            }
        }
        else if (playerHealth && playerHealth.IsInitialized)
        {
            if (!initialized)
                SnapToRealHealth();
            else
                ObserveHealth();
        }
    }

    private void ObserveHealth()
    {
        float maximum = Mathf.Max(
            1f, playerHealth.MaxHealth);

        float hp = Mathf.Clamp(
            playerHealth.CurrentHealth,
            0f,
            maximum
        );

        float delta = hp - observedHp;

        if (Mathf.Abs(delta) < 0.001f &&
            Mathf.Abs(maximum - observedMaxHp) < 0.001f)
            return;

        observedHp = hp;
        observedMaxHp = maximum;

        BeginSliderTransition(hp / maximum, delta);
        UpdateNumbers();

        if (delta < -0.001f)
            TriggerDamageEffects();
        else if (delta > 0.001f)
            TriggerHealEffects();

        if (logVisualEffects)
        {
            Debug.Log(
                "[Zimbo HP HUD] HP=" + hp +
                "/" + maximum + ", delta=" + delta,
                this
            );
        }
    }

    // Chỉ ghép và gán chuỗi khi số HP hiển thị thay đổi.
    private int shownHpNumber = int.MinValue;
    private int shownMaxHpNumber = int.MinValue;
    private TMP_Text shownNumbersTarget;

    private void UpdateNumbers()
    {
        if (healthNumbers)
        {
            int hp = Mathf.CeilToInt(observedHp);
            int max = Mathf.CeilToInt(observedMaxHp);

            if (hp == shownHpNumber &&
                max == shownMaxHpNumber &&
                shownNumbersTarget == healthNumbers)
            {
                return;
            }

            shownHpNumber = hp;
            shownMaxHpNumber = max;
            shownNumbersTarget = healthNumbers;
            healthNumbers.text = hp + " / " + max;
        }
    }

    private void BeginSliderTransition(
        float target,
        float change)
    {
        fromFraction = displayedFraction;
        toFraction = Mathf.Clamp01(target);
        transitionClock = 0f;

        transitionDuration = sliderSmoothTime;

        if (useSeparateSliderDurations)
        {
            if (change < -0.001f)
                transitionDuration = damageSlideDuration;
            else if (change > 0.001f)
                transitionDuration = healSlideDuration;
        }

        transitioning =
            enableSmoothSlider &&
            transitionDuration > 0f &&
            Mathf.Abs(fromFraction - toFraction) > 0.0001f;

        if (!transitioning)
            displayedFraction = toFraction;
    }

    private void TriggerDamageEffects()
    {
        healClock = -1f;

        if (enableDamageFlash && damageFlashDuration > 0f)
            damageClock = 0f;

        if (!enableDamageShake ||
            !shakeTarget ||
            damageShakeDuration <= 0f ||
            damageShakeAmplitude <= 0f)
            return;

        if (shaking)
        {
            shakeTarget.anchoredPosition =
                shakeOriginalPosition;
        }

        shakeOriginalPosition =
            shakeTarget.anchoredPosition;

        shakeClock = 0f;
        shaking = true;
    }

    private void TriggerHealEffects()
    {
        damageClock = -1f;

        if (enableHealEffect && healFlashDuration > 0f)
            healClock = 0f;
    }

    private void LateUpdate()
    {
        float dt = Time.unscaledDeltaTime;

        AnimateSlider(dt);
        AnimateShake(dt);
        AnimateEffects(dt);
        ApplyBaseFillColor();
    }

    private void AnimateSlider(float dt)
    {
        if (!healthSlider || !initialized)
            return;

        if (transitioning)
        {
            transitionClock += dt;

            float t = Mathf.Clamp01(
                transitionClock /
                Mathf.Max(0.001f, transitionDuration)
            );

            float easing =
                sliderEaseCurve != null &&
                sliderEaseCurve.length >= 2
                ? Mathf.Clamp01(sliderEaseCurve.Evaluate(t))
                : t * t * (3f - 2f * t);

            displayedFraction = Mathf.Lerp(
                fromFraction,
                toFraction,
                easing
            );

            if (t >= 1f)
            {
                displayedFraction = toFraction;
                transitioning = false;
            }
        }

        healthSlider.SetValueWithoutNotify(
            Mathf.Clamp01(displayedFraction)
        );
    }

    private void AnimateShake(float dt)
    {
        if (!shaking || !shakeTarget)
            return;

        shakeClock += dt;

        float t = Mathf.Clamp01(
            shakeClock /
            Mathf.Max(0.001f, damageShakeDuration)
        );

        float fade = Mathf.Pow(
            1f - t,
            damageShakeFadePower
        );

        float phase =
            shakeClock *
            damageShakeFrequency *
            Mathf.PI * 2f;

        float dx =
            Mathf.Sin(phase) *
            damageShakeAmplitude *
            fade;

        float dy =
            Mathf.Sin(phase * 0.61f) *
            damageShakeAmplitude *
            damageShakeVerticalRatio *
            fade;

        shakeTarget.anchoredPosition =
            shakeOriginalPosition + new Vector2(dx, dy);

        if (t >= 1f)
        {
            shakeTarget.anchoredPosition =
                shakeOriginalPosition;

            shaking = false;
        }
    }

    private void AnimateEffects(float dt)
    {
        if (!fxRoot)
            return;

        // Cập nhật texture gradient khi thay
        // Heal Sweep Softness ngay trong Play Mode.
        if (gradientTexture &&
            !Mathf.Approximately(
                appliedSoftness,
                healSweepSoftness))
        {
            RebuildGradientTexture();
        }

        // Với Image.Type.Filled, chỉ phủ
        // phần thanh HP còn hiển thị.
        float portion =
            healthFillGraphic &&
            healthFillGraphic.type == Image.Type.Filled
                ? displayedFraction
                : 1f;

        fxRoot.anchorMax =
            new Vector2(Mathf.Clamp01(portion), 1f);

        AnimateDamageFlash(dt);
        AnimateHealSweep(dt);
    }

    private void AnimateDamageFlash(float dt)
    {
        if (!enableDamageFlash || damageClock < 0f)
        {
            SetOverlay(damageDimImage, damageDimColor, 0f);
            SetOverlay(damageWhiteImage, damageFlashColor, 0f);
            return;
        }

        damageClock += dt;

        float t = Mathf.Clamp01(
            damageClock /
            Mathf.Max(0.001f, damageFlashDuration)
        );

        float pulse = Mathf.Max(
            0f,
            Mathf.Sin(
                t * Mathf.PI * 2f * damageFlashCount
            )
        );

        float fade = Mathf.Pow(
            1f - t,
            damageFlashFadePower
        );

        float darkAlpha = enableDamagePreDim
            ? (1f - pulse) * fade * damageDimOpacity
            : 0f;

        float flashAlpha =
            pulse * fade * damageFlashIntensity;

        SetOverlay(
            damageDimImage,
            damageDimColor,
            darkAlpha
        );

        SetOverlay(
            damageWhiteImage,
            damageFlashColor,
            flashAlpha
        );

        if (t >= 1f)
            damageClock = -1f;
    }

    private void AnimateHealSweep(float dt)
    {
        if (!enableHealEffect || healClock < 0f)
        {
            SetOverlay(healWashImage, healWashColor, 0f);
            SetOverlay(healSweepImage, healSweepColor, 0f);
            return;
        }

        healClock += dt;

        float t = Mathf.Clamp01(
            healClock /
            Mathf.Max(0.001f, healFlashDuration)
        );

        float pulse = Mathf.Sin(t * Mathf.PI);

        SetOverlay(
            healWashImage,
            healWashColor,
            healFlashIntensity * healWashOpacity * pulse
        );

        SetOverlay(
            healSweepImage,
            healSweepColor,
            healFlashIntensity * healSweepOpacity * pulse
        );

        if (healSweepImage)
        {
            RectTransform rect =
                healSweepImage.rectTransform;

            float fillWidth = fxRoot.rect.width;

            float sweepWidth = Mathf.Max(
                12f,
                fillWidth * healSweepWidth
            );

            rect.SetSizeWithCurrentAnchors(
                RectTransform.Axis.Horizontal,
                sweepWidth
            );

            float moveT = healSweepEaseInOut
                ? t * t * (3f - 2f * t)
                : t;

            float x = Mathf.Lerp(
                -sweepWidth,
                fillWidth + sweepWidth,
                moveT
            );

            rect.anchoredPosition =
                new Vector2(x, 0f);
        }

        if (t >= 1f)
            healClock = -1f;
    }

    private static void SetOverlay(
        Image graphic,
        Color tint,
        float opacity)
    {
        if (!graphic)
            return;

        // Alpha của Color Picker và Opacity Inspector
        // đều được áp dụng.
        tint.a *= Mathf.Clamp01(opacity);

        graphic.color = tint;
    }

    private void ApplyBaseFillColor()
    {
        if (!healthFillGraphic)
            return;

        Color desired = overrideNormalFillColor
            ? normalFillColor
            : originalFillTint;

        if (healthFillGraphic.color != desired)
            healthFillGraphic.color = desired;
    }

    private void ClearOverlays()
    {
        SetOverlay(damageDimImage, damageDimColor, 0f);
        SetOverlay(damageWhiteImage, damageFlashColor, 0f);
        SetOverlay(healWashImage, healWashColor, 0f);
        SetOverlay(healSweepImage, healSweepColor, 0f);
    }

    private void StopEffects()
    {
        if (shaking && shakeTarget)
        {
            shakeTarget.anchoredPosition =
                shakeOriginalPosition;
        }

        shaking = false;
        damageClock = -1f;
        healClock = -1f;

        ClearOverlays();

        if (healthFillGraphic)
            healthFillGraphic.color = originalFillTint;
    }

    [ContextMenu("Test HUD/01 - Giam HP + Rung + Nhay")]
    private void TestDamageVisual()
    {
        if (!Application.isPlaying)
            return;

        Preview(1f, 0.25f);
        TriggerDamageEffects();
    }

    [ContextMenu("Test HUD/02 - Tang HP + Quet Sang")]
    private void TestHealVisual()
    {
        if (!Application.isPlaying)
            return;

        Preview(0.2f, 0.9f);
        TriggerHealEffects();
    }

    private void Preview(float from, float to)
    {
        SetupUI();

        if (!healthSlider)
            return;

        initialized = true;
        previewActive = true;

        previewClock = Mathf.Max(
            2f,
            Mathf.Max(
                sliderSmoothTime,
                Mathf.Max(
                    damageSlideDuration,
                    healSlideDuration
                )
            ) + 1f
        );

        displayedFraction = Mathf.Clamp01(from);

        BeginSliderTransition(
            to,
            to - from
        );

        healthSlider.SetValueWithoutNotify(
            displayedFraction
        );
    }

    private void OnDisable()
    {
        if (worldSave)
            worldSave.WorldLoaded -= OnWorldLoaded;

        worldSave = null;

        StopEffects();

        initialized = false;
        previewActive = false;
    }

    private void OnDestroy()
    {
        if (solidSprite)
            Destroy(solidSprite);

        if (gradientSprite)
            Destroy(gradientSprite);

        if (gradientTexture)
            Destroy(gradientTexture);
    }

    private void OnValidate()
    {
        sliderSmoothTime =
            Mathf.Max(0f, sliderSmoothTime);

        damageSlideDuration =
            Mathf.Max(0f, damageSlideDuration);

        healSlideDuration =
            Mathf.Max(0f, healSlideDuration);

        damageShakeAmplitude =
            Mathf.Max(0f, damageShakeAmplitude);

        damageShakeDuration =
            Mathf.Max(0f, damageShakeDuration);

        damageShakeFrequency =
            Mathf.Max(0f, damageShakeFrequency);

        damageFlashDuration =
            Mathf.Max(0f, damageFlashDuration);

        healFlashDuration =
            Mathf.Max(0f, healFlashDuration);

        searchInterval =
            Mathf.Max(0.1f, searchInterval);
    }
}
