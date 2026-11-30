using DreamOfMilitary.Routine;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class LobbyTooltipTarget : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerMoveHandler
{
    [SerializeField] private LobbyTooltipView view;
    [SerializeField] private LobbyTooltipKind kind;
    [SerializeField] private LobbyMenuController lobbyMenu;

    private Graphic hoverGraphic;
    private bool isHovering;
    private readonly Vector3[] corners = new Vector3[4];

    private void Awake()
    {
        hoverGraphic = GetComponent<Graphic>();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        UpdateHover(eventData);
    }

    public void OnPointerMove(PointerEventData eventData)
    {
        UpdateHover(eventData);
    }

    private void UpdateHover(PointerEventData eventData)
    {
        // Children can forward pointer events outside their parent's padded hit area.
        if (!RectTransformUtility.RectangleContainsScreenPoint(
                hoverGraphic.rectTransform, eventData.position,
                eventData.enterEventCamera, hoverGraphic.raycastPadding))
        {
            OnPointerExit(eventData);
            return;
        }

        if (isHovering)
        {
            view.Reposition(this);
            return;
        }

        isHovering = true;
        var resolvedKind = kind;
        if (kind == LobbyTooltipKind.Routine && lobbyMenu != null && lobbyMenu.CanTakeExam)
        {
            resolvedKind = RoutineFlowController.Instance.IsDischargeExam()
                ? LobbyTooltipKind.DischargeExam
                : LobbyTooltipKind.PromotionExam;
        }
        view.Show(this, resolvedKind);
    }

    public Rect GetCanvasBounds(RectTransform canvasRect)
    {
        var rect = hoverGraphic.rectTransform.rect;
        var padding = kind == LobbyTooltipKind.Rank ? hoverGraphic.raycastPadding : Vector4.zero;
        rect.xMin += padding.x;
        rect.yMin += padding.y;
        rect.xMax -= padding.z;
        rect.yMax -= padding.w;
        corners[0] = new Vector3(rect.xMin, rect.yMin);
        corners[1] = new Vector3(rect.xMin, rect.yMax);
        corners[2] = new Vector3(rect.xMax, rect.yMax);
        corners[3] = new Vector3(rect.xMax, rect.yMin);

        var matrix = canvasRect.worldToLocalMatrix * hoverGraphic.rectTransform.localToWorldMatrix;
        var minimum = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
        var maximum = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
        foreach (var corner in corners)
        {
            var point = (Vector2)matrix.MultiplyPoint3x4(corner);
            minimum = Vector2.Min(minimum, point);
            maximum = Vector2.Max(maximum, point);
        }
        return Rect.MinMaxRect(minimum.x, minimum.y, maximum.x, maximum.y);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovering = false;
        view.Hide(this);
    }

    private void OnDisable()
    {
        isHovering = false;
        if (view != null)
        {
            view.Hide(this);
        }
    }
}
