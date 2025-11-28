using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class ChallengeRecordDisplay : MonoBehaviour
{
    public Image playerAvatar;
    public TMP_Text playerNameText;
    public TMP_Text playerTimeText;

    [Header("Avatar")]
    public Sprite placeholderAvatar;
    
    [Header("Auto Update (Novo Sistema)")]
    [Tooltip("Se > 0, busca automaticamente do cache no Start")]
    public int challengeDistance = 0; // 100, 250, 500, -1 (Free), 0 = desabilitado

    void Start()
    {
        Debug.Log($"[ChallengeRecordDisplay] Start() - GameObject: {gameObject.name}, challengeDistance: {challengeDistance}");
        
        if (challengeDistance != 0)
        {
            UpdateFromCache();
        }
        else
        {
            Debug.LogWarning($"[ChallengeRecordDisplay] {gameObject.name} - challengeDistance não configurado (0), auto-update desabilitado");
        }
    }
    
    /// <summary>
    /// Atualiza display buscando top 1 do cache (novo sistema otimizado).
    /// Instantâneo, sem API calls.
    /// </summary>
    public void UpdateFromCache()
    {
        Debug.Log($"[ChallengeRecordDisplay] UpdateFromCache() - GameObject: {gameObject.name}, challengeDistance: {challengeDistance}");
        
        if (PlayFabRankingManager.Instance == null)
        {
            Debug.LogWarning($"[ChallengeRecordDisplay] {gameObject.name} - PlayFabRankingManager.Instance é NULL");
            ClearDisplay();
            return;
        }
        
        var top1 = PlayFabRankingManager.Instance.GetTop1FromCache(challengeDistance);
        
        if (top1 == null)
        {
            Debug.Log($"[ChallengeRecordDisplay] {gameObject.name} - GetTop1FromCache({challengeDistance}) retornou NULL (sem dados)");
            ClearDisplay();
            return;
        }
        
        Debug.Log($"[ChallengeRecordDisplay] {gameObject.name} - Top1 encontrado: {top1.DisplayName}, Stat: {top1.StatValue}, Time: {top1.TimeInSeconds}");
        
        // Extrair metadata para avatar
        var metadata = top1.GetMetadata();
        Debug.Log($"[🎭 AVATAR] ChallengeRecordDisplay.UpdateFromCache() → Metadata extraído: a='{metadata.a}', c={metadata.c}, t={metadata.t}");
        
        Sprite avatarSprite = null;
        
        if (!string.IsNullOrEmpty(metadata.a))
        {
            Debug.Log($"[🎭 AVATAR]   Buscando sprite para avatarKey: '{metadata.a}'");
            
            if (GameManager.Instance?.AvatarCatalog != null)
            {
                avatarSprite = GameManager.Instance.AvatarCatalog.GetByKey(metadata.a);
                Debug.Log($"[🎭 AVATAR]   Sprite retornado: {(avatarSprite != null ? avatarSprite.name : "NULL")}");
                Debug.Log($"[ChallengeRecordDisplay] {gameObject.name} - Avatar: {metadata.a}, Sprite: {(avatarSprite != null ? "OK" : "NULL")}");
            }
            else
            {
                Debug.LogError($"[🎭 AVATAR]   GameManager.Instance ou AvatarCatalog é NULL!");
            }
        }
        else
        {
            Debug.LogWarning($"[🎭 AVATAR]   metadata.a está vazio, não há avatarKey");
            Debug.LogWarning($"[ChallengeRecordDisplay] {gameObject.name} - Avatar não disponível. Metadata: {metadata.a}, GameManager: {(GameManager.Instance != null ? "OK" : "NULL")}, Catalog: {(GameManager.Instance?.AvatarCatalog != null ? "OK" : "NULL")}");
        }
        
        // Verificar se é Free Run
        bool isFreeRun = (challengeDistance == -1 || challengeDistance == -2 || challengeDistance == -3);
        int distanceMeters = isFreeRun ? top1.StatValue : 0;
        
        Debug.Log($"[ChallengeRecordDisplay] {gameObject.name} - isFreeRun: {isFreeRun}, distanceMeters: {distanceMeters}");
        
        // Aplicar filtro de limpeza no nome antes de exibir
        SetRecord(
            top1.DisplayName, 
            top1.TimeInSeconds, 
            avatarSprite, 
            isFreeRun, 
            distanceMeters
        );
    }

    /// <summary>
    /// Método legado para compatibilidade (chamadas manuais).
    /// </summary>
    public void SetRecord(string name, float time, Sprite avatar = null, bool isFreeRun = false, int distanceMeters = 0)
    {
        bool hasValidRecord = time > 0f && !string.IsNullOrEmpty(name) && name != "Sem recorde";

        Debug.Log($"[ChallengeRecordDisplay] SetRecord() - GameObject: {gameObject.name}");
        Debug.Log($"[ChallengeRecordDisplay]   name: '{name}', time: {time}, avatar: {(avatar != null ? "OK" : "NULL")}");
        Debug.Log($"[ChallengeRecordDisplay]   isFreeRun: {isFreeRun}, distanceMeters: {distanceMeters}");
        Debug.Log($"[ChallengeRecordDisplay]   hasValidRecord: {hasValidRecord}");

        gameObject.SetActive(hasValidRecord);
        Debug.Log($"[ChallengeRecordDisplay]   gameObject.SetActive({hasValidRecord}) executado");

        if (hasValidRecord)
        {
            if (playerNameText) 
            {
                playerNameText.text = StringUtils.RemovePlayFabSuffix(name);
                Debug.Log($"[ChallengeRecordDisplay]   playerNameText.text = '{StringUtils.RemovePlayFabSuffix(name)}'");
            }
            
            if (playerTimeText)
            {
                if (isFreeRun)
                {
                    playerTimeText.text = distanceMeters > 0 ? $"{distanceMeters}m" : "—";
                }
                else
                {
                    playerTimeText.text = FormatTime(time);
                }
                Debug.Log($"[ChallengeRecordDisplay]   playerTimeText.text = '{playerTimeText.text}'");
            }

            if (playerAvatar)
            {
                playerAvatar.sprite = avatar != null ? avatar : placeholderAvatar;
                Debug.Log($"[ChallengeRecordDisplay]   playerAvatar.sprite = {(playerAvatar.sprite != null ? playerAvatar.sprite.name : "NULL")}");
            }
        }
    }
    
    private void ClearDisplay()
    {
        Debug.LogWarning($"[ChallengeRecordDisplay] ClearDisplay() - GameObject: {gameObject.name} - Desabilitando (sem dados)");
        
        gameObject.SetActive(false);
        
        if (playerNameText) playerNameText.text = "—";
        if (playerTimeText) playerTimeText.text = "—";
        if (playerAvatar) playerAvatar.sprite = placeholderAvatar;
    }

    private string FormatTime(float seconds)
    {
        if (float.IsNaN(seconds) || float.IsInfinity(seconds) || seconds < 0f)
            seconds = 0f;

        return $"{seconds:0.00}s";
    }
}
