using UnityEngine;

public class TextApproximateKcal : TextBase
{
    public float TotalKcal { get; private set; }
    private float lastUpdateTime = 0f;

    protected override void Start()
    {
        base.Start();
        TotalKcal = 0f;
        lastUpdateTime = Time.time;
    }

    protected override void Tick()
    {
        UpdateCalories();
        _textComponent.text = $"{Mathf.RoundToInt(TotalKcal)}";
    }

    public void UpdateCalories()
    {
        if (_raceDataHub.CalculatedSpeedMs <= 0) return;

        // Calculate power in Watts from speed
        float power = 2.8f * Mathf.Pow(_raceDataHub.CalculatedSpeedMs, 3);

        // Calculate caloric burn rate (kcal per hour)
        float kcalPerHour = (power / 0.290555f) + 300f;

        // Convert rate to kcal per second
        float kcalPerSecond = kcalPerHour / 3600f;

        // Accumulate total calories based on time elapsed
        float deltaTime = Time.time - lastUpdateTime;
        if (deltaTime > 0)
        {
            TotalKcal += kcalPerSecond * deltaTime;
        }
        lastUpdateTime = Time.time;
    }
}