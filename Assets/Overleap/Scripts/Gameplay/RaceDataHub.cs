using System;
using UnityEngine;

public class RaceDataHub : MonoBehaviour
{
    public static RaceDataHub Instance { get; private set; }
    private PM5BLEConnector _connector;

    public float ElapsedTimeSeconds { get; private set; }
    public float DistanceMeters { get; private set; }
    public int StrokeRateSPM { get; private set; }
    public int HeartrateBPM { get; private set; }
    public float CurrentPaceSecondsPer500m { get; private set; }
    public float AveragePaceSecondsPer500m { get; private set; }
    public int AveragePowerWatts { get; private set; }
    public int TotalCalories { get; private set; }
    public float CalculatedSpeedMs { get; private set; }

    public bool RaceStarted { get; private set; }
    public bool RaceEnded { get; private set; }
    public int RaceDistance { get; private set; }

    private float _initialDistanceOffset = 0f;
    private float _rawDistanceMeters = 0f;
    private int _initialCalories = 0;
    private int _rawCalories = 0;

    private float _lastDistance = 0f;
    private float _lastTime = 0f;
    private float _lastRealTime = 0f; // NOVO: usar Time.time para calcular velocidade (não pausa)

    [Header("Debug")]
    [SerializeField] private bool mockTimeScaleEnabled = false;
    [SerializeField] private float mockTimeMultiplier = 1.0f;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
        }
        else
        {
            Instance = this;
        }
    }

    private void Start()
    {
        RaceStarted = false;
        RaceEnded = false;

        _connector = PM5BLEConnector.Instance;
        _connector.OnValuesChanged += UpdateRawData;

        RaceDistance = GameManager.Instance.ChallengeDistance;
    }

    private void UpdateRawData(GeneralStatusData gsd, AdditionalStatus1Data asd1, AdditionalStatus2Data asd2)
    {
        _rawDistanceMeters = gsd.DistanceMeters;
        _rawCalories = asd2.TotalCalories;
        
        if (RaceStarted)
        {
            UpdateCalculatedSpeed();
            CurrentPaceSecondsPer500m = asd1.CurrentPaceSecondsPer500m;
            AveragePaceSecondsPer500m = asd1.AveragePaceSecondsPer500m;
            StrokeRateSPM = asd1.StrokeRateSPM;
            HeartrateBPM = asd1.HeartrateBPM;
            AveragePowerWatts = asd2.AveragePowerWatts;

            return;
        }

        if (RaceEnded)
        {
            UpdateCalculatedSpeed();
        }
    }

    private void Update()
    {
        if (RaceStarted && !RaceEnded)
        {
            // ✅ No modo Livre, só conta tempo se estiver se movendo (exceto no mock)
            bool shouldCountTime = true;
            if (GameManager.Instance != null && GameManager.Instance.IsFreeRun)
            {
                // Verificar se está em modo mock
                bool isMockMode = PM5BLEConnector.Instance != null && PM5BLEConnector.Instance.IsMockMode;
                
                // Só pausa tempo se for modo REAL e velocidade zero
                if (!isMockMode)
                {
                    shouldCountTime = CalculatedSpeedMs > 0f;
                }
                // No mock, sempre conta tempo (mock sempre gera velocidade)
            }
            
            if (shouldCountTime)
            {
                ElapsedTimeSeconds += Time.deltaTime * (mockTimeScaleEnabled ? mockTimeMultiplier : 1f);
            }
            
            TotalCalories = _rawCalories - _initialCalories;
            DistanceMeters = _rawDistanceMeters - _initialDistanceOffset;
            
            // Debug apenas para modo livre (evitar spam no log)
            if (GameManager.Instance != null && GameManager.Instance.IsFreeRun && Time.frameCount % 50 == 0)
            {
                Debug.Log($"[RaceDataHub.Update] DistanceMeters: {DistanceMeters} = {_rawDistanceMeters} - {_initialDistanceOffset}");
            }

            return;
        }

        // REMOVIDO: não atualizar mais nada após RaceEnded
        // Os valores foram capturados no momento exato do EndRace()
    }

    private void UpdateCalculatedSpeed()
    {
        float currentDistance = DistanceMeters;
        float currentRealTime = Time.time; // ✅ USAR Time.time ao invés de ElapsedTimeSeconds

        float deltaTime = currentRealTime - _lastRealTime;
        float deltaDistance = currentDistance - _lastDistance;

        if (deltaTime > 0.1f) // Tolerância para evitar flutuação
        {
            CalculatedSpeedMs = deltaDistance / deltaTime;
            _lastDistance = currentDistance;
            _lastRealTime = currentRealTime; // ✅ Atualizar com tempo real
        }
    }

    public void StartRace()
    {
        Debug.Log($"[RaceDataHub.StartRace] _rawDistanceMeters: {_rawDistanceMeters}");
        _initialDistanceOffset = _rawDistanceMeters;
        Debug.Log($"[RaceDataHub.StartRace] _initialDistanceOffset: {_initialDistanceOffset}");
        _initialCalories = _rawCalories;

        DistanceMeters = 0f;
        ElapsedTimeSeconds = 0f;
        TotalCalories = 0;
        
        // ✅ Inicializar tempo real para cálculo de velocidade
        _lastRealTime = Time.time;
        _lastDistance = 0f;

        RaceStarted = true;
        RaceEnded = false;
        
        Debug.Log($"[RaceDataHub.StartRace] DistanceMeters resetado para: {DistanceMeters}");
    }

    public void EndRace()
    {
        RaceStarted = false;
        RaceEnded = true;
        
        // Debug logs desabilitados (focar em ghost)
        // Debug.Log($"[RaceDataHub.EndRace] Corrida finalizada");
    }

    private void OnDestroy()
    {
        _connector.OnValuesChanged -= UpdateRawData;
    }
}