using UnityEngine;
using DG.Tweening;

[RequireComponent(typeof(CanvasGroup))]
public class UISlideFadeUI : MonoBehaviour
{
    [Header("Entrada")]
    public Vector2 enterOffset = new Vector2(0f, -200f);  // deslocamento para fora da tela
    public float enterDuration = 0.5f;
    public float enterDelay = 0f;
    public Ease enterEase = Ease.OutCubic;

    [Header("Saída")]
    public Vector2 exitOffset = new Vector2(0f, -200f);   // deslocamento para saída
    public float exitDuration = 0.5f;
    public float exitDelay = 0f;
    public Ease exitEase = Ease.InCubic;

    private RectTransform rect;
    private CanvasGroup canvasGroup;
    private Vector2 originalPosition;

    private void Awake()
    {
        rect = GetComponent<RectTransform>();
        canvasGroup = GetComponent<CanvasGroup>();
        originalPosition = rect.anchoredPosition;
    }

    private void OnEnable()
    {
        Show();
    }

    public void Show()
    {
        // Estado inicial
        rect.anchoredPosition = originalPosition + enterOffset;
        canvasGroup.alpha = 0f;

        // Animação de entrada
        rect.DOAnchorPos(originalPosition, enterDuration).SetEase(enterEase).SetDelay(enterDelay);
        canvasGroup.DOFade(1f, enterDuration).SetDelay(enterDelay);
    }

    public void Hide(System.Action onComplete = null)
    {
        // Animação de saída
        rect.DOAnchorPos(originalPosition + exitOffset, exitDuration).SetEase(exitEase).SetDelay(exitDelay);
        canvasGroup.DOFade(0f, exitDuration).SetDelay(exitDelay).OnComplete(() =>
        {
            onComplete?.Invoke();
            gameObject.SetActive(false); // opcional
        });
    }
}
