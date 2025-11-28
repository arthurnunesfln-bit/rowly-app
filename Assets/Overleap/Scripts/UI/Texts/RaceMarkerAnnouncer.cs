using UnityEngine;

public class RaceMarkerAnnouncer : MonoBehaviour
{
    [Header("Refer�ncias")]
    [SerializeField] private RaceMessageUI messageUI;

    [Header("Sprites por dist�ncia (em metros)")]
    [SerializeField] private Sprite sprite50;
    [SerializeField] private Sprite sprite100;
    [SerializeField] private Sprite sprite200;
    [SerializeField] private Sprite sprite300;
    [SerializeField] private Sprite sprite400;

    private int _lastAnnounced = 0;

    public void CheckAndAnnounceMarker(float distance)
    {
        int meter = Mathf.FloorToInt(distance);
        int challenge = GameManager.Instance.ChallengeDistance;

        if (meter >= 50 && _lastAnnounced < 50)
        {
            Show(sprite50);
            AudioController.Instance.PlaySFX("connect");
            _lastAnnounced = 50;
        }
        else if (meter >= 100 && _lastAnnounced < 100 && challenge != 100)
        {
            Show(sprite100);
            AudioController.Instance.PlaySFX("connect");
            _lastAnnounced = 100;
        }
        else if (meter >= 200 && _lastAnnounced < 200)
        {
            Show(sprite200);
            AudioController.Instance.PlaySFX("connect");
            _lastAnnounced = 200;
        }
        else if (meter >= 300 && _lastAnnounced < 300)
        {
            Show(sprite300);
            AudioController.Instance.PlaySFX("connect");
            _lastAnnounced = 300;
        }
        else if (meter >= 400 && _lastAnnounced < 400)
        {
            Show(sprite400);
            AudioController.Instance.PlaySFX("connect");
            _lastAnnounced = 400;
        }
    }

    private void Show(Sprite s)
    {
        if (messageUI && s) messageUI.ShowMessage(s, null, true); // fadeOut = true para mensagem sumir
    }

    public void ResetMarkers()
    {
        _lastAnnounced = 0;
    }
}

