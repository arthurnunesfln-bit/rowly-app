using UnityEngine;

/// <summary>
/// Exibe a distância total percorrida em metros no modo livre
/// Usa diretamente os dados do RaceDataHub
/// </summary>
public class TextApproximateMeters : TextBase
{
    private int _tickCount = 0; // Debug counter

    protected override void Tick()
    {
        // Só executar se estiver no modo livre
        if (GameManager.Instance != null && !GameManager.Instance.IsFreeRun)
            return;
        
        // Debug a cada 20 ticks (aprox 1 segundo) para não encher o log
        if (_tickCount % 20 == 0)
        {
            Debug.Log($"[TextApproximateMeters] DistanceMeters: {_raceDataHub.DistanceMeters}, Formatted: {FormatMeters(_raceDataHub.DistanceMeters)}");
        }
        _tickCount++;
            
        _textComponent.text = FormatMeters(_raceDataHub.DistanceMeters);
    }

    private string FormatMeters(float meters)
    {
        if (meters >= 1000f)
        {
            // Mostrar em km para distâncias grandes
            float km = meters / 1000f;
            return $"{km:F2}";
        }
        else
        {
            // Mostrar em metros para distâncias menores
            return $"{Mathf.RoundToInt(meters)}";
        }
    }
}
