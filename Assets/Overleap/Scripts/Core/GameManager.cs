using UnityEngine;
using System;
using System.Collections.Generic;

public enum DataSource
{
    LocalChange,     // Mudança vinda do jogo (UI, Tutorial, etc.)
    PlayFabSync      // Mudança vinda da sincronização do PlayFab
}

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }
    public static event System.Action<PlayerData> OnPlayerDataUpdated;

    // ---- Perfil (persistido por telefone)
    public PlayerData PlayerData { get; private set; }
    public string DisplayName => PlayerData?.displayName ?? "Jogador";
    public string PhoneE164 => PlayerData?.phoneE164;
    public CharacterId CurrentCharacterId => (CharacterId)(PlayerData?.characterId ?? 0);

    // ---- Challenge/Dificuldade
    public ChallengeId SelectedChallenge { get; private set; }
    public int ChallengeDistance { get; private set; }

    public bool isNewPlayer = false;
    public bool tutorialFromManualAccess = false; // TRUE = acesso manual, FALSE = acesso automático
    public bool avatarFromProfile = false; // TRUE = acesso do perfil, FALSE = acesso do login

    readonly Dictionary<ChallengeId, int> challengeDistances = new ()
    {
        { ChallengeId.Easy,   100 },
        { ChallengeId.Medium, 250 },
        { ChallengeId.Hard,   500 },
        { ChallengeId.Livre,  -1 },  // -1 = sem limite
    };

    public void SetChallenge(ChallengeId id)
    {
        SelectedChallenge = id;
        
        if (id == ChallengeId.Livre)
        {
            ChallengeDistance = -1; // Sem limite
        }
        else
        {
            ChallengeDistance = challengeDistances[id];
        }
    }
    
    public bool IsFreeRun => SelectedChallenge == ChallengeId.Livre;

    [SerializeField] AvatarCatalog avatarCatalog;
    
    // Acesso público ao catálogo de avatares
    public AvatarCatalog AvatarCatalog => avatarCatalog;

    // chama depois de SetCharacter(id)
    public void EnsureAvatarForCurrentCharacter()
    {
        if (PlayerData == null || avatarCatalog == null) return;

        var id = CurrentCharacterId;
        if (!AvatarCatalog.KeyMatchesCharacter(PlayerData.avatarKey, id))
        {
            PlayerData.avatarKey = avatarCatalog.GetRandomKey(id);
        }
    }


    // para UI (perfil atual)
    public Sprite GetCurrentAvatarSprite()
    {
        if (PlayerData == null || avatarCatalog == null) return null;
        return avatarCatalog.GetByKey(PlayerData.avatarKey);
    }

    // para ranking: resolve sprite de user salvo localmente (userId = phoneE164)
    public Sprite ResolveAvatarSpriteForUser(string phoneE164)
    {
        if (avatarCatalog == null || string.IsNullOrEmpty(phoneE164)) return null;
        string key = "playerdata_" + phoneE164;
        if (!PlayerPrefs.HasKey(key)) return null;

        var pd = JsonUtility.FromJson<PlayerData>(PlayerPrefs.GetString(key));
        return avatarCatalog.GetByKey(pd.avatarKey);
    }

    // ---- Lifecycle (singleton)
    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    // ---- Login por telefone (cria/atualiza PlayerData)
    // rawPhoneOrE164: pode vir com m�scara; ser� normalizado para +55DDDN�MERO
    public bool LoginOrCreate(string rawPhoneOrE164, string displayName, int? characterId = null, string avatarKey = null)
    {
        string phone = Identity.NormalizePhoneToE164(rawPhoneOrE164);
        string key = ProfileKey(phone);

        bool existed = PlayerPrefs.HasKey(key);

        if (existed)
        {
            string existingJson = PlayerPrefs.GetString(key);
            PlayerData = JsonUtility.FromJson<PlayerData>(existingJson);
            
            Debug.Log($"[GameManager.LoginOrCreate] Login de usuário existente:");
            Debug.Log($"[GameManager.LoginOrCreate]   Key: {key}");
            Debug.Log($"[GameManager.LoginOrCreate]   Dados carregados do local: {existingJson}");
            
            if (!string.IsNullOrWhiteSpace(displayName) && PlayerData.displayName != displayName)
                PlayerData.displayName = displayName;
            if (characterId.HasValue) PlayerData.characterId = characterId.Value;
            if (!string.IsNullOrEmpty(avatarKey)) PlayerData.avatarKey = avatarKey;
            isNewPlayer = !PlayerData.tutorialSeen; // Se não viu tutorial = novo usuário
            
            Debug.Log($"[GameManager.LoginOrCreate]   IsNewPlayer: {isNewPlayer}");
        }
        else
        {
            Debug.Log($"[GameManager.LoginOrCreate] Criando novo usuário:");
            Debug.Log($"[GameManager.LoginOrCreate]   PhoneE164: {phone}");
            Debug.Log($"[GameManager.LoginOrCreate]   DisplayName: {displayName}");
            
            PlayerData = new PlayerData
            {
                phoneE164 = phone,
                displayName = displayName,
                internalCode = Identity.GenerateCode(),
                characterId = characterId ?? 0,
                avatarKey = avatarKey,
                tutorialSeen = false // Novo usuário nunca viu tutorial
            };
            isNewPlayer = true;
            
            Debug.Log($"[GameManager.LoginOrCreate]   InternalCode gerado: {PlayerData.internalCode}");
        }

        SavePlayerData();
        return existed;
    }

    // ---- Atualiza��es pontuais (opcionais para telas futuras)
    public void UpdateDisplayName(string newName)
    {
        if (PlayerData == null || string.IsNullOrWhiteSpace(newName)) return;
        if (PlayerData.displayName == newName) return;
        PlayerData.displayName = newName;
        SavePlayerData();
    }

    public void SetCharacter(CharacterId id)
    {
        if (PlayerData == null) return;
        if (PlayerData.characterId == (int)id) return;
        PlayerData.characterId = (int)id;
    }

    public void ClearCurrentPlayerData() => PlayerData = null;
    
    // Limpar sessão atual (para multi-usuário na academia)
    public void ClearCurrentSession()
    {
        Debug.Log("[GameManager] Limpando sessão atual...");
        
        // Limpar PlayerData atual
        PlayerData = null;
        isNewPlayer = false;
        
        // Notificar que dados foram limpos
        OnPlayerDataUpdated?.Invoke(null);
        
        Debug.Log("[GameManager] Sessão limpa - próximo usuário deve fazer login");
    }
    
    public void MarkTutorialAsSeen()
    {
        if (PlayerData != null)
        {
            PlayerData.tutorialSeen = true;
            isNewPlayer = false;
            SavePlayerData();
            
            // ✅ NOVO: Sincronizar para PlayFab
            SyncTutorialSeenToPlayFab();
            
            Debug.Log("[GameManager] Tutorial marcado como visto");
        }
    }
    
    private void SyncTutorialSeenToPlayFab()
    {
        if (PlayFabAuthManager.Instance == null || !PlayFabAuthManager.Instance.IsLoggedIn)
        {
            Debug.LogWarning("[GameManager] PlayFab não disponível para sincronizar tutorial");
            return;
        }
        
        // Usar método direto do AuthManager
        PlayFabAuthManager.Instance.SyncTutorialSeenToPlayFab();
    }

    // ---- Persist�ncia de PlayerData
    public void SavePlayerData(DataSource source = DataSource.LocalChange)
    {
        if (PlayerData == null) return;

        string key = ProfileKey(PlayerData.phoneE164);
        string jsonData = JsonUtility.ToJson(PlayerData);
        PlayerPrefs.SetString(key, jsonData);
        PlayerPrefs.Save();

        // Debug log dos dados salvos localmente
        Debug.Log($"[GameManager.SavePlayerData] Dados salvos localmente (fonte: {source}):");
        Debug.Log($"[GameManager.SavePlayerData]   Key: {key}");
        Debug.Log($"[GameManager.SavePlayerData]   PhoneE164: {PlayerData.phoneE164}");
        Debug.Log($"[GameManager.SavePlayerData]   DisplayName: {PlayerData.displayName}");
        Debug.Log($"[GameManager.SavePlayerData]   CharacterId: {PlayerData.characterId}");
        Debug.Log($"[GameManager.SavePlayerData]   AvatarKey: {PlayerData.avatarKey}");
        Debug.Log($"[GameManager.SavePlayerData]   TutorialSeen: {PlayerData.tutorialSeen}");
        Debug.Log($"[GameManager.SavePlayerData]   InternalCode: {PlayerData.internalCode}");
        Debug.Log($"[GameManager.SavePlayerData]   JSON: {jsonData}");

        RegisterPlayerDataKey(key);
        
        // Só notificar se mudança vem do jogo (não do PlayFab)
        if (source == DataSource.LocalChange)
        {
            Debug.Log($"[GameManager.SavePlayerData] Notificando listeners (fonte: {source})");
            OnPlayerDataUpdated?.Invoke(PlayerData);
        }
        else
        {
            Debug.Log($"[GameManager.SavePlayerData] Sincronização do PlayFab - não notificando listeners");
        }
    }

    static string ProfileKey(string phoneE164) => "playerdata_" + phoneE164;

    private void RegisterPlayerDataKey(string key)
    {
        const string registryKey = "known_playerdata_keys";
        string raw = PlayerPrefs.GetString(registryKey, "");
        var keys = new HashSet<string>(raw.Split(',', StringSplitOptions.RemoveEmptyEntries));

        if (keys.Add(key)) // s� adiciona se for nova
        {
            string updated = string.Join(",", keys);
            PlayerPrefs.SetString(registryKey, updated);
            PlayerPrefs.Save();
            
            Debug.Log($"[GameManager.RegisterPlayerDataKey] Registro de keys atualizado:");
            Debug.Log($"[GameManager.RegisterPlayerDataKey]   Key adicionada: {key}");
            Debug.Log($"[GameManager.RegisterPlayerDataKey]   Total de keys: {keys.Count}");
            Debug.Log($"[GameManager.RegisterPlayerDataKey]   Registro completo: {updated}");
        }
    }
}
