using UnityEngine;
using PlayFab;
using PlayFab.ClientModels;
using System.Collections.Generic;
using System;

/// <summary>
/// Gerencia autenticação e sessão do PlayFab.
/// Separado do RankingManager para seguir o princípio de responsabilidade única.
/// </summary>
[DefaultExecutionOrder(-1)] // Inicializa antes de outros managers
public class PlayFabAuthManager : MonoBehaviour
{
    [Header("Academy Configuration")]
    [SerializeField] private AcademyConfig academyConfig;
    [SerializeField] private string fallbackTitleId = ""; // Configure seu Title ID aqui
    
    [Header("Connection Settings")]
    [SerializeField] private bool autoLoginOnStart = true;
    [SerializeField] private int maxRetryAttempts = 3;
    [SerializeField] private float retryDelay = 2f;
    
    [Header("Status (Read Only)")]
    [SerializeField] private bool isLoggedIn = false;
    [SerializeField] private string currentPlayerId = "";
    [SerializeField] private string currentPlayerName = "";
    [SerializeField] private int currentRetryAttempt = 0;
    [SerializeField] private bool isNewOnPlayFab = true;

    [Header("Integration")]
    [SerializeField] private bool useGameManagerDisplayName = true;
    
    // Flag para controlar inicialização única
    private bool hasInitialized = false;
    
    // EntityToken para Progression API (leaderboards modernos)
    private EntityTokenResponse entityToken;
    
