using UnityEngine;
using UnityEngine.UI;

public class ButtonEndSession : MonoBehaviour
{
    [Header("Button Configuration")]
    [SerializeField] private bool showConfirmationDialog = true;
    [SerializeField] private string confirmationMessage = "Deseja realmente encerrar a sessão?";
    [SerializeField] private string confirmationTitle = "Encerrar Sessão";
    
    private Button button;
    
    void Awake()
    {
        button = GetComponent<Button>();
        if (button != null)
        {
            button.onClick.AddListener(OnButtonClicked);
        }
    }
    
    void OnDestroy()
    {
        if (button != null)
        {
            button.onClick.RemoveAllListeners();
        }
    }
    
    private void OnButtonClicked()
    {
        if (showConfirmationDialog)
        {
            // TODO: Implementar dialog de confirmação se necessário
            // Por enquanto, encerra diretamente
            Debug.Log($"[ButtonEndSession] Confirmação: {confirmationMessage}");
        }
        
        EndSession();
    }
    
    public void EndSession()
    {
        Debug.Log("[ButtonEndSession] Encerrando sessão...");
        SessionManager.EndSessionFromAnywhere();
    }
}
