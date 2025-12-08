using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Gerencia o fluxo de login simplificado:
/// - Cena 1 (Telefone + QR): Verifica se conta existe, se nova vai para cena de cadastro, se existente faz login direto
/// - Cena 2 (Telefone + Nome): Telefone preenchido (ineditável), faz cadastro completo
/// </summary>
public class ButtonConfirmLogin : MonoBehaviour
{
    [Header("Destino")]
    [SerializeField] private string registrationScene;     // Cena de cadastro (telefone + nome) para conta nova
    [SerializeField] private string sceneToOpen;            // Cena para NOVO login (avatar selection)
    [SerializeField] private string existingUserScene;      // Cena para login existente (home)

    [Header("Entradas")]
    [SerializeField] private TMP_InputField nameInput;      // Apenas na cena de cadastro
    [SerializeField] private NameValidatorTMP nameValidator;
    [SerializeField] private TMP_InputField phoneInput;    // Na cena de login: editável | Na cena de cadastro: ineditável
    [SerializeField] private PhoneMaskTMP phoneValidator;

    [Header("Botão")]
    [SerializeField] private Button button;
    [SerializeField] private Image buttonImage;
    [SerializeField] private Sprite spriteActive;
    [SerializeField] private Sprite spriteInactive;

    // Telefone temporário para passar entre cenas (usado quando vai para cena de cadastro)
    private static string pendingPhoneE164 = null;

    // Key para salvar último telefone (usado no auto-login do Companion)
    private const string LAST_PHONE_KEY = "companion_last_phone";

    void Awake()
    {
        if (nameInput) nameInput.onValueChanged.AddListener(_ => UpdateState());
        if (phoneInput) phoneInput.onValueChanged.AddListener(_ => UpdateState());
        UpdateState();
    }
    
    void Start()
    {
        // Verificar se estamos na cena de cadastro (tem nameInput)
        bool isRegistrationScene = nameInput != null;
        
        if (isRegistrationScene && !string.IsNullOrEmpty(pendingPhoneE164) && phoneInput != null)
        {
            // Estamos na cena de cadastro E há telefone pendente: preencher e tornar ineditável
            // Extrair apenas os dígitos do telefone E.164 (remover +55)
            string digits = System.Text.RegularExpressions.Regex.Replace(pendingPhoneE164, @"\D", "");
            if (digits.StartsWith("55") && digits.Length > 11)
            {
                digits = digits.Substring(2); // Remover código do país
            }
            
            // Preencher telefone com apenas dígitos (PhoneMaskTMP vai formatar)
            phoneInput.text = digits;
            phoneInput.interactable = false; // Tornar ineditável na cena de cadastro
            
            // Atualizar validação do telefone
            if (phoneValidator != null)
            {
                // Forçar atualização do validator
                phoneInput.onValueChanged?.Invoke(digits);
            }
        }
        else
        {
            // Estamos na cena de login OU não há telefone pendente
            // Limpar telefone pendente se voltamos para a cena de login
            if (!isRegistrationScene)
            {
                pendingPhoneE164 = null;
            }
            
            // Limpar formulário ao iniciar (para multi-usuário)
            ClearLoginForm();
        }
    }

    void OnDestroy()
    {
        if (nameInput) nameInput.onValueChanged.RemoveAllListeners();
        if (phoneInput) phoneInput.onValueChanged.RemoveAllListeners();
    }

    public void Execute()
    {
        if (!IsFormValid()) return;

        // Se estamos na cena de cadastro (tem nameInput e telefone está ineditável)
        bool isRegistrationScene = nameInput != null && phoneInput != null && !phoneInput.interactable;
        
        if (isRegistrationScene)
        {
            // Cena de cadastro: fazer login completo com telefone + nome
            ExecuteRegistration();
        }
        else
        {
            // Cena de login: verificar se conta existe
            ExecutePhoneCheck();
        }
    }
    
    /// <summary>
    /// Executa na cena de login: verifica se conta existe e navega apropriadamente
    /// </summary>
    private void ExecutePhoneCheck()
    {
        string phoneE164 = phoneValidator ? phoneValidator.NormalizedE164 : null;
        if (string.IsNullOrEmpty(phoneE164)) return;
        
        StartCoroutine(CheckPhoneAndProceed(phoneE164));
    }
    
