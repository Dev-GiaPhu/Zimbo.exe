using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Điều khiển Inventory UI trong Canvas cha.
///
/// Tạm ẩn Item tại ô nguồn khi kéo.
/// Tạm cất vũ khí nếu kéo từ Hotbar đang chọn.
/// Khôi phục trang bị sau khi Server xác nhận kết quả.
///
/// Không cho thao tác UI đồng thời kích hoạt
/// input bắn, đánh hoặc nạp đạn.
/// </summary>
[DisallowMultipleComponent]
public sealed class ZimboOnlineInventoryUI : MonoBehaviour
{
    [Header("1. Inventory")]

    [Tooltip("Panel nền và nội dung của Inventory.")]
    [SerializeField]
    private GameObject inventoryPanel;

    [Tooltip("Các ô Inventory được thiết kế sẵn.")]
    [SerializeField]
    private ZimboInventorySlotView[] bagSlots;

    [Tooltip("Bốn ô Hotbar theo thứ tự từ trên xuống.")]
    [SerializeField]
    private ZimboInventorySlotView[] hotbarSlots;

    [Tooltip("Grid Content trong Scroll View.")]
    [SerializeField]
    private RectTransform bagContent;

    [Tooltip(
        "Slot mẫu dùng khi Server mở rộng sức chứa.\n" +
        "Slot mới kế thừa thiết kế từ Slot này."
    )]
    [SerializeField]
    private ZimboInventorySlotView bagSlotTemplate;

    [Tooltip("Text trạng thái, có thể để trống.")]
    [SerializeField]
    private TMP_Text statusText;

    [Header("2. Animation trượt")]

    [Tooltip(
        "RectTransform chứa InventoryPanel và HotbarPanel.\n" +
        "Vị trí trong Editor là vị trí khi mở túi."
    )]
    [SerializeField]
    private RectTransform slideRoot;

    [Tooltip("RectTransform chứa Hotbar dọc.")]
    [SerializeField]
    private RectTransform hotbarPanel;

    [Tooltip("Thời gian mở hoặc đóng Inventory.")]
    [SerializeField]
    private float slideDuration = 0.22f;

    [Tooltip(
        "Khoảng cách Hotbar với mép trái vùng UI " +
        "khi Inventory đóng."
    )]
    [SerializeField]
    private float closedHotbarLeft = 16f;

    [Header("3. Tooltip")]

    [Tooltip("Panel mô tả khi rê chuột vào Item.")]
    [SerializeField]
    private RectTransform tooltipPanel;

    [Tooltip("Image hiển thị Sprite gốc của Item.")]
    [SerializeField]
    private Image tooltipIcon;

    [Tooltip("Tên đầy đủ của vật phẩm.")]
    [SerializeField]
    private TMP_Text tooltipName;

    [Tooltip("Nội dung mô tả vật phẩm.")]
    [SerializeField]
    private TMP_Text tooltipDescription;

    [Tooltip("Số lượng phía dưới Tooltip.")]
    [SerializeField]
    private TMP_Text tooltipQuantity;

    [Tooltip("Khoảng cách Tooltip với con trỏ chuột.")]
    [SerializeField]
    private Vector2 tooltipOffset =
        new Vector2(16f, -16f);

    [Header("4. Kéo thả")]

    [Tooltip("RectTransform của Item đang kéo.")]
    [SerializeField]
    private RectTransform dragGhost;

    [Tooltip("Image của Item đang kéo.")]
    [SerializeField]
    private Image dragIcon;

    [Tooltip("Số lượng Item đang kéo.")]
    [SerializeField]
    private TMP_Text dragAmount;

    [Tooltip(
        "Thời gian tối đa chờ Server cập nhật " +
        "Inventory sau khi thả Item."
    )]
    [SerializeField]
    [Min(0.1f)]
    private float transferVisualTimeout = 1.5f;

    [Header("5. Input")]

    [Tooltip("Phím mở hoặc đóng Inventory.")]
    [SerializeField]
    private Key toggleKey = Key.Tab;

    [Tooltip("Phím hủy thao tác kéo hoặc chọn Item.")]
    [SerializeField]
    private Key cancelDragKey = Key.Escape;

    // UI thuộc Player đang điều khiển trên máy hiện tại.
    // Không sử dụng Instance này cho Player từ xa.
    public static ZimboOnlineInventoryUI LocalInstance
    {
        get;
        private set;
    }

    private ZimboOnlineInventory inventory;

    private ZimboOnlineEquipmentBridge equipmentBridge;

    // Bridge đã tạm cất vũ khí cho thao tác kéo hiện tại.
    private ZimboOnlineEquipmentBridge dragEquipmentBridge;

