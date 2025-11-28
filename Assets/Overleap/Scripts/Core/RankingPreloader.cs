using UnityEngine;
using System;
using System.Collections;

/// <summary>
/// Pré-carrega todos os rankings do PlayFab na inicialização.
/// Deve ser usado na primeira cena (ConnectionScene) antes do login.
/// Atualiza cache se >2h ou nova sessão.
/// </summary>
public class RankingPreloader : MonoBehaviour
{
    [Header("Configurações")]
    [SerializeField] private float refreshIntervalHours = 2f;
    [SerializeField] private int maxResultsPerRanking = 50;
    [SerializeField] private bool preloadOnStart = true;
    [SerializeField] private bool logVerbose = true;
    
    private const string LastFetchKey = "rankings_last_fetch";
    private const string SessionIdKey = "rankings_session_id";
    
    // Rankings a serem pré-carregados
    private readonly int[] challengeDistances = { 100, 250, 500, -1, -2, -3 }; // 100m, 250m, 500m, Free, Weekly, Lifetime
    private bool isPreloading = false;
    private int successCount = 0;
    private int failureCount = 0;
    
    // Timestamps e rastreamento para debug
    private System.Collections.Generic.Dictionary<int, float> fetchStartTimes = new System.Collections.Generic.Dictionary<int, float>();
    private System.Collections.Generic.List<int> successList = new System.Collections.Generic.List<int>();
    private System.Collections.Generic.Dictionary<int, string> failureList = new System.Collections.Generic.Dictionary<int, string>();
    
