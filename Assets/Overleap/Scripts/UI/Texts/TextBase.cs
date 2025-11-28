using TMPro;
using UnityEngine;

public abstract class TextBase : MonoBehaviour
{
    protected TextMeshProUGUI _textComponent;
    protected RaceDataHub _raceDataHub;

    private readonly float TICK_INTERVAL = .05f;

    private void OnEnable()
    {
        _textComponent = GetComponent<TextMeshProUGUI>();
        InvokeRepeating(nameof(Tick), 0, TICK_INTERVAL);
    }

    protected virtual void Start()
    {
        _raceDataHub = RaceDataHub.Instance;
    }

    protected abstract void Tick();

    // Formata o pace de segundos totais para o formato "MM:SS.0"
    protected string FormatPace(float totalSeconds)
    {
        if (totalSeconds <= 0) return "--:--.--";
        int minutes = Mathf.FloorToInt(totalSeconds / 60f);
        float seconds = totalSeconds % 60f;
        return $"{minutes:00}:{seconds:00.0}";
    }
}
