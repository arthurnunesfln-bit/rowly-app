#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using System.IO;
using System.Text.RegularExpressions;

public class RankingDebugWindow : EditorWindow
{
    // ----- Export/visualizar Ranking -----
    int challengeMeters = 500;
    string outDir = "Assets/REMO_Debug";
    bool exportGhosts = false;

    // ----- Seed/reset -----
    [SerializeField] RankingSeed seed;
    [SerializeField] AvatarCatalog avatarCatalog;
    const string SeedVersionKey = "ranking_seed_version";
    const int CurrentSeedVersion = 1;

    // ----- PlayerData (novo) -----
    string playerIdInput = "";           // manual
    List<string> collectedIds = new();   // coletados de rankings + seed
    int selectedIdIdx = -1;

    // ajuste se suas distâncias forem outras
    static readonly int[] Distances = { 100, 250, 500 };

    // ----- PlayFab Integration -----
    [SerializeField] PlayFabRankingManager playFabManager;
    bool showPlayFabSection = true;

    [MenuItem("Rowly/Ranking/Debugger")]
    public static void Open() => GetWindow<RankingDebugWindow>("Ranking Debugger");

    void OnGUI()
    {
        // ===================== RANKING =====================
        GUILayout.Label("Exportar/Visualizar Ranking", EditorStyles.boldLabel);
        challengeMeters = EditorGUILayout.IntField("Challenge (m)", challengeMeters);
        outDir = EditorGUILayout.TextField("Pasta de saída", outDir);
        exportGhosts = EditorGUILayout.Toggle("Exportar ghosts", exportGhosts);

        if (GUILayout.Button("Mostrar Ranking JSON no Console"))
        {
            string key = $"ranking_{challengeMeters}";
            string json = PlayerPrefs.GetString(key, "");
            Debug.Log(string.IsNullOrEmpty(json) ? $"[RankingDebug] Sem dados para '{key}'." : $"[RankingDebug] {key}:\n{json}");
        }

        if (GUILayout.Button(exportGhosts ? "Exportar Ranking + Ghosts" : "Exportar Ranking"))
            ExportRankingJson(challengeMeters, outDir, exportGhosts);

        EditorGUILayout.Space(8);
        GUILayout.Label("Seed & Reset", EditorStyles.boldLabel);
        seed = (RankingSeed)EditorGUILayout.ObjectField("Ranking Seed", seed, typeof(RankingSeed), false);
        avatarCatalog = (AvatarCatalog)EditorGUILayout.ObjectField("Avatar Catalog (opc.)", avatarCatalog, typeof(AvatarCatalog), false);

        EditorGUILayout.BeginHorizontal();
        GUI.enabled = seed != null;
        if (GUILayout.Button("Aplicar Seed (limpar & popular)"))
        {
            if (EditorUtility.DisplayDialog("Aplicar Seed",
                "Limpará os rankings (100/250/500) e populará com o RankingSeed.\nContinuar?", "Sim", "Cancelar"))
            {
                ClearRankingKeys();
                ApplySeed(seed, avatarCatalog);
                AssetDatabase.Refresh();
            }
        }
        GUI.enabled = true;

        if (GUILayout.Button("Limpar Base (ranking + flag)"))
        {
            if (EditorUtility.DisplayDialog("Limpar Base",
                "Apagará ranking_100/250/500 e a flag de versão do seed.", "Limpar", "Cancelar"))
            {
                ClearRankingKeys();
                PlayerPrefs.DeleteKey(SeedVersionKey);
                PlayerPrefs.Save();
                Debug.Log("[RankingDebug] Base limpa.");
            }
        }
        EditorGUILayout.EndHorizontal();

        // ===================== PLAYFAB INTEGRATION =====================
        EditorGUILayout.Space(12);
        showPlayFabSection = EditorGUILayout.Foldout(showPlayFabSection, "PlayFab Integration", true);
        if (showPlayFabSection)
        {
            playFabManager = (PlayFabRankingManager)EditorGUILayout.ObjectField("PlayFab Manager", playFabManager, typeof(PlayFabRankingManager), true);
            
            if (playFabManager == null)
            {
                EditorGUILayout.HelpBox("Arraste o PlayFabRankingManager da cena ou prefab para habilitar as funções PlayFab.", MessageType.Info);
            }
            else
            {
                if (!Application.isPlaying)
                {
                    EditorGUILayout.HelpBox("Entre em Play Mode para usar as funções PlayFab.", MessageType.Warning);
                }
                else if (!playFabManager.IsLoggedIn)
                {
                    EditorGUILayout.HelpBox("PlayFab não está conectado. Aguarde a conexão.", MessageType.Warning);
                }
                else
                {
        EditorGUILayout.BeginHorizontal();
        GUI.enabled = seed != null;
        if (GUILayout.Button("Upload Seed → PlayFab"))
        {
            if (EditorUtility.DisplayDialog("Upload Seed para PlayFab",
                "Enviará todas as entradas do RankingSeed para os leaderboards do PlayFab.\nContinuar?", "Sim", "Cancelar"))
            {
                UploadSeedToPlayFab(seed);
            }
        }
        GUI.enabled = true;
        
        if (GUILayout.Button("Popular PlayFab com Players Fake"))
        {
            if (EditorUtility.DisplayDialog("Popular PlayFab",
                "Criará players fake e enviará scores para popular o ranking.\nRequer configuração de Admin API.\nContinuar?", "Sim", "Cancelar"))
            {
                PopulatePlayFabWithFakePlayers(seed);
            }
        }
                    
                    if (GUILayout.Button("Limpar PlayFab"))
                    {
                        if (EditorUtility.DisplayDialog("Limpar PlayFab",
                            "Isto irá apagar todas as statistics dos leaderboards no PlayFab.\nEsta ação é IRREVERSÍVEL!\nContinuar?", "Sim", "Cancelar"))
                        {
                            // TODO: Implementar limpeza PlayFab
                            Debug.LogWarning("Função de limpeza PlayFab ainda não implementada.");
                        }
                    }
                    EditorGUILayout.EndHorizontal();
                }
            }
        }

        // ===================== PLAYFAB → BAIXAR RANKING =====================
        EditorGUILayout.Space(10);
        GUILayout.Label("PlayFab → Baixar Ranking", EditorStyles.boldLabel);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Baixar (Academia) → Console + .json"))
        {
            if (playFabManager && playFabManager.IsLoggedIn)
            {
                playFabManager.GetAcademyLeaderboard(challengeMeters, 50,
                    (list) =>
                    {
                        var json = JsonUtility.ToJson(new SerializableLeaderboard(list), true);
                        Debug.Log($"[PlayFab] Ranking {challengeMeters}m (Academia):\n{json}");
                        var file = Path.Combine(outDir, $"playfab_academy_{challengeMeters}.json");
                        Directory.CreateDirectory(outDir);
                        File.WriteAllText(file, json);
                        AssetDatabase.Refresh();
                        EditorUtility.RevealInFinder(file);
                    },
                    (err) => Debug.LogError($"[PlayFab] Falha ao baixar ranking academia: {err}"));
            }
            else Debug.LogWarning("[PlayFab] Conecte o PlayFabManager em Play Mode.");
        }
        if (GUILayout.Button("Baixar (Global) → Console + .json"))
        {
            if (playFabManager && playFabManager.IsLoggedIn)
            {
                playFabManager.GetGlobalLeaderboard(challengeMeters, 50,
                    (list) =>
                    {
                        var json = JsonUtility.ToJson(new SerializableLeaderboard(list), true);
                        Debug.Log($"[PlayFab] Ranking {challengeMeters}m (Global):\n{json}");
                        var file = Path.Combine(outDir, $"playfab_global_{challengeMeters}.json");
                        Directory.CreateDirectory(outDir);
                        File.WriteAllText(file, json);
                        AssetDatabase.Refresh();
                        EditorUtility.RevealInFinder(file);
                    },
                    (err) => Debug.LogError($"[PlayFab] Falha ao baixar ranking global: {err}"));
            }
            else Debug.LogWarning("[PlayFab] Conecte o PlayFabManager em Play Mode.");
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(12);
        GUILayout.Label("Perigo ⚠️", EditorStyles.boldLabel);
        if (GUILayout.Button("LIMPAR TUDO (PlayerPrefs.DeleteAll)"))
        {
            if (EditorUtility.DisplayDialog(
                "Limpar TUDO?",
                "Isto vai apagar TODOS os PlayerPrefs deste projeto: rankings, ghosts, PlayerData, seed flags e quaisquer outras prefs.\n\nTem certeza?",
                "Apagar tudo", "Cancelar"))
            {
                PlayerPrefs.DeleteAll();
                PlayerPrefs.Save();
                Debug.Log("[RankingDebug] TODOS os PlayerPrefs foram apagados. Rode o seeder para repopular.");
            }
        }

        // ===================== PLAYERDATA (NOVO) =====================
        EditorGUILayout.Space(12);
        GUILayout.Label("PlayerData (ver/exportar)", EditorStyles.boldLabel);

        // Campo manual
        playerIdInput = EditorGUILayout.TextField("UserId (phone E.164 ou seed:...)", playerIdInput);

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Mostrar PlayerData no Console"))
        {
            ShowPlayerData(playerIdInput);
        }
        if (GUILayout.Button("Exportar PlayerData"))
        {
            ExportPlayerData(playerIdInput, outDir);
        }
        EditorGUILayout.EndHorizontal();

        // Coletar IDs de rankings + seed
        EditorGUILayout.Space(6);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Coletar IDs (rankings + seed)"))
        {
            collectedIds = CollectIdsFromRankingsAndSeed(seed);
            selectedIdIdx = collectedIds.Count > 0 ? 0 : -1;
            Debug.Log($"[RankingDebug] IDs coletados: {collectedIds.Count}");
        }
        GUI.enabled = collectedIds.Count > 0;
        selectedIdIdx = EditorGUILayout.Popup("Selecionar ID", selectedIdIdx, collectedIds.ToArray());
        if (GUI.changed && selectedIdIdx >= 0 && selectedIdIdx < collectedIds.Count)
        {
            playerIdInput = collectedIds[selectedIdIdx];
            Repaint();
        }
        GUI.enabled = true;
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();
        GUI.enabled = collectedIds.Count > 0;
        if (GUILayout.Button("Exportar TODOS os PlayerData coletados"))
        {
            int exported = 0;
            foreach (var id in collectedIds) if (ExportPlayerData(id, outDir)) exported++;
            AssetDatabase.Refresh();
            Debug.Log($"[RankingDebug] Exportados {exported}/{collectedIds.Count} PlayerData para {outDir}");
        }
        GUI.enabled = true;
        EditorGUILayout.EndHorizontal();
    }

    // -------- Seed/Reset --------
    void ApplySeed(RankingSeed s, AvatarCatalog catalog)
    {
        SeedDistance(100, s.distance100, catalog);
        SeedDistance(250, s.distance250, catalog);
        SeedDistance(500, s.distance500, catalog);
        PlayerPrefs.SetInt(SeedVersionKey, CurrentSeedVersion);
        PlayerPrefs.Save();
        Debug.Log($"[RankingSeeder] Seed aplicado (v{CurrentSeedVersion}).");
    }

    void SeedDistance(int meters, List<RankingSeed.SeedEntry> entries, AvatarCatalog catalog)
    {
        if (entries == null || entries.Count == 0) { Debug.LogWarning($"[Seed] Sem entradas para {meters}m."); return; }

        var ranking = new Ranking { scores = new List<PlayerScore>() };
        foreach (var e in entries)
        {
            ranking.scores.Add(new PlayerScore { userId = e.userId, playerName = e.playerName, time = e.time });

            if (catalog != null)
            {
                var pd = new PlayerData
                {
                    phoneE164   = e.userId,
                    displayName = e.playerName,
                    internalCode = "SEED",
                    characterId = (int)e.characterId,
                    avatarKey   = catalog.GetRandomKey(e.characterId)
                };
                PlayerPrefs.SetString("playerdata_" + e.userId, JsonUtility.ToJson(pd));
            }
        }

        ranking.scores = ranking.scores.OrderBy(s => s.time).Take(10).ToList();
        PlayerPrefs.SetString($"ranking_{meters}", JsonUtility.ToJson(ranking));
        PlayerPrefs.Save();
        Debug.Log($"[Seed] {meters}m: {ranking.scores.Count} entradas.");
    }

    void ClearRankingKeys()
    {
        foreach (var m in Distances)
        {
            PlayerPrefs.DeleteKey($"ranking_{m}");
            Debug.Log($"[RankingDebug] Apagado: ranking_{m}");
        }
        PlayerPrefs.Save();
    }

    // -------- PlayerData helpers --------
    void ShowPlayerData(string userId)
    {
        if (string.IsNullOrEmpty(userId))
        {
            Debug.LogWarning("[PlayerData] Informe um userId.");
            return;
        }
        string key = "playerdata_" + userId;
        string json = PlayerPrefs.GetString(key, "");
        if (string.IsNullOrEmpty(json))
            Debug.LogWarning($"[PlayerData] Não encontrado: {key}");
        else
            Debug.Log($"[PlayerData] {key}:\n{json}");
    }

    bool ExportPlayerData(string userId, string dir)
    {
        if (string.IsNullOrEmpty(userId))
        {
            Debug.LogWarning("[PlayerData] userId vazio.");
            return false;
        }
        string key = "playerdata_" + userId;
        string json = PlayerPrefs.GetString(key, "");
        if (string.IsNullOrEmpty(json))
        {
            Debug.LogWarning($"[PlayerData] Não encontrado: {key}");
            return false;
        }

        Directory.CreateDirectory(dir);
        string safe = SanitizeFileName(userId);
        string file = Path.Combine(dir, $"playerdata_{safe}.json");
        File.WriteAllText(file, json);
        Debug.Log($"[PlayerData] Exportado: {file}");
        return true;
    }

    List<string> CollectIdsFromRankingsAndSeed(RankingSeed s)
    {
        var ids = new HashSet<string>();

        // de rankings
        foreach (var m in Distances)
        {
            string json = PlayerPrefs.GetString($"ranking_{m}", "");
            if (string.IsNullOrEmpty(json)) continue;
            try
            {
                var r = JsonUtility.FromJson<Ranking>(json);
                if (r?.scores == null) continue;
                foreach (var sc in r.scores) if (!string.IsNullOrEmpty(sc.userId)) ids.Add(sc.userId);
            }
            catch { /* ignore */ }
        }

        // do seed (se fornecido)
        if (s != null)
        {
            void add(List<RankingSeed.SeedEntry> list)
            { if (list != null) foreach (var e in list) if (!string.IsNullOrEmpty(e.userId)) ids.Add(e.userId); }

            add(s.distance100); add(s.distance250); add(s.distance500);
        }

        return ids.OrderBy(x => x).ToList();
    }

    // -------- Export Ranking --------
    static void ExportRankingJson(int meters, string dir, bool includeGhosts)
    {
        Directory.CreateDirectory(dir);
        string key = $"ranking_{meters}";
        string json = PlayerPrefs.GetString(key, "");
        if (string.IsNullOrEmpty(json))
        {
            Debug.LogWarning($"[RankingDebug] Sem dados para '{key}'.");
            return;
        }

        string file = Path.Combine(dir, $"ranking_{meters}.json");
        File.WriteAllText(file, json);
        Debug.Log($"[RankingDebug] Ranking exportado: {file}");

        if (includeGhosts)
        {
            try
            {
                var rank = JsonUtility.FromJson<Ranking>(json);
                if (rank?.scores != null)
                {
                    foreach (var s in rank.scores)
                    {
                        string gKey = $"ghost_{s.userId}_{meters}";
                        string gJson = PlayerPrefs.GetString(gKey, "");
                        if (!string.IsNullOrEmpty(gJson))
                        {
                            string safe = SanitizeFileName(s.userId ?? "");
                            string gFile = Path.Combine(dir, $"ghost_{safe}_{meters}.json");
                            File.WriteAllText(gFile, gJson);
                            Debug.Log($"[RankingDebug] Ghost exportado: {gFile}");
                        }
                    }
                }
            }
            catch { Debug.LogWarning("[RankingDebug] Não foi possível parsear o ranking para listar ghosts."); }
        }

        AssetDatabase.Refresh();
        EditorUtility.RevealInFinder(file);
    }

    static string SanitizeFileName(string name)
    {
        return Regex.Replace(name ?? "", @"[^a-zA-Z0-9_\-\.]", "_");
    }

    [System.Serializable]
    private struct SerializableLeaderboard
    {
        public List<LeaderboardEntry> entries;
        public SerializableLeaderboard(List<LeaderboardEntry> e) { entries = e; }
    }

    // -------- PlayFab Integration --------
    async void UploadSeedToPlayFab(RankingSeed s)
    {
        if (s == null || playFabManager == null)
        {
            Debug.LogError("[RankingDebug] Seed ou PlayFabManager não configurados.");
            return;
        }

        if (!playFabManager.IsLoggedIn)
        {
            Debug.LogError("[RankingDebug] PlayFab não está conectado.");
            return;
        }

        Debug.Log("[RankingDebug] Iniciando upload da seed para PlayFab...");
        Debug.Log($"[RankingDebug] Academy ID: {playFabManager.CurrentAcademy?.academyId ?? "NULL"}");
        Debug.Log($"[RankingDebug] PlayFab conectado: {playFabManager.IsLoggedIn}");
        
        // Verificar se as estatísticas estão configuradas
        var academy = playFabManager.CurrentAcademy;
        if (academy != null)
        {
            Debug.Log($"[RankingDebug] Estatísticas esperadas:");
            Debug.Log($"  - {academy.GetStatisticName(100)}");
            Debug.Log($"  - {academy.GetStatisticName(250)}");
            Debug.Log($"  - {academy.GetStatisticName(500)}");
            Debug.Log("[RankingDebug] ⚠️ CERTIFIQUE-SE de que essas estatísticas existem no PlayFab Dashboard!");
        }
        
        var distances = new int[] { 100, 250, 500 };
        var seedLists = new List<RankingSeed.SeedEntry>[] 
        { 
            s.distance100, 
            s.distance250, 
            s.distance500 
        };
        
        int totalEntries = 0;
        for (int i = 0; i < distances.Length; i++)
        {
            var distance = distances[i];
            var entries = seedLists[i];
            
            if (entries != null && entries.Count > 0)
            {
                Debug.Log($"[RankingDebug] 📊 Processando {distance}m: {entries.Count} entradas");
                
                foreach (var entry in entries)
                {
                    Debug.Log($"[RankingDebug] 🚀 Enviando {entry.playerName}: {entry.time}s para {distance}m");
                    Debug.Log($"[RankingDebug] ⚠️ ATENÇÃO: Todos os scores estão sendo enviados pelo mesmo player!");
                    Debug.Log($"[RankingDebug] ⚠️ Cada player só pode ter 1 score por estatística no PlayFab!");
                    playFabManager.SubmitScore(entry.time, distance);
                    totalEntries++;
                    
                    // Pequeno delay para evitar conflitos
                    await System.Threading.Tasks.Task.Delay(100);
                }
                Debug.Log($"[RankingDebug] ✅ Upload para {distance}m: {entries.Count} entradas enviadas.");
            }
            else
            {
                Debug.LogWarning($"[RankingDebug] ⚠️ Sem entradas para {distance}m");
            }
        }
        
        Debug.Log($"[RankingDebug] 🎯 Upload da seed concluído! Total: {totalEntries} entradas enviadas.");
        Debug.Log("[RankingDebug] ⏳ Aguarde as confirmações no console...");
    }

    // -------- População com Players Fake --------
    async void PopulatePlayFabWithFakePlayers(RankingSeed s)
    {
        if (s == null)
        {
            Debug.LogError("[RankingDebug] Seed não configurado.");
            return;
        }

        Debug.Log("[RankingDebug] 🎭 Iniciando população com players fake...");
        Debug.Log("[RankingDebug] ⚠️ Esta funcionalidade requer configuração manual de Admin API.");
        Debug.Log("[RankingDebug] 📖 Veja a documentação: https://docs.microsoft.com/en-us/rest/api/playfab/admin");
        
        var distances = new int[] { 100, 250, 500 };
        var seedLists = new List<RankingSeed.SeedEntry>[] 
        { 
            s.distance100, 
            s.distance250, 
            s.distance500 
        };
        
        // Gerar script em arquivo .txt
        string scriptContent = GeneratePlayFabScript(s);
        string fileName = $"PlayFab_Populate_Script_{System.DateTime.Now:yyyyMMdd_HHmmss}.txt";
        string filePath = Path.Combine(outDir, fileName);
        
        Directory.CreateDirectory(outDir);
        File.WriteAllText(filePath, scriptContent);
        
        Debug.Log($"[RankingDebug] ✅ Script salvo em: {filePath}");
        Debug.Log("[RankingDebug] 📁 Abra o arquivo .txt para ver as requisições da Admin API");
        AssetDatabase.Refresh();
        EditorUtility.RevealInFinder(filePath);
    }

    string GeneratePlayFabScript(RankingSeed s)
    {
        var sb = new System.Text.StringBuilder();
        
        sb.AppendLine("// ===== SCRIPT PARA POPULAR PLAYFAB =====");
        sb.AppendLine("// Gerado automaticamente pelo RankingDebugWindow");
        sb.AppendLine($"// Data: {System.DateTime.Now:dd/MM/yyyy HH:mm:ss}");
        sb.AppendLine("// Execute via Admin API do PlayFab");
        sb.AppendLine("");
        sb.AppendLine("// ===== CONFIGURAÇÃO ======");
        sb.AppendLine($"// Title ID: {playFabManager.CurrentAcademy?.academyId ?? "CONFIGURAR"}");
        sb.AppendLine("// Secret Key: [CONFIGURE SUA SECRET KEY]");
        sb.AppendLine("// Base URL: https://[TITLE_ID].playfabapi.com");
        sb.AppendLine("");
        sb.AppendLine("// ===== REQUISIÇÕES ======");
        sb.AppendLine("");
        
        var distances = new int[] { 100, 250, 500 };
        var seedLists = new List<RankingSeed.SeedEntry>[] 
        { 
            s.distance100, 
            s.distance250, 
            s.distance500 
        };
        
        for (int i = 0; i < distances.Length; i++)
        {
            var distance = distances[i];
            var entries = seedLists[i];
            
            if (entries != null && entries.Count > 0)
            {
                sb.AppendLine($"// === {distance}m ({entries.Count} entradas) ===");
                sb.AppendLine("");
                
                foreach (var entry in entries)
                {
                    string playerId = $"fake_{entry.userId.Replace("seed:", "")}_{distance}";
                    int timeInMs = Mathf.RoundToInt(entry.time * 1000);
                    string statisticName = playFabManager.CurrentAcademy?.GetStatisticName(distance) ?? $"BestTime_{distance}";
                    
                    sb.AppendLine($"// Player: {entry.playerName} ({entry.time}s = {timeInMs}ms)");
                    sb.AppendLine("POST /Admin/UpdatePlayerStatistic");
                    sb.AppendLine("{");
                    sb.AppendLine($"  \"PlayFabId\": \"{playerId}\",");
                    sb.AppendLine($"  \"StatisticName\": \"{statisticName}\",");
                    sb.AppendLine($"  \"Value\": {timeInMs}");
                    sb.AppendLine("}");
                    sb.AppendLine("");
                }
            }
        }
        
        sb.AppendLine("// ===== INSTRUÇÕES =====");
        sb.AppendLine("// 1. Configure sua Secret Key no PlayFab Dashboard");
        sb.AppendLine("// 2. Use Postman, cURL ou PowerShell para executar as requisições");
        sb.AppendLine("// 3. Substitua [TITLE_ID] pelo seu Title ID");
        sb.AppendLine("// 4. Headers necessários: Content-Type: application/json, X-SecretKey: [SUA_KEY]");
        sb.AppendLine("");
        sb.AppendLine("// ===== EXEMPLO cURL =====");
        sb.AppendLine("// curl -X POST \"https://[TITLE_ID].playfabapi.com/Admin/UpdatePlayerStatistic\" \\");
        sb.AppendLine("//   -H \"Content-Type: application/json\" \\");
        sb.AppendLine("//   -H \"X-SecretKey: [SUA_SECRET_KEY]\" \\");
        sb.AppendLine("//   -d '{\"PlayFabId\":\"fake_ana_100\",\"StatisticName\":\"Criarte_BestTime_100\",\"Value\":36200}'");
        
        return sb.ToString();
    }
}
#endif