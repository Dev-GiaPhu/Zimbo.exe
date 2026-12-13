using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HUD sinh tồn của Player cục bộ:
/// - Thanh Đói / Khát (nháy khi thấp), Tiền (nảy khi nhận + "+$").
/// - Đạn: băng đạn / dự trữ, "RELOADING", "NO AMMO".
/// - Thanh tiến trình ăn/uống, thông báo ngắn.
/// - Viền tối dần khi Đói/Khát = 0.
/// - Màn hình chết: Respawn / Revive Here ($).
///
/// Chỉ đọc dữ liệu đồng bộ từ Server, không đổi gameplay.
/// Dựng sẵn trong prefab Menu trong World (ZimboPauseMenu.Build).
/// </summary>
[DisallowMultipleComponent]
public sealed class ZimboSurvivalHUD : MonoBehaviour
{
    [Header("1. Liên kết (tự tạo khi dựng prefab)")]

    [SerializeField] private CanvasGroup rootGroup;
    [SerializeField] private Image hungerFill;
    [SerializeField] private Image thirstFill;
    [SerializeField] private RectTransform hungerRow;
    [SerializeField] private RectTransform thirstRow;
    [SerializeField] private TMP_Text moneyText;
    [SerializeField] private RectTransform moneyRoot;
    [SerializeField] private TMP_Text moneyGainText;
    [SerializeField] private TMP_Text ammoText;
    [SerializeField] private TMP_Text ammoStateText;
    [SerializeField] private RectTransform ammoRoot;
    [SerializeField] private CanvasGroup useGroup;
    [SerializeField] private Image useFill;
    [SerializeField] private TMP_Text useLabel;
    [SerializeField] private TMP_Text toastText;
    [SerializeField] private Image vignette;
    [SerializeField] private CanvasGroup deathGroup;
    [SerializeField] private TMP_Text deathTimerText;
    [SerializeField] private Button respawnButton;
    [SerializeField] private Button reviveButton;
    [SerializeField] private TMP_Text reviveLabel;
    [SerializeField] private TMP_Text bloodMoonText;
    [SerializeField] private TMP_Text weatherText;
    [SerializeField] private TMP_Text bloodMoonTag;
    [SerializeField] private Image moneyIcon;
    [SerializeField] private RectTransform ammoBullets;
    [SerializeField] private Image[] ammoIcons = new Image[MaxAmmoIcons];
    [SerializeField] private ZimboHudSkin skin;

    private const int MaxAmmoIcons = 12;

    /// <summary>Tăng khi đổi bố cục HUD để công cụ Editor dựng lại prefab.</summary>
    public const int HudVersion = 6;

    [SerializeField, HideInInspector] private int builtVersion;

    public int BuiltVersion => builtVersion;

    [Header("2. Màu")]

    [Tooltip("Màu thanh Đói.")]
    [SerializeField]
    private Color hungerColor = new Color(0.95f, 0.62f, 0.22f, 1f);

    [Tooltip("Màu thanh Khát.")]
    [SerializeField]
    private Color thirstColor = new Color(0.3f, 0.7f, 1f, 1f);

    [Tooltip("Màu cảnh báo khi chỉ số thấp.")]
    [SerializeField]
    private Color lowColor = new Color(1f, 0.25f, 0.2f, 1f);

    [Tooltip("Dưới mức này (0-1) thanh bắt đầu nháy cảnh báo.")]
    [Range(0f, 1f)]
    [SerializeField]
    private float lowThreshold = 0.2f;

    [Tooltip("Độ tối tối đa của viền khi Đói/Khát = 0.")]
    [Range(0f, 1f)]
    [SerializeField]
    private float starvingVignetteAlpha = 0.75f;

    private ZimboOnlinePlayerSurvival bound;
    private ZimboOnlineWeaponCombat combat;
    private ZimboOnlineInventory inventory;
    private PlayerEquipmentVisual equipment;
    private int shownMoney = -1;
    private float moneyPop;
    private float gainTimer;
    private float toastTimer;
    private float vignetteAlpha;
    private float deathAlpha;
    private float ammoPop;
    private float bloodBanner;
    private bool wasBloodMoon;
    private float bloodTint;
    private int lastAmmo = -1;

    // Cache chuỗi HUD: chỉ gán text (và ghép chuỗi) khi giá trị đổi.
    private int shownAmmoTextAmmo = int.MinValue;
    private int shownAmmoTextTotal = int.MinValue;
    private string shownUseItemId;
    private int shownReviveCost = int.MinValue;
    private int shownReviveSeconds = int.MinValue;
    private int shownReviveAffordable = -1;
    private int shownAutoRespawnSeconds = int.MinValue;
    private int shownWeather = int.MinValue;
    private int shownDayState = int.MinValue;
    private Vector2 moneyGainBase;

    private void Awake()
    {
        // HUD cũ còn sót trong prefab Menu: bỏ, chỉ dùng HUD đặt trong Scene (chỉnh được trong Editor).
        if (GetComponentInParent<ZimboPauseMenu>(true))
        {
            Destroy(gameObject);
            return;
        }

        if (respawnButton)
            respawnButton.onClick.AddListener(() => { if (bound) bound.RequestRespawn(); });

        if (reviveButton)
            reviveButton.onClick.AddListener(() => { if (bound) bound.RequestRevive(); });


        if (vignette && !vignette.sprite)
            vignette.sprite = CreateVignetteSprite();

        SetGroup(deathGroup, 0f);
        SetGroup(useGroup, 0f);

#if UNITY_EDITOR
        // Chỉ chỉnh bố cục trong Editor; bản build dùng bố cục đã lưu trong Scene.
        ConfigureDeathButtonsLayout();
#endif

        if (toastText)
            toastText.alpha = 0f;

        if (moneyGainText)
        {
            moneyGainText.alpha = 0f;
            // Giữ vị trí đã chỉnh trong Scene, chỉ nảy lên từ đó.
            moneyGainBase = moneyGainText.rectTransform.anchoredPosition;
        }
    }

