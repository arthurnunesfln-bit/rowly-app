using System.Collections;
using System.Linq;
using UnityEngine;
using TMPro;

[RequireComponent(typeof(RaceDataHub))]
public class RaceController : MonoBehaviour
{
    private RaceDataHub _raceDataHub;

    // Ghost recording
    private GhostReplay _currentRaceRecording;
    private Coroutine _recordingCoroutine;
    [SerializeField] private float recordingInterval = 5.0f;  // Grava a cada 5 segundos (redução de 98% vs 0.1s)

    [HideInInspector] public bool isRaceActive = false;

    [Header("Race Settings")]
    [SerializeField] private float cooldownDuration = 1.0f;

    [Header("Race Players")]
    [SerializeField] private GameObject maleCanoa;
    [SerializeField] private GameObject femaleCanoa;
    [SerializeField] private CanoeAnimator canoeAnimator;
    [SerializeField] private CanoeController canoeController;

    [Header("Ghost Players")]
    [SerializeField] private GameObject ghostMaleCanoa;
    [SerializeField] private GameObject ghostFemaleCanoa;
    [SerializeField] private GhostAnimator ghostAnimator;

    [Header("UI Switch (mesma cena)")]
    [SerializeField] private GameObject gameplayUIRoot;             // HUD da corrida
    [SerializeField] private ResultsController resultOverlay; // overlay resultados

    [Header("C�meras")]
    [SerializeField] private CameraMover cameraMover; // componente que cicla c�meras

    [Header("Countdown UI")]
    [SerializeField] private TextMeshProUGUI countdownText;
    [SerializeField] private RaceMessageUI messageUI;
    [SerializeField] private RaceMarkerAnnouncer markerAnnouncer;
    [SerializeField] private Sprite sprite3, sprite2, sprite1, spriteGo, spriteFinish;

    [Header("Win/Lose Animation")]
    [SerializeField] private Animator activeAnimator; // guarda qual animator est� ativo
    [SerializeField] private string winTrigger = "win";
    [SerializeField] private string loseTrigger = "lose";

    [Header("Linha de Chegada")]
    [SerializeField] private GameObject finishEasy;
    [SerializeField] private GameObject finishMedium;
    [SerializeField] private GameObject finishHard;
    [SerializeField] private GameObject finishFreeIndicator; // NOVO: indicador opcional para Free Run
    
    [Header("Free Run")]
    [SerializeField] private UnityEngine.UI.Button finishFreeRunButton; // NOVO: botão "Finalizar"
    [SerializeField] private GameObject freeRunControls; // NOVO: container do botão
    [SerializeField] private RaceProgressUI progressBar; // NOVO: barra de progresso (ocultar no Livre)

    // ---- Coleta de calorias (mesma f�rmula do TextApproximateKcal) ----
    private float _totalKcal = 0f;
    private float _lastKcalUpdateTime = 0f;
    
    // ---- Free Run: controle de parada ----
    private float _lastMovementTime = 0f;
    private float _raceStartTime = 0f; // NOVO: tempo em que a corrida começou
    private const float FREE_RUN_STOP_DELAY = 8f; // 8 segundos parado para finalizar
    private const float FREE_RUN_GRACE_PERIOD = 5f; // NOVO: 5s de tolerância no início

    void Start()
    {
        _raceDataHub = GetComponent<RaceDataHub>();

        if (countdownText) countdownText.gameObject.SetActive(false);
        
        // ✅ Verificar e atualizar display name se for fallback "Rower_"
        if (PlayFabAuthManager.Instance != null && 
            PlayFabAuthManager.Instance.IsDisplayNameFallback())
        {
            Debug.Log("[RaceController] Display name é fallback, tentando atualizar...");
            PlayFabAuthManager.Instance.RefreshDisplayNameIfNeeded();
        }

        StartCoroutine(StartRaceSequence());

        var charId = GameManager.Instance ? GameManager.Instance.CurrentCharacterId : CharacterId.Male;
        ApplyCanoeByCharacter(charId);
        SetupFinishLine();
        SetupFreeRunUI();
        
        // Desabilitar botão de finalizar durante countdown
        if (GameManager.Instance.IsFreeRun && finishFreeRunButton)
            finishFreeRunButton.interactable = false;
        
        // Ghost agora controla sua própria visibilidade no GhostController.Start()
    }

