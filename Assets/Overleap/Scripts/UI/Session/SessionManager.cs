using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class SessionManager : MonoBehaviour
{
    private static SessionManager _instance;
    public static SessionManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<SessionManager>();
            }
            return _instance;
        }
    }
    
    // UI References serão gerenciadas por SessionUI em cada cena
    
    [Header("Timeout Settings")]
    [SerializeField] private float timeoutDuration = 300f; // 5 minutos
    [SerializeField] private float warningDuration = 30f; // 30 segundos de aviso
    [SerializeField] private bool enableTimeout = true;
    
    [Header("Allowed Scenes for Timeout")]
    [SerializeField] private string[] allowedScenes = {
        "3.AvatarSelectionScene",
        "4.1.ChallengeSelectionScene",
        "4.Home",
        "4.2.FreeRow",
        "6.RankingScene"
        // TutorialScene pode ser adicionado quando existir
    };
    
    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = true;
    
    private float lastActivityTime;
    private bool isWarningActive = false;
    private Coroutine timeoutCoroutine;
    private bool isSessionActive = false;
    
    // Eventos para UI
    public static System.Action OnTimeoutWarning;
    public static System.Action OnTimeoutCanceled;
    public static System.Action<int> OnTimeoutCountdown; // segundos restantes
    
    void Awake()
    {
        // Singleton pattern
        if (_instance == null)
        {
            _instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeGlobalSession();
        }
        else if (_instance != this)
        {
            Destroy(gameObject);
            return;
        }
    }
    
    void Start()
    {
        if (_instance == this)
        {
            CheckSessionState();
            // Reiniciar timeout se mudou de cena
            if (isSessionActive)
            {
                StartTimeoutMonitoring();
            }
        }
    }
    
    void Update()
    {
        // Só monitorar se sessão estiver ativa E cena permitir timeout
        if (!isSessionActive || !IsCurrentSceneAllowedForTimeout()) return;
        
        // Detectar atividade do usuário
        if (Input.anyKeyDown || Input.GetMouseButtonDown(0) || Input.touchCount > 0)
        {
            ResetActivityTimer();
        }
    }
    
    private void InitializeGlobalSession()
    {
        // Registrar eventos do GameManager
        GameManager.OnPlayerDataUpdated += OnPlayerDataChanged;
        
        if (showDebugLogs)
            Debug.Log("[SessionManager] Global Session Manager inicializado");
    }
    
    private void CheckSessionState()
    {
        // Verificar se há usuário logado
        if (GameManager.Instance?.PlayerData != null)
        {
            StartSession();
        }
        else
        {
            StopSession();
        }
    }
    
    private void OnPlayerDataChanged(PlayerData playerData)
    {
        if (playerData != null)
        {
            StartSession();
        }
        else
        {
            StopSession();
        }
    }
    
    public void StartSession()
    {
        if (isSessionActive) return;
        
        isSessionActive = true;
        lastActivityTime = Time.time;
        
        if (showDebugLogs)
            Debug.Log($"[SessionManager] 🚀 Sessão iniciada. Timeout em {timeoutDuration}s");
        
        StartTimeoutMonitoring();
    }
    
    public void StopSession()
    {
        if (!isSessionActive) return;
        
        isSessionActive = false;
        
        // Parar timeout monitoring
        if (timeoutCoroutine != null)
        {
            StopCoroutine(timeoutCoroutine);
            timeoutCoroutine = null;
        }
        
        HideTimeoutWarning();
        
        if (showDebugLogs)
            Debug.Log("[SessionManager] 🛑 Sessão encerrada");
    }
    
    // SetupUI removido - será gerenciado por SessionUI em cada cena
    
    private void StartTimeoutMonitoring()
    {
        if (!enableTimeout) return;
        
        // Só iniciar timeout se cena permitir
        if (!IsCurrentSceneAllowedForTimeout())
        {
            if (showDebugLogs)
                Debug.Log($"[SessionManager] ⏸️ Timeout pausado - cena '{GetCurrentSceneName()}' não permite timeout");
            return;
        }
        
        if (timeoutCoroutine != null)
            StopCoroutine(timeoutCoroutine);
            
        timeoutCoroutine = StartCoroutine(TimeoutMonitoring());
    }
    
    private System.Collections.IEnumerator TimeoutMonitoring()
    {
        while (true)
        {
            float timeSinceActivity = Time.time - lastActivityTime;
            float timeUntilTimeout = timeoutDuration - timeSinceActivity;
            
            // Mostrar warning quando restam 30s
            if (timeUntilTimeout <= warningDuration && !isWarningActive)
            {
                ShowTimeoutWarning();
            }
            
            // Disparar evento de countdown se warning ativo
            if (isWarningActive)
            {
                OnTimeoutCountdown?.Invoke(Mathf.CeilToInt(timeUntilTimeout));
            }
            
            // Timeout completo
            if (timeSinceActivity >= timeoutDuration)
            {
                if (showDebugLogs)
                    Debug.Log("[SessionManager] ⏰ Timeout de inatividade atingido!");
                
                EndSession();
                yield break;
            }
            
            // Contador será atualizado via eventos
            
            yield return new WaitForSeconds(1f);
        }
    }
    
    private void ResetActivityTimer()
    {
        lastActivityTime = Time.time;
        
        // Esconder warning se estava ativo
        if (isWarningActive)
        {
            HideTimeoutWarning();
        }
        
        if (showDebugLogs)
            Debug.Log("[SessionManager] 🔄 Atividade detectada - timer resetado");
    }
    
    private void ShowTimeoutWarning()
    {
        isWarningActive = true;
        OnTimeoutWarning?.Invoke();
        
        if (showDebugLogs)
            Debug.Log("[SessionManager] ⚠️ Warning de timeout ativado");
    }
    
    private void HideTimeoutWarning()
    {
        isWarningActive = false;
        OnTimeoutCanceled?.Invoke();
        
        if (showDebugLogs)
            Debug.Log("[SessionManager] ✅ Warning de timeout cancelado");
    }
    
    public void CancelTimeout()
    {
        ResetActivityTimer();
        StartTimeoutMonitoring(); // Reiniciar monitoramento
    }
    
    public void EndSession()
    {
        if (showDebugLogs)
            Debug.Log("[SessionManager] 🚪 Encerrando sessão...");
        
        // Parar sessão
        StopSession();
        
        // Limpar sessão atual
        if (GameManager.Instance != null)
        {
            GameManager.Instance.ClearCurrentSession();
        }
        
        // Logout do PlayFab
        if (PlayFabRankingManager.Instance != null)
        {
            PlayFabRankingManager.Instance.Logout();
        }
        
        // Voltar para tela de login
        SceneManager.LoadScene("2.LoginScene");
    }
    
    // Método público para botões de outras cenas
    public static void EndSessionFromAnywhere()
    {
        if (Instance != null)
        {
            Instance.EndSession();
        }
    }
    
    // Verificar se cena atual permite timeout
    private bool IsCurrentSceneAllowedForTimeout()
    {
        string currentScene = GetCurrentSceneName();
        
        foreach (string allowedScene in allowedScenes)
        {
            if (currentScene == allowedScene)
            {
                return true;
            }
        }
        
        return false;
    }
    
    // Obter nome da cena atual
    private string GetCurrentSceneName()
    {
        return UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
    }
    
    // Método público para verificar se timeout está ativo
    public bool IsTimeoutActive()
    {
        return isSessionActive && IsCurrentSceneAllowedForTimeout() && timeoutCoroutine != null;
    }
    
    void OnDestroy()
    {
        // Cleanup
        if (timeoutCoroutine != null)
        {
            StopCoroutine(timeoutCoroutine);
        }
            
        // Unregister events
        GameManager.OnPlayerDataUpdated -= OnPlayerDataChanged;
    }
}
