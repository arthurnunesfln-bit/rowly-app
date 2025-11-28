using TMPro;
using UnityEngine;

/// <summary>
/// Exibe mensagem de boas-vindas personalizada com o primeiro nome do jogador.
/// Exemplo: "OLÁ GIZELLE! TREINE TODA SEMANA PARA VER SEU PROGRESSO."
/// </summary>
[RequireComponent(typeof(TMP_Text))]
public class WelcomeMessage : MonoBehaviour
{
    [Header("Settings")]
    [TextArea(2, 4)]
    [SerializeField] private string messageTemplate = "OLÁ {0}! TREINE TODA SEMANA PARA VER SEU PROGRESSO.";
    [SerializeField] private string fallbackName = "ATLETA";
    [SerializeField] private bool useUpperCase = true;
    [SerializeField] private bool autoRefreshOnEnable = true;
    
    private TMP_Text messageText;
    
    void Awake()
    {
        messageText = GetComponent<TMP_Text>();
        
        if (messageText == null)
        {
            Debug.LogError("[WelcomeMessage] Componente TMP_Text não encontrado!");
        }
    }
    
    void OnEnable()
    {
        if (autoRefreshOnEnable)
        {
            RefreshMessage();
        }
    }
    
    /// <summary>
    /// Atualiza a mensagem com o nome atual do jogador.
    /// </summary>
    public void RefreshMessage()
    {
        if (messageText == null)
        {
            Debug.LogError("[WelcomeMessage] messageText é null!");
            return;
        }
        
        string firstName = GetFirstName();
        string formattedName = useUpperCase ? firstName.ToUpper() : firstName;
        messageText.SetText(string.Format(messageTemplate, formattedName));
        
        Debug.Log($"[WelcomeMessage] Mensagem atualizada: {messageText.text}");
    }
    
    /// <summary>
    /// Obtém o primeiro nome do jogador a partir do GameManager.
    /// </summary>
    private string GetFirstName()
    {
        // Obter DisplayName do GameManager
        var displayName = GameManager.Instance?.DisplayName;
        
        if (string.IsNullOrEmpty(displayName) || displayName == "Jogador")
        {
            Debug.LogWarning($"[WelcomeMessage] DisplayName inválido ('{displayName}'), usando fallback: {fallbackName}");
            return fallbackName;
        }
        
        // Extrair primeiro nome (antes do primeiro espaço)
        string[] nameParts = displayName.Trim().Split(' ');
        string firstName = nameParts[0];
        
        Debug.Log($"[WelcomeMessage] DisplayName: '{displayName}' → Primeiro nome: '{firstName}'");
        
        return firstName;
    }
}