    private void ApplyCanoeByCharacter(CharacterId id)
    {
        bool male = id == CharacterId.Male;

        // Principal
        if (maleCanoa) maleCanoa.SetActive(male);
        if (femaleCanoa) femaleCanoa.SetActive(!male);
        var active = male ? maleCanoa : femaleCanoa;
        if (active)
        {
            activeAnimator = active.GetComponent<Animator>();
            if (canoeAnimator && activeAnimator) canoeAnimator.SetAnimator(activeAnimator);
        }

        if (ghostMaleCanoa) ghostMaleCanoa.SetActive(male);
        if (ghostFemaleCanoa) ghostFemaleCanoa.SetActive(!male);
        var ghostActive = male ? ghostMaleCanoa : ghostFemaleCanoa;
        if (ghostActive)
        {
            var ghostActiveAnimator = ghostActive.GetComponent<Animator>();
            if (ghostAnimator && ghostActiveAnimator) ghostAnimator.SetAnimator(ghostActiveAnimator);
        }
    }

    private IEnumerator StartRaceSequence()
    {
        yield return new WaitForEndOfFrame(); // aguarda renderiza��o
                                              // Espera 1 frame adicional para dispositivos lentos (opcional)
        yield return null;
        
        yield return new WaitForSecondsRealtime(1f);
        yield return ShowCountdown();

        isRaceActive = true;
        _raceDataHub.StartRace();
        
        // Habilitar botão de finalizar após countdown
        if (GameManager.Instance.IsFreeRun && finishFreeRunButton)
            finishFreeRunButton.interactable = true;

        // ghost
        _currentRaceRecording = new GhostReplay();
        _recordingCoroutine = StartCoroutine(RecordRaceProgress());

        // kcal
        _totalKcal = 0f;
        _lastKcalUpdateTime = Time.time;
        
        // Inicializar timers do Free Run
        _lastMovementTime = Time.time;
        _raceStartTime = Time.time;
    }

    private IEnumerator ShowCountdown()
    {
        AudioController.Instance.PlaySFX("countdown", 0.2f);
        yield return Show(sprite3);
        yield return Show(sprite2);
        yield return Show(sprite1);
        yield return Show(spriteGo, 0.7f, true);
    }

    private IEnumerator Show(Sprite s, float duration = 1f, bool fadeOut = false)
    {
        messageUI?.ShowMessage(s, null, fadeOut);
        yield return new WaitForSecondsRealtime(duration);
    }

    void Update()
    {
        if (!isRaceActive) return;

        float dist = _raceDataHub.DistanceMeters;
        markerAnnouncer?.CheckAndAnnounceMarker(dist);

        AccumulateCalories();
        CheckForRaceEnd();
    }

    private void CheckForRaceEnd()
    {
        if (!GameManager.Instance.IsFreeRun)
        {
            // Desafios fixos: termina por distância
            if (_raceDataHub.DistanceMeters >= _raceDataHub.RaceDistance)
                EndRace();
        }
        else
        {
            // Free Run: só finaliza pelo botão "Finalizar" na UI
            // (auto-finalização por velocidade desabilitada)
        }
    }

    private void EndRace()
    {
        // IMPORTANTE: Capturar valores ANTES de EndRace() para congelar no momento exato
        float currentTime = _raceDataHub.ElapsedTimeSeconds;
        int distance = GameManager.Instance.IsFreeRun 
            ? Mathf.RoundToInt(_raceDataHub.DistanceMeters)
            : GameManager.Instance.ChallengeDistance;
        string userId = GameManager.Instance.PhoneE164;

        // Agora sim, finalizar a corrida (para de atualizar)
        isRaceActive = false;
        _raceDataHub.EndRace();
        messageUI?.ShowMessage(spriteFinish, null, true);
        AudioController.Instance.PlaySFX("finish", 0.3f);

        if (_recordingCoroutine != null)
            StopCoroutine(_recordingCoroutine);

        // ler PB antes de salvar
        // CORRIGIDO: No Free Run, usar -1 para buscar (mesma chave usada no Save)
        int lookupDistance = GameManager.Instance.IsFreeRun ? -1 : distance;
        float? previousBest = TryGetPreviousBest(userId, lookupDistance);

        // IMPORTANTE: Carregar bestMeta ANTES de salvar novo recorde
        PlayerBestMeta? prevBestMeta = previousBest.HasValue
            ? PlayerBestMetaStore.Load(userId, lookupDistance)
            : (PlayerBestMeta?)null;

        // NOVO: No Free Run, comparar distância (maior é melhor)
        // Nos desafios fixos, comparar tempo (menor é melhor)
        bool isNewRecord;
        if (GameManager.Instance.IsFreeRun)
        {
            // No Free Run, TryGetPreviousBest retorna DISTÂNCIA (armazenada no campo 'time')
            isNewRecord = !previousBest.HasValue || distance > previousBest.Value + 0.0001f;
        }
        else
        {
            // Nos desafios fixos, TryGetPreviousBest retorna TEMPO
            isNewRecord = !previousBest.HasValue || currentTime < previousBest.Value - 0.0001f;
        }

        // salva ranking + ghost (RankingManager existente)
        SaveScoreAndGhost(currentTime);

        // salva metadados se novo recorde
        if (isNewRecord)
        {
            var meta = new PlayerBestMeta
            {
                calories = Mathf.RoundToInt(_totalKcal),
                avgSpeedMs = GetFinalAverageSpeedMs(),
                distanceMeters = distance,
                timeSeconds = currentTime,  // ✅ Salvar tempo da corrida
                savedAtIso = System.DateTime.UtcNow.ToString("o")
            };
            // CORRIGIDO: No Free Run, usar -1 para salvar (mesma chave usada no Load)
            int saveDistance = GameManager.Instance.IsFreeRun ? -1 : distance;
            PlayerBestMetaStore.Save(userId, saveDistance, meta);
        }

        string key = $"victory{Random.Range(1, 3)}";
        AudioController.Instance.PlayBGM(key);

        // abre overlay ap�s curto delay
        StartCoroutine(ShowOverlayAfterDelay(previousBest, prevBestMeta, isNewRecord, currentTime, distance));
    }

