using System;
using UnityEngine;

public enum LobbyTooltipKind
{
    Training,
    Routine,
    Rank,
    ServiceMonths,
    PromotionExam,
    DischargeExam
}

[CreateAssetMenu(fileName = "LobbyTooltipData", menuName = "Dream Of Military/Lobby Tooltip Data")]
public sealed class LobbyTooltipData : ScriptableObject
{
    [Serializable]
    public sealed class TooltipText
    {
        [SerializeField] private string title;
        [SerializeField, TextArea(2, 6)] private string body;

        public string Title => title;
        public string Body => body;
    }

    [Header("훈련 시작")]
    [SerializeField] private TooltipText training = new();
    [Header("일과 시작")]
    [SerializeField] private TooltipText routine = new();
    [Header("계급")]
    [SerializeField] private TooltipText rank = new();
    [Header("복무 개월 수")]
    [SerializeField] private TooltipText serviceMonths = new();
    [Header("일과 버튼이 심사로 바뀔 때")]
    [SerializeField] private TooltipText promotionExam = new();
    [SerializeField] private TooltipText dischargeExam = new();

    public TooltipText GetText(LobbyTooltipKind kind)
    {
        return kind switch
        {
            LobbyTooltipKind.Training => training,
            LobbyTooltipKind.Routine => routine,
            LobbyTooltipKind.Rank => rank,
            LobbyTooltipKind.ServiceMonths => serviceMonths,
            LobbyTooltipKind.PromotionExam => promotionExam,
            LobbyTooltipKind.DischargeExam => dischargeExam,
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };
    }
}
