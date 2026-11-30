using DreamOfMilitary.Localization;
using UnityEngine;
using UnityEngine.UI;

public sealed class LobbyTooltipView : MonoBehaviour
{
    [SerializeField] private LobbyTooltipData data;
    [SerializeField] private RectTransform canvasRect;
    [SerializeField] private RectTransform panel;
    [SerializeField] private Text titleText;
    [SerializeField] private Text bodyText;
    [SerializeField] private float screenMargin = 12f;
    [SerializeField] private float targetGap = 12f;

    private LobbyTooltipTarget owner;
    private readonly Rect[] placements = new Rect[4];

    private void Awake()
    {
        panel.gameObject.SetActive(false);
    }

    public void Show(LobbyTooltipTarget target, LobbyTooltipKind kind)
    {
        var text = data.GetText(kind);
        if (string.IsNullOrWhiteSpace(text.Body))
        {
            Hide();
            return;
        }

        owner = target;
        GameTextLocalization.Set(titleText, text.Title);
        GameTextLocalization.Set(bodyText, text.Body);
        var bodyHeight = Mathf.Ceil(bodyText.preferredHeight);
        bodyText.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, bodyHeight);
        panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, bodyHeight + 80f);
        Reposition(target);
    }

    public void Reposition(LobbyTooltipTarget target)
    {
        if (owner != target)
        {
            return;
        }

        var targetBounds = target.GetCanvasBounds(canvasRect);
        var width = panel.rect.width;
        var height = panel.rect.height;
        var centeredX = targetBounds.center.x - width * 0.5f;
        var centeredY = targetBounds.center.y - height * 0.5f;
        placements[0] = new Rect(targetBounds.xMin - targetGap - width, centeredY, width, height);
        placements[1] = new Rect(targetBounds.xMax + targetGap, centeredY, width, height);
        placements[2] = new Rect(centeredX, targetBounds.yMax + targetGap, width, height);
        placements[3] = new Rect(centeredX, targetBounds.yMin - targetGap - height, width, height);

        var bounds = canvasRect.rect;
        foreach (var candidate in placements)
        {
            var placement = candidate;
            placement.x = Mathf.Clamp(placement.x, bounds.xMin + screenMargin, bounds.xMax - width - screenMargin);
            placement.y = Mathf.Clamp(placement.y, bounds.yMin + screenMargin, bounds.yMax - height - screenMargin);
            if (placement.Overlaps(targetBounds))
            {
                continue;
            }

            panel.anchoredPosition = new Vector2(placement.xMin, placement.yMax);
            panel.gameObject.SetActive(true);
            return;
        }

        panel.gameObject.SetActive(false);
    }

    public void Hide(LobbyTooltipTarget target)
    {
        if (owner == target)
        {
            Hide();
        }
    }

    private void Hide()
    {
        owner = null;
        panel.gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        Hide();
    }
}
