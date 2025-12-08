using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Linq;

/// <summary>
/// Controlador de UI para a cena de ranking.
/// Gerencia a exibição visual do pódio, lista e status de carregamento.
/// </summary>
public class RankingUIController : MonoBehaviour
{
    [Header("Título")]
    [SerializeField] TextMeshProUGUI titleText;
    [SerializeField] int unitSizePercent = 70;

    [Header("Header")]
    [SerializeField] Image headerRibbon;
    [SerializeField] Sprite sprRibbon100;
    [SerializeField] Sprite sprRibbon250;
    [SerializeField] Sprite sprRibbon500;
    [SerializeField] Sprite sprRibbonDefault;

    [Header("Pódio")]
    [SerializeField] RankingCard podiumGold;
    [SerializeField] RankingCard podiumSilver;
    [SerializeField] RankingCard podiumCopper;
    [SerializeField] bool hideEmptyPodiumSlots = true;

    [Header("Lista")]
    [SerializeField] Transform listContent;
    [SerializeField] RankingCard listCardPrefab;
    [SerializeField] ScrollRect scroll;

    [Header("Status (cache/online)")]
    [SerializeField] GameObject statusBadge;         // Arraste um GameObject (ex: painel com texto)
    [SerializeField] TextMeshProUGUI statusText;     // (opcional) Texto dentro do badge
    [SerializeField] string statusUpdating = "Atualizando...";
    [SerializeField] string statusOffline = "Offline – exibindo dados salvos";
    [SerializeField] int onlineMaxResults = 50;

    [Header("Build automático")]
    [SerializeField] bool autoBuildOnEnable = true;
    [SerializeField] bool readChallengeFromGameManager = true;
    [SerializeField] bool readLocalUserFromGameManager = true;
    [SerializeField] string localUserIdOverride = "";

    readonly List<RankingCard> pool = new List<RankingCard>();

    void Start()
    {
        if (!autoBuildOnEnable) return;

        int challengeMeters = 0;
        if (readChallengeFromGameManager && GameManager.Instance != null)
            challengeMeters = GameManager.Instance.ChallengeDistance;

        // Fallback: se ChallengeDistance não foi setado (0), usar 100m como padrão
        if (challengeMeters == 0)
            challengeMeters = 100;

        string localUserId = localUserIdOverride;
        if (readLocalUserFromGameManager && GameManager.Instance != null)
            localUserId = GameManager.Instance.PhoneE164;

        ShowForChallenge(challengeMeters, localUserId);

        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
    }

    public void ShowForChallenge(int challengeMeters, string localUserId)
    {
        // Header (exatamente igual ao original)
        if (titleText)
        {
            if (challengeMeters == -2) // Semanal
                titleText.SetText("SEMANAL");
            else if (challengeMeters == -3) // Geral
                titleText.SetText("GERAL");
            else if (challengeMeters == -1) // Livre
                titleText.SetText("LIVRE");
            else
                titleText.SetText($"{challengeMeters}<size={unitSizePercent}%>m</size>");
        }

        if (headerRibbon)
        {
            headerRibbon.sprite = GetRibbonFor(challengeMeters);
            headerRibbon.enabled = headerRibbon.sprite != null;
        }

        // NOVA LÓGICA: Cache-first + online update
        if (PlayFabRankingManager.Instance != null)
        {
            // Verificar se é ranking semanal ou geral
            if (challengeMeters == -2 || challengeMeters == -3)
            {
                // Rankings especiais (semanal/geral)
                LoadSpecialRanking(challengeMeters, localUserId);
            }
            else
            {
                // Rankings normais (100m/250m/500m/Livre)
                // 1) Mostrar cache imediatamente (se houver)
                if (PlayFabRankingManager.Instance.TryGetCachedLeaderboard(challengeMeters, out var cached, onlineMaxResults))
                {
                    var cachedRanking = ConvertPlayFabToRanking(cached);
                    var cachedAvatars = BuildAvatarMapFromLeaderboard(cached); // Usa metadata
                    Refresh(cachedRanking, GetPlayerIdForPlayFab(localUserId), cachedAvatars, challengeMeters);
                }

                // Exibir status de atualização
                SetStatus(true, statusUpdating);

                // 2) Buscar online e substituir ao chegar
                LoadFromPlayFab(challengeMeters, localUserId);
            }
        }
        else
        {
            // PlayFab não disponível - mostrar vazio
            ClearAll();
            SetStatus(false, null);
        }
    }
    
