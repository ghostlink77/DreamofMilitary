using DreamOfMilitary.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Displays timing supplied by the minigame without owning its clock or judgement.</summary>
public sealed class EasyTimingBar : MonoBehaviour
{
    [SerializeField] private RectTransform timingWindow;
    [SerializeField] private RectTransform cursor;
    [SerializeField] private Image windowImage;
    [SerializeField] private TextMeshProUGUI instruction;

    private bool available;

    public void SetDifficulty(int tier)
    {
        available = tier == 1;
        Hide();
    }

    public void Show(float progress, float windowStart, float windowEnd,
        bool highlighted, string message)
    {
        if (!available)
        {
            Hide();
            return;
        }

        if (!gameObject.activeSelf) gameObject.SetActive(true);

        windowStart = Mathf.Clamp01(windowStart);
        windowEnd = Mathf.Clamp(windowEnd, windowStart, 1f);
        timingWindow.anchorMin = new Vector2(windowStart, 0f);
        timingWindow.anchorMax = new Vector2(windowEnd, 1f);
        timingWindow.offsetMin = Vector2.zero;
        timingWindow.offsetMax = Vector2.zero;

        var position = new Vector2(Mathf.Clamp01(progress), 0.5f);
        cursor.anchorMin = position;
        cursor.anchorMax = position;
        cursor.anchoredPosition = Vector2.zero;

        windowImage.color = highlighted
            ? new Color(1f, 0.08f, 0.08f, 0.95f)
            : new Color(1f, 1f, 1f, 0.48f);
        GameTextLocalization.Set(instruction, message);
    }

    public void Hide()
    {
        if (gameObject.activeSelf) gameObject.SetActive(false);
    }
}
