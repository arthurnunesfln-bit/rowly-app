#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

public class RankingTestRunner : EditorWindow
{
    [SerializeField] PlayFabRankingManager playFabManager;
    [SerializeField] RankingSeed testSeed;
    [SerializeField] AvatarCatalog avatarCatalog;
    
    private List<string> testResults = new List<string>();
    private bool isRunningTests = false;
    private int currentTest = 0;
    private int totalTests = 0;
    
    [MenuItem("Rowly/Ranking/Test Runner")]
    public static void Open() => GetWindow<RankingTestRunner>("Ranking Test Runner");
    
    void OnGUI()
    {
        GUILayout.Label("🧪 Ranking Test Runner", EditorStyles.boldLabel);
        
        playFabManager = (PlayFabRankingManager)EditorGUILayout.ObjectField("PlayFab Manager", playFabManager, typeof(PlayFabRankingManager), true);
        testSeed = (RankingSeed)EditorGUILayout.ObjectField("Test Seed", testSeed, typeof(RankingSeed), false);
        avatarCatalog = (AvatarCatalog)EditorGUILayout.ObjectField("Avatar Catalog", avatarCatalog, typeof(AvatarCatalog), false);
        
        EditorGUILayout.Space(10);
        
        if (!Application.isPlaying)
        {
            EditorGUILayout.HelpBox("Entre em Play Mode para executar os testes.", MessageType.Warning);
            return;
        }
        
        if (playFabManager == null)
        {
            EditorGUILayout.HelpBox("Configure o PlayFabRankingManager para executar os testes.", MessageType.Error);
            return;
        }
        
        EditorGUILayout.BeginHorizontal();
        GUI.enabled = !isRunningTests;
        if (GUILayout.Button("🚀 Executar Todos os Testes"))
        {
            StartAllTests();
        }
        GUI.enabled = true;
        
        if (GUILayout.Button("🛑 Parar Testes"))
        {
            StopTests();
        }
        EditorGUILayout.EndHorizontal();
        
        EditorGUILayout.Space(10);
        
        // Testes individuais
        EditorGUILayout.LabelField("Testes Individuais", EditorStyles.boldLabel);
        
        EditorGUILayout.BeginHorizontal();
        GUI.enabled = !isRunningTests;
        if (GUILayout.Button("Teste 1: Conectividade"))
        {
            TestConnectivity();
        }
        if (GUILayout.Button("Teste 2: Cache Local"))
        {
            TestLocalCache();
        }
        EditorGUILayout.EndHorizontal();
        
        EditorGUILayout.BeginHorizontal();
        GUI.enabled = !isRunningTests;
        if (GUILayout.Button("Teste 3: Envio de Score"))
        {
            TestScoreSubmission();
        }
        if (GUILayout.Button("Teste 4: Download Ranking"))
        {
            TestRankingDownload();
        }
        EditorGUILayout.EndHorizontal();
        
        EditorGUILayout.BeginHorizontal();
        GUI.enabled = !isRunningTests;
        if (GUILayout.Button("Teste 5: Sincronização"))
        {
            TestSynchronization();
        }
        if (GUILayout.Button("🧹 Limpar Tudo"))
        {
            ClearEverything();
        }
        EditorGUILayout.EndHorizontal();
        
        EditorGUILayout.Space(10);
        
        // Progresso
        if (isRunningTests)
        {
            EditorGUILayout.LabelField($"Progresso: {currentTest}/{totalTests}");
            EditorGUI.ProgressBar(EditorGUILayout.GetControlRect(), (float)currentTest / totalTests, $"Teste {currentTest} de {totalTests}");
        }
        
        // Resultados
        EditorGUILayout.Space(10);
        EditorGUILayout.LabelField("📊 Resultados dos Testes", EditorStyles.boldLabel);
        
        if (testResults.Count > 0)
        {
            EditorGUILayout.BeginVertical("box");
            foreach (var result in testResults.TakeLast(20)) // Mostrar últimos 20
            {
                EditorGUILayout.LabelField(result);
            }
            EditorGUILayout.EndVertical();
        }
    }
    
    private float testTimer = 0f;
    private int currentTestStep = 0;
    // Sync test state
    private bool waitingLoginCallback = false;
    private bool lastLoginSucceeded = false;
    private float syncStartTime = 0f;
    private const float syncTimeoutSeconds = 8f;
    
