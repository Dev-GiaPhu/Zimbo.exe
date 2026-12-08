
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
/// Hỗ trợ kéo vật phẩm Nearby vào Slot và thả
/// vật phẩm từ Inventory hoặc Hotbar xuống World.
///
/// Cho phép tấn công bên ngoài vùng giao diện
/// kể cả khi Inventory đang mở.
///
/// Không cho thao tác UI đồng thời kích hoạt
/// input bắn, đánh hoặc nạp đạn.
///
/// Giữ Tooltip khi thả đồ bằng phím và cập nhật
/// số lượng theo cùng dữ liệu hiển thị của Slot.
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

    [Tooltip("Thời gian mở hoặc đóng Inventory, tính bằng giây.")]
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

    [Tooltip(
        "Số lượng phía dưới Tooltip.\n" +
        "Đồng bộ với số lượng hiển thị trong Slot.\n" +
        "Tự cập nhật khi nhặt, gộp, chia hoặc thả đồ.\n" +
        "Khi nhấn Q, Tooltip vẫn hiện nếu Slot còn Item."
    )]
    [SerializeField]
    private TMP_Text tooltipQuantity;

    [Tooltip("Khoảng cách Tooltip với con trỏ chuột.")]
    [SerializeField]
    private Vector2 tooltipOffset =
        new Vector2(16f, -16f);

    [Header("4. Kéo thả")]

    [Tooltip(
        "RectTransform của Item đang kéo.\n" +
        "Dùng chung cho Inventory, Hotbar và Nearby.\n" +
        "DragGhost không được chặn Raycast của các Slot."
    )]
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
        "Inventory sau khi thả Item, tính bằng giây.\n" +
        "Nếu quá thời gian này, UI khôi phục hiển thị " +
        "theo dữ liệu đã đồng bộ gần nhất.\n" +
        "Tăng nếu kết nối mạng có độ trễ lớn.\n" +
        "Thông số này chỉ ảnh hưởng hiển thị UI, " +
        "không tự cấp hoặc xóa vật phẩm."
    )]
    [SerializeField]
    private float transferVisualTimeout = 1.5f;

    [Header("5. Input")]

    // Phím mở/đóng Inventory, thả đồ và thả cả Stack
    // được gán trong Settings (ZimboInputBindings),
    // lưu theo máy và dùng chung cho mọi World.

    [Tooltip("Phím hủy thao tác kéo hoặc chọn Item.")]
    [SerializeField]
    private Key cancelDragKey = Key.Escape;

    [Header("6. Thả đồ xuống World")]

    [Tooltip(
        "Cho phép kéo Item ra ngoài Inventory hoặc " +
        "Hotbar để thả xuống World.\n" +
        "Có thể thả vào vùng gameplay hoặc Nearby.\n" +
        "Thả bên trong ô Inventory không hợp lệ chỉ " +
        "hủy kéo, không làm rơi vật phẩm ngoài ý muốn.\n" +
        "Tắt nếu chỉ muốn thả đồ bằng phím."
    )]
    [SerializeField]
    private bool enableDragDropToWorld = true;

    // UI thuộc Player đang điều khiển trên máy hiện tại.
    // Không sử dụng Instance này cho Player từ xa.
    public static ZimboOnlineInventoryUI LocalInstance
    {
        get;
        private set;
    }

    private ZimboOnlineInventory inventory;
    private ZimboOnlineEquipmentBridge equipmentBridge;
    private ZimboOnlineItemPickup localPickup;
    private ZimboOnlinePlayerHealth localHealth;

    // Bridge đã tạm cất vũ khí cho thao tác kéo hiện tại.
    private ZimboOnlineEquipmentBridge dragEquipmentBridge;

    // Cache Canvas và các vùng giao diện thực tế.
    // Không kiểm tra RectTransform của toàn bộ UI Root
    // vì Root có thể bao phủ toàn bộ màn hình.
    private Canvas rootCanvas;

    private RectTransform inventoryCombatRect;
    private RectTransform nearbyCombatRect;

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

    // Nearby sử dụng tham chiếu World Item thay vì
    // index Slot, vì danh sách Nearby được sắp xếp
    // lại liên tục theo khoảng cách Player.
    private bool sourceNearby;
    private ZimboWorldItem nearbySourceItem;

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

    // Giao dịch World chỉ có một Slot thuộc Inventory:
    // Pickup có Slot đích, Drop có Slot nguồn.
    private bool pendingWorldTransfer;

    private uint worldRequestCounter;
    private uint pendingWorldRequestId;

    // Phân biệt thao tác thả bằng phím với kéo thả.
    // Giao dịch bằng phím được phép giữ Tooltip
    // trong khi chờ Server xác nhận số lượng.
    //
    // Không thay đổi điều kiện khóa Combat,
    // điều kiện gửi RPC hoặc quyền của Server.
    private bool pendingKeyboardDrop;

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

    /// <summary>
    /// Tooltip được hiển thị khi không có giao dịch
    /// hoặc khi giao dịch hiện tại là thả bằng phím.
    ///
    /// Kéo thả Inventory và Nearby vẫn ẩn Tooltip.
    /// </summary>
    private bool TooltipTransferAllowed =>
        !transferPending ||
        (
            pendingWorldTransfer &&
            pendingKeyboardDrop
        );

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

        localPickup =
            target.GetComponent<ZimboOnlineItemPickup>();

        localHealth =
            target.GetComponent<ZimboOnlinePlayerHealth>();

        dragEquipmentBridge = null;

        CancelInteraction();
        ClearPendingTransfer();

        bagViews.Clear();

        if (bagSlots != null)
            bagViews.AddRange(bagSlots);

        BindSlots(bagViews, false);
        BindSlots(hotbarSlots, true);

        ConfigureDragGhost();
        ConfigureTooltipRaycasts();

        CacheCombatUIReferences();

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

        inventory.WorldTransferCompleted +=
            OnWorldTransferCompleted;

        Refresh();
    }

    /// <summary>
    /// Lấy các vùng giao diện cần khóa Combat.
    ///
    /// NearbyPanel hiện tại là con trực tiếp của
    /// Inventory UI Root, không phải NearbyPanel cũ
    /// còn nằm trong InventorySlideRoot.
    ///
    /// Chỉ tìm một lần khi khởi tạo, tránh tìm kiếm
    /// Hierarchy liên tục trong mỗi frame.
    /// </summary>
    private void CacheCombatUIReferences()
    {
        Canvas canvas =
            GetComponentInParent<Canvas>(true);

        rootCanvas =
            canvas ? canvas.rootCanvas : null;

        inventoryCombatRect =
            inventoryPanel
                ? inventoryPanel.transform as RectTransform
                : null;

        nearbyCombatRect =
            transform.Find("NearbyPanel") as RectTransform;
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

    /// <summary>
    /// Tooltip chỉ dùng để hiển thị, không nhận input.
    ///
    /// Khi Tooltip đổi kích thước do số lượng hoặc
    /// nội dung thay đổi, không được che Raycast của
    /// Slot đang nằm bên dưới con trỏ.
    ///
    /// Tránh tạo PointerExit giả khi nhấn Q hoặc
    /// khi Tooltip xuất hiện sát con trỏ chuột.
    /// Không thay đổi layout, Font hoặc hình nền.
    /// </summary>
    private void ConfigureTooltipRaycasts()
    {
        if (!tooltipPanel)
            return;

        CanvasGroup canvasGroup =
            tooltipPanel.GetComponent<CanvasGroup>();

        if (canvasGroup)
        {
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;
        }

        Graphic[] graphics =
            tooltipPanel.GetComponentsInChildren<Graphic>(
                true
            );

        foreach (Graphic graphic in graphics)
        {
            graphic.raycastTarget = false;
        }
    }

    public void Release(
        ZimboOnlineInventory target)
    {
        if (inventory != target)
            return;

        inventory.Changed -= Refresh;

        inventory.WorldTransferCompleted -=
            OnWorldTransferCompleted;

        // Khi disconnect, Server tự dọn phiên kéo.
        // Không gửi thêm RPC từ UI đang bị giải phóng.
        dragEquipmentBridge = null;
        equipmentBridge = null;

        localPickup = null;
        localHealth = null;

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

        rootCanvas = null;
        inventoryCombatRect = null;
        nearbyCombatRect = null;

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
    /// - Đang kéo Item từ Inventory, Hotbar hoặc Nearby.
    /// - Đang chờ Server xác nhận chuyển Item.
    /// - Server đang tạm cất vũ khí do kéo Hotbar.
    /// - Con trỏ đang nằm trên vùng Inventory,
    ///   Hotbar hoặc Nearby đang hiển thị.
    ///
    /// Không khóa chỉ vì Inventory đang mở.
    /// Player vẫn có thể tấn công khi con trỏ nằm
    /// bên ngoài các vùng UI tương tác.
    ///
    /// ZimboOnlineWeaponCombat chịu trách nhiệm
    /// ngăn việc giữ chuột từ UI rồi kéo ra World
    /// biến thành một thao tác bắn tự động.
    /// </summary>
    public bool BlocksCombatInput()
    {
        if (!inventory ||
            !inventory.IsOwner ||
            !isActiveAndEnabled)
        {
            return false;
        }

        // Khóa toàn bộ Combat trong lúc kéo vật phẩm
        // hoặc chờ giao dịch với Server hoàn tất.
        //
        // UIT-DF-15: túi đang mở thì không bắn dù chuột ở ngoài khung.
        if (inventoryOpen || dragging || transferPending)
        {
            return true;
        }

        // Vũ khí có thể vẫn đang trong trạng thái
        // tạm cất trên Server, kể cả khi UI đã
        // kết thúc thao tác kéo ở phía Client.
        if (equipmentBridge &&
            equipmentBridge.IsHotbarDragActive)
        {
            return true;
        }

        // Chỉ khóa khi con trỏ thực sự nằm trên UI.
        return IsPointerOverInventoryUI();
    }

    /// <summary>
    /// Camera dùng để chuyển tọa độ màn hình
    /// sang tọa độ của Canvas.
    ///
    /// Screen Space Overlay phải sử dụng camera null.
    /// Screen Space Camera hoặc World Space sử dụng
    /// Camera được gán cho Canvas.
    /// </summary>
    private Camera GetUIEventCamera()
    {
        if (!rootCanvas ||
            rootCanvas.renderMode ==
                RenderMode.ScreenSpaceOverlay)
        {
            return null;
        }

        return rootCanvas.worldCamera;
    }

    /// <summary>
    /// Kiểm tra con trỏ có nằm bên trong một Panel
    /// đang thực sự hiển thị hay không.
    ///
    /// Panel đã tắt không được khóa Combat.
    /// Panel đang trượt vẫn sử dụng vị trí hiện tại,
    /// không sử dụng vị trí mở được lưu trong Editor.
    ///
    /// Kiểm tra RectTransform giúp khóa cả phần nền
    /// và khoảng trống giữa các Slot, kể cả khi
    /// Image nền không bật Raycast Target.
    /// </summary>
    private static bool ContainsPointer(
        RectTransform panel,
        Vector2 screenPosition,
        Camera eventCamera)
    {
        if (!panel ||
            !panel.gameObject.activeInHierarchy)
        {
            return false;
        }

        return RectTransformUtility
            .RectangleContainsScreenPoint(
                panel,
                screenPosition,
                eventCamera
            );
    }

    /// <summary>
    /// Kiểm tra GameObject nhận Raycast có thuộc
    /// một vùng Inventory UI cụ thể hay không.
    /// </summary>
    private static bool IsInsidePanel(
        Transform hit,
        RectTransform panel)
    {
        return hit &&
               panel &&
               panel.gameObject.activeInHierarchy &&
               (hit == panel || hit.IsChildOf(panel));
    }

    /// <summary>
    /// Xác định con trỏ nằm trên giao diện quản lý
    /// vật phẩm hay nằm trên World.
    ///
    /// Sử dụng kết hợp:
    /// 1. RectTransform của từng Panel.
    /// 2. Kết quả Raycast thực tế của EventSystem.
    ///
    /// Không dùng EventSystem.IsPointerOverGameObject
    /// để khóa mọi UI, vì Canvas Root hoặc Graphic
    /// trang trí toàn màn hình có thể khiến Player
    /// không thể tấn công ở bất kỳ vị trí nào.
    /// </summary>
    private bool IsPointerOverInventoryUI()
    {
        Mouse mouse = Mouse.current;

        if (mouse == null)
            return false;

        Vector2 screenPosition =
            mouse.position.ReadValue();

        Camera eventCamera =
            GetUIEventCamera();

        // Kiểm tra trực tiếp từng vùng giao diện.
        // Không phụ thuộc vào trạng thái InventoryOpen.
        //
        // Khi Inventory đóng, Hotbar vẫn được hiển thị
        // và vẫn phải chặn click tấn công trên Hotbar.
        if (ContainsPointer(
            inventoryCombatRect,
            screenPosition,
            eventCamera))
        {
            return true;
        }

        if (ContainsPointer(
            hotbarPanel,
            screenPosition,
            eventCamera))
        {
            return true;
        }

        // Nearby chỉ khóa Combat trong phần Panel
        // thực sự đang hiển thị trên màn hình.
        if (ContainsPointer(
            nearbyCombatRect,
            screenPosition,
            eventCamera))
        {
            return true;
        }

        EventSystem current =
            EventSystem.current;

        if (!current)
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
            screenPosition;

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

            // Kiểm tra thêm các Graphic con có thể
            // nằm ngoài RectTransform của Panel cha.
            if (IsInsidePanel(
                hit,
                inventoryCombatRect))
            {
                return true;
            }

            if (IsInsidePanel(
                hit,
                hotbarPanel))
            {
                return true;
            }

            if (IsInsidePanel(
                hit,
                nearbyCombatRect))
            {
                return true;
            }

            // Kiểm tra dự phòng các Slot thực tế.
            // Không khóa vì Canvas Root, HUD trang trí
            // hoặc những Graphic không thuộc Inventory.
            ZimboInventorySlotView inventorySlot =
                hit.GetComponentInParent<
                    ZimboInventorySlotView
                >();

            if (inventorySlot &&
                inventorySlot.transform.IsChildOf(transform))
            {
                return true;
            }

            ZimboNearbySlotView nearbySlot =
                hit.GetComponentInParent<
                    ZimboNearbySlotView
                >();

            if (nearbySlot &&
                nearbySlot.transform.IsChildOf(transform))
            {
                return true;
            }
        }

        // Con trỏ nằm ngoài tất cả vùng quản lý Item.
        // Cho phép Combat kể cả khi Inventory đang mở.
        return false;
    }

    // ==================================================
    // UPDATE
    // ==================================================

    private void Update()
    {
        if (!inventory || !inventory.IsSpawned)
            return;

        if (hasSource && !dragging && !sourceNearby &&
            dragGhost && dragGhost.gameObject.activeSelf)
        {
            FollowPointer();
        }

        // Nếu Player chết khi đang quản lý vật phẩm,
        // đóng Inventory và hủy thao tác kéo hiện tại.
        bool playerDead =
            localHealth && localHealth.IsDead;

        if (playerDead)
        {
            if (inventoryOpen)
                SetInventoryOpen(false);
        }
        else
        {
            Keyboard keyboard = Keyboard.current;

            // Menu/Pause/Settings đang mở: bỏ qua phím Inventory.
            if (keyboard != null &&
                !ZimboInputBindings.GameplayInputBlocked)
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
                    ZimboInputBindings.WasPressedThisFrame(
                        ZimboInputAction.Inventory))
                {
                    ToggleInventory();
                }
                else
                {
                    HandleDropKey(keyboard);
                }
            }
        }

        // Nearby có thể mất vật phẩm do Player khác
        // nhặt trước hoặc Player local đi ra khỏi
        // bán kính pickup trong lúc kéo.
        bool wasDragging = dragging;

        ValidateCurrentDrag();

        if (wasDragging && !dragging)
            Refresh();

        UpdatePendingTransfer();
        UpdateSlide();

        // Tooltip vẫn đi theo chuột khi đang chờ
        // Server xác nhận thao tác Q.
        //
        // Không áp dụng điều kiện này cho DragDrop.
        if (hovering &&
            !dragging &&
            TooltipTransferAllowed &&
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

        if (open &&
            localHealth &&
            localHealth.IsDead)
        {
            return;
        }

        inventoryOpen = open;

        // Đóng Inventory trong lúc kéo:
        // hủy kéo và khôi phục vũ khí nếu hợp lệ.
        // World Item chưa được nhặt nên vẫn nằm
        // nguyên vị trí nếu đang kéo từ Nearby.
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
        RefreshWeight();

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

        // Cập nhật Tooltip bằng cùng nguồn hiển thị
        // với Inventory Slot.
        //
        // Không chặn toàn bộ RefreshTooltip khi
        // transferPending, vì Q cần hiển thị số lượng
        // dự đoán ngay cả trước khi NetworkList cập nhật.
        //
        // RefreshTooltip tự kiểm tra loại giao dịch,
        // trạng thái kéo và Stack còn lại.
        if (hovering)
        {
            RefreshTooltip();
        }
    }

    // ==================================================
    // TRỌNG LƯỢNG BALO
    // ==================================================

    private TMP_Text weightText;

    /// <summary>
    /// Nhãn khối lượng tạo lúc chạy, ngang hàng tiêu đề túi đồ
    /// (góc phải), dùng cùng font: không sửa Prefab của người dùng.
    /// </summary>
    private void EnsureWeightLabel()
    {
        if (weightText || !inventoryPanel)
            return;

        RectTransform panel = inventoryPanel.transform as RectTransform;

        if (!panel)
            return;

        TMP_Text title = null;

        foreach (Transform child in panel)
        {
            if (child.name == "Title" && child.TryGetComponent(out TMP_Text text))
            {
                title = text;
                break;
            }
        }

        GameObject go = new GameObject("WeightLabel", typeof(RectTransform));
        go.transform.SetParent(panel, false);

        TextMeshProUGUI label = go.AddComponent<TextMeshProUGUI>();
        label.raycastTarget = false;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.alignment = TextAlignmentOptions.MidlineRight;
        label.richText = true;

        RectTransform rect = label.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(1f, 0.5f);

        float height = 36f;
        float centerFromTop = -26f;

        if (title)
        {
            label.font = title.font;
            label.fontSharedMaterial = title.fontSharedMaterial;
            label.fontSize = title.fontSize * 0.62f;

            Vector3[] corners = new Vector3[4];
            title.rectTransform.GetWorldCorners(corners);
            Vector3 center = panel.InverseTransformPoint((corners[0] + corners[2]) * 0.5f);
            height = Mathf.Max(28f, title.rectTransform.rect.height);
            centerFromTop = center.y - panel.rect.yMax;
        }
        else
        {
            label.fontSize = 22f;
        }

        rect.sizeDelta = new Vector2(300f, height);
        rect.anchoredPosition = new Vector2(-22f, centerFromTop);
        label.enableAutoSizing = true;
        label.fontSizeMax = label.fontSize;
        label.fontSizeMin = label.fontSize * 0.6f;

        weightText = label;
    }

    private void RefreshWeight()
    {
        EnsureWeightLabel();

        if (!weightText || !inventory)
            return;

        float weight = inventory.TotalWeight;
        float load = inventory.LoadFactor;

        string state;
        Color color;

        if (weight <= ZimboOnlineInventory.LightLoad)
        {
            state = "Light";
            color = new Color(0.62f, 0.9f, 0.55f);
        }
        else if (load < 0.6f)
        {
            state = "Medium";
            color = new Color(1f, 0.82f, 0.4f);
        }
        else
        {
            state = "Heavy";
            color = new Color(1f, 0.45f, 0.38f);
        }

        weightText.color = color;
        weightText.text =
            weight.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) +
            " / " + ZimboOnlineInventory.HeavyLoad.ToString("0", System.Globalization.CultureInfo.InvariantCulture) +
            " kg  <size=80%>" + state + "</size>";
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
                !sourceNearby &&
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
    ///
    /// Tooltip và Slot đều đọc từ phương thức này
    /// để số lượng hiển thị không bị lệch nhau.
    /// </summary>
    private ZimboItemStack GetDisplayStack(
        bool isHotbar,
        int index)
    {
        if (!inventory ||
            !IsValidSlot(isHotbar, index))
        {
            return default;
        }

        ZimboItemStack stack =
            inventory.GetSlot(isHotbar, index);

        if (stack.IsEmpty)
            return default;

        if (dragging &&
            hasSource &&
            !sourceNearby &&
            sourceHotbar == isHotbar &&
            sourceIndex == index &&
            stack.Equals(draggingSourceStack))
        {
            return SubtractVisualAmount(
                stack,
                draggingAmount
            );
        }

        // UIT-DF-21: nhấc bằng click (chưa kéo) cũng ẩn phần đang cầm ở ô nguồn.
        if (!dragging &&
            hasSource &&
            !sourceNearby &&
            !transferPending &&
            sourceHotbar == isHotbar &&
            sourceIndex == index)
        {
            return SubtractVisualAmount(
                stack,
                splitMode
                    ? (stack.Amount + 1) / 2
                    : stack.Amount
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
        if (eventData == null)
            return;

        // Hover biểu thị vị trí con trỏ chuột,
        // không phải trạng thái của giao dịch Item.
        //
        // Vẫn ghi nhận Hover khi Slot đang trống
        // để có thể tự hiển thị Tooltip nếu Server
        // cập nhật Item vào Slot đó.
        hovering = true;
        hoverHotbar = isHotbar;
        hoverIndex = index;
        hoverCamera = eventData.enterEventCamera;

        if (dragging ||
            !TooltipTransferAllowed)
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

        // Chỉ mất Hover khi con trỏ thực sự
        // rời Slot, không phụ thuộc Amount.
        hovering = false;

        HideTooltip();
    }

    private void RefreshTooltip()
    {
        if (!tooltipPanel ||
            !inventory ||
            !hovering ||
            dragging ||
            !TooltipTransferAllowed ||
            (!hoverHotbar && !inventoryOpen) ||
            !IsValidSlot(
                hoverHotbar,
                hoverIndex))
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
            // Ẩn Tooltip khi Slot hết Item.
            //
            // Không xóa hovering tại đây.
            // Nếu Server từ chối Drop, hoặc Slot
            // được cấp Item mới trong khi chuột
            // vẫn nằm trên đó, Tooltip tự xuất hiện.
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

        // Giữ hệ thống thông số vũ khí hiện tại.
        // Các giá trị được đọc từ WeaponData.
        if (tooltipPanel.TryGetComponent(
            out ZimboItemTooltipStats tooltipStats))
        {
            tooltipStats.Render(definition);
        }

        if (tooltipQuantity)
        {
            // Giữ nguyên thiết kế Tooltip hiện tại:
            // Tooltip vẫn hiển thị x1.
            //
            // Quy tắc ẩn x1 chỉ áp dụng cho
            // số lượng trên Icon World Item.
            tooltipQuantity.text =
                "x" + stack.Amount;
        }

        if (!tooltipPanel.gameObject.activeSelf)
        {
            tooltipPanel.gameObject.SetActive(true);
        }

        tooltipPanel.SetAsLastSibling();

        // Cập nhật vị trí ngay khi Tooltip được
        // khôi phục sau một giao dịch bị từ chối.
        if (Mouse.current != null)
        {
            PositionTooltip(
                Mouse.current.position.ReadValue()
            );
        }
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
        // Chỉ ẩn giao diện.
        // Không thay đổi trạng thái Hover.
        if (tooltipPanel &&
            tooltipPanel.gameObject.activeSelf)
        {
            tooltipPanel.gameObject.SetActive(false);
        }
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
            else if (isHotbar &&
                     button == PointerEventData.InputButton.Right)
            {
                // Chuột phải vào ô Hotbar khi túi đóng: dùng nhanh.
                TryQuickUse(stack);
            }

            return;
        }

        // Nhấp đúp chuột trái vào đồ ăn / nước / thuốc: dùng ngay.
        if (button == PointerEventData.InputButton.Left &&
            !hasSource &&
            lastClickHotbar == isHotbar &&
            lastClickIndex == index &&
            Time.unscaledTime - lastClickTime < 0.32f &&
            TryQuickUse(stack))
        {
            lastClickIndex = -1;
            CancelInteraction();
            Refresh();
            return;
        }

        if (button == PointerEventData.InputButton.Left)
        {
            lastClickHotbar = isHotbar;
            lastClickIndex = index;
            lastClickTime = Time.unscaledTime;
        }

        if (button ==
            PointerEventData.InputButton.Right)
        {
            CancelInteraction();

            if (!stack.IsEmpty && stack.Amount > 1)
            {
                SetSource(isHotbar, index, true);
                ShowCarriedGhost();
            }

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
        {
            SetSource(isHotbar, index, false);
            ShowCarriedGhost();
        }

        Refresh();
    }

    private bool lastClickHotbar;
    private int lastClickIndex = -1;
    private float lastClickTime;

    /// <summary>Dùng nhanh vật phẩm tiêu hao (Server kiểm tra lại số lượng).</summary>
    private bool TryQuickUse(ZimboItemStack stack)
    {
        if (stack.IsEmpty || !inventory || !inventory.Database)
            return false;

        string id = stack.ItemId.ToString();

        if (!inventory.Database.TryGetItem(id, out ZimboItemDefinition item) ||
            !item ||
            !(item.IsHealing || item.IsFoodOrDrink))
        {
            return false;
        }

        ZimboOnlinePlayerSurvival survival = inventory.GetComponent<ZimboOnlinePlayerSurvival>();

        if (!survival || survival.IsUsing)
            return false;

        survival.RequestQuickUse(id);
        return true;
    }

    // Item đang cầm bằng click: icon bám theo con trỏ như kéo.
    private void ShowCarriedGhost()
    {
        if (!hasSource || sourceNearby || dragging || !inventory)
            return;

        ZimboItemStack stack =
            inventory.GetSlot(sourceHotbar, sourceIndex);

        if (stack.IsEmpty)
            return;

        int amount = splitMode
            ? (stack.Amount + 1) / 2
            : stack.Amount;

        if (dragIcon)
        {
            ZimboItemDefinition definition = GetDefinition(stack);
            dragIcon.sprite = definition ? definition.Icon : null;
            dragIcon.enabled = dragIcon.sprite != null;
        }

        if (dragAmount)
            dragAmount.text = amount > 1 ? "x" + amount : "";

        if (dragGhost)
        {
            dragGhost.gameObject.SetActive(true);
            dragGhost.SetAsLastSibling();
            FollowPointer();
        }
    }

    private void FollowPointer()
    {
        if (!dragGhost || Mouse.current == null)
            return;

        RectTransform parent = dragGhost.parent as RectTransform;
        Canvas canvas = dragGhost.GetComponentInParent<Canvas>();

        if (!parent)
            return;

        Camera cam = canvas &&
            canvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? canvas.worldCamera
                : null;

        if (RectTransformUtility.ScreenPointToWorldPointInRectangle(
                parent,
                Mouse.current.position.ReadValue(),
                cam,
                out Vector3 position))
        {
            dragGhost.position = position;
        }
    }

    private void SetSource(
        bool isHotbar,
        int index,
        bool split)
    {
        sourceNearby = false;
        nearbySourceItem = null;

        sourceHotbar = isHotbar;
        sourceIndex = index;
        splitMode = split;
        hasSource = true;
    }

    // ==================================================
    // BẮT ĐẦU KÉO INVENTORY / HOTBAR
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
            !sourceNearby &&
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

        ShowDragGhost(
            GetDefinition(stack),
            draggingAmount,
            eventData
        );

        // Ẩn Item tại ô nguồn ngay lập tức.
        Refresh();
    }

    // ==================================================
    // BẮT ĐẦU KÉO NEARBY
    // ==================================================

    /// <summary>
    /// Bắt đầu kéo một World Item từ Nearby.
    ///
    /// Chưa gửi RPC nhặt vật phẩm ở thời điểm này.
    /// World Item vẫn tồn tại và Player khác vẫn
    /// có thể nhặt nó theo luật của Server.
    /// </summary>
    public bool BeginNearbyDrag(
        ZimboWorldItem worldItem,
        PointerEventData eventData)
    {
        if (!inventoryOpen ||
            !inventory ||
            dragging ||
            transferPending ||
            !worldItem ||
            !worldItem.IsAvailable ||
            !IsNearbyItemInRange(worldItem) ||
            eventData.button !=
                PointerEventData.InputButton.Left)
        {
            return false;
        }

        ZimboItemStack stack =
            worldItem.Stack;

        if (stack.IsEmpty ||
            !worldItem.TryGetDefinition(
                out ZimboItemDefinition definition))
        {
            return false;
        }

        CancelInteraction();

        sourceNearby = true;
        nearbySourceItem = worldItem;

        hasSource = true;
        sourceHotbar = false;
        sourceIndex = -1;

        draggingSourceStack = stack;
        draggingAmount = stack.Amount;

        dragging = true;

        hovering = false;

        HideTooltip();

        // Dùng DragGhost có sẵn của Inventory,
        // không tạo thêm Image hoặc Canvas riêng.
        ShowDragGhost(
            definition,
            draggingAmount,
            eventData
        );

        Refresh();

        return dragging && sourceNearby;
    }

    /// <summary>
    /// Nearby Slot sử dụng để tạm ẩn nội dung
    /// của chính World Item đang được kéo.
    /// Không thay đổi World Item thật.
    /// </summary>
    public bool IsDraggingNearbyItem(
        ZimboWorldItem worldItem)
    {
        return dragging &&
               sourceNearby &&
               ReferenceEquals(
                   nearbySourceItem,
                   worldItem
               );
    }

    /// <summary>
    /// Hủy kéo nếu Nearby Slot bị thu hồi về Pool
    /// do vật phẩm biến mất hoặc nằm ngoài bán kính.
    /// </summary>
    public void CancelNearbyDrag(
        ZimboWorldItem worldItem)
    {
        if (!IsDraggingNearbyItem(worldItem))
            return;

        CancelInteraction();

        Refresh();
    }

    private bool IsNearbyItemInRange(
        ZimboWorldItem worldItem)
    {
        if (!localPickup ||
            !worldItem ||
            !worldItem.IsAvailable)
        {
            return false;
        }

        float radius =
            localPickup.PickupRadius;

        if (radius <= 0f ||
            float.IsNaN(radius) ||
            float.IsInfinity(radius))
        {
            return false;
        }

        return worldItem.GetSqrDistanceXZ(
            inventory.transform.position
        ) <= radius * radius;
    }

    // ==================================================
    // HIỂN THỊ ITEM ĐANG KÉO
    // ==================================================

    private void ShowDragGhost(
        ZimboItemDefinition definition,
        int amount,
        PointerEventData eventData)
    {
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
            dragAmount.text = amount > 1
                ? "x" + amount
                : "";
        }

        if (dragGhost)
        {
            dragGhost.gameObject.SetActive(true);
            dragGhost.SetAsLastSibling();

            MoveDrag(eventData);
        }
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

        if (!inventory ||
            (localHealth && localHealth.IsDead))
        {
            CancelInteraction();
            return;
        }

        // World Item có thể thay đổi giữa hai frame.
        // Không tiếp tục kéo Snapshot đã lỗi thời.
        if (sourceNearby)
        {
            if (!nearbySourceItem ||
                !IsNearbyItemInRange(nearbySourceItem) ||
                !nearbySourceItem.Stack.Equals(
                    draggingSourceStack))
            {
                CancelInteraction();

                hovering = false;

                HideTooltip();
            }

            return;
        }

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
    // THẢ ITEM VÀO SLOT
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

        if (sourceNearby)
        {
            SubmitNearbyPickup(
                isHotbar,
                index
            );

            return;
        }

        SubmitTransfer(isHotbar, index);
    }

    private void SubmitTransfer(
        bool targetHotbar,
        int targetIndex)
    {
        if (!hasSource ||
            sourceNearby ||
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
    // GỬI YÊU CẦU NHẶT NEARBY VÀO SLOT
    // ==================================================

    private void SubmitNearbyPickup(
        bool targetHotbar,
        int targetIndex)
    {
        if (!inventory ||
            !sourceNearby ||
            !dragging ||
            transferPending ||
            !nearbySourceItem ||
            !IsValidSlot(targetHotbar, targetIndex) ||
            !IsNearbyItemInRange(nearbySourceItem))
        {
            CancelInteraction();
            Refresh();
            return;
        }

        ZimboWorldItem worldItem =
            nearbySourceItem;

        ZimboItemStack source =
            draggingSourceStack;

        ZimboItemStack target =
            inventory.GetSlot(
                targetHotbar,
                targetIndex
            );

        int amount = draggingAmount;

        if (!worldItem.Stack.Equals(source) ||
            !CanPreviewNearbyPickup(
                source,
                target,
                targetHotbar,
                targetIndex))
        {
            CancelInteraction();
            Refresh();
            return;
        }

        // Đăng ký yêu cầu đang chờ trước khi gửi RPC,
        // vì Host có thể nhận kết quả ngay lập tức.
        uint requestId =
            BeginPendingWorldTransfer(
                false,
                -1,
                targetHotbar,
                targetIndex,
                default,
                target,
                amount
            );

        CancelInteraction();

        hovering = false;

        HideTooltip();

        bool sent = inventory.RequestPickupToSlot(
            requestId,
            worldItem,
            source,
            targetHotbar,
            targetIndex,
            target,
            amount
        );

        if (!sent &&
            pendingWorldRequestId == requestId)
        {
            ClearPendingTransfer();
        }

        Refresh();
    }

    /// <summary>
    /// Kiểm tra sơ bộ tại Client để không gửi yêu cầu
    /// rõ ràng không hợp lệ. Server vẫn kiểm tra lại.
    /// </summary>
    private bool CanPreviewNearbyPickup(
        ZimboItemStack source,
        ZimboItemStack target,
        bool targetHotbar,
        int targetIndex)
    {
        if (source.IsEmpty)
            return false;

        ZimboItemDefinition definition =
            GetDefinition(source);

        if (!definition)
            return false;

        if (targetHotbar &&
            !definition.CanPlaceInHotbarSlot(
                targetIndex + 1))
        {
            return false;
        }

        if (target.IsEmpty)
            return true;

        // Nearby không đổi chỗ với Stack khác loại.
        // Tránh tự làm rơi vật phẩm đang có trong túi.
        return source.ItemId.Equals(target.ItemId) &&
               target.Amount < definition.MaxStack;
    }

    // ==================================================
    // THẢ ĐỒ BẰNG PHÍM
    // ==================================================

    private void HandleDropKey(
        Keyboard keyboard)
    {
        if (!inventory ||
            dragging ||
            transferPending ||
            !ZimboInputBindings.WasPressedThisFrame(
                ZimboInputAction.DropItem))
        {
            return;
        }

        bool fromHotbar;
        int fromIndex;

        if (inventoryOpen)
        {
            // Khi túi mở, thả vật phẩm ở Slot
            // đang được con trỏ chuột trỏ tới.
            if (!hovering)
                return;

            fromHotbar = hoverHotbar;
            fromIndex = hoverIndex;
        }
        else
        {
            // Khi túi đóng, sử dụng ô Hotbar
            // đang được Player chọn.
            fromHotbar = true;
            fromIndex = inventory.SelectedHotbar;
        }

        if (!IsValidSlot(fromHotbar, fromIndex))
            return;

        ZimboItemStack stack =
            inventory.GetSlot(
                fromHotbar,
                fromIndex
            );

        if (stack.IsEmpty)
            return;

        bool dropFullStack =
            IsDropStackModifierPressed(keyboard);

        int amount = dropFullStack
            ? stack.Amount
            : 1;

        // Đánh dấu giao dịch bằng phím.
        // Không xử lý giống thao tác kết thúc kéo.
        SubmitWorldDrop(
            fromHotbar,
            fromIndex,
            stack,
            amount,
            fromKeyboard: true
        );
    }

    private bool IsDropStackModifierPressed(
        Keyboard keyboard)
    {
        // Phím bổ trợ đọc từ Settings
        // (mặc định LeftCtrl, phụ RightCtrl).
        return ZimboInputBindings.IsPressed(
            ZimboInputAction.DropStackModifier
        );
    }

    // ==================================================
    // THẢ ĐỒ BẰNG KÉO CHUỘT
    // ==================================================

    /// <summary>
    /// Kiểm tra vị trí thả chuột có thuộc vùng
    /// gameplay hoặc Nearby hay không.
    ///
    /// Không coi ô trống giữa các Slot, Scrollbar
    /// hoặc nền Inventory là vùng thả đồ ra World.
    /// Lưu ý: vùng thả đồ và vùng khóa Combat là
    /// hai khái niệm khác nhau. Nearby cho phép
    /// thả đồ nhưng không cho click tấn công.
    /// </summary>
    private bool IsWorldDropArea(
        PointerEventData eventData)
    {
        if (eventData == null)
            return false;

        Vector2 position =
            eventData.position;

        // Không làm rơi Item khi kéo chuột ra khỏi
        // cửa sổ Game hoặc ra ngoài màn hình.
        if (position.x < 0f ||
            position.y < 0f ||
            position.x >= Screen.width ||
            position.y >= Screen.height)
        {
            return false;
        }

        Camera eventCamera =
            eventData.pressEventCamera;

        RectTransform inventoryRect =
            inventoryPanel
                ? inventoryPanel.transform as RectTransform
                : null;

        if (ContainsPointer(
            inventoryRect,
            position,
            eventCamera))
        {
            return false;
        }

        if (ContainsPointer(
            hotbarPanel,
            position,
            eventCamera))
        {
            return false;
        }

        // Kiểm tra thêm đối tượng UI thực tế đang
        // nhận Raycast, đề phòng Slot nằm ngoài Rect.
        GameObject hitObject =
            eventData.pointerCurrentRaycast.gameObject;

        if (hitObject)
        {
            Transform hit =
                hitObject.transform;

            if (inventoryPanel &&
                (hit == inventoryPanel.transform ||
                 hit.IsChildOf(inventoryPanel.transform)))
            {
                return false;
            }

            if (hotbarPanel &&
                (hit == hotbarPanel ||
                 hit.IsChildOf(hotbarPanel)))
            {
                return false;
            }
        }

        // Nearby nằm ngoài Inventory và Hotbar.
        // Kéo từ túi sang Nearby cũng được hiểu là
        // chủ động thả vật phẩm trở lại World.
        return true;
    }

    /// <summary>
    /// Gửi yêu cầu thả vật phẩm xuống World.
    ///
    /// fromKeyboard = true:
    /// Giữ trạng thái Hover, cập nhật Tooltip bằng
    /// Amount dự đoán giống như nội dung Slot.
    ///
    /// fromKeyboard = false:
    /// Kết thúc thao tác kéo, ẩn Tooltip như trước.
    ///
    /// Cả hai trường hợp dùng chung RPC và các
    /// điều kiện xác thực của Server.
    /// </summary>
    private void SubmitWorldDrop(
        bool fromHotbar,
        int fromIndex,
        ZimboItemStack source,
        int amount,
        bool fromKeyboard = false)
    {
        if (!inventory ||
            transferPending ||
            source.IsEmpty ||
            !IsValidSlot(fromHotbar, fromIndex) ||
            amount <= 0 ||
            amount > source.Amount ||
            !inventory.GetSlot(fromHotbar, fromIndex)
                .Equals(source))
        {
            CancelInteraction();
            Refresh();
            return;
        }

        uint requestId =
            BeginPendingWorldTransfer(
                fromHotbar,
                fromIndex,
                false,
                -1,
                source,
                default,
                amount
            );

        // Phải thiết lập trước khi gửi RPC.
        // NGO Host có thể nhận kết quả đồng bộ
        // ngay trong RequestDropToWorld.
        pendingKeyboardDrop = fromKeyboard;

        // Khi kéo từ Hotbar đang dùng, giữ trạng thái
        // tạm cất vũ khí đến khi gửi yêu cầu Drop.
        CancelInteraction(false);

        if (!fromKeyboard)
        {
            // Kéo thả vẫn sử dụng hành vi cũ.
            hovering = false;

            HideTooltip();
        }

        // Khi nhấn Q, không xóa hovering,
        // hoverHotbar, hoverIndex hoặc hoverCamera.
        //
        // GetDisplayStack sẽ hiển thị số lượng còn
        // lại trong thời gian chờ Server.
        //
        // Nếu Stack còn Item, Tooltip cập nhật xN
        // mà không bị tắt rồi bật lại.
        // Nếu Stack về 0, RefreshTooltip tự ẩn.

        try
        {
            bool sent = inventory.RequestDropToWorld(
                requestId,
                fromHotbar,
                fromIndex,
                source,
                amount
            );

            if (!sent &&
                pendingWorldRequestId == requestId)
            {
                ClearPendingTransfer();
            }
        }
        finally
        {
            EndEquipmentDrag();
        }

        Refresh();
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
        pendingWorldTransfer = false;
        pendingWorldRequestId = 0;

        // Mọi giao dịch bắt đầu với hành vi
        // ẩn Tooltip mặc định.
        //
        // Chỉ SubmitWorldDrop bằng phím
        // mới được phép bật lại cờ này.
        pendingKeyboardDrop = false;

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

    /// <summary>
    /// Đăng ký giao dịch giữa World và Inventory.
    ///
    /// Slot index = -1 biểu thị đầu còn lại thuộc
    /// World, không phải một Slot của Player.
    /// </summary>
    private uint BeginPendingWorldTransfer(
        bool fromHotbar,
        int fromIndex,
        bool toHotbar,
        int toIndex,
        ZimboItemStack source,
        ZimboItemStack target,
        int amount)
    {
        BeginPendingTransfer(
            fromHotbar,
            fromIndex,
            toHotbar,
            toIndex,
            source,
            target,
            amount
        );

        pendingWorldTransfer = true;

        unchecked
        {
            worldRequestCounter++;

            if (worldRequestCounter == 0)
                worldRequestCounter++;
        }

        pendingWorldRequestId =
            worldRequestCounter;

        return pendingWorldRequestId;
    }

    private void OnWorldTransferCompleted(
        uint requestId,
        int amount)
    {
        if (!transferPending ||
            !pendingWorldTransfer ||
            requestId != pendingWorldRequestId)
        {
            return;
        }

        // Server từ chối: bỏ trạng thái dự đoán UI,
        // hiển thị lại dữ liệu Inventory thực tế.
        //
        // Nếu Q đã làm Tooltip tạm ẩn vì số lượng
        // dự đoán bằng 0, trạng thái Hover vẫn còn.
        // Refresh sẽ tự khôi phục Tooltip đúng Amount.
        if (amount <= 0)
        {
            ClearPendingTransfer();
            Refresh();

            if (statusText)
            {
                statusText.text =
                    "Không thể chuyển vật phẩm";
            }

            return;
        }

        // Nếu Server đã chấp nhận nhưng NetworkList
        // chưa đến Client, tiếp tục chờ đồng bộ.
        // Không tự cộng hoặc trừ vật phẩm tại UI.
        ResolvePendingTransfer();

        Refresh();
    }

    private void ResolvePendingTransfer()
    {
        if (!transferPending || !inventory)
            return;

        if (pendingWorldTransfer)
        {
            // Drop có Slot nguồn thuộc Inventory.
            if (pendingSourceIndex >= 0)
            {
                if (!IsValidSlot(
                    pendingSourceHotbar,
                    pendingSourceIndex) ||
                    !inventory.GetSlot(
                        pendingSourceHotbar,
                        pendingSourceIndex
                    ).Equals(pendingSourceStack))
                {
                    ClearPendingTransfer();
                    return;
                }
            }

            // Pickup có Slot đích thuộc Inventory.
            if (pendingTargetIndex >= 0)
            {
                if (!IsValidSlot(
                    pendingTargetHotbar,
                    pendingTargetIndex) ||
                    !inventory.GetSlot(
                        pendingTargetHotbar,
                        pendingTargetIndex
                    ).Equals(pendingTargetStack))
                {
                    ClearPendingTransfer();
                    return;
                }
            }

            return;
        }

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

        pendingWorldTransfer = false;
        pendingWorldRequestId = 0;

        pendingKeyboardDrop = false;

        pendingSourceHotbar = false;
        pendingSourceIndex = -1;

        pendingTargetHotbar = false;
        pendingTargetIndex = -1;

        pendingSourceStack = default;
        pendingTargetStack = default;

        pendingTransferAmount = 0;
        pendingTransferDeadline = 0f;

        // Không thay đổi Hover khi giao dịch kết thúc.
        // Hover chỉ phản ánh vị trí con trỏ chuột.
    }

    // ==================================================
    // KẾT THÚC KÉO
    // ==================================================

    /// <summary>
    /// Được Inventory Slot gọi khi thả chuột.
    ///
    /// Nếu DropOn đã xử lý thành công, trạng thái
    /// dragging sẽ được xóa trước khi hàm này chạy.
    ///
    /// Nếu chuột nằm ngoài Inventory/Hotbar thì
    /// thực hiện thả vật phẩm xuống World.
    /// </summary>
    public void EndDrag(
        PointerEventData eventData)
    {
        if (dragging &&
            hasSource &&
            !sourceNearby &&
            inventoryOpen &&
            !transferPending &&
            enableDragDropToWorld &&
            eventData != null &&
            eventData.button ==
                PointerEventData.InputButton.Left &&
            IsWorldDropArea(eventData))
        {
            bool fromHotbar = sourceHotbar;
            int fromIndex = sourceIndex;

            ZimboItemStack source =
                draggingSourceStack;

            int amount = draggingAmount;

            // Kéo thả không sử dụng cơ chế giữ Tooltip
            // dành riêng cho thao tác bằng phím.
            SubmitWorldDrop(
                fromHotbar,
                fromIndex,
                source,
                amount,
                fromKeyboard: false
            );

            return;
        }

        // Thả trong vùng Inventory không hợp lệ
        // hoặc hủy kéo: khôi phục hiển thị ô nguồn.
        EndDrag();
    }

    /// <summary>
    /// Giữ API cũ cho các thành phần cần hủy kéo
    /// mà không có PointerEventData.
    /// </summary>
    public void EndDrag()
    {
        CancelInteraction();

        Refresh();
    }

    /// <summary>
    /// Nearby chỉ nhặt khi thả vào Slot hợp lệ.
    /// Thả ở nơi khác không làm thay đổi World Item.
    /// </summary>
    public void EndNearbyDrag(
        ZimboWorldItem worldItem)
    {
        if (!IsDraggingNearbyItem(worldItem))
            return;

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

        sourceNearby = false;
        nearbySourceItem = null;

        draggingSourceStack = default;
        draggingAmount = 0;

        HideDragGhost();

        if (endEquipmentDrag)
            EndEquipmentDrag();

        // Không xóa hovering tại đây.
        // Hủy lựa chọn/kéo không đồng nghĩa với
        // việc con trỏ đã rời Inventory Slot.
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
        {
            inventory.Changed -= Refresh;

            inventory.WorldTransferCompleted -=
                OnWorldTransferCompleted;
        }

        if (LocalInstance == this)
            LocalInstance = null;
    }

    private void OnValidate()
    {
        transferVisualTimeout =
            Mathf.Max(0.1f, transferVisualTimeout);
    }
}