    private void OnDisable()
    {
        Bind(null);
    }

    private void Bind(ZimboOnlinePlayerSurvival survival)
    {
        if (bound == survival)
            return;

        if (bound)
        {
            bound.UseFeedback -= OnUseFeedback;
            bound.MoneyGained -= OnMoneyGained;
        }

        if (pickup)
            pickup.PickupCompleted -= OnPickupCompleted;

        bound = survival;
        combat = survival ? survival.GetComponent<ZimboOnlineWeaponCombat>() : null;
        inventory = survival ? survival.GetComponent<ZimboOnlineInventory>() : null;
        equipment = survival ? survival.GetComponentInChildren<PlayerEquipmentVisual>(true) : null;
        shownMoney = -1;

        if (bound)
        {
            bound.UseFeedback += OnUseFeedback;
            bound.MoneyGained += OnMoneyGained;
        }

        pickup = survival ? survival.GetComponent<ZimboOnlineItemPickup>() : null;

        if (pickup)
            pickup.PickupCompleted += OnPickupCompleted;
    }

    private ZimboOnlineItemPickup pickup;
    private static ZimboSurvivalHUD activeHud;

    private void OnPickupCompleted(ZimboOnlineItemPickup.PickupResult result, int amount)
    {
        if (result == ZimboOnlineItemPickup.PickupResult.InventoryFull)
            ShowToast("Backpack full!", new Color(1f, 0.45f, 0.35f));
        else if (result == ZimboOnlineItemPickup.PickupResult.Partial)
            ShowToast("Backpack full - picked up x" + amount, new Color(1f, 0.7f, 0.4f));
    }

    /// <summary>Thông báo ngắn giữa màn hình (dùng chung cho hệ thống khác).</summary>
    public static void Toast(string text, Color color)
    {
        if (activeHud)
            activeHud.ShowToast(text, color);
    }

    private void Update()
    {
        activeHud = this;
        Bind(ZimboOnlinePlayerSurvival.Local);

        float dt = Time.unscaledDeltaTime;

        if (rootGroup)
            rootGroup.alpha = Mathf.MoveTowards(rootGroup.alpha, bound ? 1f : 0f, dt * 4f);

        if (!bound)
            return;

        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f);

