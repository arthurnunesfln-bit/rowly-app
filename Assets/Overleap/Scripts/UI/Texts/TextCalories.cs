using TMPro;
using UnityEngine;

public class TextCalories : TextBase
{
    protected override void Tick()
    {
        _textComponent.text = $"{_raceDataHub.TotalCalories} cal";
    }
}
