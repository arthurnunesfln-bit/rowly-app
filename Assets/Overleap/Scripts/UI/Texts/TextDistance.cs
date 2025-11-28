using TMPro;
using UnityEngine;

public class TextDistance : TextBase
{
    protected override void Tick()
    {
        if (_raceDataHub.RaceEnded)
        {
            _textComponent.text = $"{_raceDataHub.RaceDistance:F1} m";
        }
        else
        {
            _textComponent.text = $"{_raceDataHub.DistanceMeters:F1} m";
        }
    }
}
