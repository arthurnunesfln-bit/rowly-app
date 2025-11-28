using UnityEngine;
using UnityEngine.UI;
using TMPro;

// View-model vindo do adapter
using RankData = RankItemUI;

public class RankingCard : MonoBehaviour
{
    [Header("Prefab Mode")]
    [SerializeField] bool isPodiumCard = false;            // TRUE nos 3 cards do p�dio

    [Header("Refs")]
    [SerializeField] Image Avatar;
    [SerializeField] TMP_Text PlayerName;
    [SerializeField] TMP_Text PlayerTime;
    [SerializeField] TMP_Text PlayerPosition;
    [SerializeField] Image BG;                 // box para destaque do jogador (lista)
    [SerializeField] Image IconRankArrow;      // delta � desativado agora

    [Header("Refs (Obsolete)")]
    [SerializeField] TMP_Text UnitTime;  // Desativado - unidade agora � inline no PlayerTime

    [Header("Settings")]
    [SerializeField] int unitSizePercent = 70;  // Tamanho da unidade (s/m) em %

    [Header("Sprites (opcional)")]
    [SerializeField] public Sprite sprBoxDefault;
    [SerializeField] public Sprite sprBoxSelected;
    [SerializeField] Sprite placeholderAvatar;

    int lastRank = -1;

    void Awake()
    {
        if (IconRankArrow) IconRankArrow.enabled = false; // delta - desativado
        if (UnitTime) UnitTime.gameObject.SetActive(false); // unidade agora � inline
    }

    public void SetData(RankData d)
    {
        Debug.Log($"[🎭 AVATAR] RankingCard.SetData() → Rank: {d.rank}, Jogador: {d.playerName}");
        Debug.Log($"[🎭 AVATAR]   Avatar sprite recebido: {(d.avatar != null ? d.avatar.name : "NULL")}");
        
        if (Avatar)
        {
            Avatar.sprite = d.avatar ? d.avatar : placeholderAvatar;
            Debug.Log($"[🎭 AVATAR]   Avatar.sprite definido como: {Avatar.sprite.name}");
        }
        
        if (PlayerName) PlayerName.SetText(StringUtils.RemovePlayFabSuffix(d.playerName));
        if (PlayerTime) PlayerTime.SetText(FormatTime(d.timeSec, d.isDistanceBased));
        if (PlayerPosition) PlayerPosition.SetText(d.rank.ToString());
        lastRank = d.rank;

        // Destaque do jogador local (somente na lista)
        if (BG && !isPodiumCard) BG.sprite = d.isLocalPlayer && sprBoxSelected ? sprBoxSelected : sprBoxDefault;
        else if (BG && isPodiumCard) BG.gameObject.SetActive(d.isLocalPlayer);
    }

    /// <summary>
    /// Formata tempo/distância com unidade inline de tamanho reduzido.
    /// </summary>
    /// <param name="value">Valor em segundos (desafios) ou metros (Free Run)</param>
    /// <param name="isDistanceBased">Se true, usa metros (m). Se false, usa segundos (s)</param>
    string FormatTime(float value, bool isDistanceBased = false)
    {
        if (float.IsNaN(value) || float.IsInfinity(value) || value < 0f)
            value = 0f;

        string unit = isDistanceBased ? "m" : "s";
        
        // Free Run: sem casas decimais (metros inteiros)
        // Desafios: 2 casas decimais (segundos)
        string formattedValue = isDistanceBased 
            ? $"{value:0}" 
            : $"{value:0.00}";
        
        // Valor + unidade com tamanho inline reduzido
        return $"{formattedValue}<size={unitSizePercent}%>{unit}</size>";
    }

    public int CurrentRank => lastRank;
}