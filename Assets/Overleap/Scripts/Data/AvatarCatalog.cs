using UnityEngine;

[CreateAssetMenu(menuName = "REMO/Avatar Catalog")]
public class AvatarCatalog : ScriptableObject
{
    public Sprite[] male;
    public Sprite[] female;

    public string GetRandomKey(CharacterId id)
    {
        if (id == CharacterId.Male)
        {
            int i = Random.Range(0, Mathf.Max(1, male.Length));
            return $"male_{i}";
        }
        else
        {
            int i = Random.Range(0, Mathf.Max(1, female.Length));
            return $"female_{i}";
        }
    }

    public Sprite GetByKey(string key)
    {
        Debug.Log($"[🎭 AVATAR] AvatarCatalog.GetByKey() → Buscando sprite para key: '{key}'");
        
        if (string.IsNullOrEmpty(key))
        {
            Debug.LogWarning($"[🎭 AVATAR]   Key está vazio ou NULL, retornando null");
            return null;
        }
        
        var parts = key.Split('_'); // ex.: "male_3"
        if (parts.Length != 2)
        {
            Debug.LogError($"[🎭 AVATAR]   ❌ ERRO: Formato de key inválido '{key}' (esperado: 'male_X' ou 'female_X')");
            return null;
        }

        bool isMale = parts[0] == "male";
        if (!int.TryParse(parts[1], out int idx))
        {
            Debug.LogError($"[🎭 AVATAR]   ❌ ERRO: Índice inválido em key '{key}'");
            return null;
        }

        var arr = isMale ? male : female;
        bool isValid = (arr != null && idx >= 0 && idx < arr.Length);
        
        if (isValid)
        {
            var sprite = arr[idx];
            Debug.Log($"[🎭 AVATAR]   ✅ Sprite encontrado para key '{key}': {sprite.name}");
            return sprite;
        }
        
        Debug.LogError($"[🎭 AVATAR]   ❌ ERRO: Sprite NÃO encontrado para key '{key}' (índice {idx} fora do range)");
        Debug.Log($"[🎭 AVATAR]   Arrays disponíveis - male: {male?.Length ?? 0}, female: {female?.Length ?? 0}");
        return null;
    }

    public static bool KeyMatchesCharacter(string key, CharacterId id)
    {
        return !string.IsNullOrEmpty(key) &&
               ((id == CharacterId.Male && key.StartsWith("male_")) ||
                (id == CharacterId.Female && key.StartsWith("female_")));
    }
}
