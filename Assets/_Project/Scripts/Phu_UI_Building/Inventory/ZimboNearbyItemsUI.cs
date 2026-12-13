using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Quản lý danh sách vật phẩm gần Player local.
///
/// Nearby trượt từ mép phải màn hình.
/// Inventory trượt từ mép trái màn hình.
///
/// Cung cấp vùng màn hình không bị UI che
/// để Camera Follow tự căn chỉnh Player.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(100)]
public sealed class ZimboNearbyItemsUI : MonoBehaviour
{
    [Header("1. Giao diện")]

    [Tooltip("Inventory UI của Player local.")]
    [SerializeField]
    private ZimboOnlineInventoryUI inventoryUI;

    [Tooltip("Panel Nearby nằm sát mép phải màn hình.")]
    [SerializeField]
    private GameObject nearbyPanel;

    [Tooltip("Content chứa các Slot vật phẩm Nearby.")]
    [SerializeField]
    private RectTransform nearbyContent;

    [Tooltip("Slot mẫu dùng để sinh danh sách vật phẩm.")]
    [SerializeField]
    private ZimboNearbySlotView slotTemplate;

    [Tooltip(
        "HotbarPanel nằm trong InventorySlideRoot.\n" +
        "Camera sử dụng cạnh phải Hotbar để tính " +
        "giới hạn bên trái của vùng màn hình trống."
    )]
    [SerializeField]
    private RectTransform hotbarPanel;

    [Header("2. Animation")]

    [Tooltip(
        "Thời gian trượt Nearby, đơn vị giây.\n" +
        "Nên bằng Slide Duration của Inventory UI " +
        "để hai Panel mở và đóng cùng thời gian.\n" +
        "Đặt 0 để tắt animation."
    )]
    [SerializeField]
    [Min(0f)]
    private float slideDuration = 0.22f;

    [Tooltip(
        "Khoảng cách bổ sung khi Nearby trượt " +
        "ra ngoài mép phải màn hình.\n" +
        "Đơn vị RectTransform.\n" +
        "Tăng nếu viền Panel vẫn còn xuất hiện " +
        "khi Inventory đã đóng."
    )]
    [SerializeField]
    [Min(0f)]
    private float closedExtraOffset = 16f;

    [Header("3. Debug")]

    [Tooltip("Ghi thông tin liên kết Player local.")]
    [SerializeField]
    private bool logNearby = false;

    private ZimboOnlineItemPickup pickup;

    private RectTransform panelRect;
    private CanvasGroup panelCanvasGroup;

    private Vector2 openPosition;

    private float slideProgress;

    private bool layoutInitialized;

    private readonly Vector3[] worldCorners =
        new Vector3[4];

    private readonly Dictionary<
        ZimboWorldItem,
        ZimboNearbySlotView
    > activeSlots =
        new Dictionary<
            ZimboWorldItem,
            ZimboNearbySlotView
        >();

    private readonly Stack<ZimboNearbySlotView>
        pooledSlots =
            new Stack<ZimboNearbySlotView>();

    private readonly HashSet<ZimboWorldItem>
        visibleItems =
            new HashSet<ZimboWorldItem>();

    private readonly List<ZimboWorldItem>
        removedItems =
            new List<ZimboWorldItem>();

    private void Awake()
    {
        ResolveUIReferences();

        if (slotTemplate)
            slotTemplate.gameObject.SetActive(false);

        if (panelRect)
        {
            // Vị trí trong Prefab là vị trí mở.
            openPosition =
                panelRect.anchoredPosition;

            layoutInitialized = true;

            slideProgress = 0f;

            ApplySlidePosition();
        }

        SetInteractionEnabled(false);
        SetPanelVisible(false);
    }

    private void ResolveUIReferences()
    {
        if (!inventoryUI)
        {
            inventoryUI =
                GetComponentInParent<
                    ZimboOnlineInventoryUI
                >(true);
        }

        if (!hotbarPanel && inventoryUI)
        {
            Transform found =
                inventoryUI.transform.Find(
                    "InventorySlideRoot/HotbarPanel"
                );

            hotbarPanel = found as RectTransform;
        }

        if (!nearbyPanel)
            return;

        panelRect =
            nearbyPanel.GetComponent<RectTransform>();

        panelCanvasGroup =
            nearbyPanel.GetComponent<CanvasGroup>();

        if (!panelCanvasGroup)
        {
            panelCanvasGroup =
                nearbyPanel.AddComponent<CanvasGroup>();
        }
    }

