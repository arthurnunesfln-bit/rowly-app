using UnityEngine;
using PlayFab;
using PlayFab.ClientModels;
using PlayFab.ProfilesModels;
using PlayFab.CloudScriptModels;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System;

/// <summary>
/// Exportador de rankings para CSV que busca dados diretamente do PlayFab.
/// IMPORTANTE: Funciona APENAS em PlayMode!
/// 
/// Como usar:
/// 1. Adicionar este componente a qualquer GameObject em uma cena
/// 2. Entrar em PlayMode
/// 3. Fazer login no PlayFab
/// 4. Configurar opções no Inspector
/// 5. Clicar botão "Export All Rankings"
/// 6. Arquivos salvos em: {Project}/Rankings_Export/
/// 7. Deletar o GameObject depois de usar
/// </summary>
public class RankingExporterRuntime : MonoBehaviour
{
    [Header("Configuração de Export")]
    [Tooltip("Máximo de resultados por ranking (limite: 100)")]
    public int maxResultsPerRanking = 100;
    
    [Tooltip("Incluir telefones dos usuários? (LENTO: ~100ms por jogador)")]
    public bool includePhones = true;
    
    [Tooltip("Pasta de destino (relativa ao projeto)")]
    public string exportPath = "Rankings_Export";
    
    [Header("Rankings a Exportar")]
    public bool export100m = true;
    public bool export250m = true;
    public bool export500m = true;
    public bool exportFree = true;
    
    [Header("Status (Read-Only)")]
    [SerializeField] private bool isExporting = false;
    [SerializeField] private string currentStatus = "";
    [SerializeField] private int progressCurrent = 0;
    [SerializeField] private int progressTotal = 0;
    
    // Cache temporário de telefones (não persiste)
    private Dictionary<string, string> phoneCache = new Dictionary<string, string>();
    
    /// <summary>
    /// Exporta todos os rankings selecionados (chamado via Inspector ou código).
    /// </summary>
    [ContextMenu("Export All Rankings")]
    public void ExportAllRankings()
    {
        if (!ValidateBeforeExport()) return;
        
        StartCoroutine(ExportAllCoroutine(includePhones));
    }
    
    /// <summary>
    /// Exporta SEM telefones (rápido).
    /// </summary>
    [ContextMenu("Export WITHOUT Phones (Fast)")]
    public void ExportWithoutPhones()
    {
        if (!ValidateBeforeExport()) return;
        
        StartCoroutine(ExportAllCoroutine(withPhones: false));
    }
    
    /// <summary>
    /// Exporta COM telefones (lento).
    /// </summary>
    [ContextMenu("Export WITH Phones (Slow)")]
    public void ExportWithPhones()
    {
        if (!ValidateBeforeExport()) return;
        
        StartCoroutine(ExportAllCoroutine(withPhones: true));
    }
    
    private bool ValidateBeforeExport()
    {
        if (!Application.isPlaying)
        {
            Debug.LogError("[Exporter] ❌ ERRO: Execute em PLAYMODE!");
            return false;
        }
        
        if (PlayFabAuthManager.Instance == null)
        {
            Debug.LogError("[Exporter] ❌ PlayFabAuthManager não encontrado!");
            return false;
        }
        
        if (!PlayFabAuthManager.Instance.IsLoggedIn)
        {
            Debug.LogError("[Exporter] ❌ Não está logado no PlayFab! Faça login antes de exportar.");
            return false;
        }
        
        if (isExporting)
        {
            Debug.LogWarning("[Exporter] ⚠️ Já está exportando! Aguarde a conclusão.");
            return false;
        }
        
        // Validar limite de resultados
        if (maxResultsPerRanking > 100)
        {
            Debug.LogWarning($"[Exporter] ⚠️ maxResultsPerRanking ({maxResultsPerRanking}) limitado a 100 (limite da API)");
            maxResultsPerRanking = 100;
        }
        
        return true;
    }
    