        UpdateBar(hungerFill, hungerRow, bound.Hunger01, hungerColor, pulse);
        UpdateBar(thirstFill, thirstRow, bound.Thirst01, thirstColor, pulse);
        UpdateMoney(dt);
        UpdateAmmo(dt, pulse);
        UpdateUse(dt);
        UpdateToast(dt);
        UpdateVignette(dt, pulse);
        UpdateDeath(dt);
        UpdateWorldEvents(dt, pulse);

    }

    private void UpdateBar(Image fill, RectTransform row, float value, Color color, float pulse)
    {
        if (!fill)
            return;

        fill.fillAmount = Mathf.MoveTowards(fill.fillAmount, value, Time.unscaledDeltaTime * 0.8f);

        bool low = value <= lowThreshold;
        fill.color = low ? Color.Lerp(color, lowColor, pulse) : color;

        if (row)
        {
            float shake = value <= 0f ? Mathf.Sin(Time.unscaledTime * 40f) * 2f : 0f;
            row.localScale = Vector3.one * (low ? 1f + pulse * 0.04f : 1f);
            row.localRotation = Quaternion.Euler(0f, 0f, shake * 0.4f);
        }
    }

    private void UpdateMoney(float dt)
    {
        int money = bound.Money;

        if (money != shownMoney)
        {
            if (shownMoney >= 0 && money > shownMoney)
                moneyPop = 1f;

            shownMoney = money;

            if (moneyText)
                moneyText.text = "$ " + money.ToString("N0");
        }

        // Icon đồng xu lấy từ Item Database (được tạo bởi công cụ Survival).
        if (moneyIcon && !moneyIcon.sprite &&
            inventory && inventory.Database &&
            inventory.Database.TryGetItem("currency.coins", out ZimboItemDefinition coin) &&
            coin && coin.Icon)
        {
            moneyIcon.sprite = coin.Icon;
            moneyIcon.enabled = true;
        }

        moneyPop = Mathf.MoveTowards(moneyPop, 0f, dt * 3f);

        if (moneyRoot)
            moneyRoot.localScale = Vector3.one * (1f + EaseOutBack(moneyPop) * 0.25f);

        if (moneyGainText)
        {
            gainTimer = Mathf.Max(0f, gainTimer - dt);
            float t = gainTimer / 1.2f;
            moneyGainText.alpha = Mathf.Clamp01(t * 2f);
            moneyGainText.rectTransform.anchoredPosition = moneyGainBase + new Vector2(0f, -46f + (1f - t) * 26f);
        }
    }

    private void OnMoneyGained(int amount)
    {
        ZimboSfx.PlayUi(ZimboSfx.Kind.Coin);
        gainTimer = 1.2f;

        if (moneyGainText)
            moneyGainText.text = "+$" + amount;
    }

    private void UpdateAmmo(float dt, float pulse)
    {
        if (!ammoRoot || !ammoText)
            return;

        bool hasGun = combat && combat.MagazineSize > 0;
        ammoRoot.gameObject.SetActive(hasGun);

        if (!hasGun)
        {
            lastAmmo = -1;
            return;
        }

        int ammo = combat.CurrentAmmo;
        int reserve = combat.ReserveAmmo;

        if (lastAmmo >= 0 && ammo != lastAmmo)
            ammoPop = 1f;

        lastAmmo = ammo;
        ammoPop = Mathf.MoveTowards(ammoPop, 0f, dt * 6f);
        ammoRoot.localScale = Vector3.one * (1f + ammoPop * 0.08f);

        UpdateAmmoIcons(ammo, combat.MagazineSize);

        int total = reserve >= 0 ? reserve : combat.MagazineSize;

        if (ammo != shownAmmoTextAmmo || total != shownAmmoTextTotal)
        {
            shownAmmoTextAmmo = ammo;
            shownAmmoTextTotal = total;
            ammoText.text = ammo + "<size=60%><color=#B9B29A> / " + total + "</color></size>";
        }

        ammoText.color = ammo <= 0 ? Color.Lerp(Color.white, lowColor, pulse) : Color.white;

        if (ammoStateText)
        {
            if (combat.IsReloading)
            {
                ammoStateText.text = "RELOADING";
                ammoStateText.color = new Color(1f, 0.85f, 0.35f, 0.5f + 0.5f * pulse);
            }
            else if (ammo <= 0 && reserve == 0)
            {
                ammoStateText.text = "NO AMMO";
                ammoStateText.color = Color.Lerp(lowColor, Color.white, pulse * 0.4f);
            }
            else if (ammo <= 0)
            {
                ammoStateText.text = "PRESS R";
                ammoStateText.color = new Color(1f, 1f, 1f, 0.5f + 0.5f * pulse);
            }
            else
            {
                ammoStateText.text = string.Empty;
            }
        }
    }

    // Hàng viên đạn: sprite theo loại súng, viên vừa bắn nảy nhẹ.
    private void UpdateAmmoIcons(int ammo, int magazine)
    {
        if (!skin || !ammoBullets || ammoIcons == null)
            return;

        WeaponData weapon = equipment ? equipment.SelectedWeapon : null;
        WeaponType type = weapon ? weapon.weaponType : WeaponType.Pistol;
        Sprite full = type == WeaponType.Shotgun ? skin.shotgunShell : type == WeaponType.Rifle ? skin.rifleBullet : skin.pistolBullet;
        Sprite empty = type == WeaponType.Shotgun ? skin.shotgunShellEmpty : type == WeaponType.Rifle ? skin.rifleBulletEmpty : skin.pistolBulletEmpty;

        int count = Mathf.Clamp(magazine, 0, ammoIcons.Length);
        int filled = magazine <= count ? ammo : Mathf.CeilToInt(ammo * (float)count / Mathf.Max(1, magazine));
        float spacing = Mathf.Min(26f, (ammoBullets.rect.width - 4f) / Mathf.Max(1, count));

        for (int i = 0; i < ammoIcons.Length; i++)
        {
            Image icon = ammoIcons[i];

            if (!icon)
                continue;

            bool active = i < count;

            if (icon.gameObject.activeSelf != active)
                icon.gameObject.SetActive(active);

            if (!active)
                continue;

            icon.sprite = i < filled ? full : empty;
            RectTransform rect = icon.rectTransform;
            rect.anchoredPosition = new Vector2((i - (count - 1) * 0.5f) * spacing, 0f);
            float pop = i == filled ? ammoPop * 0.35f : 0f;
            rect.localScale = Vector3.one * (1f + pop);
        }
    }

    private void UpdateUse(float dt)
    {
        bool using_ = bound.IsUsing && !bound.IsDead;

        if (useGroup)
            useGroup.alpha = Mathf.MoveTowards(useGroup.alpha, using_ ? 1f : 0f, dt * 8f);

        if (!using_)
            return;

        if (useFill)
            useFill.fillAmount = bound.UseProgress01;

        FollowPlayer((RectTransform)useGroup.transform);

        if (useLabel && bound.UsingItemId != shownUseItemId)
        {
            shownUseItemId = bound.UsingItemId;
            useLabel.text = ItemName(shownUseItemId).ToUpperInvariant();
        }
    }

    // Thanh tiến trình bám theo đầu nhân vật (không đè lên túi đồ ở giữa màn hình).
    private void FollowPlayer(RectTransform rect)
    {
        Camera camera = Camera.main;
        RectTransform parent = rect.parent as RectTransform;

        if (!camera || !parent)
            return;

        Vector3 screen = camera.WorldToScreenPoint(bound.transform.position + Vector3.up * 1.35f);

        if (screen.z <= 0f)
            return;

        Canvas canvas = rect.GetComponentInParent<Canvas>();
        Camera uiCamera = canvas && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen, uiCamera, out Vector2 local))
        {
            Vector2 anchor = Vector2.Scale(parent.rect.size, rect.anchorMin - parent.pivot);
            rect.anchoredPosition = local - anchor + new Vector2(0f, rect.rect.height * 0.5f);
        }
    }

    private void OnUseFeedback(ZimboOnlinePlayerSurvival.UseResult result, string itemId)
    {
        string name = ItemName(itemId);

        switch (result)
        {
            case ZimboOnlinePlayerSurvival.UseResult.Healed:
                ZimboSfx.PlayUi(ZimboSfx.Kind.Heal);
                ShowToast("+HP  " + name, new Color(0.5f, 1f, 0.55f));
                ZimboVfx.Sparkle(bound.transform.position + Vector3.up, new Color(0.45f, 1f, 0.5f));
                break;

            case ZimboOnlinePlayerSurvival.UseResult.Finished:
                ZimboSfx.PlayUi(ZimboSfx.Kind.Eat);
                ShowToast(name + "  consumed", new Color(1f, 0.85f, 0.45f));
                ZimboVfx.Sparkle(bound.transform.position + Vector3.up, new Color(1f, 0.8f, 0.35f));
                break;

            case ZimboOnlinePlayerSurvival.UseResult.Cancelled:
                ShowToast("Cancelled", new Color(0.8f, 0.78f, 0.7f));
                break;

            case ZimboOnlinePlayerSurvival.UseResult.StatFull:
                ZimboSfx.PlayUi(ZimboSfx.Kind.Error);
                ShowToast("Already full", new Color(1f, 0.6f, 0.45f));
                break;
        }
    }

    private void ShowToast(string text, Color color)
    {
        if (!toastText)
            return;

        toastText.text = text;
        toastText.color = color;
        toastTimer = 1.6f;
    }

    private void UpdateToast(float dt)
    {
        if (!toastText)
            return;

        toastTimer = Mathf.Max(0f, toastTimer - dt);
        toastText.alpha = Mathf.Clamp01(toastTimer * 3f);
        toastText.rectTransform.localScale = Vector3.one * (1f + Mathf.Clamp01((toastTimer - 1.45f) * 6f) * 0.2f);
    }

    private void UpdateVignette(float dt, float pulse)
    {
        if (!vignette)
            return;

        float target = 0f;

        if (!bound.IsDead)
        {
            if (bound.Hunger01 <= 0f)
                target += starvingVignetteAlpha * 0.5f;

            if (bound.Thirst01 <= 0f)
                target += starvingVignetteAlpha * 0.5f;

            float lowest = Mathf.Min(bound.Hunger01, bound.Thirst01);

            if (lowest > 0f && lowest < lowThreshold)
                target = Mathf.Max(target, (1f - lowest / lowThreshold) * starvingVignetteAlpha * 0.3f);

            if (target > 0f)
                target *= 0.85f + 0.15f * pulse;
        }

        vignetteAlpha = Mathf.MoveTowards(vignetteAlpha, target, dt * 1.5f);
        float alphaOut = Mathf.Max(vignetteAlpha, bloodTint * (0.35f + 0.1f * pulse));
        vignette.color = Color.Lerp(new Color(0.08f, 0f, 0f, alphaOut), new Color(0.45f, 0f, 0.02f, alphaOut), bloodTint);
        vignette.enabled = alphaOut > 0.001f;
    }

    private bool wasDead;

    private void UpdateDeath(float dt)
    {
        bool dead = bound.IsDead;

        if (dead && !wasDead)
            ZimboSfx.PlayUi(ZimboSfx.Kind.Death);

        wasDead = dead;
        deathAlpha = Mathf.MoveTowards(deathAlpha, dead ? 1f : 0f, dt * (dead ? 1.5f : 4f));
        SetGroup(deathGroup, deathAlpha);

        if (!dead)
            return;

        float reviveLeft = bound.ReviveSecondsLeft;
        bool canRevive = bound.CanRevive;

        if (reviveButton)
        {
            reviveButton.gameObject.SetActive(reviveLeft > 0f);
            reviveButton.interactable = canRevive;
        }

        if (reviveLabel)
        {
            int cost = bound.ReviveCost;
            int affordable = bound.Money >= cost ? 1 : 0;
            int seconds = affordable == 1 ? Mathf.CeilToInt(reviveLeft) : 0;

            if (cost != shownReviveCost ||
                affordable != shownReviveAffordable ||
                seconds != shownReviveSeconds)
            {
                shownReviveCost = cost;
                shownReviveAffordable = affordable;
                shownReviveSeconds = seconds;
                reviveLabel.text = affordable == 1
                    ? "Revive Here  $" + cost + "  (" + seconds + ")"
                    : "Need $" + cost + " to revive";
            }
        }

        if (deathTimerText)
        {
            float auto = bound.AutoRespawnSecondsLeft;
            int autoSeconds = auto > 0f ? Mathf.CeilToInt(auto) : 0;

            if (autoSeconds != shownAutoRespawnSeconds)
            {
                shownAutoRespawnSeconds = autoSeconds;
                deathTimerText.text = auto > 0f
                    ? "Your items will drop here.  Auto respawn in " + autoSeconds
                    : "Your items will drop here.";
            }
        }
    }

    private void UpdateWorldEvents(float dt, float pulse)
    {
        ZimboOnlineWorldTime clock = ZimboOnlineWorldTime.Instance;
        bool blood = clock && clock.IsReady && clock.IsBloodMoonNight;

        if (blood && !wasBloodMoon)
        {
            bloodBanner = 4f;
            ZimboSfx.PlayUi(ZimboSfx.Kind.BloodMoon);
            ZimboCameraShake.Add(0.35f);
        }

        wasBloodMoon = blood;
        bloodBanner = Mathf.Max(0f, bloodBanner - dt);
        bloodTint = Mathf.MoveTowards(bloodTint, blood ? 1f : 0f, dt * 0.5f);

        if (bloodMoonText)
        {
            if (bloodBanner > 0f)
            {
                float elapsed = 4f - bloodBanner;
                bloodMoonText.text = "THE BLOOD MOON RISES";
                bloodMoonText.fontSize = 72f;
                bloodMoonText.alpha = Mathf.Clamp01(bloodBanner);
                bloodMoonText.rectTransform.localScale = Vector3.one * (elapsed < 0.3f ? Mathf.Lerp(1.8f, 1f, elapsed / 0.3f) : 1f);
            }
            else
            {
                bloodMoonText.alpha = 0f;
            }
        }

        // Nhãn nhỏ góc trên trái suốt đêm Blood Moon (không đè thanh XP).
        if (bloodMoonTag)
            bloodMoonTag.alpha = blood && bloodBanner <= 0f ? 0.6f + 0.4f * pulse : 0f;

        ZimboDayNightWeather currentWeather = ZimboDayNightWeather.Instance;
        int weatherKey = currentWeather ? (int)currentWeather.CurrentWeather : -1;
        int dayKey = clock && clock.IsReady ? (clock.IsNighttime ? 1 : 0) : -1;

        if (weatherText &&
            (weatherKey != shownWeather || dayKey != shownDayState))
        {
            shownWeather = weatherKey;
            shownDayState = dayKey;

            ZimboDayNightWeather weather = currentWeather;
            string label = string.Empty;

            if (weather)
            {
                switch (weather.CurrentWeather)
                {
                    case ZimboDayNightWeather.Weather.Cloudy: label = "Cloudy"; break;
                    case ZimboDayNightWeather.Weather.Rain: label = "Rain"; break;
                    case ZimboDayNightWeather.Weather.Storm: label = "Storm"; break;
                    case ZimboDayNightWeather.Weather.Fog: label = "Fog"; break;
                    default: label = "Clear"; break;
                }
            }

            if (clock && clock.IsReady)
                label = (clock.IsNighttime ? "Night" : "Day") + "  -  " + label;

            weatherText.text = label;
        }
    }

    private string ItemName(string itemId)
    {
        if (inventory &&
            inventory.Database &&
            !string.IsNullOrEmpty(itemId) &&
            inventory.Database.TryGetItem(itemId, out ZimboItemDefinition item) &&
            item)
        {
            return item.DisplayName;
        }

        return itemId ?? string.Empty;
    }

    private static void SetGroup(CanvasGroup group, float alpha)
    {
        if (!group)
            return;

        group.alpha = alpha;
        bool visible = alpha > 0.5f;
        group.interactable = visible;
        group.blocksRaycasts = visible;
    }

    private static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        float x = t - 1f;
        return 1f + c3 * x * x * x + c1 * x * x;
    }

    private static Sprite CreateVignetteSprite()
    {
        const int size = 128;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f;
                float dy = (y + 0.5f) / size * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy) / 1.41421f;
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 1f, d));
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }

        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    // ==================================================
    // DỰNG GIAO DIỆN (Editor)
    // ==================================================

    /// <summary>
    /// Dựng HUD trong Canvas của Menu (gọi từ công cụ Editor).
    /// </summary>
    public static ZimboSurvivalHUD Build(ZimboMenuUIBuilder ui, RectTransform canvas)
    {
        ZimboGameMenuStyle style = ui.Style;

        GameObject layer = new GameObject("SurvivalHUD", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster), typeof(CanvasGroup));
        layer.transform.SetParent(canvas, false);
        RectTransform layerRect = (RectTransform)layer.transform;
        ZimboMenuUIBuilder.Stretch(layerRect);

        Canvas layerCanvas = layer.GetComponent<Canvas>();
        layerCanvas.overrideSorting = true;
        layerCanvas.sortingOrder = 30;

        ZimboSurvivalHUD hud = layer.AddComponent<ZimboSurvivalHUD>();
        hud.rootGroup = layer.GetComponent<CanvasGroup>();
        hud.rootGroup.alpha = 1f; // Hiện trong Editor để chỉnh; khi chơi tự ẩn tới khi có Player.
        hud.rootGroup.blocksRaycasts = true;
        hud.rootGroup.interactable = true;

        // Viền tối (vẽ dưới cùng).
        hud.vignette = NewImage("Vignette", layerRect, null, new Color(0f, 0f, 0f, 0f));
        ZimboMenuUIBuilder.Stretch(hud.vignette.rectTransform);
        hud.vignette.enabled = false;
        hud.builtVersion = HudVersion;

        // Blood Moon + thời tiết.
        hud.bloodMoonText = Label(ui, layerRect, string.Empty, 72f, new Color(1f, 0.22f, 0.18f), TextAlignmentOptions.Center);
        hud.bloodMoonText.font = ui.TitleFont;
        RectTransform bloodRect = hud.bloodMoonText.rectTransform;
        bloodRect.anchorMin = bloodRect.anchorMax = new Vector2(0.5f, 0.5f);
        bloodRect.sizeDelta = new Vector2(1400f, 120f);
        hud.bloodMoonText.alpha = 0f;

        // ---- Bố cục (Canvas 1920x1080) ----
        // Dưới trái: thanh HP có sẵn (x100-500, y~87-162) -> Đói/Khát cùng hàng bên phải.
        // Trái giữa: Hotbar dọc. Trên phải: đồng hồ World. Trên giữa: XP.
        // => Tiền + thời tiết + Blood Moon ở trên trái; Đạn ở dưới phải.
        ZimboHudSkin skin = ZimboHudSkin.Load();
        hud.skin = skin;

        if (skin)
            hud.hungerColor = hud.thirstColor = Color.white;

        // Tiền: góc trên trái.
        hud.moneyRoot = NewPanel(ui, skin, layerRect, "Money", new Vector2(0f, 1f), new Vector2(40f, -36f), new Vector2(250f, 76f), new Vector2(0f, 1f));
        hud.moneyIcon = NewImage("Coin", hud.moneyRoot, null, Color.white);
        RectTransform coinRect = hud.moneyIcon.rectTransform;
        coinRect.anchorMin = coinRect.anchorMax = new Vector2(0f, 0.5f);
        coinRect.pivot = new Vector2(0f, 0.5f);
        coinRect.sizeDelta = new Vector2(44f, 44f);
        coinRect.anchoredPosition = new Vector2(18f, 0f);
        hud.moneyIcon.preserveAspect = true;
        hud.moneyIcon.enabled = false;

        hud.moneyText = Label(ui, hud.moneyRoot, "$ 0", style.bodyFontSize * 0.85f, new Color(1f, 0.86f, 0.3f), TextAlignmentOptions.Left);
        RectTransform moneyTextRect = hud.moneyText.rectTransform;
        ZimboMenuUIBuilder.Stretch(moneyTextRect);
        moneyTextRect.offsetMin = new Vector2(74f, 0f);
        moneyTextRect.offsetMax = new Vector2(-12f, 0f);

        hud.moneyGainText = Label(ui, hud.moneyRoot, "+$0", style.smallFontSize * 0.85f, new Color(0.6f, 1f, 0.5f), TextAlignmentOptions.Center);
        RectTransform gainRect = hud.moneyGainText.rectTransform;
        gainRect.anchorMin = gainRect.anchorMax = new Vector2(0.5f, 0f);
        gainRect.sizeDelta = new Vector2(240f, 40f);

        // Thời tiết + nhãn Blood Moon: dưới ô tiền.
        hud.weatherText = Label(ui, layerRect, string.Empty, style.smallFontSize * 0.7f, style.mutedTextColor, TextAlignmentOptions.Left);
        RectTransform weatherRect = hud.weatherText.rectTransform;
        weatherRect.anchorMin = weatherRect.anchorMax = new Vector2(0f, 1f);
        weatherRect.pivot = new Vector2(0f, 1f);
        weatherRect.sizeDelta = new Vector2(420f, 36f);
        weatherRect.anchoredPosition = new Vector2(46f, -150f);

        hud.bloodMoonTag = Label(ui, layerRect, "BLOOD MOON", style.smallFontSize * 0.8f, new Color(1f, 0.25f, 0.2f), TextAlignmentOptions.Left);
        RectTransform tagRect = hud.bloodMoonTag.rectTransform;
        tagRect.anchorMin = tagRect.anchorMax = new Vector2(0f, 1f);
        tagRect.pivot = new Vector2(0f, 1f);
        tagRect.sizeDelta = new Vector2(420f, 40f);
        tagRect.anchoredPosition = new Vector2(46f, -188f);
        hud.bloodMoonTag.alpha = 0f;

        // Đói / Khát: cùng hàng, bên phải thanh HP (trên là Hotbar dọc nên không xếp chồng).
        if (skin && skin.hungerBar && skin.thirstBar)
        {
            hud.hungerRow = ZimboHudSkin.BuildBar(skin, layerRect, "Hunger", skin.hungerBar, skin.hungerFill, new Vector2(515f, 84f), 300f, out hud.hungerFill);
            hud.thirstRow = ZimboHudSkin.BuildBar(skin, layerRect, "Thirst", skin.thirstBar, skin.thirstFill, new Vector2(827f, 84f), 300f, out hud.thirstFill);
        }
        else
        {
            hud.hungerRow = BuildBar(ui, layerRect, "FOOD", new Vector2(100f, 168f), hud.hungerColor, out hud.hungerFill);
            hud.thirstRow = BuildBar(ui, layerRect, "WATER", new Vector2(470f, 168f), hud.thirstColor, out hud.thirstFill);
        }

        // Đạn: góc dưới phải, hàng viên đạn + số.
        hud.ammoRoot = NewPanel(ui, skin, layerRect, "Ammo", new Vector2(1f, 0f), new Vector2(-40f, 40f), new Vector2(360f, 132f), new Vector2(1f, 0f));

        GameObject bulletsGo = new GameObject("Bullets", typeof(RectTransform));
        bulletsGo.transform.SetParent(hud.ammoRoot, false);
        hud.ammoBullets = (RectTransform)bulletsGo.transform;
        hud.ammoBullets.anchorMin = new Vector2(0f, 0.5f);
        hud.ammoBullets.anchorMax = new Vector2(1f, 1f);
        hud.ammoBullets.offsetMin = new Vector2(22f, 0f);
        hud.ammoBullets.offsetMax = new Vector2(-22f, -14f);

        for (int i = 0; i < MaxAmmoIcons; i++)
        {
            Image bullet = NewImage("Bullet_" + i, hud.ammoBullets, skin ? skin.pistolBullet : null, Color.white);
            RectTransform bulletRect = bullet.rectTransform;
            bulletRect.anchorMin = bulletRect.anchorMax = new Vector2(0.5f, 0.5f);
            bulletRect.sizeDelta = new Vector2(24f, 46f);
            bullet.preserveAspect = true;
            bullet.gameObject.SetActive(false);
            hud.ammoIcons[i] = bullet;
        }

        hud.ammoText = Label(ui, hud.ammoRoot, "0 / 0", style.bodyFontSize, Color.white, TextAlignmentOptions.Center);
        RectTransform ammoRect = hud.ammoText.rectTransform;
        ammoRect.anchorMin = new Vector2(0f, 0f);
        ammoRect.anchorMax = new Vector2(1f, 0.5f);
        ammoRect.offsetMin = new Vector2(0f, 8f);
        ammoRect.offsetMax = Vector2.zero;

        hud.ammoStateText = Label(ui, hud.ammoRoot, string.Empty, style.smallFontSize * 0.85f, Color.white, TextAlignmentOptions.Center);
        RectTransform stateRect = hud.ammoStateText.rectTransform;
        stateRect.anchorMin = stateRect.anchorMax = new Vector2(0.5f, 1f);
        stateRect.sizeDelta = new Vector2(340f, 40f);
        stateRect.anchoredPosition = new Vector2(0f, 24f);

        // Tiến trình ăn/uống: dưới tâm màn hình.
        GameObject useGo = new GameObject("UseProgress", typeof(RectTransform), typeof(CanvasGroup));
        useGo.transform.SetParent(layerRect, false);
        RectTransform useRect = (RectTransform)useGo.transform;
        useRect.anchorMin = useRect.anchorMax = new Vector2(0.5f, 0.5f);
        useRect.sizeDelta = new Vector2(240f, 56f);
        useRect.anchoredPosition = new Vector2(0f, -120f);
        hud.useGroup = useGo.GetComponent<CanvasGroup>();
        hud.useGroup.blocksRaycasts = false;
        hud.useLabel = Label(ui, useRect, "EATING", style.smallFontSize, style.textColor, TextAlignmentOptions.Center);
        RectTransform useLabelRect = hud.useLabel.rectTransform;
        useLabelRect.anchorMin = new Vector2(0f, 0.5f);
        useLabelRect.anchorMax = new Vector2(1f, 1f);
        useLabelRect.offsetMin = useLabelRect.offsetMax = Vector2.zero;
        Image useBack = NewImage("Back", useRect, style.pixelSprite, new Color(0f, 0f, 0f, 0.7f));
        RectTransform useBackRect = useBack.rectTransform;
        useBackRect.anchorMin = new Vector2(0f, 0f);
        useBackRect.anchorMax = new Vector2(1f, 0.4f);
        useBackRect.offsetMin = useBackRect.offsetMax = Vector2.zero;
        hud.useFill = NewImage("Fill", useBackRect, style.pixelSprite, new Color(0.95f, 0.8f, 0.35f));
        MakeFill(hud.useFill, 3f);

        // Thông báo ngắn.
        hud.toastText = Label(ui, layerRect, string.Empty, style.bodyFontSize * 0.8f, Color.white, TextAlignmentOptions.Center);
        RectTransform toastRect = hud.toastText.rectTransform;
        toastRect.anchorMin = toastRect.anchorMax = new Vector2(0.5f, 0.5f);
        toastRect.sizeDelta = new Vector2(800f, 60f);
        toastRect.anchoredPosition = new Vector2(0f, -190f);

        // Màn hình chết.
        GameObject deathGo = new GameObject("DeathScreen", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
        deathGo.transform.SetParent(layerRect, false);
        RectTransform deathRect = (RectTransform)deathGo.transform;
        ZimboMenuUIBuilder.Stretch(deathRect);
        Image deathBack = deathGo.GetComponent<Image>();
        deathBack.color = new Color(0.18f, 0.01f, 0.02f, 0.72f);
        hud.deathGroup = deathGo.GetComponent<CanvasGroup>();

        TMP_Text died = Label(ui, deathRect, "YOU DIED", style.titleFontSize * 1.3f, new Color(0.95f, 0.2f, 0.18f), TextAlignmentOptions.Center);
        died.font = ui.TitleFont;
        RectTransform diedRect = died.rectTransform;
        diedRect.anchorMin = diedRect.anchorMax = new Vector2(0.5f, 0.5f);
        diedRect.sizeDelta = new Vector2(1200f, 160f);
        diedRect.anchoredPosition = new Vector2(0f, 170f);

        hud.deathTimerText = Label(ui, deathRect, string.Empty, style.smallFontSize, style.mutedTextColor, TextAlignmentOptions.Center);
        RectTransform timerRect = hud.deathTimerText.rectTransform;
        timerRect.anchorMin = timerRect.anchorMax = new Vector2(0.5f, 0.5f);
        timerRect.sizeDelta = new Vector2(1200f, 50f);
        timerRect.anchoredPosition = new Vector2(0f, 70f);

        hud.reviveButton = ui.CreateButton(deathRect, "Revive Here", 620f);
        RectTransform reviveRect = (RectTransform)hud.reviveButton.transform;
        reviveRect.anchorMin = reviveRect.anchorMax = new Vector2(0.5f, 0.5f);
        reviveRect.sizeDelta = new Vector2(620f, 96f);
        reviveRect.anchoredPosition = new Vector2(0f, -30f);
        hud.reviveLabel = hud.reviveButton.GetComponentInChildren<TMP_Text>(true);

        hud.respawnButton = ui.CreateButton(deathRect, "Respawn", 620f);
        RectTransform respawnRect = (RectTransform)hud.respawnButton.transform;
        respawnRect.anchorMin = respawnRect.anchorMax = new Vector2(0.5f, 0.5f);
        respawnRect.sizeDelta = new Vector2(620f, 96f);
        respawnRect.anchoredPosition = new Vector2(0f, -130f);

        hud.deathGroup.alpha = 0f;
        hud.deathGroup.blocksRaycasts = false;
        hud.deathGroup.interactable = false;

        return hud;
    }

