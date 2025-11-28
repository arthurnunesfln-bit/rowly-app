using UnityEngine;
using TMPro;

[RequireComponent(typeof(TMP_Text))]
public class DifficultyUIColor : MonoBehaviour
{
    [Header("Cores da dificuldade")]
    [SerializeField] private Color easyColor = Color.green;
    [SerializeField] private Color mediumColor = Color.yellow;
    [SerializeField] private Color hardColor = Color.red;

    [Header("Configurações")]
    [SerializeField] private bool updateTextValue = false;

    private TMP_Text textComponent;

    private void Awake()
    {
        textComponent = GetComponent<TMP_Text>();
    }

    private void OnEnable()
    {
        ApplyColor();
    }

    private void ApplyColor()
    {
        if (GameManager.Instance == null) return;

        Color bottomColor;
        switch (GameManager.Instance.SelectedChallenge)
        {
            case ChallengeId.Easy:
                bottomColor = easyColor;
                break;
            case ChallengeId.Medium:
                bottomColor = mediumColor;
                break;
            case ChallengeId.Hard:
                bottomColor = hardColor;
                break;
            default:
                bottomColor = Color.gray;
                break;
        }

        // Aplica degradê vertical: topo branco, base cor
        textComponent.enableVertexGradient = true;
        textComponent.colorGradient = new VertexGradient(
            Color.white, Color.white, // topo
            bottomColor, bottomColor  // base
        );

        // Se for para atualizar também o texto com a distância
        if (updateTextValue)
        {
            int dist = GameManager.Instance.ChallengeDistance;
            textComponent.text = $"{dist}m";
        }
    }
}