    private IEnumerator ExportAllCoroutine(bool withPhones)
    {
        isExporting = true;
        phoneCache.Clear();
        
        var startTime = Time.realtimeSinceStartup;
        
        Debug.Log($"[Exporter] ===== INICIANDO EXPORTAÇÃO =====");
        Debug.Log($"[Exporter] Com telefones: {withPhones}");
        Debug.Log($"[Exporter] Max resultados: {maxResultsPerRanking}");
        
        // Criar diretório de export
        string fullPath = Path.Combine(Application.dataPath, "..", exportPath);
        if (!Directory.Exists(fullPath))
        {
            Directory.CreateDirectory(fullPath);
            Debug.Log($"[Exporter] Diretório criado: {fullPath}");
        }
        
        // Lista de rankings a exportar
        var rankingsToExport = new List<(int distance, string label)>();
        
        if (export100m) rankingsToExport.Add((100, "100m"));
        if (export250m) rankingsToExport.Add((250, "250m"));
        if (export500m) rankingsToExport.Add((500, "500m"));
        if (exportFree) rankingsToExport.Add((-1, "Free"));
        
        if (rankingsToExport.Count == 0)
        {
            Debug.LogWarning("[Exporter] ⚠️ Nenhum ranking selecionado para exportar!");
            isExporting = false;
            yield break;
        }
        
        progressTotal = rankingsToExport.Count;
        progressCurrent = 0;
        
        // Exportar cada ranking
        foreach (var (distance, label) in rankingsToExport)
        {
            progressCurrent++;
            currentStatus = $"Exportando {label}... ({progressCurrent}/{progressTotal})";
            
            Debug.Log($"[Exporter] 📊 Exportando ranking: {label}");
            
            yield return ExportRankingCoroutine(distance, label, withPhones);
            
            // Delay entre rankings
            yield return new WaitForSeconds(0.5f);
        }
        
        var elapsed = Time.realtimeSinceStartup - startTime;
        
        Debug.Log($"[Exporter] ===== EXPORTAÇÃO CONCLUÍDA =====");
        Debug.Log($"[Exporter] Rankings exportados: {rankingsToExport.Count}");
        Debug.Log($"[Exporter] Tempo total: {elapsed:F1}s");
        Debug.Log($"[Exporter] Arquivos salvos em: {fullPath}");
        
        currentStatus = "Concluído!";
        isExporting = false;
    }
    
    private IEnumerator ExportRankingCoroutine(int challengeDistance, string label, bool withPhones)
    {
        // Validar se ainda está em PlayMode
        if (!Application.isPlaying)
        {
            Debug.LogError("[Exporter] PlayMode terminado, abortando export!");
            yield break;
        }
        
        // Buscar ranking do PlayFab
        List<LeaderboardEntry> entries = null;
        bool fetchDone = false;
        string fetchError = null;
        
        PlayFabRankingManager.Instance.GetAcademyLeaderboard(
            challengeDistance,
            maxResultsPerRanking,
            (result) =>
            {
                entries = result;
                fetchDone = true;
            },
            (error) =>
            {
                fetchError = error;
                fetchDone = true;
            }
        );
        
        // Aguardar resposta
        yield return new WaitUntil(() => fetchDone);
        
        if (entries == null || entries.Count == 0)
        {
            Debug.LogWarning($"[Exporter] ⚠️ {label}: Nenhum dado retornado. Erro: {fetchError ?? "desconhecido"}");
            yield break;
        }
        
        Debug.Log($"[Exporter] ✅ {label}: {entries.Count} jogadores carregados");
        
        // Buscar telefones (se necessário)
        if (withPhones)
        {
            yield return FetchPhonesCoroutine(entries, label);
        }
        
        // Gerar CSV
        string fileName = GenerateFileName(challengeDistance, label);
        string filePath = Path.Combine(Application.dataPath, "..", exportPath, fileName);
        
        WriteCSV(entries, filePath, challengeDistance);
        
        Debug.Log($"[Exporter] 💾 {label}: Salvo em {fileName}");
    }
    
