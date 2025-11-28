using TMPro;
using UnityEngine;

public class TextAvgPacePer500m : TextBase
{
    protected override void Tick()
    {
        _textComponent.text = $"{FormatPace(_raceDataHub.AveragePaceSecondsPer500m)} /500m";
    }
}