    private readonly List<ZimboInventorySlotView> bagViews =
        new List<ZimboInventorySlotView>();

    private readonly List<RaycastResult> uiRaycastResults =
        new List<RaycastResult>();

    private PointerEventData combatPointerData;

    private EventSystem combatEventSystem;

    private readonly Vector3[] corners =
        new Vector3[4];

    private bool inventoryOpen;
    private bool dragging;
    private bool splitMode;

    private bool hasSource;
    private bool sourceHotbar;
    private int sourceIndex = -1;

    private ZimboItemStack draggingSourceStack;
    private int draggingAmount;

    private bool transferPending;

    private bool pendingSourceHotbar;
    private int pendingSourceIndex = -1;

    private bool pendingTargetHotbar;
    private int pendingTargetIndex = -1;

    private ZimboItemStack pendingSourceStack;
    private ZimboItemStack pendingTargetStack;

    private int pendingTransferAmount;
    private float pendingTransferDeadline;

    private bool hovering;
    private bool hoverHotbar;
    private int hoverIndex = -1;

    private Camera hoverCamera;

    private float openX;
    private float closedX;
    private float slideProgress;

    private bool missingTemplateLogged;

    public bool IsInventoryOpen => inventoryOpen;

    public bool IsDragging => dragging;

    public bool IsTransferPending => transferPending;

    // ==================================================
    // KHỞI TẠO
    // ==================================================

    public static ZimboOnlineInventoryUI Create(
        ZimboOnlineInventory target)
    {
        if (!target ||
            !target.IsSpawned ||
            !target.IsClient ||
            !target.IsOwner)
        {
            return null;
        }

        ZimboOnlineInventoryUI[] views =
            FindObjectsByType<ZimboOnlineInventoryUI>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );

        ZimboOnlineInventoryUI result = null;

        foreach (ZimboOnlineInventoryUI view in views)
        {
            if (!view.gameObject.scene.IsValid() ||
                !view.gameObject.scene.isLoaded)
            {
                continue;
            }

            Transform parent =
                view.transform.parent;

            if (!parent ||
                !parent.GetComponentInParent<Canvas>(true) ||
                view.GetComponent<Canvas>())
            {
                continue;
            }

            if (result && result != view)
            {
                Debug.LogError(
                    "[Zimbo Inventory UI] Có nhiều " +
                    "Inventory UI trong Scene.",
                    target
                );

                return null;
            }

            result = view;
        }

        if (!result)
        {
            Debug.LogError(
                "[Zimbo Inventory UI] Không tìm thấy " +
                "Inventory UI bên dưới Canvas cha.",
                target
            );

            return null;
        }

        if (result.inventory == target)
            return result;

        if (result.inventory)
        {
            Debug.LogError(
                "[Zimbo Inventory UI] UI đã liên kết " +
                "với Player khác.",
                result
            );

            return null;
        }

        result.Initialize(target);

