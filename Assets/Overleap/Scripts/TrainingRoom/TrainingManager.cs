using UnityEngine;
using UnityEngine.Video;

public class TrainingManager : MonoBehaviour
{
    [Header("Referências")]
    public VideoPlayer videoPlayer;
    public VideoClip trainingClip;

    void OnEnable()
    {
        // Pausa BGM antes de rodar o vídeo
        if (AudioController.Instance != null)
            AudioController.Instance.StopBGM(true);

        if (videoPlayer == null || trainingClip == null)
        {
            Debug.LogError("VideoPlayer ou TrainingClip não configurados!");
            return;
        }

        videoPlayer.clip = trainingClip;
        videoPlayer.isLooping = false;

        videoPlayer.Play();
    }

    void OnDisable()
    {
        if (videoPlayer != null)
        {
            // Libera recursos do vídeo
            if (videoPlayer.targetTexture != null)
                videoPlayer.targetTexture.Release();

            videoPlayer.clip = null;
        }

        // Força limpeza de memória
        Resources.UnloadUnusedAssets();
        System.GC.Collect();
    }
}
