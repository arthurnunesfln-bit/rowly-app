using TMPro;
using UnityEngine;

public class TextHeartRate : TextBase
{
    protected override void Tick()
    {
        _textComponent.text = $"{(_raceDataHub.HeartrateBPM == 255 ? "N/A" : _raceDataHub.HeartrateBPM.ToString())} bpm";
    }
}
