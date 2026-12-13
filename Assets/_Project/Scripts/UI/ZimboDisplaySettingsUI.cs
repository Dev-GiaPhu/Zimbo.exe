using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Nút chỉnh hiển thị dùng chung cho menu chính và menu tạm dừng
/// (cùng giá trị lưu PlayerPrefs, xem ZimboDisplaySettings).
/// Chuột trái: lựa chọn kế tiếp (vòng lại), chuột phải: lựa chọn trước.
///
/// Nút được nhân bản lúc chạy từ nút "Sound Effects" có sẵn
/// (EnsureButtons) nên giữ đúng kiểu dáng mà không cần dựng lại prefab.
/// </summary>
public sealed class ZimboDisplaySettingsUI : MonoBehaviour, IPointerClickHandler
{
    public enum Option
    {
        FrameRate,
        Graphics
    }

    private const string AudioRowName = "Row_Audio";
    private const string DisplayRowName = "Row_Display";

    [SerializeField] private Option option;
    [SerializeField] private Button button;

    public Option Kind => option;

    /// <summary>
    /// Thêm các nút hiển thị ngay sau nút âm lượng Hiệu ứng trong menu
    /// (nếu menu chưa có). Gọi trong Awake của menu.
    ///
    /// compactRows = true: xếp Nhạc/Hiệu ứng thành một hàng và các nút
    /// hiển thị thành một hàng bên dưới, để menu không cao thêm
    /// (dùng cho menu tạm dừng vốn đã nhiều nút).
    /// </summary>
    public static void EnsureButtons(GameObject menuRoot, bool compactRows = false)
    {
        if (!menuRoot)
            return;

        if (menuRoot.GetComponentsInChildren<ZimboDisplaySettingsUI>(true).Length > 0)
            return;

        ZimboAudioSettingsUI music = null;
        ZimboAudioSettingsUI sound = null;

        foreach (ZimboAudioSettingsUI view in menuRoot.GetComponentsInChildren<ZimboAudioSettingsUI>(true))
        {
            if (!view)
                continue;

            if (view.AudioChannel == ZimboAudioSettingsUI.Channel.Sound && !sound)
                sound = view;
            else if (view.AudioChannel == ZimboAudioSettingsUI.Channel.Music && !music)
                music = view;
        }

        if (!sound)
            return;

        Transform column = sound.transform.parent;
        System.Array kinds = System.Enum.GetValues(typeof(Option));

        bool canPair = compactRows && music &&
                       music.transform.parent == column &&
                       column.GetComponent<VerticalLayoutGroup>();

        if (!canPair)
        {
            int index = sound.transform.GetSiblingIndex();

            foreach (Option kind in kinds)
            {
                ZimboDisplaySettingsUI view = CloneFrom(sound.gameObject, kind, column);
                view.transform.SetSiblingIndex(++index);
            }

            return;
        }

        float height = RowHeight(sound.gameObject);
        int rowIndex = Mathf.Min(
            music.transform.GetSiblingIndex(),
            sound.transform.GetSiblingIndex());

        RectTransform audioRow = CreateRow(column, AudioRowName, height, rowIndex);
        RectTransform displayRow = CreateRow(column, DisplayRowName, height, rowIndex + 1);

        GameObject template = sound.gameObject;

        foreach (Option kind in kinds)
        {
            ZimboDisplaySettingsUI view = CloneFrom(template, kind, displayRow);
            MakeRowCell(view.gameObject);
        }

        music.transform.SetParent(audioRow, false);
        sound.transform.SetParent(audioRow, false);
        MakeRowCell(music.gameObject);
        MakeRowCell(sound.gameObject);
    }