    private void LoadSpecialRanking(int challengeMeters, string localUserId)
    {
        SetStatus(true, statusUpdating);
        
        if (challengeMeters == -2) // Semanal
        {
            PlayFabRankingManager.Instance.GetWeeklyRanking(
                onlineMaxResults,
                (entries) => 
                {
                    var ranking = ConvertPlayFabToRanking(entries);
                    var avatars = BuildAvatarMapFromLeaderboard(entries); // Usa metadata
                    Refresh(ranking, GetPlayerIdForPlayFab(localUserId), avatars, -2);
                    SetStatus(false, null);
                },
                (error) => 
                {
                    Debug.LogWarning("Erro ao carregar ranking semanal: " + error);
                    SetStatus(true, statusOffline);
                }
            );
        }
        else if (challengeMeters == -3) // Geral
        {
            PlayFabRankingManager.Instance.GetLifetimeRanking(
                onlineMaxResults,
                (entries) => 
                {
                    var ranking = ConvertPlayFabToRanking(entries);
                    var avatars = BuildAvatarMapFromLeaderboard(entries); // Usa metadata
                    Refresh(ranking, GetPlayerIdForPlayFab(localUserId), avatars, -3);
                    SetStatus(false, null);
                },
                (error) => 
                {
                    Debug.LogWarning("Erro ao carregar ranking geral: " + error);
                    SetStatus(true, statusOffline);
                }
            );
        }
    }
    
    private void LoadFromPlayFab(int challengeMeters, string localUserId)
    {
        PlayFabRankingManager.Instance.GetAcademyLeaderboard(
            challengeMeters,
            onlineMaxResults,
            (entries) => 
            {
                // Sucesso - converter e mostrar dados do PlayFab
                var ranking = ConvertPlayFabToRanking(entries);
                var avatars = BuildAvatarMapFromLeaderboard(entries); // Usa metadata
                Refresh(ranking, GetPlayerIdForPlayFab(localUserId), avatars, challengeMeters);
                SetStatus(false, null);
            },
            (error) => 
            {
                // PlayFab falhou - mostrar vazio
                Debug.LogWarning("PlayFab indisponível, nenhum dado disponível: " + error);
                ClearAll();
                SetStatus(true, statusOffline);
            }
        );
    }
    
    private Ranking ConvertPlayFabToRanking(List<LeaderboardEntry> entries)
    {
        var ranking = new Ranking();
        ranking.scores = new List<PlayerScore>();

        foreach (var entry in entries)
        {
            ranking.scores.Add(new PlayerScore
            {
                userId = entry.PlayFabId,
                playerName = entry.DisplayName,
                time = entry.TimeInSeconds
            });
        }

        return ranking;
    }
    
    private string GetPlayerIdForPlayFab(string fallbackLocalUserId)
    {
        // Usar EntityId (Progression API) se disponível, senão usar o local
        return PlayFabAuthManager.Instance?.IsLoggedIn == true 
            ? PlayFabAuthManager.Instance.CurrentEntityId 
            : fallbackLocalUserId;
    }
    
    Dictionary<string, Sprite> BuildAvatarMap(Ranking ranking)
    {
        var map = new Dictionary<string, Sprite>(ranking.scores.Count);
        foreach (var s in ranking.scores)
        {
            Sprite sp = null;
            
            // Tentar resolver avatar do usuário local primeiro
            if (GameManager.Instance != null)
            {
                sp = GameManager.Instance.ResolveAvatarSpriteForUser(s.userId);
            }
            
            // Se não encontrou e é PlayFab, tentar carregar do PlayFab
            if (sp == null && PlayFabAuthManager.Instance != null && PlayFabAuthManager.Instance.IsLoggedIn)
            {
                // Para o usuário atual, usar avatar do GameManager (comparar com EntityId!)
                string currentEntityId = PlayFabAuthManager.Instance.CurrentEntityId;
                if (s.userId == currentEntityId)
                {
                    sp = GameManager.Instance?.GetCurrentAvatarSprite();
                }
                // Para outros usuários, usar placeholder por enquanto
                // TODO: Implementar carregamento de avatares de outros usuários do PlayFab
            }
            
            if (sp != null) map[s.userId] = sp;
        }
        return map;
    }
    
