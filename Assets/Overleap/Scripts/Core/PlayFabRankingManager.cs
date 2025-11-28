using UnityEngine;
using PlayFab;
using PlayFab.ClientModels;
using System.Collections.Generic;
using System;
using System.Linq;
using ProgressionModels = PlayFab.ProgressionModels;

/// <summary>
/// Gerencia rankings e leaderboards do PlayFab.
/// Autenticação agora é gerenciada pelo PlayFabAuthManager.
/// </summary>
public class PlayFabRankingManager : MonoBehaviour
{
    [System.Serializable]
    private class RankingSnapshot
    {
        public List<LeaderboardEntry> entries;
        public string academyId;
        public int challengeDistance;
        public long timestamp;
        
        public DateTime SavedAt => DateTime.FromBinary(timestamp);
        public bool IsExpired(float hoursLimit) => (DateTime.Now - SavedAt).TotalHours > hoursLimit;
    }
    
    [Header("Cache Settings")]
    [SerializeField] private float cacheExpiryHours = 24f;
    
    // Metadata temporário para uso após submit (SDK não suporta enviar ao PlayFab)
    private RankingMetadata _pendingMetadata;
    private int _pendingChallengeDistance;
    private float _pendingTime;
    
    private static PlayFabRankingManager _instance;
    public static PlayFabRankingManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<PlayFabRankingManager>();
            }
            return _instance;
        }
    }
    
    // ===== Propriedades de Compatibilidade (delegam para AuthManager) =====
    [Obsolete("Use PlayFabAuthManager.Instance.IsLoggedIn")]
    public bool IsLoggedIn => PlayFabAuthManager.Instance?.IsLoggedIn ?? false;
    
    [Obsolete("Use PlayFabAuthManager.Instance.CurrentPlayerId")]
    public string CurrentPlayerId => PlayFabAuthManager.Instance?.CurrentPlayerId ?? "";
    
    [Obsolete("Use PlayFabAuthManager.Instance.CurrentPlayerName")]
    public string CurrentPlayerName => PlayFabAuthManager.Instance?.CurrentPlayerName ?? "";
    
    [Obsolete("Use PlayFabAuthManager.Instance.CurrentAcademy")]
    public AcademyConfig CurrentAcademy => PlayFabAuthManager.Instance?.CurrentAcademy;
    
    [Obsolete("Use PlayFabAuthManager.Instance.IsLoginInProgress")]
    public bool IsLoginInProgress => PlayFabAuthManager.Instance?.IsLoginInProgress ?? false;
    
    // ===== Eventos =====
    [Obsolete("Use PlayFabAuthManager.Instance.OnLoginComplete")]
    public event Action<bool> OnLoginComplete
    {
        add { if (PlayFabAuthManager.Instance != null) PlayFabAuthManager.Instance.OnLoginComplete += value; }
        remove { if (PlayFabAuthManager.Instance != null) PlayFabAuthManager.Instance.OnLoginComplete -= value; }
    }
    
    public event Action<bool> OnScoreSubmitComplete;
    public event Action<List<LeaderboardEntry>, bool> OnLeaderboardLoaded;
    
    void Awake()
    {
        if (_instance == null)
        {
            _instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else if (_instance != this)
        {
            Destroy(gameObject);
        }
    }
    
    void Start()
    {
        Debug.Log("[PlayFabRanking] Inicializado. Autenticação gerenciada por PlayFabAuthManager.");
    }
    
    // ===== Métodos de Compatibilidade (delegam para AuthManager) =====
    
    [Obsolete("Use PlayFabAuthManager.Instance.LoginPlayer()")]
    public void LoginPlayer()
    {
        PlayFabAuthManager.Instance?.LoginPlayer();
    }
    
    [Obsolete("Use PlayFabAuthManager.Instance.WaitForLoginWithTimeout()")]
    public System.Collections.IEnumerator WaitForLoginWithTimeout(float timeoutSeconds = 3f, System.Action<bool> onComplete = null)
    {
        if (PlayFabAuthManager.Instance != null)
        {
            yield return PlayFabAuthManager.Instance.WaitForLoginWithTimeout(timeoutSeconds, onComplete);
        }
        else
        {
            Debug.LogError("[PlayFabRanking] AuthManager não encontrado!");
            onComplete?.Invoke(false);
        }
    }

    [Obsolete("Use PlayFabAuthManager.Instance.SwitchAccountAndLogin()")]
    public void SwitchAccountAndLogin(string phoneE164 = null)
    {
        PlayFabAuthManager.Instance?.SwitchAccountAndLogin(phoneE164);
    }
    
    [Obsolete("Use PlayFabAuthManager.Instance.Logout()")]
    public void Logout()
    {
        PlayFabAuthManager.Instance?.Logout();
    }
    
    [Obsolete("Use PlayFabAuthManager.Instance.ForceReconnect()")]
    public void ForceReconnect()
    {
        PlayFabAuthManager.Instance?.ForceReconnect();
    }
    
    
    /// <summary>
    /// Submete score ao PlayFab (tempo para desafios fixos, distância para Free Run).
    /// NOTA: Ghost replay NÃO é enviado ao servidor, permanece apenas local.
    /// </summary>
    public void SubmitScore(float time, int challengeDistance, RankingMetadata metadata = null)
    {
        var auth = PlayFabAuthManager.Instance;
        if (auth == null || !auth.IsLoggedIn)
        {
            Debug.LogWarning("[PlayFabRanking] Score não enviado - sem conexão com servidor.");
            OnScoreSubmitComplete?.Invoke(false);
            return;
        }
        
        var academyConfig = auth.CurrentAcademy;
        if (academyConfig == null)
        {
            Debug.LogError("[PlayFabRanking] Configuração da academia não encontrada!");
            return;
        }
        
        // Rankings baseados em distância (Free, Weekly, Lifetime) usam METROS direto
        // Rankings baseados em tempo (100m, 250m, 500m) usam MILISSEGUNDOS
        bool isDistanceBasedRanking = (challengeDistance == -1 || challengeDistance == -2 || challengeDistance == -3);
        
        int valueToSubmit;
        if (isDistanceBasedRanking)
        {
            // Distância: usar metros direto (arredondar para inteiro)
            valueToSubmit = Mathf.RoundToInt(time);
            Debug.Log($"[PlayFabRanking.SubmitScore] Enviando DISTÂNCIA: {time:F1}m → {valueToSubmit} (sem conversão)");
        }
        else
        {
            // Tempo: converter para milissegundos
            valueToSubmit = Mathf.RoundToInt(time * 1000);
            Debug.Log($"[PlayFabRanking.SubmitScore] Enviando TEMPO: {time:F2}s → {valueToSubmit}ms");
        }
        
        // Preparar metadata (avatar do jogador atual + dados adicionais)
        if (metadata == null && GameManager.Instance?.PlayerData != null)
        {
            metadata = new RankingMetadata(GameManager.Instance.PlayerData.avatarKey);
        }
        
        Debug.Log($"[🎭 AVATAR] PlayFabRankingManager.SubmitScore() → Enviando para PlayFab");
        Debug.Log($"[🎭 AVATAR]   challengeDistance: {challengeDistance}, time: {time}");
        
        if (metadata != null)
        {
            Debug.Log($"[🎭 AVATAR]   metadata.a (avatarKey): '{metadata.a}'");
            Debug.Log($"[🎭 AVATAR]   metadata.c (calorias): {metadata.c}");
            Debug.Log($"[🎭 AVATAR]   metadata.t (tempo): {metadata.t}");
        }
        else
        {
            Debug.LogWarning($"[🎭 AVATAR]   metadata é NULL!");
        }
        
        string metadataJson = metadata?.ToJson();
        
        if (!string.IsNullOrEmpty(metadataJson))
        {
            Debug.Log($"[🎭 AVATAR]   metadata JSON a enviar: {metadataJson}");
        }
        
        // Validar tamanho do metadata (PlayFab limita a 50 caracteres UTF-8)
        if (!string.IsNullOrEmpty(metadataJson) && metadataJson.Length > 50)
        {
            Debug.LogWarning($"[PlayFabRanking] Metadata muito grande ({metadataJson.Length} chars), truncando para 50. Original: {metadataJson}");
            metadataJson = metadataJson.Substring(0, 50);
        }
        
        // Salvar para atualizar cache local após sucesso
        _pendingMetadata = metadata;
        _pendingChallengeDistance = challengeDistance;
        _pendingTime = time;
        
        // Usar Progression API (sistema moderno) com Metadata
        var statistics = new List<ProgressionModels.StatisticUpdate>
        {
            new ProgressionModels.StatisticUpdate
            {
                Name = academyConfig.GetStatisticName(challengeDistance),
                Scores = new List<string> { valueToSubmit.ToString() },
                Metadata = metadataJson  // ✅ Metadata enviado ao PlayFab
            }
        };
        
        var request = new ProgressionModels.UpdateStatisticsRequest
        {
            Statistics = statistics
        };
        
        // Debug logs desabilitados (focar em ghost)
        // Debug.Log($"[PlayFabRanking] Enviando score: {time:F2} → {valueToSubmit} para {challengeDistance}");
        
        PlayFabProgressionAPI.UpdateStatistics(request, 
            (result) => OnScoreSubmitSuccess(result, time, challengeDistance),
            OnScoreSubmitFailure);
    }
    
    private void OnScoreSubmitSuccess(ProgressionModels.UpdateStatisticsResponse result, float time, int challengeDistance)
    {
        // Debug logs desabilitados (focar em ghost)
        // Debug.Log($"[PlayFabRanking.OnScoreSubmitSuccess] Score enviado com sucesso: {time:F2}s para {challengeDistance}m");
        
        // Atualizar cache local usando metadata pendente
        UpdateLocalCacheAfterSubmit(_pendingTime, _pendingChallengeDistance, _pendingMetadata);
        
        // Limpar metadata pendente
        _pendingMetadata = null;
        
        OnScoreSubmitComplete?.Invoke(true);
    }
    
    private void OnScoreSubmitFailure(PlayFabError error)
    {
        Debug.LogError($"[PlayFabRanking.OnScoreSubmitFailure] Erro ao enviar score: {error.ErrorMessage}");
        Debug.LogError($"[PlayFabRanking.OnScoreSubmitFailure] Código do erro: {error.Error}");
        Debug.LogError($"[PlayFabRanking.OnScoreSubmitFailure] Detalhes: {JsonUtility.ToJson(error)}");
        OnScoreSubmitComplete?.Invoke(false);
    }
    
    public void GetAcademyLeaderboard(int challengeDistance, int maxResults = -1, 
                                     Action<List<LeaderboardEntry>> onSuccess = null, 
                                     Action<string> onFailure = null)
    {
        var auth = PlayFabAuthManager.Instance;
        var academyConfig = auth?.CurrentAcademy;
        
        // Buscar rankings NÃO precisa de login, só de academyConfig
        if (academyConfig == null)
        {
            Debug.LogWarning("[PlayFabRanking] Academy config não disponível");
            LoadFromCache(challengeDistance, onSuccess, onFailure);
            return;
        }
        
        int resultsCount = maxResults > 0 ? maxResults : academyConfig.maxLocalResults;
        // Limite máximo da API PlayFab Progression: PageSize ≤ 100
        // Se precisar de mais resultados, implementar paginação manual
        resultsCount = Mathf.Min(resultsCount, 100);
        
        string leaderboardName = academyConfig.GetLeaderboardName(challengeDistance);
        
        Debug.Log($"[PlayFabRanking.GetAcademyLeaderboard] 🔍 Buscando leaderboard: '{leaderboardName}' (academyId: '{academyConfig.academyId}')");
        
        var request = new ProgressionModels.GetEntityLeaderboardRequest
        {
            LeaderboardName = leaderboardName,
            StartingPosition = 1,
            PageSize = (uint)resultsCount
        };
        
        PlayFabProgressionAPI.GetLeaderboard(request, 
            (result) => 
            {
                var entries = ConvertProgressionLeaderboardResult(result.Rankings, challengeDistance);
                SaveToCache(entries, challengeDistance, academyConfig.academyId);
                
                Debug.Log($"[PlayFabRanking] Ranking carregado: {entries.Count} jogadores");
                OnLeaderboardLoaded?.Invoke(entries, false);
                onSuccess?.Invoke(entries);
            },
            (error) => 
            {
                Debug.LogWarning($"[PlayFabRanking] Erro ao carregar ranking online: {error.ErrorMessage}");
                LoadFromCache(challengeDistance, onSuccess, onFailure);
            });
    }
    
    /// <summary>
    /// Busca ranking semanal (distância acumulada na semana)
    /// </summary>
    public void GetWeeklyRanking(int maxResults = -1, 
                                Action<List<LeaderboardEntry>> onSuccess = null, 
                                Action<string> onFailure = null)
    {
        var auth = PlayFabAuthManager.Instance;
        var academyConfig = auth?.CurrentAcademy;
        
        // Buscar rankings NÃO precisa de login, só de academyConfig
        if (academyConfig == null)
        {
            Debug.LogWarning("[PlayFabRanking] Academy config não disponível");
            LoadFromCache(-2, onSuccess, onFailure);
            return;
        }
        
        int resultsCount = maxResults > 0 ? maxResults : 50;
        // Limite máximo da API PlayFab Progression: PageSize ≤ 100
        // Se precisar de mais resultados, implementar paginação manual
        resultsCount = Mathf.Min(resultsCount, 100);
        
        string leaderboardName = academyConfig.GetLeaderboardName(-2);
        
        Debug.Log($"[PlayFabRanking.GetWeeklyRanking] 🔍 Buscando leaderboard: '{leaderboardName}' (academyId: '{academyConfig.academyId}')");
        
        var request = new ProgressionModels.GetEntityLeaderboardRequest
        {
            LeaderboardName = leaderboardName,
            StartingPosition = 1,
            PageSize = (uint)resultsCount
        };
        
        PlayFabProgressionAPI.GetLeaderboard(request, 
            (result) => 
            {
                var entries = ConvertProgressionLeaderboardResult(result.Rankings, -2);
                SaveToCache(entries, -2, academyConfig.academyId);
                
                Debug.Log($"[PlayFabRanking] Ranking semanal carregado: {entries.Count} jogadores");
                onSuccess?.Invoke(entries);
            },
            (error) => 
            {
                Debug.LogWarning($"[PlayFabRanking] Erro ao carregar ranking semanal online: {error.ErrorMessage}");
                LoadFromCache(-2, onSuccess, onFailure);
            });
    }
    
    /// <summary>
    /// Busca ranking geral (distância total de vida)
    /// </summary>
    public void GetLifetimeRanking(int maxResults = -1, 
                                  Action<List<LeaderboardEntry>> onSuccess = null, 
                                  Action<string> onFailure = null)
    {
        var auth = PlayFabAuthManager.Instance;
        var academyConfig = auth?.CurrentAcademy;
        
        // Buscar rankings NÃO precisa de login, só de academyConfig
        if (academyConfig == null)
        {
            Debug.LogWarning("[PlayFabRanking] Academy config não disponível");
            LoadFromCache(-3, onSuccess, onFailure);
            return;
        }
        
        int resultsCount = maxResults > 0 ? maxResults : 50;
        // Limite máximo da API PlayFab Progression: PageSize ≤ 100
        // Se precisar de mais resultados, implementar paginação manual
        resultsCount = Mathf.Min(resultsCount, 100);
        
        string leaderboardName = academyConfig.GetLeaderboardName(-3);
        
        Debug.Log($"[PlayFabRanking.GetLifetimeRanking] 🔍 Buscando leaderboard: '{leaderboardName}' (academyId: '{academyConfig.academyId}')");
        
        var request = new ProgressionModels.GetEntityLeaderboardRequest
        {
            LeaderboardName = leaderboardName,
            StartingPosition = 1,
            PageSize = (uint)resultsCount
        };
        
        PlayFabProgressionAPI.GetLeaderboard(request, 
            (result) => 
            {
                var entries = ConvertProgressionLeaderboardResult(result.Rankings, -3);
                SaveToCache(entries, -3, academyConfig.academyId);
                
                Debug.Log($"[PlayFabRanking] Ranking geral carregado: {entries.Count} jogadores");
                onSuccess?.Invoke(entries);
            },
            (error) => 
            {
                Debug.LogWarning($"[PlayFabRanking] Erro ao carregar ranking geral online: {error.ErrorMessage}");
                LoadFromCache(-3, onSuccess, onFailure);
            });
    }
    
    /// <summary>
    /// Submete distância semanal para o ranking
    /// </summary>
    public void SubmitWeeklyDistance(float distance)
    {
        var auth = PlayFabAuthManager.Instance;
        if (auth == null || !auth.IsLoggedIn)
        {
            Debug.LogWarning("[PlayFabRanking] Não logado - não é possível submeter distância semanal");
            return;
        }
        
        var academyConfig = auth.CurrentAcademy;
        if (academyConfig == null)
        {
            Debug.LogWarning("[PlayFabRanking] Configuração da academia não encontrada");
            return;
        }
        
        int distanceInt = Mathf.RoundToInt(distance);
        
        var request = new ProgressionModels.UpdateStatisticsRequest
        {
            Statistics = new List<ProgressionModels.StatisticUpdate>
            {
                new ProgressionModels.StatisticUpdate
                {
                    Name = academyConfig.GetStatisticName(-2),
                    Scores = new List<string> { distanceInt.ToString() }
                }
            }
        };
        
        PlayFabProgressionAPI.UpdateStatistics(request,
            (result) => Debug.Log($"[PlayFabRanking] Distância semanal submetida: {distance:F1}m"),
            (error) => Debug.LogError($"[PlayFabRanking] Erro ao submeter distância semanal: {error.ErrorMessage}"));
    }
    
    /// <summary>
    /// Submete distância total de vida para o ranking
    /// </summary>
    public void SubmitLifetimeDistance(float distance)
    {
        var auth = PlayFabAuthManager.Instance;
        if (auth == null || !auth.IsLoggedIn)
        {
            Debug.LogWarning("[PlayFabRanking] Não logado - não é possível submeter distância total");
            return;
        }
        
        var academyConfig = auth.CurrentAcademy;
        if (academyConfig == null)
        {
            Debug.LogWarning("[PlayFabRanking] Configuração da academia não encontrada");
            return;
        }
        
        int distanceInt = Mathf.RoundToInt(distance);
        
        var request = new ProgressionModels.UpdateStatisticsRequest
        {
            Statistics = new List<ProgressionModels.StatisticUpdate>
            {
                new ProgressionModels.StatisticUpdate
                {
                    Name = academyConfig.GetStatisticName(-3),
                    Scores = new List<string> { distanceInt.ToString() }
                }
            }
        };
        
        PlayFabProgressionAPI.UpdateStatistics(request,
            (result) => Debug.Log($"[PlayFabRanking] Distância total submetida: {distance:F1}m"),
            (error) => Debug.LogError($"[PlayFabRanking] Erro ao submeter distância total: {error.ErrorMessage}"));
    }
    
    /// <summary>
    /// [OBSOLETO] Método de Global Rankings não usado (enableGlobalRankings = false).
    /// Mantido para compatibilidade, mas não implementado com Progression API.
    /// </summary>
    [Obsolete("Global Rankings não está habilitado neste projeto")]
    public void GetGlobalLeaderboard(int challengeDistance, int maxResults = -1,
                                   Action<List<LeaderboardEntry>> onSuccess = null, 
                                   Action<string> onFailure = null)
    {
        Debug.LogWarning("[PlayFabRanking] Global Rankings não está habilitado");
        onFailure?.Invoke("Rankings globais não disponíveis");
    }
    
    private void SaveToCache(List<LeaderboardEntry> entries, int challengeDistance, string academyId)
    {
        Debug.Log($"[🎭 AVATAR] PlayFabRankingManager.SaveToCache() → Processando {entries.Count} entradas para desafio {challengeDistance}");
        
        var snapshot = new RankingSnapshot
        {
            entries = new List<LeaderboardEntry>(entries),
            academyId = academyId ?? "DEFAULT",
            challengeDistance = challengeDistance,
            timestamp = DateTime.Now.ToBinary()
        };
        
        string key = GetCacheKey(challengeDistance, academyId);
        string json = JsonUtility.ToJson(snapshot);
        PlayerPrefs.SetString(key, json);
        PlayerPrefs.Save();
        
        // Debug logs desabilitados (focar em ghost)
        // Debug.Log($"[PlayFabRanking.SaveToCache] Cache de ranking salvo localmente:");
        
        // Extrair e salvar score pessoal no PlayerData (para acesso rápido pelo ghost)
        string currentEntityId = PlayFabAuthManager.Instance?.CurrentEntityId;
        
        Debug.Log($"[PlayFabRanking.SaveToCache] 🔍 DEBUG - Buscando jogador atual no ranking de {GetChallengeTypeName(challengeDistance)}");
        Debug.Log($"[PlayFabRanking.SaveToCache] 🔍 Meu EntityId: '{currentEntityId}'");
        Debug.Log($"[PlayFabRanking.SaveToCache] 🔍 Total de jogadores no ranking: {entries.Count}");
        
        if (!string.IsNullOrEmpty(currentEntityId) && GameManager.Instance?.PlayerData != null)
        {
            // DEBUG: Mostrar todos os PlayFabIds do ranking para comparação
            if (entries.Count > 0)
            {
                Debug.Log($"[PlayFabRanking.SaveToCache] 🔍 PlayFabIds no ranking:");
                for (int i = 0; i < Mathf.Min(5, entries.Count); i++)
                {
                    Debug.Log($"[PlayFabRanking.SaveToCache] 🔍   {i + 1}. ID: '{entries[i].PlayFabId}' | Nome: '{entries[i].DisplayName}' | Tempo: {entries[i].TimeInSeconds:F2}s");
                }
            }
            
            // Progression API usa EntityId, não PlayFabId clássico!
            var myEntry = entries.FirstOrDefault(e => e.PlayFabId == currentEntityId);
            
            if (myEntry != null)
            {
                Debug.Log($"[🎭 AVATAR] SaveToCache() → Entrada do jogador encontrada: {myEntry.DisplayName}");
                Debug.Log($"[🎭 AVATAR]   Metadata JSON: {myEntry.Metadata}");
                
                GameManager.Instance.PlayerData.SetScore(challengeDistance, myEntry.TimeInSeconds);
                GameManager.Instance.SavePlayerData(DataSource.PlayFabSync);
                
                string challengeType = GetChallengeTypeName(challengeDistance);
                Debug.Log($"[PlayFabRanking.SaveToCache] ✅ Score pessoal extraído e salvo no PlayerData: {challengeType} = {myEntry.TimeInSeconds:F2}");
                
                // ✅ NOVO: Extrair e salvar metadata no PlayerBestMeta
                if (!string.IsNullOrEmpty(myEntry.Metadata))
                {
                    var metadata = RankingMetadata.FromJson(myEntry.Metadata);
                    if (metadata != null)
                    {
                        Debug.Log($"[🎭 AVATAR]   metadata.a (avatarKey) recebido: '{metadata.a}'");
                        Debug.Log($"[🎭 AVATAR]   metadata.c (calorias): {metadata.c}");
                        Debug.Log($"[🎭 AVATAR]   metadata.t (tempo): {metadata.t}");
                        
                        // ✅ Calcular velocidade dinamicamente de distância/tempo
                        float timeSeconds = myEntry.TimeInSeconds;
                        int distanceMeters = challengeDistance == -1 ? myEntry.StatValue : challengeDistance;
                        float avgSpeedMs = timeSeconds > 0 ? distanceMeters / timeSeconds : 0f;
                        
                        var bestMeta = new PlayerBestMeta
                        {
                            calories = metadata.c,
                            avgSpeedMs = avgSpeedMs,  // ✅ CALCULADO (não mais de metadata.s)
                            distanceMeters = distanceMeters,
                            timeSeconds = metadata.t,  // ✅ Tempo da corrida (importante para Free Run)
                            savedAtIso = System.DateTime.UtcNow.ToString("o")
                        };
                        
                        string userId = GameManager.Instance.PhoneE164;
                        if (!string.IsNullOrEmpty(userId))
                        {
                            Debug.Log($"[🎭 AVATAR]   Salvando no PlayerBestMetaStore...");
                            PlayerBestMetaStore.Save(userId, challengeDistance, bestMeta);
                            Debug.Log($"[PlayFabRanking.SaveToCache] ✅ Metadata sincronizada: Calorias={metadata.c}, Velocidade={avgSpeedMs:F2}m/s (calculada)");
                        }
                    }
                    else
                    {
                        Debug.LogError($"[🎭 AVATAR]   ERRO: metadata desserializado é NULL!");
                    }
                }
                else
                {
                    Debug.LogWarning($"[🎭 AVATAR]   myEntry.Metadata está vazio ou NULL");
                    Debug.Log($"[PlayFabRanking.SaveToCache] ⚠️ Metadata vazia para {challengeType} (recorde antigo sem metadata)");
                }
            }
            else
            {
                Debug.Log($"[PlayFabRanking.SaveToCache] ❌ Jogador atual não encontrado no ranking de {GetChallengeTypeName(challengeDistance)}");
                Debug.Log($"[PlayFabRanking.SaveToCache] ❌ Meu EntityId '{currentEntityId}' não está na lista acima");
            }
        }
    }
    
    private string GetChallengeTypeName(int challengeDistance)
    {
        return challengeDistance switch
        {
            -1 => "Free Run",
            -2 => "Weekly",
            -3 => "Lifetime",
            _ => $"{challengeDistance}m"
        };
    }
    
    public void LoadFromCache(int challengeDistance, 
                              Action<List<LeaderboardEntry>> onSuccess, 
                              Action<string> onFailure)
    {
        var academyId = PlayFabAuthManager.Instance?.CurrentAcademy?.academyId ?? "DEFAULT";
        string key = GetCacheKey(challengeDistance, academyId);
        
        if (!PlayerPrefs.HasKey(key))
        {
            Debug.Log($"[PlayFabRanking.LoadFromCache] Cache não encontrado para key: {key}");
            onFailure?.Invoke("Nenhum dado salvo disponível");
            return;
        }
        
        try
        {
            string json = PlayerPrefs.GetString(key);
            var snapshot = JsonUtility.FromJson<RankingSnapshot>(json);
            
            if (snapshot.IsExpired(cacheExpiryHours))
            {
                Debug.Log($"[PlayFabRanking.LoadFromCache] Cache expirado (>{cacheExpiryHours}h): {snapshot.SavedAt:yyyy-MM-dd HH:mm:ss}");
                onFailure?.Invoke("Dados salvos muito antigos");
                return;
            }
            
            Debug.Log($"[PlayFabRanking.LoadFromCache] Cache de ranking carregado:");
            Debug.Log($"[PlayFabRanking.LoadFromCache]   Key: {key}");
            Debug.Log($"[PlayFabRanking.LoadFromCache]   AcademyId: {snapshot.academyId}");
            Debug.Log($"[PlayFabRanking.LoadFromCache]   ChallengeDistance: {snapshot.challengeDistance}m");
            Debug.Log($"[PlayFabRanking.LoadFromCache]   Entradas: {snapshot.entries.Count} jogadores");
            Debug.Log($"[PlayFabRanking.LoadFromCache]   Timestamp: {snapshot.SavedAt:yyyy-MM-dd HH:mm:ss}");
            Debug.Log($"[PlayFabRanking.LoadFromCache]   Idade do cache: {(DateTime.Now - snapshot.SavedAt).TotalHours:F1}h");
            
            OnLeaderboardLoaded?.Invoke(snapshot.entries, false);
            onSuccess?.Invoke(snapshot.entries);
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[PlayFabRanking.LoadFromCache] Erro ao carregar dados salvos: {e.Message}");
            onFailure?.Invoke("Erro ao carregar dados salvos");
        }
    }
    
    /// <summary>
    /// Converte entries do Progression API para formato interno.
    /// </summary>
    private List<LeaderboardEntry> ConvertProgressionLeaderboardResult(List<ProgressionModels.EntityLeaderboardEntry> progressionEntries, int challengeDistance)
    {
        var entries = new List<LeaderboardEntry>();
        
        // Rankings baseados em distância usam METROS, baseados em tempo usam MILISSEGUNDOS
        bool isDistanceBasedRanking = (challengeDistance == -1 || challengeDistance == -2 || challengeDistance == -3);
        
        foreach (var entry in progressionEntries)
        {
            // Extrair score (primeira coluna)
            int statValue = 0;
            if (entry.Scores != null && entry.Scores.Count > 0)
            {
                int.TryParse(entry.Scores[0], out statValue);
            }
            
            entries.Add(new LeaderboardEntry
            {
                Position = entry.Rank,
                PlayFabId = entry.Entity?.Id ?? "",
                DisplayName = StringUtils.RemovePlayFabSuffix(entry.DisplayName ?? "Jogador Desconhecido"),
                StatValue = statValue,
                TimeInSeconds = isDistanceBasedRanking ? statValue : statValue / 1000f,  // Distância: já está em metros | Tempo: converter ms → segundos
                Metadata = entry.Metadata ?? ""
            });
        }
        
        return entries;
    }
    
    /// <summary>
    /// Método legacy para compatibilidade (não usado mais com Progression API).
    /// </summary>
    [Obsolete("Use ConvertProgressionLeaderboardResult para Progression API")]
    private List<LeaderboardEntry> ConvertLeaderboardResult(List<PlayerLeaderboardEntry> playFabEntries)
    {
        var entries = new List<LeaderboardEntry>();
        var auth = PlayFabAuthManager.Instance;
        
        foreach (var entry in playFabEntries)
        {
            // PlayerLeaderboardEntry (API antiga) não tem campo Metadata
            // Injetar metadata apenas para jogador atual (compatibilidade)
            string metadata = "";
            if (auth != null && entry.PlayFabId == auth.CurrentPlayerId && GameManager.Instance?.PlayerData != null)
            {
                var meta = new RankingMetadata(GameManager.Instance.PlayerData.avatarKey);
                metadata = meta.ToJson();
            }
            
            entries.Add(new LeaderboardEntry
            {
                Position = entry.Position + 1,
                PlayFabId = entry.PlayFabId,
                DisplayName = entry.DisplayName ?? "Jogador Desconhecido",
                StatValue = entry.StatValue,
                TimeInSeconds = entry.StatValue / 1000f,
                Metadata = metadata
            });
        }
        
        return entries;
    }
    
    private string GetCacheKey(int challengeDistance, string academyId)
    {
        return $"RankingCache_{academyId ?? "DEFAULT"}_{challengeDistance}";
    }
    
    public void ClearExpiredCache()
    {
        var academyId = PlayFabAuthManager.Instance?.CurrentAcademy?.academyId ?? "DEFAULT";
        var distances = new int[] { 100, 250, 500 };
        
        foreach (var distance in distances)
        {
            string key = GetCacheKey(distance, academyId);
            if (PlayerPrefs.HasKey(key))
            {
                try
                {
                    string json = PlayerPrefs.GetString(key);
                    var snapshot = JsonUtility.FromJson<RankingSnapshot>(json);
                    
                    if (snapshot.IsExpired(cacheExpiryHours))
                    {
                        PlayerPrefs.DeleteKey(key);
                        Debug.Log($"[PlayFabRanking] Cache expirado removido para {distance}m");
                    }
                }
                catch
                {
                    PlayerPrefs.DeleteKey(key);
                }
            }
        }
        
        PlayerPrefs.Save();
    }

    // Cache-first helper for UI
    public bool TryGetCachedLeaderboard(int challengeDistance, out List<LeaderboardEntry> entries, int maxResults = 50)
    {
        entries = null;
        var academyId = PlayFabAuthManager.Instance?.CurrentAcademy?.academyId ?? "DEFAULT";
        string key = GetCacheKey(challengeDistance, academyId);
        if (!PlayerPrefs.HasKey(key)) return false;

        try
        {
            string json = PlayerPrefs.GetString(key);
            var snapshot = JsonUtility.FromJson<RankingSnapshot>(json);
            if (snapshot == null || snapshot.entries == null) return false;
            if (snapshot.IsExpired(cacheExpiryHours)) return false;

            var list = snapshot.entries;
            if (maxResults > 0 && list.Count > maxResults)
                list = list.GetRange(0, maxResults);
            entries = new List<LeaderboardEntry>(list);
            return true;
        }
        catch
        {
            return false;
        }
    }
    
    /// <summary>
    /// Retorna entries do cache sem verificar expiração (para acesso a metadata).
    /// Usado pelo GhostController para recuperar timeSpent da metadata.
    /// </summary>
    public bool GetCachedEntries(int challengeDistance, out List<LeaderboardEntry> entries)
    {
        entries = null;
        var academyId = PlayFabAuthManager.Instance?.CurrentAcademy?.academyId ?? "DEFAULT";
        string key = GetCacheKey(challengeDistance, academyId);
        
        if (!PlayerPrefs.HasKey(key)) return false;
        
        try
        {
            string json = PlayerPrefs.GetString(key);
            var snapshot = JsonUtility.FromJson<RankingSnapshot>(json);
            if (snapshot == null || snapshot.entries == null) return false;
            
            entries = snapshot.entries;
            return true;
        }
        catch
        {
            return false;
        }
    }
    
    /// <summary>
    /// Obtém apenas o top 1 de um ranking (usa cache).
    /// </summary>
    public LeaderboardEntry GetTop1FromCache(int challengeDistance)
    {
        Debug.Log($"[🎭 AVATAR] PlayFabRankingManager.GetTop1FromCache({challengeDistance})");
        
        if (TryGetCachedLeaderboard(challengeDistance, out var entries, 1))
        {
            if (entries.Count > 0)
            {
                var top1 = entries[0];
                Debug.Log($"[🎭 AVATAR]   Top1: {top1.DisplayName}");
                Debug.Log($"[🎭 AVATAR]   Metadata JSON: {top1.Metadata}");
                
                if (!string.IsNullOrEmpty(top1.Metadata))
                {
                    var metadata = RankingMetadata.FromJson(top1.Metadata);
                    Debug.Log($"[🎭 AVATAR]   metadata.a (avatarKey): '{metadata.a}'");
                }
                
                return top1;
            }
        }
        
        Debug.LogWarning($"[🎭 AVATAR]   Cache vazio para desafio {challengeDistance}");
        return null;
    }
    
    /// <summary>
    /// Atualiza o cache local após submeter score (sem buscar do PlayFab).
    /// Insere/atualiza score do jogador atual e reordena.
    /// </summary>
    public void UpdateLocalCacheAfterSubmit(float time, int challengeDistance, RankingMetadata metadata = null)
    {
        var auth = PlayFabAuthManager.Instance;
        if (auth == null || !auth.IsLoggedIn)
        {
            Debug.LogWarning("[PlayFabRanking.UpdateLocalCache] Não logado - não é possível atualizar cache");
            return;
        }
        
        var academyId = auth.CurrentAcademy?.academyId ?? "DEFAULT";
        string key = GetCacheKey(challengeDistance, academyId);
        
        List<LeaderboardEntry> entries;
        
        // Carregar cache existente ou criar novo
        if (PlayerPrefs.HasKey(key))
        {
            try
            {
                string json = PlayerPrefs.GetString(key);
                var snapshot = JsonUtility.FromJson<RankingSnapshot>(json);
                entries = snapshot.entries ?? new List<LeaderboardEntry>();
            }
            catch
            {
                entries = new List<LeaderboardEntry>();
            }
        }
        else
        {
            entries = new List<LeaderboardEntry>();
        }
        
        // Buscar entry existente do jogador (Progression API usa EntityId!)
        string currentEntityId = auth.CurrentEntityId;
        var existingEntry = entries.FirstOrDefault(e => e.PlayFabId == currentEntityId);
        
        // Rankings baseados em distância usam METROS, baseados em tempo usam MILISSEGUNDOS
        bool isDistanceBasedRanking = (challengeDistance == -1 || challengeDistance == -2 || challengeDistance == -3);
        
        int valueToSubmit = isDistanceBasedRanking 
            ? Mathf.RoundToInt(time)        // Distância: metros direto
            : Mathf.RoundToInt(time * 1000); // Tempo: milissegundos
        
        string metadataJson = metadata?.ToJson() ?? "";
        
        if (existingEntry != null)
        {
            // Atualizar score existente (se for melhor)
            bool isBetter = isDistanceBasedRanking ? (valueToSubmit > existingEntry.StatValue) : (valueToSubmit < existingEntry.StatValue);
            
            if (isBetter)
            {
                existingEntry.StatValue = valueToSubmit;
                existingEntry.TimeInSeconds = time;
                existingEntry.Metadata = metadataJson;
                
                Debug.Log($"[PlayFabRanking.UpdateLocalCache] Score atualizado no cache: {time:F2} para {challengeDistance}m");
            }
            else
            {
                Debug.Log($"[PlayFabRanking.UpdateLocalCache] Score não foi melhor, cache não alterado");
                return; // Não precisa reordenar
            }
        }
        else
        {
            // Adicionar novo entry (Progression API usa EntityId!)
            var newEntry = new LeaderboardEntry
            {
                Position = 0, // Será recalculado após ordenar
                PlayFabId = currentEntityId,
                DisplayName = auth.CurrentPlayerName,
                StatValue = valueToSubmit,
                TimeInSeconds = time,
                Metadata = metadataJson
            };
            entries.Add(newEntry);
            
            Debug.Log($"[PlayFabRanking.UpdateLocalCache] Novo score adicionado ao cache: {time:F2} para {challengeDistance}m");
        }
        
        // Reordenar (ASC para tempo, DESC para distância)
        if (isDistanceBasedRanking)
        {
            entries.Sort((a, b) => b.StatValue.CompareTo(a.StatValue)); // DESC
        }
        else
        {
            entries.Sort((a, b) => a.StatValue.CompareTo(b.StatValue)); // ASC
        }
        
        // Recalcular posições
        for (int i = 0; i < entries.Count; i++)
        {
            entries[i].Position = i + 1;
        }
        
        // Atualizar score pessoal no PlayerData (imediato, não depende do SaveToCache)
        if (GameManager.Instance?.PlayerData != null)
        {
            GameManager.Instance.PlayerData.SetScore(challengeDistance, time);
            GameManager.Instance.SavePlayerData(DataSource.PlayFabSync);
            
            Debug.Log($"[PlayFabRanking.UpdateLocalCache] Score pessoal atualizado no PlayerData: {GetChallengeTypeName(challengeDistance)} = {time:F2}");
        }
        
        // Salvar cache atualizado
        SaveToCache(entries, challengeDistance, academyId);
    }
}