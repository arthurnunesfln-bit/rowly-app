using UnityEngine;
using PlayFab;
using PlayFab.ProgressionModels;
using System.Collections.Generic;

/// <summary>
/// Script de teste para validar o sistema Progression do PlayFab.
/// 
/// COMO USAR:
/// 1. Criar leaderboard "TEST_Leaderboard" no PlayFab Dashboard
/// 2. Adicionar este script em um GameObject
/// 3. Fazer login normalmente
/// 4. Clicar nos botões de teste no Inspector
/// 
/// SE METADATA VOLTAR NOS LOGS: ✅ Sistema Progression funciona!
/// </summary>
public class ProgressionTest : MonoBehaviour
{
    [Header("Configuração")]
    [Tooltip("Nome do leaderboard de teste (criar no PlayFab Dashboard primeiro)")]
    public string testLeaderboardName = "TEST_Leaderboard";
    
    [Header("Status (Read Only)")]
    [SerializeField] private bool isLoggedIn = false;
    [SerializeField] private string entityId = "";
    [SerializeField] private string entityType = "";
    
    [Header("Instruções")]
    [TextArea(3, 5)]
    public string instructions = "1. Fazer login no jogo\n2. Botão direito no componente → '1. Test Submit Score'\n3. Botão direito no componente → '2. Test Get Leaderboard'\n4. Verificar logs";
    
    void Update()
    {
        // Atualizar status visual no Inspector
        var auth = PlayFabAuthManager.Instance;
        isLoggedIn = auth != null && auth.IsLoggedIn;
        
        // Exibir EntityId e Type do PlayFabAuthManager
        if (isLoggedIn && auth.EntityToken != null && auth.EntityToken.Entity != null)
        {
            entityId = auth.EntityToken.Entity.Id;
            entityType = auth.EntityToken.Entity.Type;
        }
        else
        {
            entityId = isLoggedIn ? "Aguardando EntityToken..." : "Not logged in";
            entityType = isLoggedIn ? "Aguardando EntityToken..." : "Not logged in";
        }
    }
    
    /// <summary>
    /// Teste 1: Submeter score com metadata
    /// </summary>
    [ContextMenu("1. Test Submit Score")]
    public void TestSubmitScore()
    {
        Debug.Log("===== TESTE 1: SUBMIT SCORE =====");
        
        var auth = PlayFabAuthManager.Instance;
        if (auth == null || !auth.IsLoggedIn)
        {
            Debug.LogError("❌ Precisa estar logado no PlayFab primeiro!");
            Debug.LogError("   Dica: Execute o jogo e faça login normalmente");
            return;
        }
        
        // Obter EntityId diretamente do PlayFabAuthManager (agora expõe EntityToken!)
        if (auth.EntityToken == null || auth.EntityToken.Entity == null)
        {
            Debug.LogError("❌ EntityToken não disponível!");
            Debug.LogError("   Verifique se o login retorna EntityToken");
            Debug.LogError("   Aguarde alguns segundos após o login e tente novamente");
            return;
        }
        
        string currentEntityId = auth.EntityToken.Entity.Id;
        
        string currentEntityType = "title_player_account"; // Tipo padrão para jogadores
        
        Debug.Log($"[ProgressionTest] EntityId: {currentEntityId}");
        Debug.Log($"[ProgressionTest] EntityType: {currentEntityType}");
        Debug.Log($"[ProgressionTest] Leaderboard: {testLeaderboardName}");
        
        // Criar score de teste com metadata (otimizado para <50 caracteres)
        var testMetadata = new RankingMetadata("male_01", 99, 0f); // timeSpent=0 para economizar espaço
        string metadataJson = testMetadata.ToJson();
        
        Debug.Log($"[ProgressionTest] Metadata ({metadataJson.Length} chars): {metadataJson}");
        
        // Usar UpdateStatistics quando leaderboard está linkado a statistic
        var request = new UpdateStatisticsRequest
        {
            Statistics = new List<StatisticUpdate>
            {
                new StatisticUpdate
                {
                    Name = "TEST_Statistic", // Nome da statistic (não do leaderboard!)
                    Scores = new List<string> { Random.Range(1000, 9999).ToString() }, // Score aleatório
                    Metadata = metadataJson
                }
            }
        };
        
        Debug.Log($"[ProgressionTest] Enviando score para statistic 'TEST_Statistic'...");
        Debug.Log($"[ProgressionTest] Leaderboard '{testLeaderboardName}' será atualizado automaticamente");
        
        PlayFabProgressionAPI.UpdateStatistics(request,
            (result) =>
            {
                Debug.Log("✅✅✅ SUCESSO! Score submetido com metadata!");
                Debug.Log($"[ProgressionTest] Score enviado para: {testLeaderboardName}");
                Debug.Log("");
                Debug.Log(">>> AGORA EXECUTE: 2. Test Get Leaderboard");
            },
            (error) =>
            {
                Debug.LogError($"❌❌❌ ERRO ao submeter score!");
                Debug.LogError($"[ProgressionTest] Erro: {error.ErrorMessage}");
                Debug.LogError($"[ProgressionTest] Detalhes: {error.GenerateErrorReport()}");
                Debug.LogError("");
                Debug.LogError("POSSÍVEIS CAUSAS:");
                Debug.LogError($"1. Leaderboard '{testLeaderboardName}' não existe no PlayFab Dashboard");
                Debug.LogError("2. Permissões incorretas no PlayFab");
                Debug.LogError("3. Entity System não habilitado");
            }
        );
    }
    
