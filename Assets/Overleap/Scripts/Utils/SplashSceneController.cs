using UnityEngine;
using UnityEngine.Video;

public class SplashScreenController : MonoBehaviour
{
    [Header("Referências")]
    public VideoPlayer videoPlayer;
    public VideoClip splashClip;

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

        // Carrega a próxima cena
        SceneTransitionManager.LoadNextScene();

        // Força GC
        Resources.UnloadUnusedAssets();
        System.GC.Collect();
    }
}