using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Collections.Generic;

/// <summary>
/// OBSOLETO: Esta ferramenta de debug usava o RankingManager local que foi removido.
/// Para exportar dados de ranking, use as ferramentas do PlayFab Dashboard.
/// </summary>
[Obsolete("RankingManager foi removido. Use PlayFab Dashboard para exportar dados de ranking.")]
public class LeadExporterUI : MonoBehaviour
{
    [SerializeField] private TMP_Text pathLabel;
    [SerializeField] private Button exportButton;
    [SerializeField] private Button openButton;
    [SerializeField] private Button resetRankingButton;
    [SerializeField] private RankingSeed seed;
    [SerializeField] private AvatarCatalog avatarCatalog;

    private string filePath;

    void Start()
    {
        exportButton.onClick.AddListener(ShowObsoleteMessage);
        openButton.onClick.AddListener(ShowObsoleteMessage);
        openButton.interactable = false;

        if (resetRankingButton != null)
            resetRankingButton.onClick.AddListener(ShowObsoleteMessage);
        
        // Mostrar mensagem de obsolescência
        if (pathLabel != null)
        {
            pathLabel.text = "FERRAMENTA OBSOLETA\n\nRankingManager foi removido.\nUse PlayFab Dashboard para exportar dados.";
        }
    }
    
    void ShowObsoleteMessage()
    {
        Debug.LogWarning("[LeadExporterUI] Esta ferramenta está obsoleta. RankingManager foi removido. Use PlayFab Dashboard.");
        if (pathLabel != null)
        {
            pathLabel.text = "FERRAMENTA OBSOLETA\n\nRankingManager foi removido.\nUse PlayFab Dashboard para exportar dados.";
        }
    }

