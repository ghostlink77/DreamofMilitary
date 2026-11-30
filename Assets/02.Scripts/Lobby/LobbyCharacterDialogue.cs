using DreamOfMilitary.Localization;
using System.Collections;
using DG.Tweening;
using DreamOfMilitary.Audio;
using DreamOfMilitary.Progression;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
[DisallowMultipleComponent]
public sealed class LobbyCharacterDialogue : MonoBehaviour, IPointerClickHandler, ICanvasRaycastFilter
{
    [SerializeField] private LobbyCharacterDialogueData data;
    [SerializeField] private RectTransform canvasRect;
    [SerializeField] private RectTransform bubble;
    [SerializeField] private Text dialogueText;
    [SerializeField] private CanvasGroup bubbleCanvasGroup;
    [SerializeField, Min(0.1f)] private float displaySeconds = 4f;

    private Image characterImage;
    private Coroutine hideRoutine;
    private Tween reaction;
    private Sequence bubbleMotion;
    private Vector3 originalScale;
    private Quaternion originalRotation;
    private Vector3 bubbleRestScale;
    private Quaternion bubbleRestRotation;
    private Vector2 bubbleRestPosition;

    private void Awake()
    {
        characterImage = GetComponent<Image>();
        originalScale = transform.localScale;
        originalRotation = transform.localRotation;
        bubbleRestScale = bubble.localScale;
        bubbleRestRotation = bubble.localRotation;
        bubbleRestPosition = bubble.anchoredPosition;
        HideImmediate();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
        {
            return;
        }

        var line = data.GetRandomLine(GameState.Instance.CurrentRank);
        HideImmediate();
        if (string.IsNullOrWhiteSpace(line))
        {
            return;
        }

        GameAudioController.Instance?.Playbutton();
        StopReaction();
        PlayRankReaction(GameState.Instance.CurrentRank);
        GameTextLocalization.Set(dialogueText, line);
        PositionBubble();
        ShowBubble();
    }

    private void PlayRankReaction(MilitaryRank rank)
    {
        Vector3 Scale(float x, float y) => Vector3.Scale(originalScale, new Vector3(x, y, 1f));
        switch (rank)
        {
            case MilitaryRank.PrivateSecondClass:
                reaction = DOTween.Sequence().SetUpdate(true)
                    .Append(transform.DOScale(Scale(0.96f, 1.10f), 0.09f).SetEase(Ease.OutCubic))
                    .Append(transform.DOScale(Scale(1.015f, 0.985f), 0.10f))
                    .Append(transform.DOScale(originalScale, 0.20f).SetEase(Ease.OutQuad));
                break;
            case MilitaryRank.PrivateFirstClass:
                reaction = DOTween.Sequence().SetUpdate(true)
                    .Append(transform.DOLocalRotateQuaternion(originalRotation * Quaternion.Euler(0f, 0f, -3f), 0.08f))
                    .Join(transform.DOScale(Scale(1.02f, 1.02f), 0.08f))
                    .Append(transform.DOLocalRotateQuaternion(originalRotation * Quaternion.Euler(0f, 0f, 1f), 0.10f))
                    .Append(transform.DOLocalRotateQuaternion(originalRotation, 0.14f))
                    .Join(transform.DOScale(originalScale, 0.14f));
                break;
            case MilitaryRank.Corporal:
                reaction = DOTween.Sequence().SetUpdate(true)
                    .Append(transform.DOScale(Scale(1.045f, 0.98f), 0.13f).SetEase(Ease.OutQuad))
                    .Join(transform.DOLocalRotateQuaternion(originalRotation * Quaternion.Euler(0f, 0f, 2.5f), 0.13f))
                    .Append(transform.DOScale(originalScale, 0.34f).SetEase(Ease.OutSine))
                    .Join(transform.DOLocalRotateQuaternion(originalRotation, 0.34f));
                break;
            case MilitaryRank.Sergeant:
                reaction = transform.DOLocalRotate(originalRotation.eulerAngles + Vector3.forward * 720f,
                        1.25f, RotateMode.FastBeyond360).SetEase(Ease.OutQuart).SetUpdate(true)
                    .OnComplete(() => transform.localRotation = originalRotation);
                break;
        }
    }

    private void ShowBubble()
    {
        bubbleRestPosition = bubble.anchoredPosition;
        bubble.localScale = BubbleScale(0.62f, 0.45f);
        bubble.localRotation = bubbleRestRotation * Quaternion.Euler(0f, 0f, -6f);
        bubble.anchoredPosition = bubbleRestPosition + new Vector2(-30f, -8f);
        bubbleCanvasGroup.alpha = 0f;
        bubble.gameObject.SetActive(true);

        // Fast launch, a wide impact pose, then a small counter-squash and settle.
        bubbleMotion = DOTween.Sequence().SetUpdate(true)
            .Append(bubble.DOScale(BubbleScale(1.035f, 0.94f), 0.13f).SetEase(Ease.OutCubic))
            .Join(bubble.DOAnchorPos(bubbleRestPosition + new Vector2(-6f, 3f), 0.13f).SetEase(Ease.OutCubic))
            .Join(bubble.DOLocalRotateQuaternion(bubbleRestRotation * Quaternion.Euler(0f, 0f, 2f), 0.13f))
            .Join(bubbleCanvasGroup.DOFade(1f, 0.065f))
            .Append(bubble.DOScale(BubbleScale(0.985f, 1.035f), 0.09f).SetEase(Ease.OutQuad))
            .Join(bubble.DOAnchorPos(bubbleRestPosition, 0.09f))
            .Join(bubble.DOLocalRotateQuaternion(bubbleRestRotation * Quaternion.Euler(0f, 0f, -0.8f), 0.09f))
            .Append(bubble.DOScale(bubbleRestScale, 0.12f).SetEase(Ease.OutQuad))
            .Join(bubble.DOLocalRotateQuaternion(bubbleRestRotation, 0.12f))
            .OnComplete(() =>
            {
                bubbleMotion = null;
                hideRoutine = StartCoroutine(HideAfterDelay());
            });
    }

