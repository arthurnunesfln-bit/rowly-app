using UnityEngine;
using UnityEngine.Video;

public class SplashScreenController : MonoBehaviour
{
    [Header("Referências")]
    public VideoPlayer videoPlayer;
    public VideoClip splashClip;

    [Header("Auto-Login (Companion)")]
    [SerializeField] private bool enableAutoLogin = false;
    [SerializeField] private string autoLoginTargetScene = "Companion.ProfileScene";
    [SerializeField] private string loginScene = "Companion.LoginScene";

    private const string LAST_PHONE_KEY = "companion_last_phone";

    void Start()
    {
        QualitySettings.vSyncCount = 0; // Desliga o VSync
        Application.targetFrameRate = 60;

        if (videoPlayer == null || splashClip == null)
        {
            Debug.LogError("VideoPlayer ou SplashClip não configurados!");
            return;
        }

        videoPlayer.clip = splashClip;
        videoPlayer.isLooping = false;

        videoPlayer.loopPointReached += OnVideoEnd;
        videoPlayer.Play();
    }

    void OnVideoEnd(VideoPlayer vp)
    {
        // Limpa recursos do vídeo
        videoPlayer.clip = null;
        videoPlayer.targetTexture?.Release();

        // Remove o VideoPlayer se não precisar mais
        Destroy(videoPlayer.gameObject);

        // Decidir próxima cena
        if (enableAutoLogin)
        {
            TryAutoLogin();
        }
        else
        {
            SceneTransitionManager.LoadNextScene();
        }

        // Força GC
        Resources.UnloadUnusedAssets();
        System.GC.Collect();
    }

    private void TryAutoLogin()
    {
        string savedPhone = PlayerPrefs.GetString(LAST_PHONE_KEY, "");
        
        if (!string.IsNullOrEmpty(savedPhone))
        {
            Debug.Log($"[Splash] Auto-login com: {savedPhone}");
            GameManager.Instance.LoginOrCreate(savedPhone, null);
            PlayFabAuthManager.Instance?.LoginPlayer();
            SceneTransitionManager.LoadScene(autoLoginTargetScene);
        }
        else
        {
            Debug.Log("[Splash] Sem telefone salvo - indo para login");
            SceneTransitionManager.LoadScene(loginScene);
        }
    }
}