    private IEnumerator ShowOverlayAfterDelay(float? previousBest, PlayerBestMeta? prevBestMeta, bool isNewRecord, float currentTime, int distance)
    {
        yield return new WaitForSeconds(cooldownDuration);

        // >>> fixa na c�mera de resultado e pausa o switcher
        cameraMover.PauseSwitching(true);
        cameraMover.SwitchToResultPosition();

        if (gameplayUIRoot) gameplayUIRoot.SetActive(false);

        // Ativa o overlay ANTES de popular
        if (resultOverlay && !resultOverlay.gameObject.activeSelf)
            resultOverlay.gameObject.SetActive(true);

        // ✅ No Free Run, usar tempo do metadata; nos desafios, usar previousBest (que já é tempo)
        float? prevTime = GameManager.Instance.IsFreeRun && prevBestMeta.HasValue
            ? prevBestMeta.Value.timeSeconds
            : previousBest;

        resultOverlay.Show(
            currentTimeSec: currentTime,
            distanceMeters: distance,
            calories: Mathf.RoundToInt(_totalKcal),
            speedMs: GetFinalAverageSpeedMs(),
            prevBestTimeSec: prevTime,  // ✅ Usa tempo correto (do metadata no Free Run)
            prevBestMeta: prevBestMeta,  // Usa o meta carregado ANTES de salvar novo
            isNewRecord: isNewRecord,
            isFreeRun: GameManager.Instance.IsFreeRun
        );

        // >>> Dispara anima��o
        if (canoeAnimator) canoeAnimator.ForceIdle(true);
        if (canoeController) canoeController.FreezeAtCurrentPosition(true);
        if (activeAnimator)
        {
            activeAnimator.ResetTrigger(winTrigger);
            activeAnimator.ResetTrigger(loseTrigger);
            activeAnimator.SetTrigger(isNewRecord ? winTrigger : loseTrigger);
        }
    }

    private float? TryGetPreviousBest(string userId, int distance)
    {
        // Buscar score direto do PlayerData (atualizado durante preload e após corridas)
        float score = GameManager.Instance?.PlayerData?.GetScore(distance) ?? 0f;
        return score > 0f ? (float?)score : null;
    }

    private IEnumerator RecordRaceProgress()
    {
        _currentRaceRecording.dataPoints.Add(new GhostDataPoint { timestamp = 0f, distance = 0f });

        float lastRecordedDistance = 0f;
        while (isRaceActive)
        {
            float currentDistance = _raceDataHub.DistanceMeters;

            if (Mathf.Abs(currentDistance - lastRecordedDistance) > 0.01f)
            {
                _currentRaceRecording.dataPoints.Add(new GhostDataPoint
                {
                    timestamp = _raceDataHub.ElapsedTimeSeconds,
                    distance = currentDistance
                });
                lastRecordedDistance = currentDistance;
            }

            yield return new WaitForSeconds(recordingInterval);
        }
    }