#if UNITY_EDITOR
    /// <summary>Remove the duplicate coordinate label that used to be added under SurvivalHUD.</summary>
    public bool RemoveDuplicateCoordinatesInSceneEditor()
    {
        Transform duplicate = transform.Find("WorldCoordinates");
        if (!duplicate)
            return false;

        UnityEditor.Undo.DestroyObjectImmediate(duplicate.gameObject);
        UnityEditor.EditorUtility.SetDirty(this);
        return true;
    }

    /// <summary>Repairs saved death buttons whose RectTransforms were left at Unity's 100x100 default.</summary>
    public bool EnsureDeathButtonsLayoutInSceneEditor()
    {
        bool changed = ConfigureDeathButtonsLayout();
        if (changed)
        {
            UnityEditor.EditorUtility.SetDirty(this);
            if (respawnButton)
            {
                UnityEditor.EditorUtility.SetDirty(respawnButton);
                UnityEditor.EditorUtility.SetDirty(respawnButton.transform);
            }
            if (reviveButton)
            {
                UnityEditor.EditorUtility.SetDirty(reviveButton);
                UnityEditor.EditorUtility.SetDirty(reviveButton.transform);
            }
        }
        return changed;
    }

    private bool ConfigureDeathButtonsLayout()
    {
        bool changed = false;
        changed |= ConfigureDeathButton(respawnButton, "Respawn", new Vector2(0f, -130f));
        changed |= ConfigureDeathButton(reviveButton, "Revive Here", new Vector2(0f, -30f));
        return changed;
    }

    private static bool ConfigureDeathButton(Button button, string name, Vector2 position)
    {
        if (!button)
            return false;

        RectTransform rect = button.transform as RectTransform;
        bool changed = rect.sizeDelta != new Vector2(620f, 96f) || rect.anchoredPosition != position;
        button.gameObject.name = "Button_" + name.Replace(" ", string.Empty);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(620f, 96f);
        rect.anchoredPosition = position;

        LayoutElement layout = button.GetComponent<LayoutElement>();
        if (layout)
        {
            layout.minWidth = 620f;
            layout.preferredWidth = 620f;
            layout.minHeight = 96f;
            layout.preferredHeight = 96f;
        }

        TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
        if (label)
        {
            ZimboUIFit.FitLabel(label, 20f);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
        }

        return changed;
    }