    /// <summary>
    /// Executa na cena de cadastro: faz login completo com telefone + nome
    /// </summary>
    private void ExecuteRegistration()
    {
        string displayName = nameValidator ? nameValidator.NormalizedName : (nameInput?.text ?? "").Trim();
        string phoneE164 = pendingPhoneE164 ?? (phoneValidator ? phoneValidator.NormalizedE164 : null);

        if (string.IsNullOrEmpty(phoneE164))
        {
            Debug.LogError("[LoginButton] Telefone não encontrado na cena de cadastro");
            return;
        }

        // Limpar telefone pendente
        pendingPhoneE164 = null;

        // ✅ IMPORTANTE: Marcar que o acesso é do login (nova conta) ANTES de fazer login
        // Isso garante que o botão "next" apareça na cena de avatar
        GameManager.Instance.avatarFromProfile = false;

        // Fazer login completo
        GameManager.Instance.LoginOrCreate(
            rawPhoneOrE164: phoneE164,
            displayName: displayName,
            characterId: null
        );

        // Salvar telefone para auto-login do Companion
        PlayerPrefs.SetString(LAST_PHONE_KEY, phoneE164);
        PlayerPrefs.Save();

        // Aguardar login do PlayFab antes de trocar de cena
        StartCoroutine(WaitForPlayFabAndLoadScene());
    }
    
    /// <summary>
    /// Aguarda o login e sincronização do PlayFab (máximo 5 segundos) antes de trocar de cena
    /// </summary>
    private System.Collections.IEnumerator WaitForPlayFabAndLoadScene()
    {
        Debug.Log("[LoginButton] Aguardando login e sincronização do PlayFab...");
        
        // Desabilitar botão para evitar cliques múltiplos
        if (button) button.interactable = false;
        
        // Aguardar PlayFab Auth + Sincronização (se disponível)
        if (PlayFabAuthManager.Instance != null)
        {
            bool loginAndSyncSuccess = false;
            yield return PlayFabAuthManager.Instance.WaitForLoginAndSyncWithTimeout(
                timeoutSeconds: 5f,
                onComplete: (success) => loginAndSyncSuccess = success
            );
            
            if (loginAndSyncSuccess)
            {
                Debug.Log("[LoginButton] PlayFab conectado e sincronizado! Trocando de cena...");
            }
            else
            {
                Debug.LogWarning("[LoginButton] PlayFab não conectou/sincronizou a tempo. Continuando sem conexão...");
            }
        }
        
        // Decidir cena baseado em isNewOnPlayFab
        string sceneName = DetermineTargetScene();
        
        // ✅ GARANTIR que avatarFromProfile está false ANTES de carregar a cena de avatar
        // Isso é crítico para que o botão "next" apareça corretamente
        if (sceneName.Contains("Avatar") || sceneName == "3.AvatarSelectionScene")
        {
            GameManager.Instance.avatarFromProfile = false;
            Debug.Log($"[LoginButton] ✅ Flag avatarFromProfile definida como FALSE antes de carregar cena de avatar");
        }
        
        // Trocar de cena
        Debug.Log($"[LoginButton] Carregando cena: {sceneName} | avatarFromProfile: {GameManager.Instance.avatarFromProfile}");
        SceneManager.LoadScene(sceneName);
    }

    void UpdateState()
    {
        bool valid = IsFormValid();

        if (button) button.interactable = valid;
        if (buttonImage)
            buttonImage.sprite = valid && spriteActive ? spriteActive : spriteInactive;
    }

    bool IsFormValid()
    {
        bool phoneOk = phoneValidator && phoneValidator.IsValid;
        bool hasScene = !string.IsNullOrEmpty(sceneToOpen) || !string.IsNullOrEmpty(existingUserScene) || !string.IsNullOrEmpty(registrationScene);
        
        // Se estamos na cena de cadastro, precisa de telefone E nome
        bool isRegistrationScene = nameInput != null && phoneInput != null && !phoneInput.interactable;
        
        if (isRegistrationScene)
        {
            bool nameOk = nameValidator && nameValidator.IsValid(out _);
            return nameOk && phoneOk && hasScene;
        }
        
        // Na cena de login, só precisa do telefone
        return phoneOk && hasScene;
    }
    
    // Limpar formulário (para multi-usuário na academia)
    public void ClearLoginForm()
    {
        Debug.Log("[LoginForm] Limpando formulário...");
        
        // Limpar campos de entrada
        if (nameInput) nameInput.text = "";
        if (phoneInput)
        {
            phoneInput.text = "";
            phoneInput.interactable = true; // Garantir que está editável na cena de login
        }
        
        // Limpar telefone pendente
        pendingPhoneE164 = null;
        
        // Atualizar estado do botão
        UpdateState();
        
        Debug.Log("[LoginForm] Formulário limpo - pronto para próximo usuário");
    }
    
