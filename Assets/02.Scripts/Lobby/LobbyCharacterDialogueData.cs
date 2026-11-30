using System;
using DreamOfMilitary.Progression;
using UnityEngine;

[CreateAssetMenu(fileName = "LobbyCharacterDialogueData", menuName = "Dream Of Military/Lobby Character Dialogue Data")]
public sealed class LobbyCharacterDialogueData : ScriptableObject
{
    [Header("이병 대사")]
    [SerializeField, TextArea(2, 4)] private string[] privateSecondClass = new string[10];
    [Header("일병 대사")]
    [SerializeField, TextArea(2, 4)] private string[] privateFirstClass = new string[10];
    [Header("상병 대사")]
    [SerializeField, TextArea(2, 4)] private string[] corporal = new string[10];
    [Header("병장 대사")]
    [SerializeField, TextArea(2, 4)] private string[] sergeant = new string[10];

    public string GetRandomLine(MilitaryRank rank)
    {
        var lines = rank switch
        {
            MilitaryRank.PrivateSecondClass => privateSecondClass,
            MilitaryRank.PrivateFirstClass => privateFirstClass,
            MilitaryRank.Corporal => corporal,
            MilitaryRank.Sergeant => sergeant,
            _ => throw new ArgumentOutOfRangeException(nameof(rank))
        };

        if (lines == null || lines.Length == 0)
        {
            return string.Empty;
        }
        return lines[UnityEngine.Random.Range(0, lines.Length)];
    }
}
