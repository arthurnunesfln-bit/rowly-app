using UnityEngine;

public class ResultsController : MonoBehaviour
{
    [Header("Cards")]
    [SerializeField] private ResultCardUI card1;  // laranja
    [SerializeField] private ResultCardUI card2;     // azul (se houver)
        
    private const float EPS = 0.0001f;

    void Awake() => gameObject.SetActive(false);

    public void Show(
        float currentTimeSec,
        int distanceMeters,
        int calories,
        float speedMs,
        float? prevBestTimeSec,
        PlayerBestMeta? prevBestMeta,
        bool isNewRecord,
        bool isFreeRun = false  // NOVO
    )
    {
        var gm = GameManager.Instance;
        var avatar = gm ? gm.GetCurrentAvatarSprite() : null;
        var name = gm ? gm.DisplayName : "Você";

        bool hasPrev = prevBestTimeSec.HasValue;
        bool newRecord = isNewRecord;

        var currentData = new ResultCardData
        {
            avatar = avatar,
            playerName = name,
            calories = calories,
            speedMs = speedMs,
            timeSec = currentTimeSec,
            distanceMeters = distanceMeters,  // NOVO
            dateStr = System.DateTime.Now.ToString("dd/MM/yy")
        };

        if (hasPrev)
        {
            var recordData = new ResultCardData
            {
                avatar = avatar,
                playerName = name,
                calories = prevBestMeta?.calories ?? 0,
                speedMs = prevBestMeta?.avgSpeedMs ?? 0f,
                timeSec = prevBestTimeSec.Value,
                distanceMeters = prevBestMeta?.distanceMeters ?? 0,  // NOVO
                dateStr = TryParseDate(prevBestMeta?.savedAtIso)
            };

            if (newRecord)
            {
                card1.gameObject.SetActive(true);
                card2.gameObject.SetActive(true);

                card1.SetData(currentData, isFreeRun);  // NOVO parâmetro
                card1.SetBoxSprite(true);
                card1.SetNewRecordBadge(true);

                card2.SetData(recordData, isFreeRun);  // NOVO parâmetro
                card2.SetBoxSprite(false);
                card2.SetNewRecordBadge(false);
            }
            else
            {
                card1.gameObject.SetActive(true);
                card2.gameObject.SetActive(true);

                card1.SetData(recordData, isFreeRun);  // NOVO parâmetro
                card1.SetBoxSprite(false);
                card1.SetNewRecordBadge(false);

                card2.SetData(currentData, isFreeRun);  // NOVO parâmetro
                card2.SetBoxSprite(true);
                card2.SetNewRecordBadge(false);
            }
        }
        else
        {
            card2.gameObject.SetActive(false);
            card1.gameObject.SetActive(true);
            card1.SetData(currentData, isFreeRun);  // NOVO parâmetro
            card1.SetBoxSprite(true);
            card1.SetNewRecordBadge(false);
        }

        gameObject.SetActive(true);
    }

    public void Hide() => gameObject.SetActive(false);

    private string TryParseDate(string iso)
    {
        if (string.IsNullOrEmpty(iso)) return "—";
        return System.DateTime.TryParse(iso, out var dt)
            ? dt.ToLocalTime().ToString("dd/MM/yy")
            : "—";
    }
}