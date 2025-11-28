using TMPro;
using UnityEngine;

public class TextCurrentPacePer500m : TextBase
{
    protected override void Tick()
    {
        _textComponent.text = $"{FormatPace(_raceDataHub.CurrentPaceSecondsPer500m)} /500m";
    }
}