    /// <summary>
    /// Teste 2: Buscar leaderboard e verificar metadata
    /// </summary>
    [ContextMenu("2. Test Get Leaderboard")]
    public void TestGetLeaderboard()
    {
        Debug.Log("===== TESTE 2: GET LEADERBOARD =====");
        
        var request = new GetEntityLeaderboardRequest
        {
            LeaderboardName = testLeaderboardName,
            PageSize = 10,
            StartingPosition = 1  // 1 = início do leaderboard
        };
        
        Debug.Log($"[ProgressionTest] Buscando leaderboard '{testLeaderboardName}'...");
        
        PlayFabProgressionAPI.GetLeaderboard(request,
            (result) =>
            {
                Debug.Log($"✅✅✅ LEADERBOARD CARREGADO!");
                Debug.Log($"[ProgressionTest] Total de entries: {result.Rankings.Count}");
                Debug.Log($"[ProgressionTest] Version: {result.Version}");
                Debug.Log("");
                
                if (result.Rankings.Count == 0)
                {
                    Debug.LogWarning("⚠️ Leaderboard vazio. Execute 'Test Submit Score' primeiro.");
                    return;
                }
                
                Debug.Log("===== ENTRIES =====");
                foreach (var entry in result.Rankings)
                {
                    Debug.Log($"Rank {entry.Rank}:");
                    Debug.Log($"  DisplayName: {entry.DisplayName}");
                    Debug.Log($"  EntityId: {entry.Entity.Id}");
                    Debug.Log($"  Score: {entry.Scores[0]}");
                    Debug.Log($"  Metadata: {entry.Metadata}"); // ✅ O QUE IMPORTA!
                    
                    if (!string.IsNullOrEmpty(entry.Metadata))
                    {
                        var meta = RankingMetadata.FromJson(entry.Metadata);
                        Debug.Log($"    → Avatar: {meta.a}");
                        Debug.Log($"    → Calories: {meta.c}");
                        Debug.Log($"    → TimeSpent: {meta.t}");
                    }
                    else
                    {
                        Debug.LogWarning("    → Metadata VAZIO!");
                    }
                    Debug.Log("");
                }
                
                Debug.Log("✅✅✅ TESTE COMPLETO!");
                Debug.Log("");
                Debug.Log("RESULTADO: Sistema Progression funciona com metadata!");
                Debug.Log("Próximo passo: Migrar sistema de ranking para Progression");
            },
            (error) =>
            {
                Debug.LogError($"❌❌❌ ERRO ao buscar leaderboard!");
                Debug.LogError($"[ProgressionTest] Erro: {error.ErrorMessage}");
                Debug.LogError($"[ProgressionTest] Detalhes: {error.GenerateErrorReport()}");
            }
        );
    }
    
    /// <summary>
    /// Verificar status do Entity System
    /// </summary>
    [ContextMenu("Check Entity Status")]
    public void CheckEntityStatus()
    {
        Debug.Log("===== ENTITY SYSTEM STATUS =====");
        
        var auth = PlayFabAuthManager.Instance;
        
        if (auth == null)
        {
            Debug.LogError("❌ PlayFabAuthManager não encontrado!");
            return;
        }
        
        Debug.Log($"IsLoggedIn: {auth.IsLoggedIn}");
        Debug.Log($"PlayFabId: {auth.CurrentPlayerId}");
        
        // Usar propriedade pública EntityToken agora disponível!
        if (auth.EntityToken != null && auth.EntityToken.Entity != null)
        {
            Debug.Log("✅ EntityToken disponível:");
            Debug.Log($"  EntityId: {auth.EntityToken.Entity.Id}");
            Debug.Log($"  EntityType: {auth.EntityToken.Entity.Type}");
        }
        else
        {
            Debug.LogWarning("⚠️ EntityToken não disponível!");
            Debug.LogWarning("   Aguarde alguns segundos após o login");
        }
    }
}

