using UnityEngine;

public class SceneBGMPlayer : MonoBehaviour
{
    [SerializeField] private string bgmKey;

    void Start()
    {
        if (!string.IsNullOrEmpty(bgmKey))
        {
            AudioController.Instance.PlayBGM(bgmKey);
        }
    }
}
