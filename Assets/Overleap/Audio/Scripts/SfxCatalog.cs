using UnityEngine;
using System;
using System.Collections.Generic;

[CreateAssetMenu(menuName = "REMO/Audio/SFX Catalog", fileName = "SfxCatalog")]
public class SfxCatalog : ScriptableObject
{
    [Serializable]
    public class SfxEntry
    {
        public string key;
        public AudioClip clip;
    }

    public List<SfxEntry> entries;

    private Dictionary<string, AudioClip> _map;

    public void BuildIndex()
    {
        _map = new ();
        foreach (var e in entries)
            if (!string.IsNullOrEmpty(e.key) && e.clip != null)
                _map[e.key] = e.clip;
    }

    public bool TryGet(string key, out AudioClip clip)
    {
        if (_map == null) BuildIndex();
        return _map.TryGetValue(key, out clip);
    }
}