using UnityEngine;
using System.Linq;
using System.Collections.Generic;

public class GhostController : MonoBehaviour
{
    [Header("Ghost Movement Settings")]
    [Tooltip("A velocidade de interpolação (Lerp) para suavizar o movimento.")]
    [SerializeField] private float lerpSpeed = 2.0f;

    [Tooltip("Fator de escala para converter metros em unidades do Unity. DEVE ser o mesmo do CanoeController.")]
    [SerializeField] private float distanceScaleFactor = 1.0f;

    private GhostReplay _ghostReplay;
    private RaceDataHub _raceDataHub;
    private int _currentDataPointIndex = 0;

    private Vector3 _startWorldPosition;
    private Vector3 _targetWorldPosition;

    // Modo de interpolação
    private bool _useLinearInterpolation = false;
    private float _linearTotalDistance = 0f;
    private float _linearTotalTime = 0f;

    public float CurrentSpeedMs { get; private set; }

    //distância real do ghost (em metros de pista do replay)
    public float GhostDistanceMeters { get; private set; }

    //indica se existe replay carregado e utilizável
    public bool IsGhostAvailable { get; private set; }

    void Start()
    {
        _raceDataHub = RaceDataHub.Instance;

        // Free Run: usar -1 como identificador
        int challengeDistance = GameManager.Instance.IsFreeRun 
            ? -1  // Free Run: usar -1 como identificador
            : GameManager.Instance.ChallengeDistance;  // Desafios fixos: usar distância normal
        
        Debug.Log($"[GhostController.Start] Iniciando ghost para challengeDistance: {challengeDistance}");
        
        // Buscar MEU score do PlayerData (atualizado durante preload e após corridas)
        float myScore = GameManager.Instance?.PlayerData?.GetScore(challengeDistance) ?? 0f;
        
        if (myScore > 0f)
        {
            Debug.Log($"[GhostController.Start] ✅ Score pessoal encontrado no PlayerData: {myScore:F2}");
            
            // Tentar carregar ghost replay do PlayerPrefs
            string userId = GameManager.Instance.PhoneE164;
            _ghostReplay = GhostReplayStorage.LoadGhostReplay(userId, challengeDistance);

            // Validar ghost vs melhor score
            if (_ghostReplay != null && _ghostReplay.dataPoints != null && _ghostReplay.dataPoints.Count > 0)
            {
                // Verificar se o ghost corresponde ao melhor score (tolerância de 0.01)
                float ghostTime = _ghostReplay.dataPoints.Last().timestamp;
                float ghostDistance = _ghostReplay.dataPoints.Last().distance;
                
                bool isValid = false;
                
                if (GameManager.Instance.IsFreeRun || challengeDistance == -1)
                {
                    // Free Run: comparar distância (score armazena distância)
                    isValid = Mathf.Abs(ghostDistance - myScore) < 0.1f;
                    Debug.Log($"[GhostController.Start] Validação Free Run: ghostDistance={ghostDistance:F2}, myBestDistance={myScore:F2}, válido={isValid}");
                }
                else
                {
                    // Desafios fixos: comparar tempo
                    isValid = Mathf.Abs(ghostTime - myScore) < 0.01f;
                    Debug.Log($"[GhostController.Start] Validação desafio: ghostTime={ghostTime:F2}, myBestTime={myScore:F2}, válido={isValid}");
                }
                
                if (isValid)
                {
                    // Ghost é válido, usar interpolação detalhada
                    IsGhostAvailable = true;
                    _useLinearInterpolation = false;
                    Debug.Log($"[GhostController.Start] Ghost válido encontrado! Usando interpolação detalhada ({_ghostReplay.dataPoints.Count} pontos)");
                }
                else
                {
                    // Ghost desatualizado, criar ghost linear
                    Debug.Log($"[GhostController.Start] Ghost desatualizado, criando ghost linear com score atual");
                    CreateLinearGhost(myScore, challengeDistance);
                }
            }
            else
            {
                // Sem ghost salvo, mas tem score - criar ghost linear
                Debug.Log($"[GhostController.Start] Sem ghost salvo, criando ghost linear com score do PlayerData");
                CreateLinearGhost(myScore, challengeDistance);
            }
        }
        else
        {
            // Sem score - primeira corrida
            IsGhostAvailable = false;
            Debug.Log($"[GhostController.Start] Nenhum score pessoal no PlayerData (primeira corrida?)");
        }

        _startWorldPosition = transform.position;
        _targetWorldPosition = _startWorldPosition;

        GhostDistanceMeters = 0f;
        
        // Controlar visibilidade do GameObject baseado na disponibilidade de dados
        if (!IsGhostAvailable)
        {
            gameObject.SetActive(false);
            Debug.Log($"[GhostController.Start] GameObject desativado (sem dados de ghost)");
        }
        else
        {
            Debug.Log($"[GhostController.Start] GameObject ativado (ghost disponível)");
        }
    }
    
