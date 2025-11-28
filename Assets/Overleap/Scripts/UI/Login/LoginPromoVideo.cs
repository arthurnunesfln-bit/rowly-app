using UnityEngine;
using UnityEngine.Video;

/// <summary>
/// Controlador simples para exibir um vídeo promocional na LoginScene.
/// Ativar o overlay reproduz o vídeo em loop; desativar interrompe e libera memória.
/// </summary>
public class LoginPromoVideo : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject overlay;            // GameObject pai do overlay (desativado por padrão)
    [SerializeField] private VideoPlayer video;             // Componente VideoPlayer presente no overlay
    [SerializeField] private AudioSource audio;             // Opcional: áudio do vídeo
    [SerializeField] private VideoClip clip;                // Clíp a ser reproduzido

    [Header("Behavior")]
    [SerializeField] private bool loop = true;              // Repetição infinita

    private bool isOpen;

    void Awake()
    {
        if (overlay != null)
            overlay.SetActive(false);

        if (video != null)
        {
            video.playOnAwake = false;
            video.isLooping = loop;
            video.clip = clip;
        }

        if (audio != null)
            audio.playOnAwake = false;
    }

    /// <summary>
    /// Alterna entre abrir e fechar o overlay/vídeo.
    /// </summary>
    public void Toggle()
    {
        if (isOpen) Close(); else Open();
    }

    /// <summary>
    /// Ativa overlay e inicia a reprodução do vídeo em loop.
    /// </summary>
    public void Open()
    {
        if (isOpen || overlay == null || video == null)
            return;

        isOpen = true;
        // Parar BGM do menu (fade)
        if (AudioController.Instance != null)
            AudioController.Instance.StopBGM(true);

        overlay.SetActive(true);

        video.isLooping = loop;
        if (clip != null && video.clip != clip)
            video.clip = clip;

        video.Play();

        if (audio != null)
            audio.Play();
    }

    /// <summary>
    /// Interrompe a reprodução, libera referência do clipe e desativa overlay.
    /// </summary>
    public void Close()
    {
        if (!isOpen)
            return;

        isOpen = false;

        if (video != null)
        {
            video.isLooping = false;
            video.Stop();
            video.clip = null; // solta a referência para permitir coleta de memória
        }

        if (audio != null)
            audio.Stop();

        if (overlay != null)
            overlay.SetActive(false);

        // Retomar BGM do menu
        if (AudioController.Instance != null)
            AudioController.Instance.PlayMenuBGM();

        // Libera recursos não referenciados (inclui o clip se nenhum outro holder estiver mantendo).
        Resources.UnloadUnusedAssets();
    }

    /// <summary>
    /// Handler para botão/evento de toque no overlay (fecha o vídeo).
    /// </summary>
    public void OnOverlayTapped()
    {
        Close();
    }
}


