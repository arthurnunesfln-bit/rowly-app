using UnityEngine;
using UnityEngine.UI;
using TMPro;

[System.Serializable]
public struct ResultCardData
{
    public Sprite avatar;
    public string playerName;
    public int calories;
    public float speedMs;
    public float timeSec;
    public int distanceMeters;
    public string dateStr;
}

public class ResultCardUI : MonoBehaviour
{
    [Header("Common Refs")]
    [SerializeField] private Image avatarImg;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text caloriesText;
    [SerializeField] private TMP_Text speedText;
    [SerializeField] private GameObject badgeNewRecord;
    [SerializeField] private Image backgroundBox;
    [SerializeField] private Sprite spriteLaranja;
    [SerializeField] private Sprite spriteAzul;

    [Header("Challenge Results (100m/250m/500m)")]
    [SerializeField] private GameObject trackResultsChallenge;
    [SerializeField] private TMP_Text challengeTimeText;
    [SerializeField] private TMP_Text challengeDateText;

    [Header("Free Run Results")]
    [SerializeField] private GameObject trackResultsFree;
    [SerializeField] private TMP_Text freeRunTimeText;
    [SerializeField] private TMP_Text freeRunDistanceText;
    [SerializeField] private TMP_Text freeRunDateText;

    public void SetData(ResultCardData d, bool isFreeRun = false)
    {
        // Campos comuns
        if (avatarImg) avatarImg.sprite = d.avatar;
        if (nameText) nameText.text = d.playerName;
        if (caloriesText) caloriesText.text = d.calories > 0 ? $"{d.calories}" : "—";
        if (speedText) speedText.text = d.speedMs > 0 ? $"{d.speedMs:0.0}" : "—";

        // Ativar/desativar estruturas corretas
        if (isFreeRun)
        {
            // Mostrar Free Run, esconder Challenge
            if (trackResultsChallenge) trackResultsChallenge.SetActive(false);
            if (trackResultsFree) trackResultsFree.SetActive(true);

            // Preencher campos Free Run
            if (freeRunTimeText) freeRunTimeText.text = FormatShortTime(d.timeSec);
            if (freeRunDistanceText) freeRunDistanceText.text = d.distanceMeters > 0 ? $"{d.distanceMeters}" : "—";
            if (freeRunDateText) freeRunDateText.text = string.IsNullOrEmpty(d.dateStr) ? "—" : d.dateStr;
        }
        else
        {
            // Mostrar Challenge, esconder Free Run
            if (trackResultsChallenge) trackResultsChallenge.SetActive(true);
            if (trackResultsFree) trackResultsFree.SetActive(false);

            // Preencher campos Challenge
            if (challengeTimeText) challengeTimeText.text = FormatShortTime(d.timeSec);
            if (challengeDateText) challengeDateText.text = string.IsNullOrEmpty(d.dateStr) ? "—" : d.dateStr;
        }

        if (badgeNewRecord) badgeNewRecord.SetActive(false);
    }

    public void SetNewRecordBadge(bool on)
    {
        if (badgeNewRecord) badgeNewRecord.SetActive(on);
    }

    public void SetBoxSprite(bool isLaranja)
    {
        if (backgroundBox)
            backgroundBox.sprite = isLaranja ? spriteLaranja : spriteAzul;
    }

    private string FormatShortTime(float s)
    {
        if (float.IsNaN(s) || float.IsInfinity(s) || s < 0f)
            s = 0f;

        if (s < 600f) return $"{s:0.00}";
        int m = Mathf.FloorToInt(s / 60f);
        float sec = s - m * 60f;
        return $"{m:00}:{sec:00.00}";
    }
}