    private IEnumerator FetchPhonesCoroutine(List<LeaderboardEntry> entries, string label)
    {
        Debug.Log($"[Exporter] 📞 {label}: Buscando telefones via CloudScript... (isso pode demorar ~{Mathf.CeilToInt(entries.Count / 100f) * 2}s)");
        Debug.Log($"[Exporter] Usando CloudScript para processar {entries.Count} jogadores em batches de 100");
        
        phoneCache.Clear();
        
        // Coletar todos os EntityIds
        var entityIds = new List<string>();
        foreach (var entry in entries)
        {
            entityIds.Add(entry.PlayFabId); // É EntityId da Progression API
        }
        
        // Processar em batches de 100 (limite do CloudScript)
        int batchSize = 100;
        int totalBatches = Mathf.CeilToInt((float)entityIds.Count / batchSize);
        
        for (int batchIndex = 0; batchIndex < totalBatches; batchIndex++)
        {
            // Validar se ainda está em PlayMode
            if (!Application.isPlaying)
            {
                Debug.LogError("[Exporter] PlayMode terminado, abortando busca de telefones!");
                yield break;
            }
            
            int startIndex = batchIndex * batchSize;
            int count = Mathf.Min(batchSize, entityIds.Count - startIndex);
            var batchIds = entityIds.GetRange(startIndex, count);
            
            Debug.Log($"[Exporter] Processando batch {batchIndex + 1}/{totalBatches} ({count} jogadores)...");
            
            bool requestDone = false;
            CloudScriptPhoneResult cloudResult = null;
            
            // Preparar parâmetros para CloudScript
            var functionParams = new Dictionary<string, object>
            {
                { "entityIds", batchIds }
            };
            
            // Chamar CloudScript
            PlayFabCloudScriptAPI.ExecuteFunction(
                new ExecuteFunctionRequest
                {
                    FunctionName = "GetPlayerPhoneNumbers",
                    FunctionParameter = functionParams,
                    GeneratePlayStreamEvent = false // Não gerar eventos (performance)
                },
                (result) =>
                {
                    Debug.Log($"[Exporter] CloudScript executado com sucesso");
                    cloudResult = ParseCloudScriptResult(result);
                    requestDone = true;
                },
                (error) =>
                {
                    Debug.LogError($"[Exporter] ❌ Erro ao chamar CloudScript: {error.ErrorMessage}");
                    if (error.ErrorDetails != null)
                    {
                        Debug.LogError($"[Exporter] Detalhes: {error.ErrorDetails}");
                    }
                    requestDone = true;
                }
            );
            
            // Aguardar resposta (timeout de 30s)
            float timeout = Time.realtimeSinceStartup + 30f;
            yield return new WaitUntil(() => requestDone || Time.realtimeSinceStartup > timeout);
            
            if (!requestDone)
            {
                Debug.LogError($"[Exporter] ⚠️ Timeout ao chamar CloudScript (batch {batchIndex + 1})");
                continue;
            }
            
            // Armazenar resultados no cache
            if (cloudResult != null && cloudResult.success && cloudResult.results != null)
            {
                foreach (var phoneResult in cloudResult.results)
                {
                    phoneCache[phoneResult.entityId] = phoneResult.phone ?? "";
                    
                    if (!string.IsNullOrEmpty(phoneResult.error))
                    {
                        Debug.LogWarning($"[Exporter] ⚠️ Erro para entityId {phoneResult.entityId}: {phoneResult.error}");
                    }
                }
                
                Debug.Log($"[Exporter] ✅ Batch {batchIndex + 1}: {cloudResult.results.Count} processados");
            }
            else if (cloudResult != null && !cloudResult.success)
            {
                Debug.LogError($"[Exporter] ❌ CloudScript retornou erro: {cloudResult.error}");
            }
            
            progressCurrent = startIndex + count;
            progressTotal = entityIds.Count;
            
            // Delay entre batches
            yield return new WaitForSeconds(0.5f);
        }
        
        int phonesFound = 0;
        foreach (var kvp in phoneCache)
        {
            if (!string.IsNullOrEmpty(kvp.Value)) phonesFound++;
        }
        
        Debug.Log($"[Exporter] ✅ {label}: {phonesFound}/{entries.Count} telefones encontrados");
    }
    
    private string ExtractPhoneFromCustomId(string customId)
    {
        if (string.IsNullOrEmpty(customId)) return "";
        
        // Formato atual: "Dev2:+5511999998888" (academy:phone)
        if (customId.Contains(":"))
        {
            string[] parts = customId.Split(':');
            if (parts.Length >= 2 && parts[1].StartsWith("+"))
                return parts[1]; // Retorna o telefone após ":"
        }
        
        // Formato legado: "phone_+5511999998888"
        if (customId.StartsWith("phone_"))
            return customId.Substring(6); // Remove "phone_"
        
        // Formato simples: "+5511999998888"
        if (customId.StartsWith("+"))
            return customId; // Já é o telefone
        
        return ""; // Formato desconhecido
    }
    