    private Vector3 BubbleScale(float x, float y)
    {
        return Vector3.Scale(bubbleRestScale, new Vector3(x, y, 1f));
    }

    private void PlayExit()
    {
        // A short anticipation makes the quick fold toward the speaker readable.
        bubbleMotion = DOTween.Sequence().SetUpdate(true)
            .Append(bubble.DOScale(BubbleScale(1.025f, 1.02f), 0.055f).SetEase(Ease.OutQuad))
            .Join(bubble.DOAnchorPos(bubbleRestPosition + new Vector2(-3f, 1f), 0.055f))
            .Append(bubble.DOScale(BubbleScale(0.20f, 0.05f), 0.13f).SetEase(Ease.InCubic))
            .Join(bubble.DOAnchorPos(bubbleRestPosition + new Vector2(-30f, -2f), 0.13f).SetEase(Ease.InCubic))
            .Join(bubble.DOLocalRotateQuaternion(bubbleRestRotation * Quaternion.Euler(0f, 0f, -8f), 0.13f))
            .Join(bubbleCanvasGroup.DOFade(0f, 0.10f).SetEase(Ease.InQuad))
            .OnComplete(() =>
            {
                bubbleMotion = null;
                HideImmediate();
            });
    }

    private void PositionBubble()
    {
        var characterRect = GetCharacterRect();
        var rectTransform = characterImage.rectTransform;
        var center = canvasRect.InverseTransformPoint(rectTransform.TransformPoint(characterRect.center));
        var top = canvasRect.InverseTransformPoint(rectTransform.TransformPoint(
            new Vector3(characterRect.center.x, characterRect.yMax)));
        var position = new Vector2(canvasRect.rect.xMax - bubble.rect.width - 24f, Mathf.Lerp(center.y, top.y, 0.5f));
        var rank = GameState.Instance.CurrentRank;
        if (rank == MilitaryRank.PrivateSecondClass)
        {
            position.x -= 64f;
        }
        else
        {
            // Face positions within each rank's aspect-fitted sprite rectangle.
            var faceAnchor = rank switch
            {
                MilitaryRank.PrivateFirstClass => new Vector2(0.87f, 0.595f),
                MilitaryRank.Corporal => new Vector2(0.58f, 0.875f),
                MilitaryRank.Sergeant => new Vector2(0.58f, 0.595f),
                _ => new Vector2(0.5f, 0.75f)
            };
            var face = canvasRect.InverseTransformPoint(rectTransform.TransformPoint(new Vector3(
                Mathf.Lerp(characterRect.xMin, characterRect.xMax, faceAnchor.x),
                Mathf.Lerp(characterRect.yMin, characterRect.yMax, faceAnchor.y))));
            // The left-pointing tail is 52% below the bubble's top edge.
            position = (Vector2)face + new Vector2(28f, bubble.rect.height * 0.52f);
        }
        var bounds = canvasRect.rect;
        position.x = Mathf.Clamp(position.x, bounds.xMin + 12f, bounds.xMax - bubble.rect.width - 12f);
        position.y = Mathf.Clamp(position.y, bounds.yMin + bubble.rect.height + 12f, bounds.yMax - 12f);
        bubble.anchoredPosition = position;
    }

    public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
    {
        if (characterImage == null)
        {
            characterImage = GetComponent<Image>();
        }
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                characterImage.rectTransform, screenPoint, eventCamera, out var localPoint))
        {
            return false;
        }
        return GetCharacterRect().Contains(localPoint);
    }

    private Rect GetCharacterRect()
    {
        var rect = characterImage.rectTransform.rect;
        var sprite = characterImage.sprite;
        if (!characterImage.preserveAspect || sprite == null)
        {
            return rect;
        }

        var aspect = sprite.rect.width / sprite.rect.height;
        var pivot = characterImage.rectTransform.pivot;
        if (aspect > rect.width / rect.height)
        {
            var height = rect.width / aspect;
            rect.y += (rect.height - height) * pivot.y;
            rect.height = height;
        }
        else
        {
            var width = rect.height * aspect;
            rect.x += (rect.width - width) * pivot.x;
            rect.width = width;
        }
        return rect;
    }

    private IEnumerator HideAfterDelay()
    {
        yield return new WaitForSecondsRealtime(displaySeconds);
        hideRoutine = null;
        PlayExit();
    }

    private void HideImmediate()
    {
        if (hideRoutine != null)
        {
            StopCoroutine(hideRoutine);
            hideRoutine = null;
        }
        bubbleMotion?.Kill();
        bubbleMotion = null;
        if (bubble != null)
        {
            bubble.gameObject.SetActive(false);
            bubble.localScale = bubbleRestScale;
            bubble.localRotation = bubbleRestRotation;
            bubble.anchoredPosition = bubbleRestPosition;
        }
        if (bubbleCanvasGroup != null)
        {
            bubbleCanvasGroup.alpha = 0f;
        }
    }

    private void StopReaction()
    {
        reaction?.Kill();
        reaction = null;
        transform.localScale = originalScale;
        transform.localRotation = originalRotation;
    }

    private void OnDisable()
    {
        StopReaction();
        HideImmediate();
    }
}