    private void SaveScoreAndGhost(float currentTime)
    {
        var gm = GameManager.Instance;
        string userIdAtStart = gm?.PhoneE164;
        if (string.IsNullOrEmpty(userIdAtStart))
        {
            Debug.LogWarning("[RaceController.SaveScoreAndGhost] Sem telefone normalizado no GameManager.");
            return;
        }

        bool isFreeRun = GameManager.Instance.IsFreeRun;
        int distance = isFreeRun 
            ? Mathf.RoundToInt(_raceDataHub.DistanceMeters)
            : GameManager.Instance.ChallengeDistance;

        // Debug logs desabilitados (focar em ghost)
        // Debug.Log($"[RaceController.SaveScoreAndGhost] Salvando dados da corrida:");

        if (isFreeRun)
        {
            // Free Run: salva DISTÂNCIA como score
            float previousBest = PlayerPrefs.GetFloat("Free_MaxDistance", 0f);
            bool isNewRecord = distance > previousBest;
            
            if (isNewRecord)
            {
                PlayerPrefs.SetFloat("Free_MaxDistance", distance);
                PlayerPrefs.SetFloat("Free_BestTime", currentTime);
                // Debug.Log($"[RaceController.SaveScoreAndGhost] Novo recorde Free Run: {distance}m em {currentTime:F2}s");
            }
            
            // Adicionar distância ao tracker semanal e total
            if (DistanceTracker.Instance != null)
            {
                DistanceTracker.Instance.AddDistance(distance);
            }
            
            // Salvar ghost replay localmente (apenas replay, não ranking)
            // Sanidade de sessão
            if (gm?.PhoneE164 != userIdAtStart)
            {
                Debug.LogError("[RaceController] Sessão trocou durante o salvamento (FREE RUN). Abortando.");
                return;
            }
            GhostReplayStorage.SaveGhostReplay(
                userIdAtStart,
                -1, // -1 = free run
                _currentRaceRecording
            );
            
            // Criar metadata com tempo real da corrida (para ghost linear futuro)
            // ✅ Arredondamento duplo para remover imprecisão de float
            float timeRounded = (float)System.Math.Round(Mathf.Round(currentTime * 100f) / 100f, 2);
            
            Debug.Log($"[🎭 AVATAR] RaceController.SaveScoreAndGhost(FREE RUN) → Criando metadata com avatarKey: '{GameManager.Instance.PlayerData.avatarKey}'");
            
            var metadata = new RankingMetadata(
                GameManager.Instance.PlayerData.avatarKey,
                Mathf.RoundToInt(_totalKcal),  // ✅ calorias calculadas durante a corrida
                timeRounded  // ✅ tempo arredondado (duplo)
            );
            
            Debug.Log($"[🎭 AVATAR] RaceController.SaveScoreAndGhost(FREE RUN) → Metadata criado: a='{metadata.a}', c={metadata.c}, t={metadata.t}");
            
            // PlayFab ranking: usa DISTÂNCIA para Free Run (ranking central)
            // Sanidade de sessão
            if (gm?.PhoneE164 != userIdAtStart)
            {
                Debug.LogError("[RaceController] Sessão trocou durante o envio (FREE RUN). Abortando.");
                return;
            }
            PlayFabRankingManager.Instance?.SubmitScore(
                time: distance,  // envia DISTÂNCIA (metros)
                challengeDistance: -1,  // -1 = free run
                metadata: metadata  // metadata com timeSpent para ghost linear
            );
            
            // ✅ Registrar treino no perfil (check-in, streaks, totais)
            if (PlayFabAuthManager.Instance != null)
            {
                string entityId = PlayFabAuthManager.Instance.CurrentEntityId;
                if (!string.IsNullOrEmpty(entityId))
                {
                    PlayerProfileStatsStore.RecordWorkout(
                        entityId,
                        Mathf.RoundToInt(_totalKcal),
                        currentTime,
                        Mathf.RoundToInt(distance)  // Metros percorridos (Free Run)
                    );
                }
                else
                {
                    Debug.LogWarning("[RaceController] EntityId não disponível - treino não registrado no perfil");
                }
            }
        }
        else
        {
            // Salvar ghost replay localmente (apenas replay, não ranking)
            if (gm?.PhoneE164 != userIdAtStart)
            {
                Debug.LogError("[RaceController] Sessão trocou durante o salvamento (DESAFIO). Abortando.");
                return;
            }
            GhostReplayStorage.SaveGhostReplay(
                userIdAtStart,
                gm.ChallengeDistance,
                _currentRaceRecording
            );
            
            // Criar metadata com dados da corrida
            Debug.Log($"[🎭 AVATAR] RaceController.SaveScoreAndGhost(DESAFIO {GameManager.Instance.ChallengeDistance}m) → Criando metadata com avatarKey: '{GameManager.Instance.PlayerData.avatarKey}'");
            
            var metadata = new RankingMetadata(
                GameManager.Instance.PlayerData.avatarKey,
                Mathf.RoundToInt(_totalKcal),  // ✅ calorias calculadas durante a corrida
                0f  // timeSpent não usado em desafios fixos (já temos o score)
            );
            
            Debug.Log($"[🎭 AVATAR] RaceController.SaveScoreAndGhost(DESAFIO) → Metadata criado: a='{metadata.a}', c={metadata.c}, t={metadata.t}");
            
            // PlayFab ranking: usa TEMPO para desafios fixos (ranking central)
            if (gm?.PhoneE164 != userIdAtStart)
            {
                Debug.LogError("[RaceController] Sessão trocou durante o envio (DESAFIO). Abortando.");
                return;
            }
            PlayFabRankingManager.Instance?.SubmitScore(
                time: currentTime,
                challengeDistance: gm.ChallengeDistance,
                metadata: metadata  // ✅ metadata com calorias e velocidade
            );
            
            // ✅ Registrar treino no perfil (check-in, streaks, totais)
            if (PlayFabAuthManager.Instance != null)
            {
                string entityId = PlayFabAuthManager.Instance.CurrentEntityId;
                if (!string.IsNullOrEmpty(entityId))
                {
                    PlayerProfileStatsStore.RecordWorkout(
                        entityId,
                        Mathf.RoundToInt(_totalKcal),
                        currentTime,
                        gm.ChallengeDistance  // Distância do desafio (100m, 250m ou 500m)
                    );
                }
                else
                {
                    Debug.LogWarning("[RaceController] EntityId não disponível - treino não registrado no perfil");
                }
            }
        }
    }