    private void LateUpdate()
    {
        if (!inventoryUI ||
            !nearbyPanel ||
            !layoutInitialized)
        {
            return;
        }

        if (!ResolveLocalPickup())
        {
            ResetNearby();

            return;
        }

        bool inventoryOpen =
            inventoryUI.IsInventoryOpen;

        // Khi Inventory mở, cập nhật các vật phẩm
        // theo khoảng cách thực tế của Player.
        if (inventoryOpen)
        {
            RefreshNearby();
        }

        bool shouldOpen =
            inventoryOpen &&
            activeSlots.Count > 0;

        // Khi đóng Inventory, giữ danh sách cũ
        // cho đến khi animation trượt hoàn tất.
        UpdateSlide(shouldOpen);

        SetInteractionEnabled(
            shouldOpen &&
            slideProgress > 0f
        );

        if (!shouldOpen &&
            slideProgress <= 0f)
        {
            SetPanelVisible(false);

            ReleaseAllSlots();
        }
    }

    /// <summary>
    /// Tìm Pickup của Player local.
    /// Không điều khiển Player từ xa.
    /// </summary>
    private bool ResolveLocalPickup()
    {
        if (pickup &&
            pickup.IsSpawned &&
            pickup.IsOwner &&
            pickup.IsClient)
        {
            return true;
        }

        pickup = null;

        NetworkManager manager =
            NetworkManager.Singleton;

        if (!manager ||
            !manager.IsListening ||
            !manager.IsClient ||
            manager.LocalClient == null)
        {
            return false;
        }

        NetworkObject player =
            manager.LocalClient.PlayerObject;

        if (!player)
            return false;

        pickup =
            player.GetComponent<
                ZimboOnlineItemPickup
            >();

        if (!pickup ||
            !pickup.IsSpawned ||
            !pickup.IsOwner)
        {
            pickup = null;

            return false;
        }

        if (logNearby)
        {
            Debug.Log(
                "[Zimbo Nearby] Đã liên kết Player local.",
                this
            );
        }

        return true;
    }

    // ==================================================
    // DANH SÁCH VẬT PHẨM
    // ==================================================

    private void RefreshNearby()
    {
        if (!nearbyContent ||
            !slotTemplate ||
            !pickup)
        {
            return;
        }

        IReadOnlyList<ZimboWorldItem> items =
            pickup.NearbyItems;

        visibleItems.Clear();

        for (int i = 0; i < items.Count; i++)
        {
            ZimboWorldItem item = items[i];

            if (!item || !item.IsAvailable)
                continue;

            visibleItems.Add(item);
        }

        removedItems.Clear();

        foreach (var entry in activeSlots)
        {
            if (!entry.Key ||
                !visibleItems.Contains(entry.Key))
            {
                removedItems.Add(entry.Key);
            }
        }

        foreach (ZimboWorldItem item in removedItems)
        {
            ReleaseSlot(item);
        }

        int siblingIndex = 0;

        // NearbyItems đã được sắp xếp
        // từ vật phẩm gần nhất đến xa nhất.
        for (int i = 0; i < items.Count; i++)
        {
            ZimboWorldItem item = items[i];

            if (!item || !item.IsAvailable)
                continue;

            if (!activeSlots.TryGetValue(
                item,
                out ZimboNearbySlotView slot))
            {
                slot = GetSlot();

                if (!slot)
                    continue;

                slot.Initialize(this, item);

                activeSlots.Add(item, slot);
            }

            if (slot.transform.GetSiblingIndex() !=
                siblingIndex)
            {
                slot.transform.SetSiblingIndex(
                    siblingIndex
                );
            }

            slot.Refresh();

            siblingIndex++;
        }
    }

    private ZimboNearbySlotView GetSlot()
    {
        ZimboNearbySlotView slot = null;

        while (pooledSlots.Count > 0 && !slot)
        {
            slot = pooledSlots.Pop();
        }

        if (!slot)
        {
            slot = Instantiate(
                slotTemplate,
                nearbyContent,
                false
            );
        }

        slot.gameObject.SetActive(true);

        return slot;
    }

    private void ReleaseSlot(ZimboWorldItem item)
    {
        if (!activeSlots.TryGetValue(
            item,
            out ZimboNearbySlotView slot))
        {
            return;
        }

        activeSlots.Remove(item);

        if (!slot)
            return;

        slot.Clear();

        slot.gameObject.SetActive(false);

        pooledSlots.Push(slot);
    }

    private void ReleaseAllSlots()
    {
        foreach (var entry in activeSlots)
        {
            ZimboNearbySlotView slot =
                entry.Value;

            if (!slot)
                continue;

            slot.Clear();

            slot.gameObject.SetActive(false);

            pooledSlots.Push(slot);
        }

        activeSlots.Clear();
        visibleItems.Clear();
        removedItems.Clear();
    }

    // ==================================================
    // NHẶT VẬT PHẨM
    // ==================================================

    public void RequestPickup(ZimboWorldItem item)
    {
        if (!inventoryUI ||
            !inventoryUI.IsInventoryOpen ||
            inventoryUI.IsDragging ||
            inventoryUI.IsTransferPending ||
            !item ||
            !item.IsAvailable ||
            !ResolveLocalPickup())
        {
            return;
        }

        pickup.RequestPickupItem(item);
    }

    // ==================================================
    // ANIMATION TRƯỢT TỪ MÉP PHẢI
    // ==================================================