    private void WriteCSV(List<LeaderboardEntry> entries, string filePath, int challengeDistance)
    {
        var sb = new StringBuilder();
        
        // Header
        sb.AppendLine("Nome,Telefone,Posicao,Pontuacao,Calorias,VelocidadeMS,TempoS,DistanciaM");
        
        bool isDistanceBased = (challengeDistance == -1); // Free Run
        
        // Linhas de dados
        foreach (var entry in entries)
        {
            string name = EscapeCSV(entry.DisplayName);
            string phone = phoneCache.ContainsKey(entry.PlayFabId) ? phoneCache[entry.PlayFabId] : "";
            int position = entry.Position;
            int statValue = entry.StatValue;
            
            // Extrair metadata
            var metadata = RankingMetadata.FromJson(entry.Metadata);
            int calories = metadata?.c ?? 0;
            float timeSeconds = metadata?.t ?? entry.TimeInSeconds;
            
            // Calcular distância e velocidade
            int distanceMeters;
            float avgSpeedMs;
            
            if (isDistanceBased)
            {
                // Free Run: distância é variável, valor é a distância
                distanceMeters = statValue;
                avgSpeedMs = timeSeconds > 0 ? distanceMeters / timeSeconds : 0f;
            }
            else
            {
                // Desafios fixos: distância é fixa, valor é tempo em milissegundos
                distanceMeters = challengeDistance;
                avgSpeedMs = timeSeconds > 0 ? distanceMeters / timeSeconds : 0f;
            }
            
            sb.AppendLine($"{name},{phone},{position},{statValue},{calories},{avgSpeedMs:F2},{timeSeconds:F2},{distanceMeters}");
        }
        
        // Escrever arquivo com UTF-8 BOM (para Excel)
        var encoding = new UTF8Encoding(true);
        File.WriteAllText(filePath, sb.ToString(), encoding);
    }
    
    private string EscapeCSV(string value)
    {
        if (string.IsNullOrEmpty(value)) return "";
        
        // Se contém vírgula, aspas ou quebra de linha, envolver em aspas
        if (value.Contains(",") || value.Contains("\"") || value.Contains("\n"))
        {
            value = value.Replace("\"", "\"\""); // Duplicar aspas internas
            return $"\"{value}\"";
        }
        
        return value;
    }
    
    private string GenerateFileName(int challengeDistance, string label)
    {
        var academyId = PlayFabAuthManager.Instance?.CurrentAcademy?.academyId ?? "Unknown";
        var timestamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
        
        return $"{academyId}_{label}_{timestamp}.csv";
    }
    
    // ===== Classes para CloudScript =====
    
    [System.Serializable]
    private class CloudScriptPhoneResult
    {
        public bool success;
        public List<PhoneResult> results;
        public int totalProcessed;
        public string error;
    }
    
    [System.Serializable]
    private class PhoneResult
    {
        public string entityId;
        public string phone;
        public string error;
    }
    
    private CloudScriptPhoneResult ParseCloudScriptResult(ExecuteFunctionResult result)
    {
        if (result.FunctionResult == null)
        {
            return new CloudScriptPhoneResult { success = false, error = "FunctionResult is null" };
        }
        
        try
        {
            // PlayFab retorna Dictionary<string, object>
            var resultDict = result.FunctionResult as Dictionary<string, object>;
            
            if (resultDict == null)
            {
                return new CloudScriptPhoneResult { success = false, error = "Invalid result format" };
            }
            
            var cloudResult = new CloudScriptPhoneResult();
            
            // Extrair 'success'
            if (resultDict.ContainsKey("success"))
            {
                cloudResult.success = (bool)resultDict["success"];
            }
            
            // Extrair 'error'
            if (resultDict.ContainsKey("error") && resultDict["error"] != null)
            {
                cloudResult.error = resultDict["error"].ToString();
            }
            
            // Extrair 'totalProcessed'
            if (resultDict.ContainsKey("totalProcessed"))
            {
                cloudResult.totalProcessed = Convert.ToInt32(resultDict["totalProcessed"]);
            }
            
            // Extrair 'results'
            if (resultDict.ContainsKey("results") && resultDict["results"] != null)
            {
                var resultsArray = resultDict["results"] as List<object>;
                
                if (resultsArray != null)
                {
                    cloudResult.results = new List<PhoneResult>();
                    
                    foreach (var item in resultsArray)
                    {
                        var itemDict = item as Dictionary<string, object>;
                        if (itemDict != null)
                        {
                            var phoneResult = new PhoneResult();
                            
                            if (itemDict.ContainsKey("entityId"))
                                phoneResult.entityId = itemDict["entityId"]?.ToString() ?? "";
                            
                            if (itemDict.ContainsKey("phone"))
                                phoneResult.phone = itemDict["phone"]?.ToString() ?? "";
                            
                            if (itemDict.ContainsKey("error") && itemDict["error"] != null)
                                phoneResult.error = itemDict["error"].ToString();
                            
                            cloudResult.results.Add(phoneResult);
                        }
                    }
                }
            }
            
            return cloudResult;
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[Exporter] Erro ao parsear resultado CloudScript: {ex.Message}");
            return new CloudScriptPhoneResult { success = false, error = ex.Message };
        }
    }
}