    private static PlayFabAuthManager _instance;
    public static PlayFabAuthManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<PlayFabAuthManager>();
            }
            return _instance;
        }
    }
    
    // ===== Propriedades Públicas =====
    public bool IsLoggedIn => isLoggedIn;
    public string CurrentPlayerId => currentPlayerId;
    public string CurrentPlayerName => currentPlayerName;
    public AcademyConfig CurrentAcademy => academyConfig;
    public bool IsLoginInProgress { get; private set; } = false;
    public bool IsNewOnPlayFab => isNewOnPlayFab;
    public EntityTokenResponse EntityToken => entityToken;
    public string CurrentEntityId => entityToken?.Entity?.Id;  // Helper para Progression API
    
    // ===== Eventos =====
    public event Action<bool> OnLoginComplete;
    public event Action OnLogout;
    public event Action<string> OnDisplayNameChanged;
    
    void Awake()
    {
        if (_instance == null)
        {
            _instance = this;
            DontDestroyOnLoad(gameObject);
            LoadAcademyConfig();
        }
        else if (_instance != this)
        {
            Destroy(gameObject);
        }
    }
    
    void Start()
    {
        // Garantir que só inicializa uma vez
        if (!hasInitialized)
        {
            hasInitialized = true;
            Debug.Log("[PlayFabAuth] Inicializado. Aguardando telefone do GameManager...");
            ConfigurePlayFab();
            
            // Auto-login apenas se configurado E já tem telefone
            if (autoLoginOnStart && GameManager.Instance != null && !string.IsNullOrEmpty(GameManager.Instance.PhoneE164))
            {
                Debug.Log("[PlayFabAuth] Telefone já disponível, fazendo login...");
                LoginPlayer();
            }
        }
        else if (hasInitialized)
        {
            Debug.Log("[PlayFabAuth] Já foi inicializado anteriormente. Pulando Start().");
        }

        GameManager.OnPlayerDataUpdated += OnPlayerDataUpdated;
    }
    
    void OnDestroy()
    {
        GameManager.OnPlayerDataUpdated -= OnPlayerDataUpdated;
    }
    
    // ===== Configuração =====
    
    private void LoadAcademyConfig()
    {
        if (academyConfig == null)
        {
            academyConfig = Resources.Load<AcademyConfig>("Data/AcademyConfig");
            
            if (academyConfig == null)
            {
                Debug.LogWarning("AcademyConfig não encontrado. Configure manualmente no Inspector do PlayFabAuthManager.");
                CreateDefaultConfig();
            }
        }
    }
    
    private void CreateDefaultConfig()
    {
        academyConfig = ScriptableObject.CreateInstance<AcademyConfig>();
        academyConfig.academyId = "DEFAULT";
        academyConfig.academyName = "Academia Padrão";
        academyConfig.useGlobalTitleId = true;
    }
    
    private void ConfigurePlayFab()
    {
        string titleToUse = "";
        
        if (academyConfig != null)
        {
            titleToUse = academyConfig.useGlobalTitleId ? fallbackTitleId : academyConfig.titleId;
        }
        else
        {
            titleToUse = fallbackTitleId;
        }
        
        if (!string.IsNullOrEmpty(titleToUse))
        {
            PlayFabSettings.staticSettings.TitleId = titleToUse;
            Debug.Log($"[PlayFabAuth] PlayFab configurado para academia: {academyConfig?.academyName ?? "Default"}");
        }
        else
        {
            Debug.LogError("[PlayFabAuth] Title ID não configurado! Configure no fallbackTitleId.");
        }
    }
    
    // ===== Login/Logout =====
    
    /// <summary>
    /// Verifica se uma conta existe no PlayFab para o telefone fornecido.
    /// Tenta fazer login no PlayFab primeiro. Se falhar por conexão, usa PlayerPrefs como fallback.
    /// </summary>
    /// <param name="phoneE164">Telefone no formato E.164 (ex: +5511999999999)</param>
    /// <param name="onComplete">Callback com resultado: true = conta existe, false = conta não existe ou offline</param>
    public void CheckAccountExists(string phoneE164, System.Action<bool> onComplete)
    {
        if (string.IsNullOrEmpty(phoneE164))
        {
            Debug.LogWarning("[PlayFabAuth] Telefone vazio para verificação de conta");
            onComplete?.Invoke(false);
            return;
        }
        
        // Normalizar telefone
        string normalizedPhone = Identity.NormalizePhoneToE164(phoneE164);
        var academy = academyConfig?.academyId ?? "DEFAULT";
        string customId = $"{academy}:{normalizedPhone}";
        
        Debug.Log($"[PlayFabAuth] Verificando se conta existe para: {customId}");
        
        // Tentar login no PlayFab com CreateAccount = false
        var request = new LoginWithCustomIDRequest 
        { 
            CustomId = customId, 
            CreateAccount = false, // Não criar conta, apenas verificar se existe
            InfoRequestParameters = new GetPlayerCombinedInfoRequestParams
            {
                GetPlayerProfile = true
            }
        };
        
        PlayFabClientAPI.LoginWithCustomID(
            request,
            (result) =>
            {
                // Login bem-sucedido = conta existe
                Debug.Log($"[PlayFabAuth] Conta existe no PlayFab para {customId}");
                bool accountExists = !result.NewlyCreated;
                
                // Fazer logout imediato para não interferir com o estado
                try { PlayFabClientAPI.ForgetAllCredentials(); } catch {}
                isLoggedIn = false;
                currentPlayerId = "";
                IsLoginInProgress = false;
                
                onComplete?.Invoke(accountExists);
            },
            (error) =>
            {
                Debug.Log($"[PlayFabAuth] Erro ao verificar conta: {error.ErrorMessage} (Code: {error.Error})");
                
                // Se erro for AccountNotFound, conta não existe
                if (error.Error == PlayFabErrorCode.AccountNotFound)
                {
                    Debug.Log($"[PlayFabAuth] Conta não encontrada no PlayFab para {customId}");
                    onComplete?.Invoke(false);
                    return;
                }
                
                // Se erro for de conexão, tentar fallback para PlayerPrefs
                if (error.Error == PlayFabErrorCode.ConnectionError || 
                    error.Error == PlayFabErrorCode.ServiceUnavailable)
                {
                    Debug.LogWarning($"[PlayFabAuth] PlayFab offline, usando PlayerPrefs como fallback");
                    
                    // Fallback: verificar PlayerPrefs local
                    string key = "playerdata_" + normalizedPhone;
                    bool existsLocally = PlayerPrefs.HasKey(key);
                    
                    Debug.Log($"[PlayFabAuth] Verificação local: conta {(existsLocally ? "existe" : "não existe")} em PlayerPrefs");
                    onComplete?.Invoke(existsLocally);
                    return;
                }
                
                // Outros erros: assumir que conta não existe
                Debug.LogWarning($"[PlayFabAuth] Erro desconhecido, assumindo que conta não existe");
                onComplete?.Invoke(false);
            }
        );
    }
    
    public void LoginPlayer()
    {
        if (isLoggedIn) return;
        
        IsLoginInProgress = true;
        
        // Preferir o telefone (E.164) como CustomId para identificar o jogador
        string customId = null;
        if (GameManager.Instance != null && !string.IsNullOrEmpty(GameManager.Instance.PhoneE164))
        {
            // Opcional: namespace por academia para evitar colisão entre títulos
            var academy = academyConfig?.academyId ?? "DEFAULT";
            customId = $"{academy}:{GameManager.Instance.PhoneE164}";
        }
        else
        {
            // Fallback: device id (mantém compatibilidade)
            customId = SystemInfo.deviceUniqueIdentifier;
        }
        
        var request = new LoginWithCustomIDRequest 
        { 
            CustomId = customId, 
            CreateAccount = true,
            InfoRequestParameters = new GetPlayerCombinedInfoRequestParams
            {
                GetPlayerProfile = true
            }
        };
        
        Debug.Log("[PlayFabAuth] Conectando ao PlayFab...");
        Debug.Log($"[PlayFabAuth] Title ID: {PlayFabSettings.TitleId}");
        Debug.Log($"[PlayFabAuth] CustomID: {customId}");

        PlayFabClientAPI.LoginWithCustomID(request, OnLoginSuccess, OnLoginFailure);
    }
    
    /// <summary>
    /// Aguarda o login do PlayFab com timeout.
    /// Retorna true se logou com sucesso, false se deu timeout ou falhou.
    /// </summary>
    public System.Collections.IEnumerator WaitForLoginWithTimeout(float timeoutSeconds = 3f, System.Action<bool> onComplete = null)
    {
        Debug.Log($"[PlayFabAuth] Aguardando login (timeout: {timeoutSeconds}s)...");
        
        float elapsedTime = 0f;
        
        // Se já está logado, retorna imediatamente
        if (isLoggedIn)
        {
            Debug.Log("[PlayFabAuth] Já está logado!");
            onComplete?.Invoke(true);
            yield break;
        }
        
        // Se não está tentando logar, inicia o login
        if (!IsLoginInProgress)
        {
            LoginPlayer();
        }
        
        // Aguarda até logar ou dar timeout
        while (elapsedTime < timeoutSeconds && !isLoggedIn && IsLoginInProgress)
        {
            yield return null;
            elapsedTime += Time.deltaTime;
        }
        
        bool success = isLoggedIn;
        
        if (success)
        {
            Debug.Log($"[PlayFabAuth] Login concluído em {elapsedTime:F2}s");
        }
        else if (elapsedTime >= timeoutSeconds)
        {
            Debug.LogWarning($"[PlayFabAuth] Timeout após {timeoutSeconds}s - continuando sem conexão");
        }
        else
        {
            Debug.LogWarning("[PlayFabAuth] Login falhou - continuando sem conexão");
        }
        
        onComplete?.Invoke(success);
    }
    
    /// <summary>
    /// Aguarda login + sincronização do PlayFab com timeout.
    /// Retorna true se logou e sincronizou com sucesso, false se deu timeout ou falhou.
    /// </summary>
    public System.Collections.IEnumerator WaitForLoginAndSyncWithTimeout(float timeoutSeconds = 5f, System.Action<bool> onComplete = null)
    {
        Debug.Log($"[PlayFabAuth] Aguardando login + sincronização (timeout: {timeoutSeconds}s)...");
        
        float elapsedTime = 0f;
        bool loginSuccess = false;
        bool syncComplete = false;
        
        // Aguardar login primeiro
        yield return WaitForLoginWithTimeout(timeoutSeconds, (success) => loginSuccess = success);
        
        if (!loginSuccess)
        {
            Debug.LogWarning("[PlayFabAuth] Login falhou - não é possível sincronizar");
            onComplete?.Invoke(false);
            yield break;
        }
        
        // ✅ Aguardar sincronização real usando callback
        // (assumindo que se chegou até aqui, a conta existe no PlayFab)
        float syncTimeout = 2f;
        float syncElapsed = 0f;
        
        Debug.Log("[PlayFabAuth] Aguardando sincronização de dados...");
        
        // ✅ Chamar sincronização com callback
        SyncFromPlayFabToLocal(() => {
            syncComplete = true;
            Debug.Log("[PlayFabAuth] Callback de sincronização recebido");
        });
        
        // ✅ Aguardar callback real em vez de timeout fixo
        while (syncElapsed < syncTimeout && !syncComplete)
        {
            yield return null;
            syncElapsed += Time.deltaTime;
        }
        
        if (syncComplete)
        {
            Debug.Log($"[PlayFabAuth] Sincronização concluída em {syncElapsed:F2}s");
        }
        else
        {
            Debug.LogWarning("[PlayFabAuth] Timeout na sincronização - continuando sem sincronização completa");
        }
        
        onComplete?.Invoke(loginSuccess && syncComplete);
    }
    
    // Trocar de conta: limpa credenciais e força novo login com o telefone atual
    public void SwitchAccountAndLogin(string phoneE164 = null)
    {
        // Atualiza o GameManager (se fornecido um novo telefone)
        if (!string.IsNullOrEmpty(phoneE164) && GameManager.Instance != null)
        {
            // Garante formato E.164 e salva
            var normalized = Identity.NormalizePhoneToE164(phoneE164);
            GameManager.Instance.LoginOrCreate(normalized, GameManager.Instance.DisplayName);
        }

        // Esquecer credenciais locais do PlayFab
        try { PlayFabClientAPI.ForgetAllCredentials(); } catch {}

        // Reset de flags locais
        isLoggedIn = false;
        currentPlayerId = "";
        currentPlayerName = "";
        currentRetryAttempt = 0;
        IsLoginInProgress = false;
        entityToken = null; // Limpar EntityToken ao trocar conta

        // Reconfigura TitleId (por segurança) e reloga
        ConfigurePlayFab();
        LoginPlayer();
    }
    
    // Logout completo (para multi-usuário na academia)
    public void Logout()
    {
        Debug.Log("[PlayFabAuth] Fazendo logout...");
        
        try 
        { 
            PlayFabClientAPI.ForgetAllCredentials(); 
        } 
        catch (System.Exception e)
        {
            Debug.LogWarning($"[PlayFabAuth] Erro ao limpar credenciais: {e.Message}");
        }
        
        // Reset de flags locais
        isLoggedIn = false;
        currentPlayerId = "";
        currentPlayerName = "";
        currentRetryAttempt = 0;
        IsLoginInProgress = false;
        entityToken = null; // Limpar EntityToken no logout
        
        // Redundância segura: limpar sessão atual
        GameManager.Instance?.ClearCurrentSession();

        OnLogout?.Invoke();
        
        Debug.Log("[PlayFabAuth] Logout concluído");
    }
    
    public void ForceReconnect()
    {
        isLoggedIn = false;
        currentRetryAttempt = 0;
        IsLoginInProgress = false;
        LoginPlayer();
    }
    
    // ===== Callbacks de Login =====
    
    private void OnLoginSuccess(LoginResult result)
    {
        Debug.Log("[PlayFabAuth] Conectado ao PlayFab!");

        isLoggedIn = true;
        currentPlayerId = result.PlayFabId;
        currentRetryAttempt = 0;
        
        // Capturar EntityToken para uso com Progression API
        entityToken = result.EntityToken;
        
        if (entityToken != null && entityToken.Entity != null)
        {
            Debug.Log($"[PlayFabAuth] ✅ EntityToken obtido!");
            Debug.Log($"[PlayFabAuth] EntityId: {entityToken.Entity.Id}");
            Debug.Log($"[PlayFabAuth] EntityType: {entityToken.Entity.Type}");
        }
        else
        {
            Debug.LogWarning("[PlayFabAuth] ⚠️ EntityToken é NULL - Progression API não funcionará!");
        }
        
        // Iniciar preload de rankings SEMPRE (sem cooldown)
        if (RankingPreloader.Instance != null)
        {
            Debug.Log("[PlayFabAuth] Iniciando preload de rankings (forçado)...");
            RankingPreloader.Instance.PreloadNow();
        }
        else
        {
            Debug.LogWarning("[PlayFabAuth] RankingPreloader não encontrado!");
        }
        
        // ✅ Sincronizar dados do PlayFab sempre (conta nova ou existente)
        isNewOnPlayFab = result.NewlyCreated; // PlayFab informa se é conta nova
        
        // Sempre sincronizar para restaurar dados após clear PlayerPrefs
        Debug.Log("[PlayFabAuth] Sincronizando dados do PlayFab...");
        SyncFromPlayFabToLocal();
        
        // Se já tem display name no PlayFab, usar ele
        if (result.InfoResultPayload?.PlayerProfile != null && 
            !string.IsNullOrEmpty(result.InfoResultPayload.PlayerProfile.DisplayName))
        {
            currentPlayerName = result.InfoResultPayload.PlayerProfile.DisplayName;
            Debug.Log($"[PlayFabAuth] Display name existente no PlayFab: {currentPlayerName}");
            CompleteProfileSync();
        }
        // Se configurado para usar nome do GameManager, pegar de lá
        else if (useGameManagerDisplayName && GameManager.Instance?.PlayerData != null)
        {
            string gameManagerName = GameManager.Instance.DisplayName;
            Debug.Log($"[PlayFabAuth] GameManager PlayerData disponível: {GameManager.Instance.PlayerData != null}");
            Debug.Log($"[PlayFabAuth] GameManager DisplayName: '{gameManagerName}'");
            
            if (!string.IsNullOrEmpty(gameManagerName) && gameManagerName != "Jogador")
            {
                Debug.Log($"[PlayFabAuth] ✅ Usando nome do GameManager: {gameManagerName}");
                SetPlayerDisplayName(gameManagerName);
            }
            else
            {
                // Fallback para nome aleatório
                string randomName = $"Rower_{academyConfig?.academyId ?? "DEF"}_{UnityEngine.Random.Range(1000, 9999)}";
                Debug.LogWarning($"[PlayFabAuth] ⚠️ Nome do GameManager inválido ('{gameManagerName}'), usando fallback: {randomName}");
                SetPlayerDisplayName(randomName);
            }
        }
        // Fallback final
        else
        {
            string randomName = $"Rower_{academyConfig?.academyId ?? "DEF"}_{UnityEngine.Random.Range(1000, 9999)}";
            Debug.LogWarning($"[PlayFabAuth] ⚠️ Fallback final - GameManager não disponível ou useGameManagerDisplayName=false");
            Debug.LogWarning($"[PlayFabAuth] ⚠️ Usando nome aleatório: {randomName}");
            SetPlayerDisplayName(randomName);
        }
    }
    
    private void OnLoginFailure(PlayFabError error)
    {
        isLoggedIn = false;
        currentRetryAttempt++;
        
        Debug.LogWarning($"[PlayFabAuth] Erro de conexão (tentativa {currentRetryAttempt}/{maxRetryAttempts}): {error.ErrorMessage}");
        
        if (currentRetryAttempt < maxRetryAttempts)
        {
            Invoke(nameof(LoginPlayer), retryDelay);
        }
        else
        {
            IsLoginInProgress = false;
            Debug.LogWarning("[PlayFabAuth] Modo offline - usando dados salvos quando disponíveis.");
            OnLoginComplete?.Invoke(false);
        }
    }
    
    private void CompleteProfileSync()
    {
        IsLoginInProgress = false;
        Debug.Log("[PlayFabAuth] Sincronização de perfil concluída.");
        OnLoginComplete?.Invoke(true);
    }
    
    // ===== Display Name Management =====
    
    public void SetPlayerDisplayName(string displayName)
    {
        if (!isLoggedIn) return;
        
        var request = new UpdateUserTitleDisplayNameRequest { DisplayName = displayName };
        PlayFabClientAPI.UpdateUserTitleDisplayName(request, OnDisplayNameSuccess, OnDisplayNameFailure);
    }
    
    private void OnDisplayNameSuccess(UpdateUserTitleDisplayNameResult result)
    {
        currentPlayerName = result.DisplayName;
        Debug.Log($"[PlayFabAuth] Nome do jogador definido: {currentPlayerName}");
        
        Debug.Log($"[PlayFabAuth] ✅ Nome definido no PlayFab: {currentPlayerName}");
        
        OnDisplayNameChanged?.Invoke(currentPlayerName);
        CompleteProfileSync();
    }
    
    
    private void OnDisplayNameFailure(PlayFabError error)
    {
        Debug.LogWarning("[PlayFabAuth] Não foi possível definir nome personalizado.");
        currentPlayerName = $"Rower_{academyConfig?.academyId ?? "DEF"}_{UnityEngine.Random.Range(1000, 9999)}";
        CompleteProfileSync();
    }
    
    // ===== User Data Sync =====
    
    /// <summary>
    /// Normaliza o DisplayName do PlayFab removendo sufixos numéricos
    /// Ex: "Dani1685" → "Dani"
    /// </summary>
    private string NormalizePlayFabDisplayName(string playFabName)
    {
        if (string.IsNullOrEmpty(playFabName)) return playFabName;
        
        // Remover sufixo numérico do PlayFab (ex: "Dani1685" → "Dani")
        var match = System.Text.RegularExpressions.Regex.Match(playFabName, @"^(.+?)(\d{4})$");
        if (match.Success)
        {
            string baseName = match.Groups[1].Value;
            Debug.Log($"[PlayFabAuth] DisplayName normalizado: '{playFabName}' → '{baseName}'");
            return baseName;
        }
        
        return playFabName;
    }
    
    private void SyncFromPlayFabToLocal(System.Action onComplete = null)
    {
        Debug.Log("[PlayFabAuth] Iniciando sincronização de dados do PlayFab...");
        
        // Buscar dados do PlayFab
        var request = new GetUserDataRequest
        {
            Keys = new List<string> { "avatarKey", "characterId", "tutorialSeen", "displayName", "profileStats" }
        };
        
        PlayFabClientAPI.GetUserData(request,
            (result) =>
            {
                if (GameManager.Instance?.PlayerData != null)
                {
                    bool hasChanges = false;
                    
                    // Sincronizar avatarKey
                    if (result.Data.TryGetValue("avatarKey", out var avatarData))
                    {
                        if (GameManager.Instance.PlayerData.avatarKey != avatarData.Value)
                        {
                            GameManager.Instance.PlayerData.avatarKey = avatarData.Value;
                            hasChanges = true;
                        }
                    }
                    
                    // Sincronizar characterId
                    if (result.Data.TryGetValue("characterId", out var charData))
                    {
                        if (int.TryParse(charData.Value, out int charId) 
                            && GameManager.Instance.PlayerData.characterId != charId)
                        {
                            GameManager.Instance.PlayerData.characterId = charId;
                            hasChanges = true;
                        }
                    }
                    
                    // Sincronizar tutorialSeen
                    if (result.Data.TryGetValue("tutorialSeen", out var tutorialData))
                    {
                        if (bool.TryParse(tutorialData.Value, out bool tutorialSeen)
                            && GameManager.Instance.PlayerData.tutorialSeen != tutorialSeen)
                        {
                            GameManager.Instance.PlayerData.tutorialSeen = tutorialSeen;
                            hasChanges = true;
                        }
                    }
                    
                    // ✅ Sincronizar displayName (priorizando dados locais)
                    if (result.Data.TryGetValue("displayName", out var nameData))
                    {
                        string normalizedName = NormalizePlayFabDisplayName(nameData.Value);
                        string localName = GameManager.Instance.PlayerData.displayName;
                        
                        // Só sincronizar se o local estiver vazio ou igual ao PlayFab normalizado
                        if (string.IsNullOrEmpty(localName) || localName == normalizedName)
                        {
                            if (GameManager.Instance.PlayerData.displayName != normalizedName)
                            {
                                GameManager.Instance.PlayerData.displayName = normalizedName;
                                hasChanges = true;
                            }
                        }
                        else
                        {
                            Debug.Log($"[PlayFabAuth] DisplayName local '{localName}' prevalece sobre PlayFab '{normalizedName}'");
                        }
                    }
                    
                    // Sincronizar profileStats
                    if (result.Data.TryGetValue("profileStats", out var statsData))
                    {
                        try
                        {
                            var stats = JsonUtility.FromJson<PlayerProfileStats>(statsData.Value);
                            PlayerProfileStatsStore.Save(CurrentEntityId, stats, syncToPlayFab: false);
                            Debug.Log("[PlayFabAuth] ProfileStats sincronizados do PlayFab");
                        }
                        catch (Exception e)
                        {
                            Debug.LogWarning($"[PlayFabAuth] Erro ao desserializar profileStats: {e.Message}");
                        }
                    }
                    
                    // Atualizar flags
                    GameManager.Instance.isNewPlayer = !GameManager.Instance.PlayerData.tutorialSeen;
                    
                    // Salvar apenas se houve mudanças
                    if (hasChanges)
                    {
                        GameManager.Instance.SavePlayerData(DataSource.PlayFabSync);
                        Debug.Log("[PlayFabAuth] Dados sincronizados do PlayFab para o dispositivo");
                    }
                    else
                    {
                        Debug.Log("[PlayFabAuth] Dados locais já estão sincronizados com PlayFab");
                    }
                }
                
                // ✅ Sinalizar que a sincronização terminou
                Debug.Log("[PlayFabAuth] Sincronização concluída com sucesso");
                onComplete?.Invoke();
            },
            (error) => 
            {
                Debug.LogWarning($"[PlayFabAuth] Erro ao sincronizar: {error.ErrorMessage}");
                // ✅ Sinalizar mesmo em caso de erro
                onComplete?.Invoke();
            }
        );
    }
    
    /// <summary>
    /// Sincronizar avatar com PlayFab (via Player Data)
    /// </summary>
    public void SyncAvatarToPlayFab(string avatarKey, int characterId)
    {
        if (!isLoggedIn || string.IsNullOrEmpty(avatarKey)) return;
        
        var avatarData = new Dictionary<string, string>
        {
            { "avatarKey", avatarKey },
            { "characterId", characterId.ToString() }
        };
        
        var request = new UpdateUserDataRequest
        {
            Data = avatarData
        };
        
        PlayFabClientAPI.UpdateUserData(request, 
            (result) => Debug.Log($"[PlayFabAuth] Avatar sincronizado: {avatarKey} (char: {characterId})"),
            (error) => Debug.LogWarning($"[PlayFabAuth] Erro ao sincronizar avatar: {error.ErrorMessage}"));
    }
    
    /// <summary>
    /// Carregar avatar do PlayFab (para sincronização entre dispositivos)
    /// </summary>
    public void LoadAvatarFromPlayFab(System.Action<string, int> onAvatarLoaded = null)
    {
        if (!isLoggedIn) 
        {
            onAvatarLoaded?.Invoke(null, 0);
            return;
        }
        
        var request = new GetUserDataRequest
        {
            Keys = new List<string> { "avatarKey", "characterId" }
        };
        
        PlayFabClientAPI.GetUserData(request,
            (result) =>
            {
                string avatarKey = null;
                int characterId = 0;
                
                if (result.Data.TryGetValue("avatarKey", out var avatarData))
                    avatarKey = avatarData.Value;
                    
                if (result.Data.TryGetValue("characterId", out var charData))
                    int.TryParse(charData.Value, out characterId);
                
                Debug.Log($"[PlayFabAuth] Avatar carregado: {avatarKey} (char: {characterId})");
                onAvatarLoaded?.Invoke(avatarKey, characterId);
            },
            (error) =>
            {
                Debug.LogWarning($"[PlayFabAuth] Erro ao carregar avatar: {error.ErrorMessage}");
                onAvatarLoaded?.Invoke(null, 0);
            });
    }
    
    /// <summary>
    /// Sincronizar estatísticas de perfil com PlayFab (via Player Data)
    /// </summary>
    public void SyncProfileStatsToPlayFab(PlayerProfileStats stats)
    {
        if (!isLoggedIn)
        {
            Debug.LogWarning("[PlayFabAuth] Não logado - não é possível sincronizar profileStats");
            return;
        }
        
        var data = new Dictionary<string, string>
        {
            { "profileStats", JsonUtility.ToJson(stats) }
        };
        
        var request = new UpdateUserDataRequest
        {
            Data = data
        };
        
        PlayFabClientAPI.UpdateUserData(request, 
            (result) => Debug.Log("[PlayFabAuth] ProfileStats salvos no PlayFab"),
            (error) => Debug.LogWarning($"[PlayFabAuth] Erro ao salvar profileStats: {error.ErrorMessage}"));
    }
    
    /// <summary>
    /// Sincronizar tutorial visto com PlayFab
    /// </summary>
    public void SyncTutorialSeenToPlayFab()
    {
        if (!isLoggedIn)
        {
            Debug.LogWarning("[PlayFabAuth] Não logado - não é possível sincronizar tutorial");
            return;
        }
        
        var data = new Dictionary<string, string>
        {
            { "tutorialSeen", "true" },
            { "avatarKey", GameManager.Instance?.PlayerData?.avatarKey ?? "" },
            { "characterId", (GameManager.Instance?.PlayerData?.characterId ?? 0).ToString() }
        };
        
        var request = new UpdateUserDataRequest { Data = data };
        PlayFabClientAPI.UpdateUserData(request, 
            (result) => Debug.Log("[PlayFabAuth] Tutorial e dados sincronizados com PlayFab"),
            (error) => Debug.LogWarning($"[PlayFabAuth] Erro ao sincronizar com PlayFab: {error.ErrorMessage}")
        );
    }
    
    // ===== Event Handlers =====
    
    private void OnPlayerDataUpdated(PlayerData playerData)
    {
        // Nota: Este método agora só é chamado para mudanças LOCAIS (não do PlayFab)
        // graças ao DataSource.PlayFabSync que não dispara o evento
        
        // Não fazer nada se não está logado
        if (!isLoggedIn || !useGameManagerDisplayName) return;
        
        if (playerData != null)
        {
            // Se o nome mudou, atualizar no PlayFab
            if (!string.IsNullOrEmpty(playerData.displayName) && currentPlayerName != playerData.displayName)
            {
                Debug.Log($"[PlayFabAuth] Nome mudou localmente: '{currentPlayerName}' → '{playerData.displayName}' - atualizando PlayFab");
                SetPlayerDisplayName(playerData.displayName);
            }
            
            // Se o avatar mudou, sincronizar com PlayFab
            if (!string.IsNullOrEmpty(playerData.avatarKey))
            {
                Debug.Log($"[PlayFabAuth] Avatar mudou localmente: {playerData.avatarKey} (char: {playerData.characterId}) - atualizando PlayFab");
                SyncAvatarToPlayFab(playerData.avatarKey, playerData.characterId);
            }
        }
    }
    
    // ===== Display Name Fallback Detection and Refresh =====
    
    /// <summary>
    /// Verifica se o display name atual é um fallback temporário (começa com "Rower_").
    /// </summary>
    public bool IsDisplayNameFallback()
    {
        return !string.IsNullOrEmpty(currentPlayerName) && currentPlayerName.StartsWith("Rower_");
    }
    
    /// <summary>
    /// Tenta atualizar o display name se estiver usando fallback.
    /// 1. Busca do PlayFab primeiro (pode já estar correto lá)
    /// 2. Se PlayFab também tiver fallback, busca do GameManager
    /// 3. Atualiza NO PLAYFAB via SetPlayerDisplayName() se necessário
    /// </summary>
    public void RefreshDisplayNameIfNeeded()
    {
        if (!IsDisplayNameFallback()) 
        {
            Debug.Log("[PlayFabAuth] Display name válido, não precisa atualizar");
            return;
        }
        
        Debug.Log($"[PlayFabAuth] Display name é fallback ('{currentPlayerName}'), tentando atualizar...");
        
        if (!isLoggedIn)
        {
            Debug.LogWarning("[PlayFabAuth] Não logado, não pode atualizar display name");
            return;
        }
        
        // PASSO 1: Tentar buscar profile do PlayFab
        var request = new GetPlayerProfileRequest
        {
            PlayFabId = currentPlayerId,
            ProfileConstraints = new PlayerProfileViewConstraints
            {
                ShowDisplayName = true
            }
        };
        
        PlayFabClientAPI.GetPlayerProfile(request, 
            (result) => 
            {
                string playfabName = result.PlayerProfile?.DisplayName ?? "";
                
                // Se PlayFab tem nome válido (não é Rower_), usar
                if (!string.IsNullOrEmpty(playfabName) && !playfabName.StartsWith("Rower_"))
                {
                    currentPlayerName = playfabName;
                    Debug.Log($"[PlayFabAuth] ✅ Display name atualizado do PlayFab: {currentPlayerName}");
                    OnDisplayNameChanged?.Invoke(currentPlayerName);
                }
                // PASSO 2: Se PlayFab também tem "Rower_", pegar do GameManager
                // e ATUALIZAR NO PLAYFAB
                else if (useGameManagerDisplayName && GameManager.Instance?.PlayerData != null)
                {
                    string gmName = GameManager.Instance.DisplayName;
                    if (!string.IsNullOrEmpty(gmName) && gmName != "Jogador")
                    {
                        Debug.Log($"[PlayFabAuth] PlayFab tem '{playfabName}', atualizando do GameManager: {gmName}");
                        Debug.Log($"[PlayFabAuth] → Enviando para o PLAYFAB via SetPlayerDisplayName()");
                        
                        // ✅ AQUI: Envia para o PLAYFAB
                        SetPlayerDisplayName(gmName);
                    }
                    else
                    {
                        Debug.LogWarning($"[PlayFabAuth] GameManager também não tem nome válido ('{gmName}'), mantendo fallback");
                    }
                }
                else
                {
                    Debug.LogWarning($"[PlayFabAuth] Sem fonte de nome válido disponível");
                }
            },
            (error) => 
            {
                Debug.LogWarning($"[PlayFabAuth] Erro ao buscar profile: {error.ErrorMessage}");
                // Fallback: tentar do GameManager mesmo sem confirmar o que tem no PlayFab
                if (useGameManagerDisplayName && GameManager.Instance?.PlayerData != null)
                {
                    string gmName = GameManager.Instance.DisplayName;
                    if (!string.IsNullOrEmpty(gmName) && gmName != "Jogador")
                    {
                        Debug.Log($"[PlayFabAuth] Erro ao buscar PlayFab, usando GameManager: {gmName}");
                        SetPlayerDisplayName(gmName); // ✅ Envia para o PLAYFAB
                    }
                }
            }
        );
    }
}

