using TMPro;
using UnityEngine;

public class TextSpeed : TextBase
{
    protected override void Tick()
    {
        float speed = _raceDataHub.CalculatedSpeedMs;

        int integerPart = Mathf.FloorToInt(speed);
        int decimalPart = Mathf.FloorToInt((speed - integerPart) * 10);

        _textComponent.text = $"{integerPart}<size=60%>.</size>{decimalPart}";
    }
}
