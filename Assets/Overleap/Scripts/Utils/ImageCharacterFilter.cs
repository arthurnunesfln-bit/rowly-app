using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class ImageCharacterFilter : MonoBehaviour
{
    [SerializeField] CharacterId targetId;
    [SerializeField] bool disableGameObject = true; // se false, desabilita só o Image

    Image _img;

    void Awake() => _img = GetComponent<Image>();

    void OnEnable() => Apply();

    public void Apply()
    {
        var gm = GameManager.Instance;
        var currentId = gm ? gm.CurrentCharacterId : CharacterId.Male; // fallback seguro
        bool show = (currentId == targetId);

        if (disableGameObject)
            gameObject.SetActive(show);
        else if (_img)
            _img.enabled = show;
    }
}
