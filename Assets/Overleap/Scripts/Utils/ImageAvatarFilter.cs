using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class ImageAvatarFilter : MonoBehaviour
{
    [Tooltip("ID do usuário para puxar o avatar. Se vazio, usa o jogador atual.")]
    [SerializeField] private string userId;

    private Image _image;

    void Awake()
    {
        _image = GetComponent<Image>();
    }

    void OnEnable()
    {
        // Escutar mudanças no PlayerData
        GameManager.OnPlayerDataUpdated += OnPlayerDataUpdated;
        
        // Atualizar avatar atual
        UpdateAvatar();
    }

    void OnDisable()
    {
        // Parar de escutar mudanças
        GameManager.OnPlayerDataUpdated -= OnPlayerDataUpdated;
    }

    private void OnPlayerDataUpdated(PlayerData playerData)
    {
        // Atualizar avatar quando PlayerData mudar
        UpdateAvatar();
    }

    private void UpdateAvatar()
    {
        var avatar = GameManager.Instance.GetCurrentAvatarSprite();

        if (avatar != null)
            _image.sprite = avatar;
        else
            Debug.LogWarning($"Avatar não encontrado para o jogador atual.");
    }

    public void SetUserId(string newId)
    {
        userId = newId;
        UpdateAvatar(); // Força atualizar
    }
}
