using UnityEngine;

public class ButtonDeleteCurrentChallengeData : MonoBehaviour
{
    public void Execute()
    {
        int currentChallenge = GameManager.Instance.ChallengeDistance;
        string rankingKey = "ranking_" + currentChallenge;

        if (PlayerPrefs.HasKey(rankingKey))
        {
            string json = PlayerPrefs.GetString(rankingKey);
            Ranking ranking = JsonUtility.FromJson<Ranking>(json);

            if (ranking?.scores != null)
            {
                foreach (PlayerScore score in ranking.scores)
                {
                    if (!string.IsNullOrEmpty(score.userId))
                    {
                        string ghostKey = $"ghost_{score.userId}_{currentChallenge}";
                        if (PlayerPrefs.HasKey(ghostKey))
                        {
                            PlayerPrefs.DeleteKey(ghostKey);
                            Debug.Log($"Deleted Ghost Key: {ghostKey}");
                        }
                    }
                }
            }

            PlayerPrefs.DeleteKey(rankingKey);
            Debug.Log($"Deleted Ranking Key: {rankingKey}");

            PlayerPrefs.Save();
        }
        else
        {
            Debug.Log($"No data found for challenge {currentChallenge}m to delete.");
        }
    }
}