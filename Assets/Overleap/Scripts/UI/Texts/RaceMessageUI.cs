using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

public class RaceMessageUI : MonoBehaviour
{
    [Header("Configurações")]
    public float fadeInDuration = 0.2f;
    public float fadeOutDuration = 0.6f;
    public float holdDuration = 3f;
    public float scalePunch = 0.2f;

    private Image image;
    private CanvasGroup canvasGroup;
    private RectTransform rectTransform;

    private void Awake()
    {
        image = GetComponent<Image>();
        canvasGroup = GetComponent<CanvasGroup>();
        rectTransform = GetComponent<RectTransform>();

        if (!canvasGroup)
            canvasGroup = gameObject.AddComponent<CanvasGroup>();

        canvasGroup.alpha = 0f;
        rectTransform.localScale = Vector3.one;
    }

    public void ShowMessage(Sprite sprite, System.Action onComplete = null, bool fadeOut = false)
    {
        if (!isActiveAndEnabled || sprite == null) return;

        image.sprite = sprite;
        image.SetNativeSize();

        canvasGroup.DOKill();
        rectTransform.DOKill();
        canvasGroup.alpha = 0f;
        rectTransform.localScale = Vector3.one;

        // Executa fade-in e punch ao mesmo tempo
        canvasGroup
            .DOFade(1f, fadeInDuration)
            .SetEase(Ease.OutQuad);

        rectTransform
            .DOPunchScale(Vector3.one * scalePunch, fadeInDuration + 0.1f, 6, 0.8f);

        if (fadeOut)
        {
            DOTween.Sequence()
                .AppendInterval(fadeInDuration + holdDuration) // espera fade-in + tempo de exibição
                .Append(canvasGroup
                    .DOFade(0f, fadeOutDuration)
                    .SetEase(Ease.InQuad))
                .OnComplete(() => onComplete?.Invoke());
        }
        else
        {
            // se não vai dar fade-out, chama o onComplete depois do fade-in
            DOVirtual.DelayedCall(fadeInDuration, () => onComplete?.Invoke());
        }
    }
}