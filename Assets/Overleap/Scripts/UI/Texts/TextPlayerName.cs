using TMPro;
using UnityEngine;

[RequireComponent(typeof(TMP_Text))]
public class TextPlayerName : MonoBehaviour
{
    [SerializeField] string fallback = "Jogador";

    TMP_Text nameText;

    void Awake() => nameText = GetComponent<TMP_Text>();
    void OnEnable() => Refresh();   // atualiza ao abrir/voltar pra tela

    public void Refresh()
    {
        var gm = GameManager.Instance;
        string display = (gm != null && !string.IsNullOrWhiteSpace(gm.DisplayName))
            ? gm.DisplayName
            : fallback;

        nameText.SetText(display);
    }
}