    /* CÓDIGO DESABILITADO - RankingManager foi removido
    
    void ExportLeads()
    {
        List<PlayerData> leads = LoadAllPlayerData();

        if (leads.Count == 0)
        {
            pathLabel.text = "Nenhum cadastro encontrado.";
            return;
        }

        string csv = "Nome,Telefone,Código,Personagem,AvatarKey,Tempo100m,Ranking100m,Tempo250m,Ranking250m,Tempo500m,Ranking500m\n";

        List<PlayerScore> r100List = RankingManager.Instance.GetRanking(100).scores;
        List<PlayerScore> r250List = RankingManager.Instance.GetRanking(250).scores;
        List<PlayerScore> r500List = RankingManager.Instance.GetRanking(500).scores;

        foreach (var lead in leads)
        {
            string uid = lead.phoneE164;

            PlayerScore score100 = r100List.FirstOrDefault(s => s.userId == uid);
            PlayerScore score250 = r250List.FirstOrDefault(s => s.userId == uid);
            PlayerScore score500 = r500List.FirstOrDefault(s => s.userId == uid);

            int rank100 = score100 != null ? r100List.IndexOf(score100) + 1 : -1;
            int rank250 = score250 != null ? r250List.IndexOf(score250) + 1 : -1;
            int rank500 = score500 != null ? r500List.IndexOf(score500) + 1 : -1;

            string tempo100 = score100 != null ? score100.time.ToString("0.00") : "-";
            string tempo250 = score250 != null ? score250.time.ToString("0.00") : "-";
            string tempo500 = score500 != null ? score500.time.ToString("0.00") : "-";

            string linha = $"{lead.displayName},{lead.phoneE164},{uid},{lead.characterId},{lead.avatarKey},{tempo100},{(rank100 > 0 ? rank100.ToString() : "-")},{tempo250},{(rank250 > 0 ? rank250.ToString() : "-")},{tempo500},{(rank500 > 0 ? rank500.ToString() : "-")}\n";
            csv += linha;
        }

        filePath = Path.Combine(Application.persistentDataPath, "leads.csv");
        File.WriteAllText(filePath, csv);

        pathLabel.text = $"Arquivo salvo em:\n{filePath}";
        openButton.interactable = true;

        Debug.Log("CSV exportado em: " + filePath);
    }

    void ExportRankingCSV(List<PlayerScore> rankingList, int distance)
    {
        if (rankingList == null || rankingList.Count == 0)
            return;

        StringBuilder csv = new StringBuilder();
        csv.AppendLine("Ranking,Nome,UserID,Tempo");

        for (int i = 0; i < rankingList.Count; i++)
        {
            var score = rankingList[i];
            string nome = score.playerName;
            string userId = score.userId;
            string tempo = score.time.ToString("0.00");
            int rank = i + 1;

            csv.AppendLine($"{rank},{nome},{userId},{tempo}");
        }

        string fileName = $"ranking_{distance}m.csv";
        string filePath = Path.Combine(Application.persistentDataPath, fileName);
        File.WriteAllText(filePath, csv.ToString(), Encoding.UTF8);
        Debug.Log($"Ranking {distance}m exportado em: {filePath}");
    }

    void ResetRanking()
    {
        // Apaga rankings atuais
        PlayerPrefs.DeleteKey("ranking_100");
        PlayerPrefs.DeleteKey("ranking_250");
        PlayerPrefs.DeleteKey("ranking_500");
        
        // Recria com seed
        RankingSeeder.SeedIfNeeded(seed, avatarCatalog, force: true);

        PlayerPrefs.Save();

        Debug.Log("[LeadExporterUI] Ranking resetado e seed reaplicado.");
        pathLabel.text = "Ranking resetado para estado inicial.";
    }


    void OpenLeadsFile()
    {
        List<PlayerData> leads = LoadAllPlayerData();
        if (leads == null || leads.Count == 0)
        {
            pathLabel.text = "Nenhum dado encontrado para exportar.";
            return;
        }

        List<PlayerScore> r100List = RankingManager.Instance.GetRanking(100).scores;
        List<PlayerScore> r250List = RankingManager.Instance.GetRanking(250).scores;
        List<PlayerScore> r500List = RankingManager.Instance.GetRanking(500).scores;

        string body = "";
        foreach (var p in leads)
        {
            string uid = p.phoneE164;

            PlayerScore score100 = r100List.FirstOrDefault(s => s.userId == uid);
            PlayerScore score250 = r250List.FirstOrDefault(s => s.userId == uid);
            PlayerScore score500 = r500List.FirstOrDefault(s => s.userId == uid);

            int rank100 = score100 != null ? r100List.IndexOf(score100) + 1 : -1;
            int rank250 = score250 != null ? r250List.IndexOf(score250) + 1 : -1;
            int rank500 = score500 != null ? r500List.IndexOf(score500) + 1 : -1;

            body += $"{p.displayName}\n";
            body += $"Telefone: {p.phoneE164}\n";
            body += $"Código: {p.internalCode}\n";
            body += $"Personagem: {p.characterId}\n";
            body += $"Avatar: {p.avatarKey}\n";
            body += $"Tempo 100m: {(score100 != null ? score100.time.ToString("0.00") + "s" : "-")} - Ranking: {(rank100 > 0 ? rank100.ToString() : "-")}\n";
            body += $"Tempo 250m: {(score250 != null ? score250.time.ToString("0.00") + "s" : "-")} - Ranking: {(rank250 > 0 ? rank250.ToString() : "-")}\n";
            body += $"Tempo 500m: {(score500 != null ? score500.time.ToString("0.00") + "s" : "-")} - Ranking: {(rank500 > 0 ? rank500.ToString() : "-")}\n\n";
        }

        string subject = Uri.EscapeDataString("Leads coletados no evento");
        string escapedBody = Uri.EscapeDataString(body);

        Application.OpenURL($"mailto:?subject={subject}&body={escapedBody}");
    }
    
    */

    List<PlayerData> LoadAllPlayerData()
    {
        List<PlayerData> results = new ();

        var keys = GetKnownPlayerDataKeys();
        foreach (var key in keys)
        {
            string json = PlayerPrefs.GetString(key);
            if (string.IsNullOrEmpty(json)) continue;

            try
            {
                var data = JsonUtility.FromJson<PlayerData>(json);
                if (data != null && !string.IsNullOrEmpty(data.phoneE164))
                    results.Add(data);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Erro ao ler {key}: {e.Message}");
            }
        }

        return results;
    }

    List<string> GetKnownPlayerDataKeys()
    {
        string raw = PlayerPrefs.GetString("known_playerdata_keys", "");
        if (string.IsNullOrEmpty(raw)) return new List<string>();

        return new List<string>(raw.Split(',', StringSplitOptions.RemoveEmptyEntries));
    }
}
