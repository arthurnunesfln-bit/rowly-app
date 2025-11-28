using TMPro;
using UnityEngine;

public class TextStrokeRate : TextBase
{
    protected override void Tick()
    {
        _textComponent.text = $"{_raceDataHub.StrokeRateSPM} spm";
    }
}
