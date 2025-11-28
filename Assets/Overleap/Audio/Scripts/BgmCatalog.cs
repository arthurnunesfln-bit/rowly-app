using UnityEngine;
using System;
using System.Collections.Generic;

[CreateAssetMenu(menuName = "REMO/Audio/BGM Catalog", fileName = "BgmCatalog")]
public class BgmCatalog : ScriptableObject
{
    [Serializable]
    public class BgmEntry
    {
        public string key;            // ex: "menu", "easy", "medium", "hard", "victory"
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 1f;
        public bool loop = true;
    }

    public List<BgmEntry> tracks;

    private Dictionary<string, BgmEntry> _map;

    public void BuildIndex()
    {
        _map = new ();
        foreach (var e in tracks)
            if (!string.IsNullOrEmpty(e.key) && e.clip != null && !_map.ContainsKey(e.key))
                _map[e.key] = e;
    }

    public bool TryGet(string key, out BgmEntry entry)
    {
        if (_map == null) BuildIndex();
        return _map.TryGetValue(key, out entry);
    }
}