    /// <summary>
    /// Verifica telefone e prossegue: se conta nova, vai para cena de cadastro; se existente, faz login direto
    /// </summary>
    private System.Collections.IEnumerator CheckPhoneAndProceed(string phoneE164)
    {
        if (string.IsNullOrEmpty(phoneE164))
        {
            Debug.LogError("[LoginButton] Telefone não definido para verificação");
            yield break;
        }
        
        Debug.Log($"[LoginButton] Verificando se conta existe para: {phoneE164}");
        
        // Desabilitar botão durante verificação
        if (button) button.interactable = false;
        
        bool accountExists = false;
        bool checkComplete = false;
        
        // Verificar no PlayFab primeiro (fonte confiável)
        if (PlayFabAuthManager.Instance != null)
        {
            PlayFabAuthManager.Instance.CheckAccountExists(phoneE164, (exists) =>
            {
                accountExists = exists;
                checkComplete = true;
                Debug.Log($"[LoginButton] Verificação concluída: conta {(exists ? "existe" : "não existe")}");
            });
            
            // Aguardar verificação (timeout de 5 segundos)
            float timeout = 5f;
            float elapsed = 0f;
            while (!checkComplete && elapsed < timeout)
            {
                yield return null;
                elapsed += Time.deltaTime;
            }
            
            if (!checkComplete)
            {
                Debug.LogWarning("[LoginButton] Timeout na verificação de conta - assumindo conta nova");
                accountExists = false;
            }
        }
        else
        {
            // Fallback: verificar PlayerPrefs se PlayFab não disponível
            string key = "playerdata_" + phoneE164;
            accountExists = PlayerPrefs.HasKey(key);
            Debug.Log($"[LoginButton] PlayFab não disponível, usando PlayerPrefs: conta {(accountExists ? "existe" : "não existe")}");
        }
        
        // Reabilitar botão
        if (button) button.interactable = true;
        
        if (accountExists)
        {
            // Conta existente: fazer login completo e ir para home
            Debug.Log("[LoginButton] Conta existente - fazendo login direto...");
            
            // Criar/carregar PlayerData local (PlayFab vai sincronizar)
            GameManager.Instance.LoginOrCreate(
                rawPhoneOrE164: phoneE164,
                displayName: null, // Não precisa de nome para conta existente, PlayFab vai fornecer
                characterId: null
            );

            // Salvar telefone para auto-login do Companion
            PlayerPrefs.SetString(LAST_PHONE_KEY, phoneE164);
            PlayerPrefs.Save();
            
            // Fazer login no PlayFab e sincronizar dados
            if (PlayFabAuthManager.Instance != null)
            {
                PlayFabAuthManager.Instance.LoginPlayer();
            }
            
            // Aguardar login e sincronização do PlayFab
            yield return StartCoroutine(WaitForPlayFabAndLoadScene());
        }
        else
        {
            // Conta nova: salvar telefone e ir para cena de cadastro
            Debug.Log("[LoginButton] Conta nova - indo para cena de cadastro...");
            pendingPhoneE164 = phoneE164;
            
            // Carregar cena de cadastro
            string targetScene = !string.IsNullOrEmpty(registrationScene) ? registrationScene : sceneToOpen;
            Debug.Log($"[LoginButton] Carregando cena de cadastro: {targetScene}");
            SceneManager.LoadScene(targetScene);
        }
    }
    
    /// <summary>
    /// Determina qual cena carregar baseado em isNewOnPlayFab
    /// </summary>
    private string DetermineTargetScene()
    {
        // Verificar se não é novo no PlayFab (conta já existe)
        bool isExistingPlayFabUser = PlayFabAuthManager.Instance != null 
            && !PlayFabAuthManager.Instance.IsNewOnPlayFab;
        
        if (isExistingPlayFabUser)
        {
            // Jogador já existe no PlayFab - ir direto para Home
            string target = !string.IsNullOrEmpty(existingUserScene) ? existingUserScene : sceneToOpen;
            Debug.Log($"[LoginButton] Jogador existente no PlayFab - indo para: {target}");
            return target;
        }
        
        // Jogador novo no PlayFab - ir para seleção de avatar
        // ✅ Garantir que avatarFromProfile está false (já deve estar, mas garantimos aqui também)
        GameManager.Instance.avatarFromProfile = false;
        Debug.Log($"[LoginButton] Jogador novo no PlayFab - indo para: {sceneToOpen} | avatarFromProfile: {GameManager.Instance.avatarFromProfile}");
        return sceneToOpen;
    }
}