        return result;
    }

    private void Awake()
    {
        if (!inventory)
            gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        if (inventory)
            LocalInstance = this;
    }

    private void Initialize(
        ZimboOnlineInventory target)
    {
        inventory = target;

        equipmentBridge =
            target.GetComponent<ZimboOnlineEquipmentBridge>();

        dragEquipmentBridge = null;

        CancelInteraction();
        ClearPendingTransfer();

        bagViews.Clear();

        if (bagSlots != null)
            bagViews.AddRange(bagSlots);

        BindSlots(bagViews, false);
        BindSlots(hotbarSlots, true);

        ConfigureDragGhost();

        HideDragGhost();
        HideTooltip();

        hovering = false;
        inventoryOpen = false;
        slideProgress = 0f;

        missingTemplateLogged = false;

        LocalInstance = this;

        gameObject.SetActive(true);

        if (inventoryPanel)
            inventoryPanel.SetActive(true);

        Canvas.ForceUpdateCanvases();

        if (slideRoot && hotbarPanel)
        {
            openX =
                slideRoot.anchoredPosition.x;

            UpdateClosedPosition();
            ApplySlidePosition();
        }

        if (inventoryPanel)
            inventoryPanel.SetActive(false);

        inventory.Changed += Refresh;

        Refresh();
    }

    private void ConfigureDragGhost()
    {
        if (!dragGhost)
            return;

        CanvasGroup canvasGroup =
            dragGhost.GetComponent<CanvasGroup>();

        if (canvasGroup)
        {
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;
        }

        Graphic[] graphics =
            dragGhost.GetComponentsInChildren<Graphic>(
                true
            );

        foreach (Graphic graphic in graphics)
            graphic.raycastTarget = false;
    }

    public void Release(
        ZimboOnlineInventory target)
    {
        if (inventory != target)
            return;

        inventory.Changed -= Refresh;

        // Khi disconnect, Server tự dọn phiên kéo.
        // Không gửi thêm RPC từ UI đang bị giải phóng.
        dragEquipmentBridge = null;
        equipmentBridge = null;
        inventory = null;

        if (LocalInstance == this)
            LocalInstance = null;

        CancelInteraction();
        ClearPendingTransfer();

        hovering = false;

        HideTooltip();

        inventoryOpen = false;
        slideProgress = 0f;

        if (slideRoot && hotbarPanel)
        {
            Vector2 position =
                slideRoot.anchoredPosition;

            position.x = openX;

            slideRoot.anchoredPosition = position;
        }

        int originalCount = bagSlots != null
            ? bagSlots.Length
            : 0;

        // Chỉ xóa các Slot phát sinh trong Runtime.
        for (int i = bagViews.Count - 1;
             i >= originalCount;
             i--)
        {
            if (bagViews[i])
            {
                bagViews[i].gameObject.SetActive(false);

                Destroy(
                    bagViews[i].gameObject
                );
            }
        }

        bagViews.Clear();

        if (inventoryPanel)
            inventoryPanel.SetActive(false);

        gameObject.SetActive(false);
    }

    private void BindSlots(
        IList<ZimboInventorySlotView> slots,
        bool isHotbar)
    {
        if (slots == null)
            return;

        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i])
                slots[i].Initialize(this, isHotbar, i);
        }
    }

    // ==================================================
    // KHÓA INPUT CHIẾN ĐẤU
    // ==================================================

    /// <summary>
    /// Combat gọi hàm này trước khi đọc chuột trái
    /// hoặc phím nạp đạn.
    ///
    /// Khóa khi:
    /// - Inventory đang mở hoặc đang trượt đóng.
    /// - Đang kéo Item.
    /// - Đang chờ Server xác nhận chuyển Item.
    /// - Con trỏ đang tương tác với Hotbar.
    ///
    /// Không khóa vì các Graphic trang trí
    /// nằm ngoài Inventory và Hotbar.
    /// </summary>
    public bool BlocksCombatInput()
    {
        if (!inventory ||
            !inventory.IsOwner ||
            !isActiveAndEnabled)
        {
            return false;
        }

        if (inventoryOpen ||
            dragging ||
            transferPending)
        {
            return true;
        }

        if (inventoryPanel &&
            inventoryPanel.activeInHierarchy)
        {
            return true;
        }

        if (equipmentBridge &&
            equipmentBridge.IsHotbarDragActive)
        {
            return true;
        }

        return IsPointerOverInventoryUI();
    }

    private bool IsPointerOverInventoryUI()
    {
        EventSystem current =
            EventSystem.current;

        Mouse mouse = Mouse.current;

        if (!current || mouse == null)
            return false;

        // Tái sử dụng PointerEventData và List
        // để tránh tạo bộ nhớ rác mỗi frame.
        if (combatPointerData == null ||
            combatEventSystem != current)
        {
            combatEventSystem = current;

            combatPointerData =
                new PointerEventData(current);
        }

        combatPointerData.Reset();

        combatPointerData.position =
            mouse.position.ReadValue();

        uiRaycastResults.Clear();

        current.RaycastAll(
            combatPointerData,
            uiRaycastResults
        );

        foreach (RaycastResult result in uiRaycastResults)
        {
            if (!result.gameObject ||
                !(result.module is GraphicRaycaster))
            {
                continue;
            }

            Transform hit =
                result.gameObject.transform;

            if (hotbarPanel &&
                (hit == hotbarPanel ||
                 hit.IsChildOf(hotbarPanel)))
            {
                return true;
            }

            if (inventoryPanel &&
                (hit == inventoryPanel.transform ||
                 hit.IsChildOf(inventoryPanel.transform)))
            {
                return true;
            }
        }

        return false;
    }

    // ==================================================
    // UPDATE
    // ==================================================

    private void Update()
    {
        if (!inventory || !inventory.IsSpawned)
            return;

        Keyboard keyboard = Keyboard.current;

        if (keyboard != null)
        {
            if (cancelDragKey != Key.None &&
                keyboard[cancelDragKey].wasPressedThisFrame &&
                (dragging || hasSource))
            {
                CancelInteraction();

                hovering = false;

                HideTooltip();
                Refresh();
            }
            else if (
                toggleKey != Key.None &&
                keyboard[toggleKey].wasPressedThisFrame)
            {
                ToggleInventory();
            }
        }

        UpdatePendingTransfer();
        UpdateSlide();

        if (hovering &&
            !dragging &&
            !transferPending &&
            tooltipPanel &&
            tooltipPanel.gameObject.activeSelf &&
            Mouse.current != null)
        {
            PositionTooltip(
                Mouse.current.position.ReadValue()
            );
        }
    }

    // ==================================================
    // MỞ / ĐÓNG INVENTORY
    // ==================================================

    public void ToggleInventory()
    {
        SetInventoryOpen(!inventoryOpen);
    }

    public void SetInventoryOpen(bool open)
    {
        if (!inventory)
            return;

        inventoryOpen = open;

        // Đóng Inventory trong lúc kéo:
        // hủy kéo và khôi phục vũ khí nếu hợp lệ.
        CancelInteraction();

        hovering = false;

        HideTooltip();

        if (inventoryPanel)
        {
            if (open)
            {
                inventoryPanel.SetActive(true);
            }
            else if (!slideRoot || !hotbarPanel)
            {
                inventoryPanel.SetActive(false);
            }
        }

        if (slideDuration <= 0f)
        {
            slideProgress = open ? 1f : 0f;

            ApplySlidePosition();

            if (inventoryPanel)
                inventoryPanel.SetActive(open);
        }

        Refresh();
    }

    private void UpdateClosedPosition()
    {
        if (!slideRoot || !hotbarPanel)
            return;

        RectTransform parent =
            slideRoot.parent as RectTransform;

        if (!parent)
            return;

        hotbarPanel.GetWorldCorners(corners);

        float currentLeft =
            float.PositiveInfinity;

        foreach (Vector3 corner in corners)
        {
            float x =
                parent.InverseTransformPoint(corner).x;

            currentLeft =
                Mathf.Min(currentLeft, x);
        }

        float desiredLeft =
            parent.rect.xMin + closedHotbarLeft;

        closedX =
            slideRoot.anchoredPosition.x +
            desiredLeft -
            currentLeft;
    }

    private void UpdateSlide()
    {
        if (!slideRoot || !hotbarPanel)
            return;

        float target = inventoryOpen ? 1f : 0f;

        if (!Mathf.Approximately(
            slideProgress, target))
        {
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

        if (!inventoryOpen &&
            slideProgress <= 0f &&
            inventoryPanel &&
            inventoryPanel.activeSelf)
        {
            inventoryPanel.SetActive(false);
        }
    }

    private void ApplySlidePosition()
    {
        if (!slideRoot || !hotbarPanel)
            return;

        float eased = Mathf.SmoothStep(
            0f, 1f, slideProgress
        );

        Vector2 position =
            slideRoot.anchoredPosition;

        position.x = Mathf.Lerp(
            closedX, openX, eased
        );

        slideRoot.anchoredPosition = position;
    }

    // ==================================================
    // SINH SLOT VÀ HIỂN THỊ
    // ==================================================

    private void EnsureBagSlots()
    {
        if (!inventory)
            return;

        int required = inventory.BagCount;

        while (bagViews.Count < required)
        {
            if (!bagContent || !bagSlotTemplate)
            {
                if (!missingTemplateLogged)
                {
                    missingTemplateLogged = true;

                    Debug.LogError(
                        "[Zimbo Inventory UI] Thiếu " +
                        "Bag Content hoặc Slot Template.",
                        this
                    );
                }

                break;
            }

            int index = bagViews.Count;

            ZimboInventorySlotView slot =
                Instantiate(
                    bagSlotTemplate,
                    bagContent,
                    false
                );

            slot.name =
                "BagSlot_" + index.ToString("00");

            slot.Initialize(this, false, index);

            bagViews.Add(slot);
        }
    }

    private void Refresh()
    {
        if (!inventory)
            return;

        ValidateCurrentDrag();
        ResolvePendingTransfer();

        EnsureBagSlots();

        RefreshSlots(bagViews, false);
        RefreshSlots(hotbarSlots, true);

        if (statusText)
        {
            if (transferPending)
            {
                statusText.text =
                    "Đang chuyển vật phẩm...";
            }
            else if (dragging)
            {
                statusText.text =
                    "Đang giữ vật phẩm";
            }
            else if (hasSource)
            {
                statusText.text = splitMode
                    ? "Chọn ô đích để chia Stack"
                    : "Chọn ô đích";
            }
            else
            {
                statusText.text = "";
            }
        }

        if (hovering &&
            !dragging &&
            !transferPending)
        {
            RefreshTooltip();
        }
    }

    private void RefreshSlots(
        IList<ZimboInventorySlotView> slots,
        bool isHotbar)
    {
        if (slots == null)
            return;

        int count = isHotbar
            ? inventory.HotbarCount
            : inventory.BagCount;

        for (int i = 0; i < slots.Count; i++)
        {
            ZimboInventorySlotView view = slots[i];

            if (!view)
                continue;

            bool available = i < count;

            if (view.gameObject.activeSelf != available)
                view.gameObject.SetActive(available);

            if (!available)
                continue;

            ZimboItemStack stack =
                GetDisplayStack(isHotbar, i);

            ZimboItemDefinition definition =
                GetDefinition(stack);

            bool selected =
                hasSource &&
                !dragging &&
                sourceHotbar == isHotbar &&
                sourceIndex == i;

            bool activeHotbar =
                isHotbar &&
                inventory.SelectedHotbar == i;

            view.SetContent(
                stack,
                definition,
                selected || activeHotbar
            );
        }
    }

    /// <summary>
    /// Chỉ thay đổi bản sao dùng để hiển thị.
    /// Không xóa Item thật trên Server khi kéo.
    /// </summary>
    private ZimboItemStack GetDisplayStack(
        bool isHotbar,
        int index)
    {
        if (!inventory)
            return default;

        ZimboItemStack stack =
            inventory.GetSlot(isHotbar, index);

        if (stack.IsEmpty)
            return default;

        if (dragging &&
            hasSource &&
            sourceHotbar == isHotbar &&
            sourceIndex == index &&
            stack.Equals(draggingSourceStack))
        {
            return SubtractVisualAmount(
                stack,
                draggingAmount
            );
        }

        if (transferPending &&
            pendingSourceHotbar == isHotbar &&
            pendingSourceIndex == index &&
            stack.Equals(pendingSourceStack))
        {
            return SubtractVisualAmount(
                stack,
                pendingTransferAmount
            );
        }

        return stack;
    }

    private static ZimboItemStack SubtractVisualAmount(
        ZimboItemStack stack,
        int amount)
    {
        int remaining = stack.Amount - amount;

        if (remaining <= 0)
            return default;

        stack.Amount = remaining;

        return stack;
    }

    private ZimboItemDefinition GetDefinition(
        ZimboItemStack stack)
    {
        if (stack.IsEmpty ||
            !inventory ||
            !inventory.Database)
        {
            return null;
        }

        inventory.Database.TryGetItem(
            stack.ItemId.ToString(),
            out ZimboItemDefinition definition
        );

        return definition;
    }

    private bool IsValidSlot(
        bool isHotbar,
        int index)
    {
        if (!inventory || index < 0)
            return false;

        int count = isHotbar
            ? inventory.HotbarCount
            : inventory.BagCount;

        return index < count;
    }

    // ==================================================
    // TOOLTIP
    // ==================================================

    public void HoverSlot(
        bool isHotbar,
        int index,
        PointerEventData eventData)
    {
        hovering = true;
        hoverHotbar = isHotbar;
        hoverIndex = index;
        hoverCamera = eventData.enterEventCamera;

        if (dragging || transferPending)
        {
            HideTooltip();
            return;
        }

        RefreshTooltip();

        PositionTooltip(
            eventData.position
        );
    }

    public void ExitSlot(
        bool isHotbar,
        int index)
    {
        if (!hovering ||
            hoverHotbar != isHotbar ||
            hoverIndex != index)
        {
            return;
        }

        hovering = false;

        HideTooltip();
    }

    private void RefreshTooltip()
    {
        if (!tooltipPanel ||
            !inventory ||
            !hovering ||
            dragging ||
            transferPending ||
            (!hoverHotbar && !inventoryOpen))
        {
            HideTooltip();
            return;
        }

        ZimboItemStack stack =
            GetDisplayStack(
                hoverHotbar,
                hoverIndex
            );

        if (stack.IsEmpty)
        {
            HideTooltip();
            return;
        }

        ZimboItemDefinition definition =
            GetDefinition(stack);

        if (tooltipName)
        {
            tooltipName.text = definition
                ? definition.DisplayName
                : stack.ItemId.ToString();
        }

        if (tooltipIcon)
        {
            tooltipIcon.sprite = definition
                ? definition.Icon
                : null;

            tooltipIcon.enabled =
                tooltipIcon.sprite != null;
        }

        if (tooltipDescription)
        {
            string description = definition
                ? definition.Description
                : "";

            tooltipDescription.text = description;

            tooltipDescription.gameObject.SetActive(
                !string.IsNullOrWhiteSpace(description)
            );
        }

        if (tooltipQuantity)
            tooltipQuantity.text = "x" + stack.Amount;

        tooltipPanel.gameObject.SetActive(true);
        tooltipPanel.SetAsLastSibling();
    }

    private void PositionTooltip(
        Vector2 screenPosition)
    {
        if (!tooltipPanel ||
            !tooltipPanel.gameObject.activeSelf)
        {
            return;
        }

        RectTransform parent =
            tooltipPanel.parent as RectTransform;

        if (!parent)
            return;

        if (!RectTransformUtility
            .ScreenPointToLocalPointInRectangle(
                parent,
                screenPosition,
                hoverCamera,
                out Vector2 point))
        {
            return;
        }

        Vector3 position =
            tooltipPanel.localPosition;

        position.x = point.x + tooltipOffset.x;
        position.y = point.y + tooltipOffset.y;

        tooltipPanel.localPosition = position;

        tooltipPanel.GetWorldCorners(corners);

        Vector2 min = new Vector2(
            float.PositiveInfinity,
            float.PositiveInfinity
        );

        Vector2 max = new Vector2(
            float.NegativeInfinity,
            float.NegativeInfinity
        );

        foreach (Vector3 corner in corners)
        {
            Vector3 local =
                parent.InverseTransformPoint(corner);

            Vector2 point2D =
                new Vector2(local.x, local.y);

            min = Vector2.Min(min, point2D);
            max = Vector2.Max(max, point2D);
        }

        Rect bounds = parent.rect;

        Vector2 correction = Vector2.zero;

        if (max.x > bounds.xMax)
            correction.x = bounds.xMax - max.x;

        if (min.x + correction.x < bounds.xMin)
        {
            correction.x +=
                bounds.xMin -
                (min.x + correction.x);
        }

        if (max.y > bounds.yMax)
            correction.y = bounds.yMax - max.y;

        if (min.y + correction.y < bounds.yMin)
        {
            correction.y +=
                bounds.yMin -
                (min.y + correction.y);
        }

        tooltipPanel.localPosition +=
            new Vector3(
                correction.x,
                correction.y,
                0f
            );
    }

    private void HideTooltip()
    {
        if (tooltipPanel)
            tooltipPanel.gameObject.SetActive(false);
    }

    // ==================================================
    // CLICK SLOT
    // ==================================================

    public void OnSlotClicked(
        bool isHotbar,
        int index,
        PointerEventData.InputButton button)
    {
        if (!inventory ||
            dragging ||
            transferPending ||
            !IsValidSlot(isHotbar, index))
        {
            return;
        }

        ZimboItemStack stack =
            inventory.GetSlot(isHotbar, index);

        if (!inventoryOpen)
        {
            if (isHotbar &&
                button ==
                    PointerEventData.InputButton.Left)
            {
                inventory.RequestSelectHotbar(index);
            }

            return;
        }

        if (button ==
            PointerEventData.InputButton.Right)
        {
            CancelInteraction();

            if (!stack.IsEmpty && stack.Amount > 1)
                SetSource(isHotbar, index, true);

            Refresh();
            return;
        }

        if (button !=
            PointerEventData.InputButton.Left)
        {
            return;
        }

        if (hasSource)
        {
            SubmitTransfer(isHotbar, index);
            return;
        }

        if (!stack.IsEmpty)
            SetSource(isHotbar, index, false);

        Refresh();
    }

    private void SetSource(
        bool isHotbar,
        int index,
        bool split)
    {
        sourceHotbar = isHotbar;
        sourceIndex = index;
        splitMode = split;
        hasSource = true;
    }

    // ==================================================
    // BẮT ĐẦU KÉO
    // ==================================================

    public void BeginDrag(
        bool isHotbar,
        int index,
        PointerEventData eventData)
    {
        if (!inventoryOpen ||
            !inventory ||
            dragging ||
            transferPending ||
            !IsValidSlot(isHotbar, index) ||
            eventData.button !=
                PointerEventData.InputButton.Left)
        {
            return;
        }

        ZimboItemStack stack =
            inventory.GetSlot(isHotbar, index);

        if (stack.IsEmpty)
            return;

        bool keepSplit =
            hasSource &&
            splitMode &&
            sourceHotbar == isHotbar &&
            sourceIndex == index;

        SetSource(
            isHotbar,
            index,
            keepSplit
        );

        draggingSourceStack = stack;

        draggingAmount = splitMode
            ? (stack.Amount + 1) / 2
            : stack.Amount;

        dragging = true;

        HideTooltip();

        // Nếu đang kéo vũ khí tại Hotbar được chọn,
        // yêu cầu Server tạm cất vũ khí ngay.
        if (isHotbar && equipmentBridge)
        {
            if (equipmentBridge.RequestBeginHotbarDrag(
                index))
            {
                dragEquipmentBridge = equipmentBridge;
            }
        }

        ZimboItemDefinition definition =
            GetDefinition(stack);

        if (dragIcon)
        {
            dragIcon.sprite = definition
                ? definition.Icon
                : null;

            dragIcon.enabled =
                dragIcon.sprite != null;
        }

        if (dragAmount)
        {
            dragAmount.text = draggingAmount > 1
                ? "x" + draggingAmount
                : "";
        }

        if (dragGhost)
        {
            dragGhost.gameObject.SetActive(true);
            dragGhost.SetAsLastSibling();

            MoveDrag(eventData);
        }

        // Ẩn Item tại ô nguồn ngay lập tức.
        Refresh();
    }

    public void MoveDrag(
        PointerEventData eventData)
    {
        if (!dragging || !dragGhost)
            return;

        RectTransform parent =
            dragGhost.parent as RectTransform;

        if (!parent)
            return;

        if (RectTransformUtility
            .ScreenPointToWorldPointInRectangle(
                parent,
                eventData.position,
                eventData.pressEventCamera,
                out Vector3 position))
        {
            dragGhost.position = position;
        }
    }

    private void ValidateCurrentDrag()
    {
        if (!dragging || !hasSource)
            return;

        if (!IsValidSlot(
            sourceHotbar,
            sourceIndex))
        {
            CancelInteraction();
            return;
        }

        ZimboItemStack current =
            inventory.GetSlot(
                sourceHotbar,
                sourceIndex
            );

        if (!current.Equals(draggingSourceStack))
        {
            // Server đã thay đổi Item trong lúc kéo.
            CancelInteraction();

            hovering = false;

            HideTooltip();
        }
    }

    // ==================================================
    // THẢ ITEM
    // ==================================================

    public void DropOn(
        bool isHotbar,
        int index)
    {
        if (!dragging ||
            !hasSource ||
            !inventoryOpen)
        {
            return;
        }

        SubmitTransfer(isHotbar, index);
    }

    private void SubmitTransfer(
        bool targetHotbar,
        int targetIndex)
    {
        if (!hasSource ||
            !inventory ||
            transferPending)
        {
            return;
        }

        if (!IsValidSlot(
            sourceHotbar,
            sourceIndex) ||
            !IsValidSlot(
                targetHotbar,
                targetIndex))
        {
            CancelInteraction();
            Refresh();
            return;
        }

        bool sameSlot =
            sourceHotbar == targetHotbar &&
            sourceIndex == targetIndex;

        if (sameSlot)
        {
            // Thả lại ô nguồn: khôi phục trang bị.
            CancelInteraction();
            Refresh();
            return;
        }

        ZimboItemStack source =
            inventory.GetSlot(
                sourceHotbar,
                sourceIndex
            );

        ZimboItemStack target =
            inventory.GetSlot(
                targetHotbar,
                targetIndex
            );

        if (source.IsEmpty ||
            (dragging &&
             !source.Equals(draggingSourceStack)))
        {
            CancelInteraction();
            Refresh();
            return;
        }

        int amount = dragging
            ? draggingAmount
            : splitMode
                ? (source.Amount + 1) / 2
                : source.Amount;

        if (amount <= 0 ||
            amount > source.Amount)
        {
            CancelInteraction();
            Refresh();
            return;
        }

        if (!CanPreviewTransfer(
            source,
            target,
            amount,
            sourceHotbar,
            sourceIndex,
            targetHotbar,
            targetIndex))
        {
            CancelInteraction();
            Refresh();
            return;
        }

        bool fromHotbar = sourceHotbar;
        int fromIndex = sourceIndex;

        BeginPendingTransfer(
            fromHotbar,
            fromIndex,
            targetHotbar,
            targetIndex,
            source,
            target,
            amount
        );

        // Xóa trạng thái kéo trên UI nhưng chưa
        // kết thúc phiên tạm cất vũ khí trên Server.
        CancelInteraction(false);

        hovering = false;

        HideTooltip();

        int requestedAmount =
            amount == source.Amount
                ? 0
                : amount;

        try
        {
            // Gửi chuyển Item trước.
            inventory.RequestTransfer(
                fromHotbar,
                fromIndex,
                targetHotbar,
                targetIndex,
                requestedAmount
            );
        }
        finally
        {
            // Sau đó mới kết thúc trạng thái kéo.
            // Hai yêu cầu dùng RPC reliable trên
            // cùng Player NetworkObject.
            EndEquipmentDrag();
        }

        Refresh();
    }

    private bool CanPreviewTransfer(
        ZimboItemStack source,
        ZimboItemStack target,
        int amount,
        bool fromHotbar,
        int fromIndex,
        bool toHotbar,
        int toIndex)
    {
        if (source.IsEmpty ||
            amount <= 0 ||
            amount > source.Amount)
        {
            return false;
        }

        ZimboItemDefinition sourceDefinition =
            GetDefinition(source);

        if (!sourceDefinition)
            return false;

        if (toHotbar &&
            !sourceDefinition.CanPlaceInHotbarSlot(
                toIndex + 1))
        {
            return false;
        }

        if (target.IsEmpty)
            return true;

        ZimboItemDefinition targetDefinition =
            GetDefinition(target);

        if (!targetDefinition)
            return false;

        if (source.ItemId.Equals(target.ItemId))
        {
            return target.Amount <
                   sourceDefinition.MaxStack;
        }

        if (amount != source.Amount)
            return false;

        if (fromHotbar &&
            !targetDefinition.CanPlaceInHotbarSlot(
                fromIndex + 1))
        {
            return false;
        }

        return true;
    }

    // ==================================================
    // CHỜ SERVER XÁC NHẬN
    // ==================================================

    private void BeginPendingTransfer(
        bool fromHotbar,
        int fromIndex,
        bool toHotbar,
        int toIndex,
        ZimboItemStack source,
        ZimboItemStack target,
        int amount)
    {
        transferPending = true;

        pendingSourceHotbar = fromHotbar;
        pendingSourceIndex = fromIndex;

        pendingTargetHotbar = toHotbar;
        pendingTargetIndex = toIndex;

        pendingSourceStack = source;
        pendingTargetStack = target;

        pendingTransferAmount = amount;

        pendingTransferDeadline =
            Time.unscaledTime +
            Mathf.Max(0.1f, transferVisualTimeout);
    }

    private void ResolvePendingTransfer()
    {
        if (!transferPending || !inventory)
            return;

        if (!IsValidSlot(
            pendingSourceHotbar,
            pendingSourceIndex) ||
            !IsValidSlot(
                pendingTargetHotbar,
                pendingTargetIndex))
        {
            ClearPendingTransfer();
            return;
        }

        ZimboItemStack currentSource =
            inventory.GetSlot(
                pendingSourceHotbar,
                pendingSourceIndex
            );

        ZimboItemStack currentTarget =
            inventory.GetSlot(
                pendingTargetHotbar,
                pendingTargetIndex
            );

        if (!currentSource.Equals(pendingSourceStack) ||
            !currentTarget.Equals(pendingTargetStack))
        {
            ClearPendingTransfer();
        }
    }

    private void UpdatePendingTransfer()
    {
        if (!transferPending)
            return;

        if (Time.unscaledTime < pendingTransferDeadline)
            return;

        ClearPendingTransfer();

        Refresh();
    }

    private void ClearPendingTransfer()
    {
        transferPending = false;

        pendingSourceHotbar = false;
        pendingSourceIndex = -1;

        pendingTargetHotbar = false;
        pendingTargetIndex = -1;

        pendingSourceStack = default;
        pendingTargetStack = default;

        pendingTransferAmount = 0;
        pendingTransferDeadline = 0f;
    }

    // ==================================================
    // HỦY KÉO VÀ KHÔI PHỤC TRANG BỊ
    // ==================================================

    public void EndDrag()
    {
        CancelInteraction();

        Refresh();
    }

    /// <summary>
    /// Kết thúc phiên tạm cất vũ khí.
    /// Server kiểm tra lại Hotbar để quyết định
    /// có được lấy vũ khí ra hay không.
    /// </summary>
    private void EndEquipmentDrag()
    {
        ZimboOnlineEquipmentBridge bridge =
            dragEquipmentBridge;

        dragEquipmentBridge = null;

        if (bridge &&
            bridge.IsSpawned &&
            bridge.IsOwner)
        {
            bridge.RequestEndHotbarDrag();
        }
    }

    private void CancelInteraction(
        bool endEquipmentDrag = true)
    {
        hasSource = false;
        dragging = false;
        splitMode = false;

        sourceHotbar = false;
        sourceIndex = -1;

        draggingSourceStack = default;
        draggingAmount = 0;

        HideDragGhost();

        if (endEquipmentDrag)
            EndEquipmentDrag();
    }

    private void HideDragGhost()
    {
        if (dragGhost)
            dragGhost.gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        CancelInteraction();
        ClearPendingTransfer();

        hovering = false;

        HideTooltip();

        if (LocalInstance == this)
            LocalInstance = null;
    }

    private void OnDestroy()
    {
        if (inventory)
            inventory.Changed -= Refresh;

        if (LocalInstance == this)
            LocalInstance = null;
    }

    private void OnValidate()
    {
        transferVisualTimeout =
            Mathf.Max(0.1f, transferVisualTimeout);
    }
}