    private void UpdateSlide(bool open)
    {
        float target = open ? 1f : 0f;

        if (open)
            SetPanelVisible(true);

        slideProgress = slideDuration <= 0f
            ? target
            : Mathf.MoveTowards(
                slideProgress,
                target,
                Time.unscaledDeltaTime /
                slideDuration
            );

        ApplySlidePosition();
    }

    private void ApplySlidePosition()
    {
        if (!panelRect)
            return;

        // Panel sử dụng Anchor và Pivot bên phải.
        // Khi đóng, dịch toàn bộ chiều rộng Panel
        // ra ngoài mép phải màn hình.
        float closedX =
            panelRect.rect.width *
            Mathf.Abs(panelRect.localScale.x) +
            closedExtraOffset;

        float eased = Mathf.SmoothStep(
            0f,
            1f,
            slideProgress
        );

        Vector2 position = openPosition;

        position.x = Mathf.Lerp(
            closedX,
            openPosition.x,
            eased
        );

        panelRect.anchoredPosition = position;
    }

    private void SetPanelVisible(bool visible)
    {
        if (nearbyPanel &&
            nearbyPanel.activeSelf != visible)
        {
            nearbyPanel.SetActive(visible);
        }
    }

    private void SetInteractionEnabled(bool enabled)
    {
        if (!panelCanvasGroup)
            return;

        panelCanvasGroup.interactable = enabled;
        panelCanvasGroup.blocksRaycasts = enabled;
    }

    // ==================================================
    // CUNG CẤP VÙNG MÀN HÌNH TRỐNG CHO CAMERA
    // ==================================================

    /// <summary>
    /// Tính giới hạn ngang của vùng không bị UI che.
    ///
    /// Giá trị trả về theo tọa độ Viewport Camera:
    /// 0 là mép trái, 1 là mép phải.
    ///
    /// Tính theo RectTransform thực tế,
    /// tương thích với Canvas Scaler.
    /// </summary>
    public bool TryGetFramingBounds(
        Camera targetCamera,
        out float left,
        out float right)
    {
        left = 0f;
        right = 1f;

        if (!targetCamera ||
            !inventoryUI ||
            !inventoryUI.IsInventoryOpen ||
            !hotbarPanel)
        {
            return false;
        }

        Rect cameraPixels =
            targetCamera.pixelRect;

        if (cameraPixels.width <= 0f)
            return false;

        // Cạnh phải Hotbar là điểm kết thúc
        // của cụm Inventory bên trái.
        if (TryGetScreenBounds(
            hotbarPanel,
            out _,
            out float hotbarRight))
        {
            left = Mathf.Clamp01(
                (hotbarRight - cameraPixels.xMin) /
                cameraPixels.width
            );
        }

        // Nếu Nearby đang xuất hiện, sử dụng
        // cạnh trái của nó làm giới hạn bên phải.
        if (nearbyPanel &&
            nearbyPanel.activeInHierarchy &&
            panelRect &&
            TryGetScreenBounds(
                panelRect,
                out float nearbyLeft,
                out _))
        {
            right = Mathf.Clamp01(
                (nearbyLeft - cameraPixels.xMin) /
                cameraPixels.width
            );
        }

        // Không có đủ vùng trống nếu hai UI chồng nhau.
        return right > left;
    }

    private bool TryGetScreenBounds(
        RectTransform rect,
        out float minX,
        out float maxX)
    {
        minX = float.PositiveInfinity;
        maxX = float.NegativeInfinity;

        if (!rect)
            return false;

        Canvas canvas =
            rect.GetComponentInParent<Canvas>();

        if (!canvas)
            return false;

        Canvas rootCanvas = canvas.rootCanvas;

        Camera uiCamera = null;

        if (rootCanvas.renderMode !=
            RenderMode.ScreenSpaceOverlay)
        {
            uiCamera = rootCanvas.worldCamera;

            if (!uiCamera)
                return false;
        }

        rect.GetWorldCorners(worldCorners);

        for (int i = 0; i < worldCorners.Length; i++)
        {
            Vector2 screenPoint =
                RectTransformUtility.WorldToScreenPoint(
                    uiCamera,
                    worldCorners[i]
                );

            minX = Mathf.Min(minX, screenPoint.x);
            maxX = Mathf.Max(maxX, screenPoint.x);
        }

        return true;
    }

    // ==================================================
    // DỌN TRẠNG THÁI
    // ==================================================

    private void ResetNearby()
    {
        ReleaseAllSlots();

        slideProgress = 0f;

        if (layoutInitialized)
            ApplySlidePosition();

        SetInteractionEnabled(false);
        SetPanelVisible(false);
    }

    private void OnDisable()
    {
        ResetNearby();

        pickup = null;
    }

    private void OnValidate()
    {
        slideDuration =
            Mathf.Max(0f, slideDuration);

        closedExtraOffset =
            Mathf.Max(0f, closedExtraOffset);
    }
}