    private void CreateLinearGhost(float bestScore, int challengeDistance)
    {
        Debug.Log($"[GhostController.CreateLinearGhost] Criando ghost linear para score: {bestScore:F2}");
        
        bool isFreeRun = (GameManager.Instance.IsFreeRun || challengeDistance == -1);
        
        if (isFreeRun)
        {
            // Free Run: bestScore é a distância
            _linearTotalDistance = bestScore;
            
            // Tentar carregar timeSpent da metadata do cache
            float timeFromMetadata = GetTimeFromCachedMetadata(challengeDistance);
            _linearTotalTime = timeFromMetadata > 0 ? timeFromMetadata : 60f;  // fallback 60s se não encontrar
            
            Debug.Log($"[GhostController.CreateLinearGhost] Free Run - Distância: {_linearTotalDistance:F2}m, Tempo: {_linearTotalTime:F2}s (fonte: {(timeFromMetadata > 0 ? "metadata" : "fallback")})");
        }
        else
        {
            // Desafios fixos: bestScore é o tempo
            _linearTotalTime = bestScore;
            _linearTotalDistance = challengeDistance;
            Debug.Log($"[GhostController.CreateLinearGhost] Desafio - Distância: {_linearTotalDistance:F2}m, Tempo: {_linearTotalTime:F2}s");
        }
        
        // Criar ghost simples com 2 pontos (início e fim)
        _ghostReplay = new GhostReplay();
        _ghostReplay.dataPoints = new System.Collections.Generic.List<GhostDataPoint>
        {
            new GhostDataPoint { timestamp = 0f, distance = 0f },
            new GhostDataPoint { timestamp = _linearTotalTime, distance = _linearTotalDistance }
        };
        
        IsGhostAvailable = true;
        _useLinearInterpolation = true;
        
        Debug.Log($"[GhostController.CreateLinearGhost] Ghost linear criado com sucesso (interpolação constante)");
    }
    
