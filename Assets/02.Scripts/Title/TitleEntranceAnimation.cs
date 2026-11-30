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

    private Tween titleTextTween;
    private Tween titleCharacterTween;
    private bool initialized;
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
        initialized = true;

        PlayTitleTextEntrance();
        PlayCharacterEntrance();
    }

    private void OnEnable()
    {
        if (!initialized) return;
        StartTitleTextFloating();
        StartCharacterFloating();
    }

    private void OnDisable()
    {
        titleTextTween?.Kill();
        titleCharacterTween?.Kill();
        titleTextTween = null;
        titleCharacterTween = null;
        if (!initialized) return;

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
        titleTextTween = DOTween.Sequence()
            .Append(titleText.DOAnchorPos(titleTextPosition + new Vector2(-12, -6), duration * .58f).SetEase(Ease.OutExpo))
            .Join(titleText.DOScale(Vector3.Scale(titleTextScale, new Vector3(1.06f, .92f, 1)), duration * .58f))
            .Join(titleText.DOLocalRotateQuaternion(titleTextRotation * Quaternion.Euler(0, 0, 2), duration * .58f))
            .Append(titleText.DOAnchorPos(titleTextPosition + new Vector2(3, 3), duration * .18f))
            .Join(titleText.DOScale(Vector3.Scale(titleTextScale, new Vector3(.98f, 1.04f, 1)), duration * .18f))
            .Join(titleText.DOLocalRotateQuaternion(titleTextRotation * Quaternion.Euler(0, 0, -.8f), duration * .18f))
            .Append(titleText.DOAnchorPos(titleTextPosition, duration * .24f).SetEase(Ease.OutQuad))
            .Join(titleText.DOScale(titleTextScale, duration * .24f))
            .Join(titleText.DOLocalRotateQuaternion(titleTextRotation, duration * .24f))
            .OnComplete(StartTitleTextFloating)
            .SetLink(gameObject);
    }

    private void PlayCharacterEntrance()
    {
        var duration = Mathf.Max(.1f, entranceDuration);
        float offScreenOffset = titleCharacter.rect.width + ((RectTransform)titleCharacter.parent).rect.width;
        titleCharacter.anchoredPosition = titleCharacterPosition + Vector2.left * offScreenOffset;
        titleCharacter.localRotation = characterRotation * Quaternion.Euler(0, 0, 8);
        titleCharacterTween = DOTween.Sequence().AppendInterval(.12f)
            .Append(titleCharacter.DOAnchorPos(titleCharacterPosition + new Vector2(16, 6), duration * .7f).SetEase(Ease.OutCubic))
            .Join(titleCharacter.DOLocalRotateQuaternion(characterRotation * Quaternion.Euler(0, 0, -3), duration * .7f))
            .Append(titleCharacter.DOAnchorPos(titleCharacterPosition, duration * .3f).SetEase(Ease.OutBack))
            .Join(titleCharacter.DOLocalRotateQuaternion(characterRotation, duration * .3f))
            .OnComplete(StartCharacterFloating)
            .SetLink(gameObject);
    }

    private void StartTitleTextFloating()
    {
        var period = Mathf.Max(.1f, floatingDuration) * 2.5f;
        titleTextTween = DOVirtual.Float(0f, 2f * Mathf.PI, period, angle =>
        {
            var sway = Mathf.Sin(angle);
            var lift = (1f - Mathf.Cos(angle)) * .5f;
            titleText.anchoredPosition = titleTextPosition + floatingHeight * new Vector2(-.15f * sway, .45f * lift);
            titleText.localScale = titleTextScale * (1f + .02f * lift);
            titleText.localRotation = titleTextRotation * Quaternion.Euler(0f, 0f, .9f * sway);
        }).SetEase(Ease.Linear).SetLoops(-1).SetLink(gameObject);
    }

    private void StartCharacterFloating()
    {
        var period = Mathf.Max(.1f, floatingDuration) * 2f;
        titleCharacterTween = DOVirtual.Float(0f, 2f * Mathf.PI, period, angle =>
        {
            var sway = Mathf.Sin(angle);
            var lift = (1f - Mathf.Cos(angle)) * .5f;
            titleCharacter.anchoredPosition = titleCharacterPosition + floatingHeight * new Vector2(.26f * sway, lift);
            titleCharacter.localRotation = characterRotation * Quaternion.Euler(0f, 0f, -1.25f * sway);
        }).SetEase(Ease.Linear).SetLoops(-1).SetLink(gameObject);
    }
}