    /// <summary>
    /// Versão melhorada que extrai avatares do metadata do PlayFab.
    /// </summary>
    Dictionary<string, Sprite> BuildAvatarMapFromLeaderboard(List<LeaderboardEntry> entries)
    {
        Debug.Log($"[🎭 AVATAR] RankingUIController.BuildAvatarMapFromLeaderboard() → Processando {entries.Count} entradas");
        
        var map = new Dictionary<string, Sprite>(entries.Count);
        var avatarCatalog = GameManager.Instance?.AvatarCatalog;
        
        if (GameManager.Instance == null || avatarCatalog == null)
        {
            Debug.LogError($"[🎭 AVATAR]   GameManager.Instance ou AvatarCatalog é NULL!");
        }
        
        foreach (var entry in entries)
        {
            Debug.Log($"[🎭 AVATAR]   Processando: {entry.DisplayName}, PlayFabId: {entry.PlayFabId}");
            Debug.Log($"[🎭 AVATAR]     Metadata JSON: {entry.Metadata}");
            
            Sprite sp = null;
            
            // 1. Tentar extrair avatar do metadata do PlayFab
            if (!string.IsNullOrEmpty(entry.Metadata))
            {
                var metadata = entry.GetMetadata();
                Debug.Log($"[🎭 AVATAR]     metadata.a (avatarKey): '{metadata.a}'");
                
                if (!string.IsNullOrEmpty(metadata.a) && avatarCatalog != null)
                {
                    sp = avatarCatalog.GetByKey(metadata.a);
                    
                    if (sp != null)
                    {
                        Debug.Log($"[🎭 AVATAR]     ✅ Sprite obtido do metadata: {sp.name}");
                    }
                    else
                    {
                        Debug.LogError($"[🎭 AVATAR]     ❌ Sprite NULL para avatarKey '{metadata.a}'");
                    }
                }
                else
                {
                    Debug.LogWarning($"[🎭 AVATAR]     metadata.a vazio ou AvatarCatalog NULL");
                }
            }
            else
            {
                Debug.LogWarning($"[🎭 AVATAR]     Metadata vazio para {entry.DisplayName}");
            }
            
            // 2. Se não encontrou, tentar resolver do usuário local
            if (sp == null && GameManager.Instance != null)
            {
                Debug.Log($"[🎭 AVATAR]     Tentando resolver do usuário local...");
                sp = GameManager.Instance.ResolveAvatarSpriteForUser(entry.PlayFabId);
                if (sp != null) Debug.Log($"[🎭 AVATAR]     ✅ Sprite resolvido localmente: {sp.name}");
            }
            
            // 3. Para o usuário atual, sempre usar avatar do GameManager (comparar com EntityId!)
            string currentEntityId = PlayFabAuthManager.Instance?.CurrentEntityId;
            if (!string.IsNullOrEmpty(currentEntityId) && entry.PlayFabId == currentEntityId)
            {
                Debug.Log($"[🎭 AVATAR]     É o jogador atual, usando avatar do GameManager");
                var currentAvatar = GameManager.Instance?.GetCurrentAvatarSprite();
                if (currentAvatar != null)
                {
                    sp = currentAvatar;
                    Debug.Log($"[🎭 AVATAR]     ✅ Avatar do jogador atual: {sp.name}");
                }
            }
            
            if (sp != null)
            {
                map[entry.PlayFabId] = sp;
                Debug.Log($"[🎭 AVATAR]     ✅ Sprite adicionado ao dicionário");
            }
            else
            {
                Debug.LogWarning($"[🎭 AVATAR]     ❌ Nenhum sprite encontrado para {entry.DisplayName}");
            }
        }
        
        Debug.Log($"[🎭 AVATAR] BuildAvatarMapFromLeaderboard() → Dicionário final: {map.Count} avatares mapeados");
        return map;
    }

