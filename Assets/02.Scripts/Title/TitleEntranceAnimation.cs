using DG.Tweening;
using UnityEngine;

public sealed class TitleEntranceAnimation : MonoBehaviour
{
    [Header("Title Elements")]
    [SerializeField] private RectTransform titleText;
    [SerializeField] private RectTransform titleCharacter;

    [Header("Entrance")]
    [SerializeField, Min(0f)] private float entranceDuration = 0.9f;

    [Header("Floating")]
    [SerializeField, Min(0f)] private float floatingHeight = 16f;
    [SerializeField, Min(0f)] private float floatingDuration = 1.4f;

    private Sequence titleTextSequence;
    private Sequence titleCharacterSequence;
    private Vector2 titleTextPosition;
    private Vector2 titleCharacterPosition;
    private Vector3 titleTextScale;
    private Quaternion titleTextRotation;
    private Quaternion characterRotation;

    private void Start()
    {
        if (titleText == null || titleCharacter == null)
        {
            Debug.LogError("Title entrance animation requires both title RectTransforms.", this);
            enabled = false;
            return;
        }

        titleTextPosition = titleText.anchoredPosition;
        titleCharacterPosition = titleCharacter.anchoredPosition;
        titleTextScale = titleText.localScale;
        titleTextRotation = titleText.localRotation;
        characterRotation = titleCharacter.localRotation;

        PlayTitleTextEntrance();
        PlayCharacterEntrance();
    }

    private void OnDisable()
    {
        titleTextSequence?.Kill();
        titleCharacterSequence?.Kill();

        if (titleText != null)
        {
            titleText.anchoredPosition = titleTextPosition;
            titleText.localScale = titleTextScale;
            titleText.localRotation = titleTextRotation;
        }

        if (titleCharacter != null)
        {
            titleCharacter.anchoredPosition = titleCharacterPosition;
            titleCharacter.localRotation = characterRotation;
        }
    }

    private void PlayTitleTextEntrance()
    {
        var duration = Mathf.Max(.1f, entranceDuration);
        float offScreenOffset = titleText.rect.width + ((RectTransform)titleText.parent).rect.width;
        titleText.anchoredPosition = titleTextPosition + new Vector2(offScreenOffset, 65);
        titleText.localScale = titleTextScale * 1.25f;
        titleText.localRotation = titleTextRotation * Quaternion.Euler(0, 0, -9);
        titleTextSequence = DOTween.Sequence()
            .Append(titleText.DOAnchorPos(titleTextPosition + new Vector2(-12, -6), duration * .58f).SetEase(Ease.OutExpo))
            .Join(titleText.DOScale(Vector3.Scale(titleTextScale, new Vector3(1.06f, .92f, 1)), duration * .58f))
            .Join(titleText.DOLocalRotateQuaternion(titleTextRotation * Quaternion.Euler(0, 0, 2), duration * .58f))
            .Append(titleText.DOAnchorPos(titleTextPosition + new Vector2(3, 3), duration * .18f))
            .Join(titleText.DOScale(Vector3.Scale(titleTextScale, new Vector3(.98f, 1.04f, 1)), duration * .18f))
            .Join(titleText.DOLocalRotateQuaternion(titleTextRotation * Quaternion.Euler(0, 0, -.8f), duration * .18f))
            .Append(titleText.DOAnchorPos(titleTextPosition, duration * .24f).SetEase(Ease.OutQuad))
            .Join(titleText.DOScale(titleTextScale, duration * .24f))
            .Join(titleText.DOLocalRotateQuaternion(titleTextRotation, duration * .24f))
            .OnComplete(() => titleTextSequence = DOTween.Sequence()
                .AppendInterval(Mathf.Max(1f, floatingDuration * 1.8f))
                .Append(titleText.DOPunchScale(titleTextScale * .035f, .34f, 4, .5f))
                .Join(titleText.DOPunchRotation(new Vector3(0, 0, 1.5f), .34f, 4, .5f))
                .SetLoops(-1).SetLink(gameObject))
            .SetLink(gameObject);
    }

    private void PlayCharacterEntrance()
    {
        var duration = Mathf.Max(.1f, entranceDuration);
        float offScreenOffset = titleCharacter.rect.width + ((RectTransform)titleCharacter.parent).rect.width;
        titleCharacter.anchoredPosition = titleCharacterPosition + Vector2.left * offScreenOffset;
        titleCharacter.localRotation = characterRotation * Quaternion.Euler(0, 0, 8);
        titleCharacterSequence = DOTween.Sequence().AppendInterval(.12f)
            .Append(titleCharacter.DOAnchorPos(titleCharacterPosition + new Vector2(16, 6), duration * .7f).SetEase(Ease.OutCubic))
            .Join(titleCharacter.DOLocalRotateQuaternion(characterRotation * Quaternion.Euler(0, 0, -3), duration * .7f))
            .Append(titleCharacter.DOAnchorPos(titleCharacterPosition, duration * .3f).SetEase(Ease.OutBack))
            .Join(titleCharacter.DOLocalRotateQuaternion(characterRotation, duration * .3f))
            .OnComplete(() => titleCharacterSequence = DOTween.Sequence()
                .AppendInterval(Mathf.Max(.8f, floatingDuration))
                .Append(titleCharacter.DOAnchorPosY(titleCharacterPosition.y + floatingHeight * .7f, .16f).SetEase(Ease.OutQuad))
                .Join(titleCharacter.DOLocalRotateQuaternion(characterRotation * Quaternion.Euler(0, 0, -1.6f), .16f))
                .Append(titleCharacter.DOAnchorPos(titleCharacterPosition, .28f).SetEase(Ease.OutBounce))
                .Join(titleCharacter.DOLocalRotateQuaternion(characterRotation, .28f))
                .SetLoops(-1).SetLink(gameObject))
            .SetLink(gameObject);
    }
}
