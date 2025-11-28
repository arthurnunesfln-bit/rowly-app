using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SessionUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private Button endSessionButton;
    [SerializeField] private GameObject timeoutWarningPanel;
    [SerializeField] private TextMeshProUGUI timeoutCountdownText;
    [SerializeField] private Button cancelTimeoutButton;
    
    [Header("Settings")]
    [SerializeField] private bool showEndSessionButton = true;
    [SerializeField] private bool showTimeoutWarning = true;
    
    void Start()
    {
        SetupUI();
        SubscribeToEvents();
    }
    
    void OnDestroy()
    {
        UnsubscribeFromEvents();
    }
    
    private void SetupUI()
    {
        // Botão encerrar sessão
        if (endSessionButton)
        {
            endSessionButton.onClick.AddListener(EndSession);
            endSessionButton.gameObject.SetActive(showEndSessionButton);
        }
        
        // Botão cancelar timeout
        if (cancelTimeoutButton)
        {
            cancelTimeoutButton.onClick.AddListener(CancelTimeout);
        }
        
        // Esconder warning inicialmente
        if (timeoutWarningPanel)
        {
            timeoutWarningPanel.SetActive(false);
        }
    }
    
    private void SubscribeToEvents()
    {
        SessionManager.OnTimeoutWarning += OnTimeoutWarning;
        SessionManager.OnTimeoutCanceled += OnTimeoutCanceled;
        SessionManager.OnTimeoutCountdown += OnTimeoutCountdown;
    }
    
    private void UnsubscribeFromEvents()
    {
        SessionManager.OnTimeoutWarning -= OnTimeoutWarning;
        SessionManager.OnTimeoutCanceled -= OnTimeoutCanceled;
        SessionManager.OnTimeoutCountdown -= OnTimeoutCountdown;
    }
    
    private void OnTimeoutWarning()
    {
        if (!showTimeoutWarning) return;
        
        if (timeoutWarningPanel)
        {
            timeoutWarningPanel.SetActive(true);
        }
        
        Debug.Log("[SessionUI] ⚠️ Warning de timeout mostrado na UI");
    }
    
    private void OnTimeoutCanceled()
    {
        if (timeoutWarningPanel)
        {
            timeoutWarningPanel.SetActive(false);
        }
        
        Debug.Log("[SessionUI] ✅ Warning de timeout escondido na UI");
    }
    
    private void OnTimeoutCountdown(int secondsLeft)
    {
        if (timeoutCountdownText)
        {
            timeoutCountdownText.text = secondsLeft.ToString();
        }
    }
    
    private void EndSession()
    {
        Debug.Log("[SessionUI] Botão 'Encerrar Sessão' clicado");
        SessionManager.EndSessionFromAnywhere();
    }
    
    private void CancelTimeout()
    {
        Debug.Log("[SessionUI] Botão 'Cancelar Timeout' clicado");
        if (SessionManager.Instance != null)
        {
            SessionManager.Instance.CancelTimeout();
        }
    }
}
