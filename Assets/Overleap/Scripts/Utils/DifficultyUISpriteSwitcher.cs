using UnityEngine;
using UnityEngine.UI;

public class DifficultyUISpriteSwitcher : MonoBehaviour
{
    [Header("Sprites por dificuldade")]
    [SerializeField] private Sprite easySprite;
    [SerializeField] private Sprite mediumSprite;
    [SerializeField] private Sprite hardSprite;
    [SerializeField] private Sprite livreSprite; // NOVO: sprite para Livre

    [Header("Alvos")]
    [SerializeField] private Image[] targetImages;

    private void OnEnable()
    {
        ApplySprite();
    }

    private void ApplySprite()
    {
        if (GameManager.Instance == null) return;

        Sprite selectedSprite = null;

        switch (GameManager.Instance.SelectedChallenge)
        {
            case ChallengeId.Easy:
                selectedSprite = easySprite;
                break;
            case ChallengeId.Medium:
                selectedSprite = mediumSprite;
                break;
            case ChallengeId.Hard:
                selectedSprite = hardSprite;
                break;
            case ChallengeId.Livre:
                selectedSprite = livreSprite; // NOVO
                break;
        }

        foreach (var img in targetImages)
        {
            if (img && selectedSprite)
                img.sprite = selectedSprite;
        }
    }
}
