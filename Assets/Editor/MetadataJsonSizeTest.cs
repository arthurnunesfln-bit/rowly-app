using UnityEngine;
using UnityEditor;

/// <summary>
/// Teste para validar que JSONs de RankingMetadata não excedem 50 caracteres.
/// Execute via: Window > Metadata JSON Size Test
/// </summary>
public class MetadataJsonSizeTest : EditorWindow
{
    [MenuItem("Window/Metadata JSON Size Test")]
    public static void ShowWindow()
    {
        GetWindow<MetadataJsonSizeTest>("Metadata Test");
    }

    void OnGUI()
    {
        EditorGUILayout.LabelField("Validação de Tamanho do JSON de Metadata", EditorStyles.boldLabel);
        EditorGUILayout.Space();
        
        if (GUILayout.Button("Testar Tamanhos de JSON"))
        {
            TestJsonSizes();
        }
        
        EditorGUILayout.Space();
        EditorGUILayout.HelpBox("Limite do PlayFab: 50 caracteres UTF-8", MessageType.Info);
    }

    void TestJsonSizes()
    {
        Debug.Log("========== TESTE DE TAMANHO DE METADATA ==========");
        
        // Teste 1: Free Run - Male
        var meta1 = new RankingMetadata("male_01", 45, 120.5f);
        string json1 = meta1.ToJson();
        LogResult("Free Run (male_01)", json1);
        
        // Teste 2: Free Run - Female
        var meta2 = new RankingMetadata("female_01", 45, 120.5f);
        string json2 = meta2.ToJson();
        LogResult("Free Run (female_01)", json2);
        
        // Teste 3: Desafio Fixo - Male
        var meta3 = new RankingMetadata("male_01", 45, 0f);
        string json3 = meta3.ToJson();
        LogResult("Desafio Fixo (male_01)", json3);
        
        // Teste 4: Desafio Fixo - Female
        var meta4 = new RankingMetadata("female_01", 45, 0f);
        string json4 = meta4.ToJson();
        LogResult("Desafio Fixo (female_01)", json4);
        
        // Teste 5: Valores extremos (calorias altas, tempo longo)
        var meta5 = new RankingMetadata("male_01", 999, 999.9f);
        string json5 = meta5.ToJson();
        LogResult("Valores Extremos", json5);
        
        Debug.Log("========== FIM DO TESTE ==========");
        Debug.Log("NOTA: Velocidade média não é mais armazenada na metadata, é calculada dinamicamente (distância/tempo).");
    }
    
    void LogResult(string testName, string json)
    {
        int length = json.Length;
        bool pass = length <= 50;
        string status = pass ? "✓ PASS" : "✗ FAIL";
        
        Debug.Log($"{status} | {testName}: {length} chars | {json}");
    }
}

