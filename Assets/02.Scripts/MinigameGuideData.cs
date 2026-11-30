using System;
using UnityEngine;

[CreateAssetMenu(menuName = "Dream Of Military/Minigame Guides")]
public sealed class MinigameGuideData : ScriptableObject
{
    [Serializable]
    public sealed class Entry
    {
        [SerializeField] private GameObject prefab;
        [SerializeField] private string title;
        [SerializeField, TextArea(3, 8)] private string instructions;
        public GameObject Prefab => prefab;
        public string Title => title;
        public string Instructions => instructions;
    }
    [SerializeField] private Entry[] entries = Array.Empty<Entry>();
    public bool TryGet(GameObject prefab, out Entry entry)
    {
        foreach (var candidate in entries)
        {
            if (candidate != null && candidate.Prefab == prefab) { entry = candidate; return true; }
        }
        entry = null;
        return false;
    }
}
