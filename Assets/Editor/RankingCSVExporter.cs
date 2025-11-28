using UnityEditor;
using UnityEngine;
using System.Collections.Generic;
using System.IO;
using System.Text;

/// <summary>
/// Exporta rankings do cache local para arquivos CSV.
/// Acesso: Rowly > Rankings > Export to CSV
/// </summary>
public class RankingCSVExporter : EditorWindow
{
    private string outputFolder = "Assets/Editor/output";
    private int maxResultsFromServer = 200;
    private Vector2 scrollPos;
    private bool isFetchingPhones = false;
    private int phoneFetchProgress = 0;
    private int phoneFetchTotal = 0;
    
    [MenuItem("Rowly/Rankings/Export to CSV")]
    static void ShowWindow()
    {
        var window = GetWindow<RankingCSVExporter>("Ranking CSV Exporter");
        window.minSize = new Vector2(400, 400);
    }
    
    void OnGUI()
    {
        scrollPos = EditorGUILayout.BeginScrollView(scrollPos);
        
        GUILayout.Space(10);
        EditorGUILayout.LabelField("Ranking CSV Exporter", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Exporta rankings do cache local para arquivos CSV separados.", MessageType.Info);
        
        GUILayout.Space(10);
        
        // Configurações
        EditorGUILayout.LabelField("Configuração", EditorStyles.boldLabel);
        outputFolder = EditorGUILayout.TextField("Pasta de Saída:", outputFolder);
        maxResultsFromServer = EditorGUILayout.IntField("Max Entradas (Server):", maxResultsFromServer);
        
        GUILayout.Space(10);
        
        // Botões de exportação individual (cache)
        EditorGUILayout.LabelField("Exportar do Cache Local (Rápido)", EditorStyles.boldLabel);
        
        if (GUILayout.Button("📊 Export 100m", GUILayout.Height(30)))
        {
            ExportRanking(100);
        }
        
        if (GUILayout.Button("📊 Export 250m", GUILayout.Height(30)))
        {
            ExportRanking(250);
        }
        
        if (GUILayout.Button("📊 Export 500m", GUILayout.Height(30)))
        {
            ExportRanking(500);
        }
        
        if (GUILayout.Button("📊 Export Free Run", GUILayout.Height(30)))
        {
            ExportRanking(-1);
        }
        
        GUILayout.Space(10);
        
        // Botão de exportação em massa
        EditorGUILayout.LabelField("Exportar Todos", EditorStyles.boldLabel);
        
        if (GUILayout.Button("📦 Export All (4 rankings)", GUILayout.Height(40)))
        {
            ExportAll();
        }
        
        GUILayout.Space(15);
        
        // Botões de exportação do servidor
        EditorGUILayout.LabelField("Exportar do Servidor PlayFab (Completo)", EditorStyles.boldLabel);
        
        if (!Application.isPlaying)
        {
            EditorGUILayout.HelpBox("Entre em PlayMode para exportar do servidor", MessageType.Warning);
        }
        else
        {
            EditorGUI.BeginDisabledGroup(PlayFabAuthManager.Instance == null || !PlayFabAuthManager.Instance.IsLoggedIn);
            
            if (GUILayout.Button("🌐 Export 100m (Server)", GUILayout.Height(30)))
            {
                ExportRankingFromServer(100);
            }
            
            if (GUILayout.Button("🌐 Export 250m (Server)", GUILayout.Height(30)))
            {
                ExportRankingFromServer(250);
            }
            
            if (GUILayout.Button("🌐 Export 500m (Server)", GUILayout.Height(30)))
            {
                ExportRankingFromServer(500);
            }
            
            if (GUILayout.Button("🌐 Export Free Run (Server)", GUILayout.Height(30)))
            {
                ExportRankingFromServer(-1);
            }
            
            GUILayout.Space(10);
            
            EditorGUI.BeginDisabledGroup(isFetchingPhones);
            
            if (GUILayout.Button("📞 Export with Phones (SLOW)", GUILayout.Height(40)))
            {
                ExportWithPhonesMenu();
            }
            
            EditorGUI.EndDisabledGroup();
            
            if (isFetchingPhones)
            {
                EditorGUILayout.HelpBox($"Buscando telefones... {phoneFetchProgress}/{phoneFetchTotal}", MessageType.Info);
                Repaint();
            }
            
            EditorGUI.EndDisabledGroup();
            
            if (PlayFabAuthManager.Instance == null || !PlayFabAuthManager.Instance.IsLoggedIn)
            {
                EditorGUILayout.HelpBox("Faça login no PlayFab para exportar do servidor", MessageType.Info);
            }
        }
        
        GUILayout.Space(10);
        
        EditorGUILayout.HelpBox(
            "Os arquivos CSV serão salvos em:\n" + Path.GetFullPath(outputFolder),
            MessageType.None);
        
        EditorGUILayout.EndScrollView();
    }
    
    private void ExportAll()
    {
        int successCount = 0;
        
        if (ExportRanking(100)) successCount++;
        if (ExportRanking(250)) successCount++;
        if (ExportRanking(500)) successCount++;
        if (ExportRanking(-1)) successCount++;
        
        Debug.Log($"[RankingCSVExporter] ✅ {successCount} de 4 rankings exportados com sucesso!");
        EditorUtility.DisplayDialog("Exportação Concluída", 
            $"{successCount} rankings exportados para:\n{Path.GetFullPath(outputFolder)}", 
            "OK");
    }
    
    private bool ExportRanking(int challengeDistance)
    {
        // 1. Buscar entries do cache
        List<LeaderboardEntry> entries;
        if (PlayFabRankingManager.Instance == null || 
            !PlayFabRankingManager.Instance.GetCachedEntries(challengeDistance, out entries))
        {
            Debug.LogWarning($"[RankingCSVExporter] Nenhum cache encontrado para {GetChallengeName(challengeDistance)}");
            return false;
        }
        
        if (entries == null || entries.Count == 0)
        {
            Debug.LogWarning($"[RankingCSVExporter] Cache vazio para {GetChallengeName(challengeDistance)}");
            return false;
        }
        
        // 2. Preparar CSV
        var csv = new StringBuilder();
        
        // Header
        csv.AppendLine("Posição,Nome,Telefone,Pontuação,Avatar,Calorias,Tempo");
        
        // Linhas de dados
        foreach (var entry in entries)
        {
            string position = entry.Position.ToString();
            string name = EscapeCSV(entry.DisplayName);
            string phone = "";  // Deixar vazio para preenchimento manual
            string score = entry.TimeInSeconds.ToString("F2", System.Globalization.CultureInfo.InvariantCulture);
            
            // Parse metadata
            var metadata = entry.GetMetadata();
            string avatar = EscapeCSV(metadata?.a ?? "");
            string calories = (metadata?.c ?? 0).ToString();
            string time = (metadata?.t ?? 0f).ToString("F2", System.Globalization.CultureInfo.InvariantCulture);
            
            csv.AppendLine($"{position},{name},{phone},{score},{avatar},{calories},{time}");
        }
        
        // 3. Salvar arquivo
        string fileName = $"ranking_{GetChallengeName(challengeDistance)}.csv";
        string path = Path.Combine(outputFolder, fileName);
        
        try
        {
            // Criar diretório se não existir
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            
            // Salvar arquivo
            File.WriteAllText(path, csv.ToString(), Encoding.UTF8);
            
            Debug.Log($"[RankingCSVExporter] ✅ Exportado: {path} ({entries.Count} entradas)");
            
            // Refresh AssetDatabase para mostrar o arquivo no Unity
            AssetDatabase.Refresh();
            
            return true;
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[RankingCSVExporter] ❌ Erro ao salvar {fileName}: {e.Message}");
            return false;
        }
    }
    
    private string EscapeCSV(string value)
    {
        if (string.IsNullOrEmpty(value)) 
            return "";
        
        // Se contém vírgula, aspas ou quebra de linha, envolver em aspas
        if (value.Contains(",") || value.Contains("\"") || value.Contains("\n") || value.Contains("\r"))
        {
            // Duplicar aspas internas
            value = value.Replace("\"", "\"\"");
            return $"\"{value}\"";
        }
        
        return value;
    }
    
    private void ExportRankingFromServer(int challengeDistance)
    {
        if (!Application.isPlaying)
        {
            EditorUtility.DisplayDialog("Erro", "Entre em PlayMode para buscar do servidor", "OK");
            return;
        }
        
        if (PlayFabRankingManager.Instance == null || !PlayFabAuthManager.Instance.IsLoggedIn)
        {
            EditorUtility.DisplayDialog("Erro", "Faça login no PlayFab primeiro", "OK");
            return;
        }
        
        Debug.Log($"[RankingCSVExporter] 🌐 Buscando {GetChallengeName(challengeDistance)} do servidor (max: {maxResultsFromServer})...");
        
        PlayFabRankingManager.Instance.GetAcademyLeaderboard(
            challengeDistance,
            maxResultsFromServer,
            (entries) =>
            {
                Debug.Log($"[RankingCSVExporter] ✅ Recebido {entries.Count} entradas do servidor");
                SaveCSVFromEntries(entries, challengeDistance);
            },
            (error) =>
            {
                Debug.LogError($"[RankingCSVExporter] ❌ Erro ao buscar do servidor: {error}");
                EditorUtility.DisplayDialog("Erro", $"Erro ao buscar ranking:\n{error}", "OK");
            }
        );
    }
    
    private void SaveCSVFromEntries(List<LeaderboardEntry> entries, int challengeDistance)
    {
        if (entries == null || entries.Count == 0)
        {
            Debug.LogWarning($"[RankingCSVExporter] Nenhuma entrada para exportar");
            return;
        }
        
        // Preparar CSV
        var csv = new StringBuilder();
        
        // Header
        csv.AppendLine("Posição,Nome,Telefone,Pontuação,Avatar,Calorias,Tempo");
        
        // Linhas de dados
        foreach (var entry in entries)
        {
            string position = entry.Position.ToString();
            string name = EscapeCSV(entry.DisplayName);
            string phone = "";  // Deixar vazio
            string score = entry.TimeInSeconds.ToString("F2", System.Globalization.CultureInfo.InvariantCulture);
            
            var metadata = entry.GetMetadata();
            string avatar = EscapeCSV(metadata?.a ?? "");
            string calories = (metadata?.c ?? 0).ToString();
            string time = (metadata?.t ?? 0f).ToString("F2", System.Globalization.CultureInfo.InvariantCulture);
            
            csv.AppendLine($"{position},{name},{phone},{score},{avatar},{calories},{time}");
        }
        
        // Salvar arquivo
        string fileName = $"ranking_{GetChallengeName(challengeDistance)}_server.csv";
        string path = Path.Combine(outputFolder, fileName);
        
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, csv.ToString(), Encoding.UTF8);
            
            Debug.Log($"[RankingCSVExporter] ✅ Exportado do servidor: {path} ({entries.Count} entradas)");
            
            AssetDatabase.Refresh();
            
            EditorUtility.DisplayDialog("Sucesso", 
                $"Ranking exportado com sucesso!\n\nArquivo: {fileName}\nEntradas: {entries.Count}", 
                "OK");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[RankingCSVExporter] ❌ Erro ao salvar: {e.Message}");
            EditorUtility.DisplayDialog("Erro", $"Erro ao salvar arquivo:\n{e.Message}", "OK");
        }
    }
    
    private void ExportWithPhonesMenu()
    {
        GenericMenu menu = new GenericMenu();
        menu.AddItem(new GUIContent("100m"), false, () => ExportRankingWithPhones(100));
        menu.AddItem(new GUIContent("250m"), false, () => ExportRankingWithPhones(250));
        menu.AddItem(new GUIContent("500m"), false, () => ExportRankingWithPhones(500));
        menu.AddItem(new GUIContent("Free Run"), false, () => ExportRankingWithPhones(-1));
        menu.ShowAsContext();
    }
    
    private void ExportRankingWithPhones(int challengeDistance)
    {
        if (!Application.isPlaying || PlayFabRankingManager.Instance == null || !PlayFabAuthManager.Instance.IsLoggedIn)
        {
            EditorUtility.DisplayDialog("Erro", "Entre em PlayMode e faça login no PlayFab", "OK");
            return;
        }
        
        Debug.Log($"[RankingCSVExporter] 📞 Buscando {GetChallengeName(challengeDistance)} com telefones...");
        
        PlayFabRankingManager.Instance.GetAcademyLeaderboard(
            challengeDistance,
            maxResultsFromServer,
            (entries) =>
            {
                Debug.Log($"[RankingCSVExporter] ✅ Recebido {entries.Count} entradas. Buscando telefones...");
                EditorApplication.delayCall += () => FetchPhonesAndExport(entries, challengeDistance);
            },
            (error) =>
            {
                Debug.LogError($"[RankingCSVExporter] ❌ Erro: {error}");
                EditorUtility.DisplayDialog("Erro", $"Erro ao buscar ranking:\n{error}", "OK");
            }
        );
    }
    
    private void FetchPhonesAndExport(List<LeaderboardEntry> entries, int challengeDistance)
    {
        isFetchingPhones = true;
        phoneFetchProgress = 0;
        phoneFetchTotal = entries.Count;
        
        var entriesWithPhones = new List<(LeaderboardEntry entry, string phone)>();
        int currentIndex = 0;
        
        System.Action fetchNext = null;
        fetchNext = () =>
        {
            if (currentIndex >= entries.Count)
            {
                // Concluído
                isFetchingPhones = false;
                Debug.Log($"[RankingCSVExporter] ✅ Telefones obtidos! Salvando CSV...");
                SaveCSVWithPhones(entriesWithPhones, challengeDistance);
                return;
            }
            
            var entry = entries[currentIndex];
            currentIndex++;
            phoneFetchProgress = currentIndex;
            
            // Buscar CustomID do PlayFabId
            var request = new PlayFab.ClientModels.GetAccountInfoRequest
            {
                PlayFabId = entry.PlayFabId
            };
            
            PlayFab.PlayFabClientAPI.GetAccountInfo(request,
                (result) =>
                {
                    string phone = ExtractPhoneFromCustomId(result.AccountInfo?.CustomIdInfo?.CustomId);
                    entriesWithPhones.Add((entry, phone));
                    EditorApplication.delayCall += () => fetchNext();
                },
                (error) =>
                {
                    Debug.LogWarning($"[RankingCSVExporter] Erro ao buscar telefone de {entry.DisplayName}: {error.ErrorMessage}");
                    entriesWithPhones.Add((entry, ""));  // Telefone vazio em caso de erro
                    EditorApplication.delayCall += () => fetchNext();
                }
            );
        };
        
        fetchNext();
    }
    
    private string ExtractPhoneFromCustomId(string customId)
    {
        if (string.IsNullOrEmpty(customId)) return "";
        
        // CustomID no formato: "ACADEMIA:+5511999887766"
        if (customId.Contains(":"))
        {
            string[] parts = customId.Split(':');
            if (parts.Length == 2 && parts[1].StartsWith("+"))
            {
                return parts[1];  // Retorna o telefone
            }
        }
        
        // Se não tiver ":", pode ser deviceId (fallback antigo)
        return "";
    }
    
    private void SaveCSVWithPhones(List<(LeaderboardEntry entry, string phone)> data, int challengeDistance)
    {
        if (data == null || data.Count == 0)
        {
            Debug.LogWarning($"[RankingCSVExporter] Nenhuma entrada para exportar");
            return;
        }
        
        // Preparar CSV
        var csv = new StringBuilder();
        
        // Header
        csv.AppendLine("Posição,Nome,Telefone,Pontuação,Avatar,Calorias,Tempo");
        
        // Linhas de dados
        foreach (var item in data)
        {
            var entry = item.entry;
            string position = entry.Position.ToString();
            string name = EscapeCSV(entry.DisplayName);
            string phone = EscapeCSV(item.phone);  // ← TELEFONE REAL
            string score = entry.TimeInSeconds.ToString("F2", System.Globalization.CultureInfo.InvariantCulture);
            
            var metadata = entry.GetMetadata();
            string avatar = EscapeCSV(metadata?.a ?? "");
            string calories = (metadata?.c ?? 0).ToString();
            string time = (metadata?.t ?? 0f).ToString("F2", System.Globalization.CultureInfo.InvariantCulture);
            
            csv.AppendLine($"{position},{name},{phone},{score},{avatar},{calories},{time}");
        }
        
        // Salvar arquivo
        string fileName = $"ranking_{GetChallengeName(challengeDistance)}_phones.csv";
        string path = Path.Combine(outputFolder, fileName);
        
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, csv.ToString(), Encoding.UTF8);
            
            Debug.Log($"[RankingCSVExporter] ✅ Exportado com telefones: {path} ({data.Count} entradas)");
            
            AssetDatabase.Refresh();
            
            EditorUtility.DisplayDialog("Sucesso", 
                $"Ranking exportado com telefones!\n\nArquivo: {fileName}\nEntradas: {data.Count}", 
                "OK");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[RankingCSVExporter] ❌ Erro ao salvar: {e.Message}");
            EditorUtility.DisplayDialog("Erro", $"Erro ao salvar arquivo:\n{e.Message}", "OK");
        }
    }
    
    private string GetChallengeName(int distance)
    {
        return distance switch
        {
            -1 => "freerun",
            -2 => "weekly",
            -3 => "lifetime",
            _ => $"{distance}m"
        };
    }
}



