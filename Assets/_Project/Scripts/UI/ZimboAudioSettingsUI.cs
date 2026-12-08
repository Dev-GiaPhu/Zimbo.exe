using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Nút chỉnh âm lượng Nhạc nền / Hiệu ứng dùng chung cho menu chính
/// và menu tạm dừng (cùng giá trị lưu PlayerPrefs).
/// Chuột trái: tăng một nấc (vòng lại 0%), chuột phải: giảm một nấc.
/// Nút được nhân bản từ một nút có sẵn nên giữ đúng kiểu dáng.
/// </summary>
public sealed class ZimboAudioSettingsUI : MonoBehaviour, IPointerClickHandler
{
    public enum Channel
    {
        Music,
        Sound
    }

    private static readonly float[] Steps = { 0f, 0.1f, 0.25f, 0.4f, 0.55f, 0.7f, 0.85f, 1f };

    private Channel channel;
    private Button button;

    /// <summary>Tạo nút âm lượng bằng cách nhân bản nút mẫu, đặt ngay trước siblingIndex.</summary>
    public static Button Create(Button template, Channel channel, int siblingIndex)
    {
        if (!template)
            return null;

        Button clone = Instantiate(template, template.transform.parent);
        clone.name = "Button_" + channel + "Volume";
        clone.onClick.RemoveAllListeners();
        clone.transform.SetSiblingIndex(siblingIndex);
        clone.gameObject.SetActive(true);

        ZimboAudioSettingsUI view = clone.gameObject.AddComponent<ZimboAudioSettingsUI>();
        view.channel = channel;
        view.button = clone;
        clone.onClick.AddListener(() => view.Step(1));
        view.Refresh();
        return clone;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Right)
            Step(-1);
    }

    private void OnEnable()
    {
        Refresh();
    }

    private float Value
    {
        get => channel == Channel.Music ? ZimboMusic.Volume : ZimboSfx.Volume;
        set
        {
            if (channel == Channel.Music)
                ZimboMusic.Volume = value;
            else
                ZimboSfx.Volume = value;
        }
    }

    private void Step(int direction)
    {
        float current = Value;
        int index = 0;
        float best = float.MaxValue;

        for (int i = 0; i < Steps.Length; i++)
        {
            float d = Mathf.Abs(Steps[i] - current);

            if (d < best)
            {
                best = d;
                index = i;
            }
        }

        index = (index + direction + Steps.Length) % Steps.Length;
        Value = Steps[index];
        PlayerPrefs.Save();
        Refresh();
        ZimboSfx.PlayUi(ZimboSfx.Kind.Coin);
    }

    private void Refresh()
    {
        if (!button)
            button = GetComponent<Button>();

        float v = Value;
        string name = channel == Channel.Music ? "Music" : "Sound";
        ZimboMenuUIBuilder.SetButtonLabel(button, name + ": " + (v <= 0.001f ? "Off" : Mathf.RoundToInt(v * 100f) + "%"));
    }
}
