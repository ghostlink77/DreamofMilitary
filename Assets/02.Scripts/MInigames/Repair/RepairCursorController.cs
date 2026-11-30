using UnityEngine;
using UnityEngine.UI;

public class RepairCursorController : MonoBehaviour
{
    [Header("Canvas")]
    [SerializeField] private RectTransform canvasRect;
    [SerializeField] private Camera uiCamera;

    [Header("Screwdriver tip (normalized sprite coordinates)")]
    [SerializeField] private Vector2 tipPosition = new Vector2(0.02f, 0.99f);

    [Header("Screwdriver rotation")]
    [SerializeField] private float twistAngle = 70f;
    [SerializeField] private float twistSpeed = 12f;

    private RectTransform cursorRect;
    private float baseRotation;
    private float currentTwist;
    private bool previousCursorVisible;

    private void Awake()
    {
        cursorRect = GetComponent<RectTransform>();
        baseRotation = cursorRect.localEulerAngles.z;

        // Match the actual drawing bounds before placing the pivot at the tip.
        // Preserve Aspect otherwise adds empty space inside the tall prefab rect.
        var image = GetComponent<Image>();
        if (image != null && image.sprite != null && image.preserveAspect)
        {
            var spriteSize = image.sprite.rect.size;
            var size = cursorRect.rect.size;
            var scale = Mathf.Min(size.x / spriteSize.x, size.y / spriteSize.y);
            cursorRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, spriteSize.x * scale);
            cursorRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, spriteSize.y * scale);
        }
        cursorRect.pivot = tipPosition;
    }

    private void OnEnable()
    {
        previousCursorVisible = Cursor.visible;
        Cursor.visible = false;
        currentTwist = 0f;
        cursorRect.localRotation = Quaternion.Euler(0f, 0f, baseRotation);
        if (MouseInputManager.Instance != null) FollowMouse();
    }

    private void LateUpdate()
    {
        if (MouseInputManager.Instance == null) return;
        PlayTwistAnimation();
        FollowMouse();
    }

    private void FollowMouse()
    {
        if (cursorRect.parent is not RectTransform parentRect) return;
        var canvas = GetComponentInParent<Canvas>();
        var rootCanvas = canvas != null ? canvas.rootCanvas : null;
        var camera = rootCanvas != null && rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null : uiCamera != null ? uiCamera : rootCanvas != null ? rootCanvas.worldCamera : null;

        if (RectTransformUtility.ScreenPointToWorldPointInRectangle(parentRect,
            MouseInputManager.Instance.MouseScreenPosition, camera, out var worldPosition))
        {
            // World position addresses the pivot directly, regardless of anchors.
            cursorRect.position = worldPosition;
        }
    }

    private void PlayTwistAnimation()
    {
        var targetTwist = MouseInputManager.Instance.IsClickHeld() ? twistAngle : 0f;
        currentTwist = Mathf.Lerp(currentTwist, targetTwist, Time.unscaledDeltaTime * twistSpeed);
        cursorRect.localRotation = Quaternion.Euler(0f, 0f, baseRotation + currentTwist);
    }

    private void OnDisable()
    {
        Cursor.visible = previousCursorVisible;
    }
}