    private static RankingPreloader _instance;
    public static RankingPreloader Instance => _instance;
    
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
        if (preloadOnStart)
        {
            // Apenas se já estiver logado (reload de cena ou late join)
            if (PlayFabAuthManager.Instance != null && PlayFabAuthManager.Instance.IsLoggedIn)
            {
                Debug.Log("[RankingPreloader] Já logado, iniciando preload (forçado)...");
                PreloadNow();
            }
            else
            {
                Debug.Log("[RankingPreloader] Aguardando login de usuário...");
            }
        }
    }
    
    /// <summary>
    /// Pré-carrega rankings se necessário (>2h ou nova sessão).
    /// </summary>
    public void PreloadRankingsIfNeeded()
    {
        if (isPreloading)
        {
            if (logVerbose) Debug.LogWarning("[RankingPreloader] Já está em progresso, ignorando chamada duplicada");
            return;
        }
        if (!ShouldRefreshRankings())
        {
            if (logVerbose) Debug.Log("[RankingPreloader] Cache ainda válido, não é necessário atualizar");
            return;
        }
        StartCoroutine(PreloadAllRankingsCoroutine());
    }

    /// <summary>
    /// Força atualização de todos os rankings imediatamente, ignorando cooldown.
    /// </summary>
    public void PreloadNow()
    {
        if (isPreloading)
        {
            if (logVerbose) Debug.LogWarning("[RankingPreloader] Já está em progresso, ignorando PreloadNow()");
            return;
        }
        StartCoroutine(PreloadAllRankingsCoroutine());
    }
    
    /// <summary>
    /// Força atualização de todos os rankings (ignora cache).
    /// </summary>
    public void ForceRefreshRankings()
    {
        if (isPreloading)
        {
            if (logVerbose) Debug.LogWarning("[RankingPreloader] Já está em progresso, ignorando refresh forçado");
            return;
        }
        
        StartCoroutine(PreloadAllRankingsCoroutine());
    }
    
    /// <summary>
    /// Verifica se precisa atualizar rankings.
    /// </summary>
    private bool ShouldRefreshRankings()
    {
        // Verificar timestamp do último fetch
        string lastFetchStr = PlayerPrefs.GetString(LastFetchKey, "0");
        long lastFetchBinary;
        
        if (!long.TryParse(lastFetchStr, out lastFetchBinary) || lastFetchBinary == 0)
        {
            if (logVerbose) Debug.Log("[RankingPreloader] Cache não existe, precisa atualizar");
            return true;
        }
        
        DateTime lastFetch = DateTime.FromBinary(lastFetchBinary);
        double hoursSince = (DateTime.Now - lastFetch).TotalHours;
        
        if (hoursSince > refreshIntervalHours)
        {
            if (logVerbose) Debug.Log($"[RankingPreloader] Cache expirado ({hoursSince:F1}h > {refreshIntervalHours}h), precisa atualizar");
            return true;
        }
        
        // Verificar se é nova sessão
        string currentSessionId = SystemInfo.deviceUniqueIdentifier + "_" + DateTime.Now.ToString("yyyyMMdd");
        string lastSessionId = PlayerPrefs.GetString(SessionIdKey, "");
        
        if (currentSessionId != lastSessionId)
        {
            if (logVerbose) Debug.Log($"[RankingPreloader] Nova sessão detectada, precisa atualizar");
            PlayerPrefs.SetString(SessionIdKey, currentSessionId);
            return true;
        }
        
        if (logVerbose) Debug.Log($"[RankingPreloader] Cache válido (idade: {hoursSince:F1}h)");
        return false;
    }
    
    /// <summary>
    /// Pré-carrega todos os rankings em paralelo.
    /// </summary>
    private IEnumerator PreloadAllRankingsCoroutine()
    {
        isPreloading = true;
        successCount = 0;
        failureCount = 0;
        successList.Clear();
        failureList.Clear();
        
        Debug.Log("[RankingPreloader] ===== INICIANDO PRÉ-CARREGAMENTO DE RANKINGS =====");
        
        // Verificações rápidas (chamado após login, tudo já deve estar pronto)
        if (PlayFabAuthManager.Instance == null || PlayFabAuthManager.Instance.CurrentAcademy == null)
        {
            Debug.LogError("[RankingPreloader] PlayFab não configurado!");
            isPreloading = false;
            yield break;
        }
        
        if (PlayFabRankingManager.Instance == null)
        {
            Debug.LogError("[RankingPreloader] PlayFabRankingManager não encontrado!");
            isPreloading = false;
            yield break;
        }
        
        if (!PlayFabAuthManager.Instance.IsLoggedIn)
        {
            Debug.LogError("[RankingPreloader] PlayFab não está logado!");
            isPreloading = false;
            yield break;
        }
        
        Debug.Log($"[RankingPreloader] PlayFab logado: {PlayFabAuthManager.Instance.CurrentAcademy.academyId}");

        
        // Buscar todos os rankings (100m, 250m, 500m, Free, Weekly, Lifetime)
        foreach (int distance in challengeDistances)
        {
            FetchRanking(distance);
        }
        
        // Aguardar todas as requisições completarem (com timeout de 20s)
        float startTime = Time.time;
        float lastLogTime = startTime;
        
        while ((successCount + failureCount) < challengeDistances.Length && (Time.time - startTime) < 20f)
        {
            // Log de progresso a cada 2 segundos
            if (Time.time - lastLogTime > 2f)
            {
                float elapsed = Time.time - startTime;
                Debug.Log($"[RankingPreloader] ⏳ Aguardando... {successCount + failureCount}/6 completos (tempo: {elapsed:F1}s)");
                lastLogTime = Time.time;
            }
            
            yield return new WaitForSeconds(0.2f);
        }
        
        float totalTime = Time.time - startTime;
        
        // Verificar se atingiu timeout
        if ((successCount + failureCount) < challengeDistances.Length)
        {
            int pending = challengeDistances.Length - (successCount + failureCount);
            Debug.LogWarning($"[RankingPreloader] ⚠️ TIMEOUT! {pending} requisição(ões) não completaram em 20s");
        }
        
        // Salvar timestamp do último fetch
        PlayerPrefs.SetString(LastFetchKey, DateTime.Now.ToBinary().ToString());
        PlayerPrefs.Save();
        
        Debug.Log($"[RankingPreloader] ===== PRÉ-CARREGAMENTO CONCLUÍDO =====");
        Debug.Log($"[RankingPreloader] Sucessos: {successCount} | Falhas: {failureCount} | Tempo total: {totalTime:F1}s");
        
        // Mostrar detalhes de sucessos
        if (successList.Count > 0)
        {
            Debug.Log($"[RankingPreloader] ✅ SUCESSOS ({successList.Count}):");
            foreach (int dist in successList)
            {
                Debug.Log($"[RankingPreloader]    - {GetDistanceLabel(dist)}");
            }
        }
        
        // Mostrar detalhes de falhas
        if (failureList.Count > 0)
        {
            Debug.LogWarning($"[RankingPreloader] ⚠️ FALHAS ({failureList.Count}):");
            foreach (var kvp in failureList)
            {
                Debug.LogWarning($"[RankingPreloader]    - {GetDistanceLabel(kvp.Key)}: {kvp.Value}");
            }
        }
        
        isPreloading = false;
    }
    
    private void FetchRanking(int distance)
    {
        string distanceLabel = GetDistanceLabel(distance);
        
        // Registrar tempo de início
        float fetchStart = Time.time;
        fetchStartTimes[distance] = fetchStart;
        
        Debug.Log($"[RankingPreloader] ⏱️ {distanceLabel}: Iniciando fetch... (tempo: {fetchStart:F1}s)");
        
        // Usar método apropriado baseado no tipo de ranking
        if (distance == -2)
        {
            // Weekly
            PlayFabRankingManager.Instance.GetWeeklyRanking(
                maxResultsPerRanking,
                (entries) => 
                {
                    successCount++;
                    successList.Add(distance);
                    float elapsed = Time.time - fetchStart;
                    Debug.Log($"[RankingPreloader] ✅ {distanceLabel}: {entries.Count} jogadores carregados (tempo: {elapsed:F2}s)");
                },
                (error) => 
                {
                    failureCount++;
                    failureList[distance] = error;
                    float elapsed = Time.time - fetchStart;
                    Debug.LogWarning($"[RankingPreloader] ⚠️ {distanceLabel}: FALHOU - {error} (tempo: {elapsed:F2}s)");
                }
            );
        }
        else if (distance == -3)
        {
            // Lifetime
            PlayFabRankingManager.Instance.GetLifetimeRanking(
                maxResultsPerRanking,
                (entries) => 
                {
                    successCount++;
                    successList.Add(distance);
                    float elapsed = Time.time - fetchStart;
                    Debug.Log($"[RankingPreloader] ✅ {distanceLabel}: {entries.Count} jogadores carregados (tempo: {elapsed:F2}s)");
                },
                (error) => 
                {
                    failureCount++;
                    failureList[distance] = error;
                    float elapsed = Time.time - fetchStart;
                    Debug.LogWarning($"[RankingPreloader] ⚠️ {distanceLabel}: FALHOU - {error} (tempo: {elapsed:F2}s)");
                }
            );
        }
        else
        {
            // Desafios regulares e Free
            PlayFabRankingManager.Instance.GetAcademyLeaderboard(
                distance,
                maxResultsPerRanking,
                (entries) => 
                {
                    successCount++;
                    successList.Add(distance);
                    float elapsed = Time.time - fetchStart;
                    Debug.Log($"[RankingPreloader] ✅ {distanceLabel}: {entries.Count} jogadores carregados (tempo: {elapsed:F2}s)");
                },
                (error) => 
                {
                    failureCount++;
                    failureList[distance] = error;
                    float elapsed = Time.time - fetchStart;
                    Debug.LogWarning($"[RankingPreloader] ⚠️ {distanceLabel}: FALHOU - {error} (tempo: {elapsed:F2}s)");
                }
            );
        }
    }
    
    private string GetDistanceLabel(int distance)
    {
        switch (distance)
        {
            case -1: return "Free";
            case -2: return "Weekly";
            case -3: return "Lifetime";
            default: return $"{distance}m";
        }
    }
}