    /// <summary>
    /// Busca o tempo real (timeSpent) da metadata armazenada no cache de rankings.
    /// Usado para criar ghost linear com tempo correto ao invés de 60s fixo.
    /// </summary>
    private float GetTimeFromCachedMetadata(int challengeDistance)
    {
        // Buscar minha entry do cache local
        List<LeaderboardEntry> entries;
        if (!PlayFabRankingManager.Instance.GetCachedEntries(challengeDistance, out entries))
        {
            Debug.Log($"[GhostController.GetTimeFromCachedMetadata] Cache não encontrado para {challengeDistance}");
            return 0f;
        }
        
        string myEntityId = PlayFabAuthManager.Instance?.CurrentEntityId;
        if (string.IsNullOrEmpty(myEntityId))
        {
            Debug.Log($"[GhostController.GetTimeFromCachedMetadata] EntityId não disponível");
            return 0f;
        }
        
        var myEntry = entries.FirstOrDefault(e => e.PlayFabId == myEntityId);
        
        if (myEntry != null && !string.IsNullOrEmpty(myEntry.Metadata))
        {
            var metadata = RankingMetadata.FromJson(myEntry.Metadata);
            if (metadata != null && metadata.t > 0)
            {
                Debug.Log($"[GhostController.GetTimeFromCachedMetadata] ✅ Tempo encontrado na metadata: {metadata.t:F2}s");
                return metadata.t;
            }
            else
            {
                Debug.Log($"[GhostController.GetTimeFromCachedMetadata] ⚠️ Metadata existe mas timeSpent = {metadata?.t ?? 0f}");
            }
        }
        else
        {
            Debug.Log($"[GhostController.GetTimeFromCachedMetadata] ⚠️ Entry ou metadata não encontrada (myEntry={myEntry != null}, metadata={(myEntry?.Metadata ?? "null")})");
        }
        
        return 0f;
    }

    void Update()
    {
        if (!_raceDataHub.RaceStarted || _ghostReplay == null)
        {
            CurrentSpeedMs = 0f;
            GhostDistanceMeters = 0f;
            return;
        }

        float currentRaceTime = _raceDataHub.ElapsedTimeSeconds;

        if (_useLinearInterpolation)
        {
            // Interpolação linear simples (velocidade constante)
            float constantSpeed = _linearTotalDistance / _linearTotalTime;
            GhostDistanceMeters = Mathf.Min(constantSpeed * currentRaceTime, _linearTotalDistance);
            CurrentSpeedMs = constantSpeed;
            
            float displacementAmount = GhostDistanceMeters * distanceScaleFactor;
            _targetWorldPosition = _startWorldPosition + transform.forward * displacementAmount;
            transform.position = Vector3.Lerp(transform.position, _targetWorldPosition, Time.deltaTime * lerpSpeed);
        }
        else
        {
            // Interpolação detalhada (original)
            while (_currentDataPointIndex < _ghostReplay.dataPoints.Count - 1 &&
                   _ghostReplay.dataPoints[_currentDataPointIndex + 1].timestamp < currentRaceTime)
            {
                _currentDataPointIndex++;
            }

            if (_currentDataPointIndex < _ghostReplay.dataPoints.Count - 1)
            {
                GhostDataPoint startPoint = _ghostReplay.dataPoints[_currentDataPointIndex];
                GhostDataPoint endPoint = _ghostReplay.dataPoints[_currentDataPointIndex + 1];

                float timeBetweenPoints = endPoint.timestamp - startPoint.timestamp;
                if (timeBetweenPoints > 0)
                {
                    float distanceBetweenPoints = endPoint.distance - startPoint.distance;
                    CurrentSpeedMs = distanceBetweenPoints / timeBetweenPoints;
                }
                else
                {
                    CurrentSpeedMs = 0f;
                }

                float progress = (currentRaceTime - startPoint.timestamp) / timeBetweenPoints;
                float ghostTargetDistance = Mathf.Lerp(startPoint.distance, endPoint.distance, progress);
                GhostDistanceMeters = ghostTargetDistance;

                float displacementAmount = ghostTargetDistance * distanceScaleFactor;
                _targetWorldPosition = _startWorldPosition + transform.forward * displacementAmount;
                transform.position = Vector3.Lerp(transform.position, _targetWorldPosition, Time.deltaTime * lerpSpeed);
            }
            else
            {
                CurrentSpeedMs = 0f;
                float finalDistance = _ghostReplay.dataPoints.Last().distance;
                GhostDistanceMeters = finalDistance;
                float finalDisplacement = finalDistance * distanceScaleFactor;
                _targetWorldPosition = _startWorldPosition + transform.forward * finalDisplacement;
                transform.position = Vector3.Lerp(transform.position, _targetWorldPosition, Time.deltaTime * lerpSpeed);
            }
        }
    }
}
