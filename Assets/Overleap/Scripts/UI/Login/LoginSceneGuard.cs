using UnityEngine;

/// <summary>
/// Garante sessão limpa ao entrar na LoginScene: para sessão,
/// limpa PlayerData e desloga do PlayFab. Opcionalmente limpa
/// caches de distância enquanto DistanceTracker ainda usa chaves globais.
/// </summary>
public class LoginSceneGuard : MonoBehaviour
{
    [SerializeField] private bool clearDistanceCache = true;
    [SerializeField] private bool showLogs = true;

    void Awake()
    {
        SessionManager.Instance?.StopSession();
        GameManager.Instance?.ClearCurrentSession();
        PlayFabRankingManager.Instance?.Logout();

        if (clearDistanceCache)
        {
            PlayerPrefs.DeleteKey("weekly_distance");
            PlayerPrefs.DeleteKey("lifetime_distance");
            PlayerPrefs.Save();
        }

        if (showLogs) Debug.Log("[LoginSceneGuard] Sessão limpa e PlayFab deslogado.");
    }
}