    private static ZimboDisplaySettingsUI CloneFrom(GameObject template, Option kind, Transform parent)
    {
        // Nhân bản khi mẫu đang tắt để Awake/OnEnable của
        // ZimboAudioSettingsUI trên bản sao không chạy.
        bool wasActive = template.activeSelf;
        template.SetActive(false);
        GameObject clone = Instantiate(template, parent, false);
        template.SetActive(wasActive);

        clone.name = "Button_" + kind;

        ZimboAudioSettingsUI audio = clone.GetComponent<ZimboAudioSettingsUI>();
        if (audio)
            DestroyImmediate(audio);

        Button cloneButton = clone.GetComponent<Button>();
        if (cloneButton)
            cloneButton.onClick.RemoveAllListeners();

        ZimboDisplaySettingsUI view = clone.AddComponent<ZimboDisplaySettingsUI>();
        view.option = kind;
        view.button = cloneButton;

        clone.SetActive(wasActive);
        return view;
    }

    private static float RowHeight(GameObject button)
    {
        LayoutElement element = button.GetComponent<LayoutElement>();

        if (element && element.preferredHeight > 0f)
            return element.preferredHeight;

        RectTransform rect = button.transform as RectTransform;
        return rect && rect.rect.height > 1f ? rect.rect.height : 84f;
    }

    private static RectTransform CreateRow(Transform column, string name, float height, int siblingIndex)
    {
        GameObject row = new GameObject(
            name,
            typeof(RectTransform),
            typeof(HorizontalLayoutGroup),
            typeof(LayoutElement));

        RectTransform rect = (RectTransform)row.transform;
        rect.SetParent(column, false);
        rect.SetSiblingIndex(siblingIndex);

        VerticalLayoutGroup columnLayout = column.GetComponent<VerticalLayoutGroup>();

        HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
        layout.spacing = columnLayout ? columnLayout.spacing : 18f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = true;

        LayoutElement element = row.GetComponent<LayoutElement>();
        element.minHeight = height;
        element.preferredHeight = height;
        element.flexibleWidth = 1f;

        return rect;
    }

    // Nút trong hàng: chia đều bề ngang, chữ tự thu nhỏ nếu thiếu chỗ.
    private static void MakeRowCell(GameObject cell)
    {
        LayoutElement element = cell.GetComponent<LayoutElement>();

        if (!element)
            element = cell.AddComponent<LayoutElement>();

        element.minWidth = 0f;
        element.preferredWidth = 0f;
        element.flexibleWidth = 1f;

        TMP_Text text = cell.GetComponentInChildren<TMP_Text>(true);

        if (text && !text.enableAutoSizing)
        {
            float size = text.fontSize;
            text.fontSizeMax = size;
            text.fontSizeMin = Mathf.Max(8f, size * 0.6f);
            text.enableAutoSizing = true;
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Right)
            Step(-1);
    }

    private void Awake()
    {
        if (!button)
            button = GetComponent<Button>();
        if (button)
            button.onClick.AddListener(() => Step(1));
    }

    private void OnEnable()
    {
        Refresh();
    }

    private void Step(int direction)
    {
        switch (option)
        {
            case Option.Graphics:
            {
                int count = ZimboDisplaySettings.GraphicsLevelCount;
                int next = ((int)ZimboDisplaySettings.CurrentGraphicsLevel + direction + count) % count;
                ZimboDisplaySettings.CurrentGraphicsLevel = (ZimboDisplaySettings.GraphicsLevel)next;
                break;
            }

            default:
            {
                int count = ZimboDisplaySettings.FrameModeCount;
                int next = ((int)ZimboDisplaySettings.CurrentFrameMode + direction + count) % count;
                ZimboDisplaySettings.CurrentFrameMode = (ZimboDisplaySettings.FrameMode)next;
                break;
            }
        }

        Refresh();
        ZimboSfx.PlayUi(ZimboSfx.Kind.Coin);
    }

    public string Label
    {
        get
        {
            switch (option)
            {
                case Option.Graphics:
                    return "Graphics: " + ZimboDisplaySettings.GraphicsLevelLabel(ZimboDisplaySettings.CurrentGraphicsLevel);

                default:
                    return "FPS: " + ZimboDisplaySettings.FrameModeLabel(ZimboDisplaySettings.CurrentFrameMode);
            }
        }
    }

    private void Refresh()
    {
        if (!button)
            button = GetComponent<Button>();

        ZimboMenuUIBuilder.SetButtonLabel(button, Label);
    }
}