#endif

    private static RectTransform BuildBar(
        ZimboMenuUIBuilder ui,
        RectTransform parent,
        string label,
        Vector2 position,
        Color color,
        out Image fill)
    {
        ZimboGameMenuStyle style = ui.Style;
        RectTransform row = NewPanel(ui, null, parent, "Bar_" + label, Vector2.zero, position, new Vector2(360f, 40f), new Vector2(0f, 0f));

        TMP_Text text = Label(ui, row, label, style.smallFontSize * 0.75f, color, TextAlignmentOptions.Left);
        RectTransform textRect = text.rectTransform;
        textRect.anchorMin = new Vector2(0f, 0f);
        textRect.anchorMax = new Vector2(0f, 1f);
        textRect.sizeDelta = new Vector2(100f, 0f);
        textRect.anchoredPosition = new Vector2(62f, 0f);

        Image back = NewImage("Back", row, style.pixelSprite, new Color(0f, 0f, 0f, 0.6f));
        RectTransform backRect = back.rectTransform;
        backRect.anchorMin = new Vector2(0f, 0f);
        backRect.anchorMax = new Vector2(1f, 1f);
        backRect.offsetMin = new Vector2(118f, 10f);
        backRect.offsetMax = new Vector2(-12f, -10f);

        fill = NewImage("Fill", backRect, style.pixelSprite, color);
        MakeFill(fill, 2f);
        return row;
    }

    private static void MakeFill(Image fill, float inset)
    {
        RectTransform rect = fill.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(inset, inset);
        rect.offsetMax = new Vector2(-inset, -inset);
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = 0;
        fill.fillAmount = 1f;
    }

    private static RectTransform NewPanel(
        ZimboMenuUIBuilder ui,
        ZimboHudSkin skin,
        RectTransform parent,
        string name,
        Vector2 anchor,
        Vector2 position,
        Vector2 size,
        Vector2 pivot)
    {
        Image image = NewImage(name, parent, null, new Color(0.05f, 0.04f, 0.05f, 0.78f));

        if (skin && skin.panel)
        {
            image.color = new Color(1f, 1f, 1f, 0.94f);
            ZimboHudSkin.Apply(image, skin.panel, skin.panelScale);
        }
        else
        {
            ui.ApplySliced(image, ui.Style.panelSprite);
        }
        RectTransform rect = image.rectTransform;
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        return rect;
    }

    private static Image NewImage(string name, RectTransform parent, Sprite sprite, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Image image = go.GetComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static TMP_Text Label(
        ZimboMenuUIBuilder ui,
        RectTransform parent,
        string text,
        float size,
        Color color,
        TextAlignmentOptions alignment)
    {
        GameObject go = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.font = ui.BodyFont;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.raycastTarget = false;
        tmp.richText = true;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        return tmp;
    }
}