    void StartAllTests()
    {
        testResults.Clear();
        isRunningTests = true;
        currentTest = 0;
        totalTests = 5;
        currentTestStep = 0;
        testTimer = 0f;
        
        EditorApplication.update += RunTestsUpdate;
    }
    
    void RunTestsUpdate()
    {
        if (!isRunningTests) 
        {
            EditorApplication.update -= RunTestsUpdate;
            return;
        }
        
        testTimer += Time.deltaTime;
        
        switch (currentTestStep)
        {
            case 0:
                TestConnectivity();
                currentTestStep++;
                break;
            case 1:
                if (testTimer > 1f)
                {
                    TestLocalCache();
                    currentTestStep++;
                    testTimer = 0f;
                }
                break;
            case 2:
                if (testTimer > 1f)
                {
                    TestScoreSubmission();
                    currentTestStep++;
                    testTimer = 0f;
                }
                break;
            case 3:
                if (testTimer > 1f)
                {
                    TestRankingDownload();
                    currentTestStep++;
                    testTimer = 0f;
                }
                break;
            case 4:
                // Start sync test once
                if (!waitingLoginCallback && syncStartTime <= 0f)
                {
                    TestSynchronization();
                }
                // Wait for callback or timeout
                if (waitingLoginCallback)
                {
                    if (Time.realtimeSinceStartup - syncStartTime > syncTimeoutSeconds)
                    {
                        waitingLoginCallback = false;
                        AddResult("❌ Falha na reconexão (timeout)");
                    }
                }
                else
                {
                    // Completed
                    currentTestStep++;
                    testTimer = 0f;
                    syncStartTime = 0f;
                }
                break;
            case 5:
                if (testTimer > 1f)
                {
                    isRunningTests = false;
                    AddResult("🎉 Todos os testes concluídos!");
                    EditorApplication.update -= RunTestsUpdate;
                }
                break;
        }
    }
    
    void TestConnectivity()
    {
        currentTest = 1;
        AddResult("🔍 Teste 1: Conectividade PlayFab");
        
        if (!playFabManager.IsLoggedIn)
        {
            AddResult("❌ PlayFab não está conectado");
            return;
        }
        
        AddResult($"✅ PlayFab conectado: {playFabManager.CurrentPlayerName}");
        AddResult($"✅ Academy: {playFabManager.CurrentAcademy?.academyId}");
        AddResult($"✅ Player ID: {playFabManager.CurrentPlayerId}");
    }
    
    void TestLocalCache()
    {
        currentTest = 2;
        AddResult("🔍 Teste 2: Cache Local");
        
        // Limpar cache
        PlayerPrefs.DeleteKey("ranking_100");
        PlayerPrefs.DeleteKey("ranking_250");
        PlayerPrefs.DeleteKey("ranking_500");
        PlayerPrefs.Save();
        
        // Popular com seed
        if (testSeed != null)
        {
            ApplyTestSeed();
            AddResult("✅ Seed aplicado ao cache local");
        }
        else
        {
            AddResult("⚠️ Nenhum seed configurado para teste");
        }
        
        // Verificar se dados estão no cache
        var hasLocalData = PlayerPrefs.HasKey("ranking_100") || 
                          PlayerPrefs.HasKey("ranking_250") || 
                          PlayerPrefs.HasKey("ranking_500");
        
        if (hasLocalData)
        {
            AddResult("✅ Cache local populado");
        }
        else
        {
            AddResult("❌ Cache local vazio");
        }
    }
    
    void TestScoreSubmission()
    {
        currentTest = 3;
        AddResult("🔍 Teste 3: Envio de Score");
        
        float testTime = Random.Range(30f, 60f); // Tempo aleatório para teste
        
        // Callback para capturar resultado
        System.Action<bool> onScoreResult = (success) => {
            if (success)
            {
                AddResult($"✅ Score enviado com sucesso: {testTime:F2}s");
            }
            else
            {
                AddResult($"❌ Falha ao enviar score: {testTime:F2}s");
            }
        };
        
        // Registrar callback temporário
        playFabManager.OnScoreSubmitComplete += onScoreResult;
        
        // Enviar score de teste
        playFabManager.SubmitScore(testTime, 100);
        
        AddResult($"📤 Score de teste enviado: {testTime:F2}s para 100m");
        
        // Remover callback após um tempo
        EditorApplication.delayCall += () => {
            playFabManager.OnScoreSubmitComplete -= onScoreResult;
        };
    }
    
