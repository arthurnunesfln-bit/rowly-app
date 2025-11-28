using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

[RequireComponent(typeof(Button), typeof(RectTransform))]
public class UIButtonSFX : MonoBehaviour
{
    [SerializeField] private string sfxKey = "ui_click";
    [SerializeField] private float scaleFactor = 0.9f;
    [SerializeField] private float tweenDuration = 0.1f;

    private Button button;
    private RectTransform rectTransform;

    private void Awake()
    {
        button = GetComponent<Button>();
        rectTransform = GetComponent<RectTransform>();

        button.onClick.AddListener(() =>
        {
            // Som
            AudioController.Instance.PlaySFX(sfxKey, 0.1f);

            // Anima��o de clique com escala
            rectTransform.DOKill(); // cancela tweens anteriores
            rectTransform.localScale = Vector3.one; // garante estado base

            rectTransform
                .DOScale(scaleFactor, tweenDuration / 2f)
                .SetEase(Ease.OutQuad)
                .OnComplete(() =>
                {
                    rectTransform
                        .DOScale(1f, tweenDuration / 2f)
                        .SetEase(Ease.OutBack);
                });
        });
    }
}