    public void Refresh(Ranking model, string localUserId, Dictionary<string, Sprite> avatars = null, int challengeDistance = 100)
    {
        // ✅ Free Run usa distância (maior = melhor)
        bool isDistanceBased = (challengeDistance == -1);
        var items = RankingAdapter.ToUI(model, localUserId, avatars, isDistanceBased);
        Refresh(items);
    }

    public void Refresh(List<RankItemUI> items)
    {
        if (items == null) { ClearAll(); return; }
        items.Sort((a, b) => a.rank.CompareTo(b.rank));

        SetPodiumSlot(podiumGold,   items, 0);
        SetPodiumSlot(podiumSilver, items, 1);
        SetPodiumSlot(podiumCopper, items, 2);

        int needed = Mathf.Max(0, items.Count - 3);
        EnsurePool(needed); // se online chegar com mais itens, aumenta o pool

        for (int i = 0; i < needed; i++)
        {
            var ui = items[i + 3];
            var card = pool[i];
            if (!card.gameObject.activeSelf) card.gameObject.SetActive(true);
            card.transform.SetSiblingIndex(i);
            card.SetData(ui);
        }

        for (int i = needed; i < pool.Count; i++)
            if (pool[i].gameObject.activeSelf) pool[i].gameObject.SetActive(false);

        CenterScrollOnLocalPlayer();
    }

    void SetStatus(bool on, string message)
    {
        if (statusBadge) statusBadge.SetActive(on);
        if (statusText && !string.IsNullOrEmpty(message)) statusText.SetText(message);
    }

    void SetPodiumSlot(RankingCard slot, List<RankItemUI> items, int index)
    {
        if (!slot) return;
        bool has = items.Count > index;

        if (!has)
        {
            if (hideEmptyPodiumSlots && slot.gameObject.activeSelf)
                slot.gameObject.SetActive(false);
            return;
        }

        if (!slot.gameObject.activeSelf) slot.gameObject.SetActive(true);
        slot.SetData(items[index]);
    }

    void EnsurePool(int count)
    {
        while (pool.Count < count)
        {
            var c = Instantiate(listCardPrefab, listContent);
            pool.Add(c);
        }
    }

    public void ClearAll()
    {
        if (podiumGold) podiumGold.gameObject.SetActive(false);
        if (podiumSilver) podiumSilver.gameObject.gameObject.SetActive(false);
        if (podiumCopper) podiumCopper.gameObject.SetActive(false);
        foreach (var c in pool) if (c) c.gameObject.SetActive(false);
        if (titleText) titleText.SetText($"–");
    }

    Sprite GetRibbonFor(int meters)
    {
        switch (meters)
        {
            case 100: return sprRibbon100 ? sprRibbon100 : sprRibbonDefault;
            case 250: return sprRibbon250 ? sprRibbon250 : sprRibbonDefault;
            case 500: return sprRibbon500 ? sprRibbon500 : sprRibbonDefault;
            default: return sprRibbonDefault;
        }
    }

    private void CenterScrollOnLocalPlayer()
    {
        RankingCard localCard = pool.Find(c =>
            c.gameObject.activeSelf &&
            c.GetComponent<RankingCard>().CurrentRank > 3 &&
            c.GetComponent<Image>()?.sprite == listCardPrefab.GetComponent<RankingCard>().sprBoxSelected);

        if (localCard == null) return;

        Canvas.ForceUpdateCanvases();

        RectTransform content = scroll.content;
        RectTransform target = localCard.GetComponent<RectTransform>();

        float contentHeight = content.rect.height;
        float viewportHeight = scroll.viewport.rect.height;

        float cardPos = Mathf.Abs(target.anchoredPosition.y);
        float centerOffset = (viewportHeight / 2f) - (target.rect.height / 2f);

        float scrollY = Mathf.Clamp01((cardPos - centerOffset) / (contentHeight - viewportHeight));
        scroll.verticalNormalizedPosition = 1f - scrollY;
    }
}

