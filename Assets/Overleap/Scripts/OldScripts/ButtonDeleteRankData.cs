using UnityEngine;

public class ButtonDeleteRankData : MonoBehaviour
{
    public void Execute()
    {
        string challenge = GameManager.Instance.ChallengeDistance.ToString();
        string key = "ranking_" + challenge;

        if (PlayerPrefs.HasKey(key))
        {
            PlayerPrefs.DeleteKey(key);
        }

        PlayerPrefs.Save();
    }
}