    void TestRankingDownload()
    {
        currentTest = 4;
        AddResult("🔍 Teste 4: Download Ranking");
        
        // Callback para capturar resultado
        System.Action<List<LeaderboardEntry>, bool> onRankingResult = (entries, fromCache) => {
            AddResult($"✅ Ranking baixado: {entries?.Count ?? 0} jogadores (cache: {fromCache})");
            
            if (entries != null && entries.Count > 0)
            {
                AddResult($"✅ Ranking válido com {entries.Count} entradas");
                
                // Verificar se nomes estão corretos
                int validNames = entries.Count(e => !string.IsNullOrEmpty(e.DisplayName) && e.DisplayName != "Jogador Desconhecido");
                AddResult($"✅ Nomes válidos: {validNames}/{entries.Count}");
            }
        };
        
        System.Action<string> onRankingError = (error) => {
            AddResult($"❌ Erro ao baixar ranking: {error}");
        };
        
        // Registrar callbacks temporários
        playFabManager.OnLeaderboardLoaded += onRankingResult;
        
        // Baixar ranking
        playFabManager.GetAcademyLeaderboard(100, 50, 
            (entries) => onRankingResult(entries, false),
            onRankingError);
        
        AddResult("📥 Download de ranking iniciado...");
        
        // Remover callback após um tempo
        EditorApplication.delayCall += () => {
            playFabManager.OnLeaderboardLoaded -= onRankingResult;
        };
    }
    
    void TestSynchronization()
    {
        currentTest = 5;
        AddResult("🔍 Teste 5: Sincronização");
        
        // Simular cenário offline/online
        AddResult("📡 Simulando reconexão...");
        
        // Forçar reconexão
        playFabManager.ForceReconnect();
        AddResult("🔄 Reconexão iniciada...");

        // Acompanhar via callback do PlayFab
        waitingLoginCallback = true;
        lastLoginSucceeded = false;
        syncStartTime = Time.realtimeSinceStartup;

        System.Action<bool> cb = null;
        cb = (ok) =>
        {
            playFabManager.OnLoginComplete -= cb;
            waitingLoginCallback = false;
            lastLoginSucceeded = ok;
            if (ok) AddResult("✅ Reconexão bem-sucedida");
            else AddResult("❌ Falha na reconexão");
        };
        playFabManager.OnLoginComplete += cb;
    }
    
    void ApplyTestSeed()
    {
        if (testSeed == null) return;
        
        var distances = new int[] { 100, 250, 500 };
        var seedLists = new List<RankingSeed.SeedEntry>[] 
        { 
            testSeed.distance100, 
            testSeed.distance250, 
            testSeed.distance500 
        };
        
        for (int i = 0; i < distances.Length; i++)
        {
            var distance = distances[i];
            var entries = seedLists[i];
            
            if (entries != null && entries.Count > 0)
            {
                var ranking = new Ranking { scores = new List<PlayerScore>() };
                foreach (var e in entries)
                {
                    ranking.scores.Add(new PlayerScore { userId = e.userId, playerName = e.playerName, time = e.time });
                }
                
                ranking.scores = ranking.scores.OrderBy(s => s.time).Take(10).ToList();
                PlayerPrefs.SetString($"ranking_{distance}", JsonUtility.ToJson(ranking));
            }
        }
        
        PlayerPrefs.Save();
    }
    
    void ClearEverything()
    {
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();
        testResults.Clear();
        AddResult("🧹 Tudo limpo!");
    }
    
    void StopTests()
    {
        isRunningTests = false;
        AddResult("🛑 Testes interrompidos");
    }
    
    void AddResult(string message)
    {
        string timestamp = System.DateTime.Now.ToString("HH:mm:ss");
        testResults.Add($"[{timestamp}] {message}");
        Debug.Log($"[RankingTest] {message}");
        Repaint();
    }
    
}
#endif
