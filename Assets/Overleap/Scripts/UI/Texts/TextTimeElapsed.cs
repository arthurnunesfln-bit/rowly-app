using TMPro;
using UnityEngine;

public class TextTimeElapsedMulti : TextBase
{
    [Header("Refs")]
    [SerializeField] private TMP_Text minutesText;
    [SerializeField] private TMP_Text secondsText;
    [SerializeField] private TMP_Text centisecondsText;

    protected override void Tick()
    {
        float elapsed = _raceDataHub.ElapsedTimeSeconds;

        int seconds = Mathf.FloorToInt(elapsed);
        int centiseconds = Mathf.FloorToInt((elapsed * 100f) % 100f);

        if (secondsText)
            secondsText.text = seconds.ToString();
        if (centisecondsText)
            centisecondsText.text = centiseconds.ToString("00");
    }
}
