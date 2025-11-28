using TMPro;
using UnityEngine;

public class TextAvgPowerWatts : TextBase
{
    protected override void Tick()
    {
        _textComponent.text = $"{_raceDataHub.AveragePowerWatts} W";
    }
}