    // ======= Calorias / Velocidade =======
    private void AccumulateCalories()
    {
        float speed = _raceDataHub.CalculatedSpeedMs;
        if (speed <= 0f)
        {
            _lastKcalUpdateTime = Time.time;
            return;
        }

        // Pot�ncia ~ 2.8 * v^3   |   kcal/h = (W / 0.290555) + 300
        float powerW = 2.8f * speed * speed * speed;
        float kcalPerHour = (powerW / 0.290555f) + 300f;
        float kcalPerSecond = kcalPerHour / 3600f;

        float dt = Time.time - _lastKcalUpdateTime;
        if (dt > 0f) _totalKcal += kcalPerSecond * dt;

        _lastKcalUpdateTime = Time.time;
    }

    private float GetFinalAverageSpeedMs()
    {
        float t = Mathf.Max(_raceDataHub.ElapsedTimeSeconds, 0.0001f);
        return _raceDataHub.DistanceMeters / t;
    }

    private void SetupFinishLine()
    {
        if (finishEasy) finishEasy.SetActive(false);
        if (finishMedium) finishMedium.SetActive(false);
        if (finishHard) finishHard.SetActive(false);
        if (finishFreeIndicator) finishFreeIndicator.SetActive(false); // NOVO

        var challenge = GameManager.Instance.SelectedChallenge;

        switch (challenge)
        {
            case ChallengeId.Easy:
                if (finishEasy) finishEasy.SetActive(true);
                break;
            case ChallengeId.Medium:
                if (finishMedium) finishMedium.SetActive(true);
                break;
            case ChallengeId.Hard:
                if (finishHard) finishHard.SetActive(true);
                break;
            case ChallengeId.Livre:
                // NOVO: Não ativa linha física, só indicador opcional
                if (finishFreeIndicator) finishFreeIndicator.SetActive(true);
                break;
        }
    }
    
    private void SetupFreeRunUI()
    {
        bool isFreeRun = GameManager.Instance.IsFreeRun;
        
        // Mostra controles do Free Run só no modo livre
        if (freeRunControls) 
            freeRunControls.SetActive(isFreeRun);
        
        // Oculta barra de progresso no modo Livre (não tem fim fixo)
        if (progressBar)
            progressBar.gameObject.SetActive(!isFreeRun);
        
        if (isFreeRun && finishFreeRunButton)
        {
            finishFreeRunButton.onClick.RemoveAllListeners();
            finishFreeRunButton.onClick.AddListener(OnFinishFreeRunClicked);
        }
    }
    
    private void OnFinishFreeRunClicked()
    {
        if (!isRaceActive) return;
        
        // Confirmação com preview da distância atual
        string message = $"Você percorreu {_raceDataHub.DistanceMeters:F1}m em {_raceDataHub.ElapsedTimeSeconds:F1}s\n\nDeseja finalizar o treino?";
        
        // Finaliza imediatamente (botão é alternativa ao parar de remar)
        Debug.Log($"[FreeRun] Botão 'Finalizar' clicado: {_raceDataHub.DistanceMeters:F1}m em {_raceDataHub.ElapsedTimeSeconds:F1}s");
        EndRace();
    }
}