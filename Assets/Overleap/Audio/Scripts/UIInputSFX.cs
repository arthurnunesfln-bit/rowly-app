using UnityEngine;
using TMPro;
using System.Collections;

[RequireComponent(typeof(TMP_InputField))]
public class SimpleInputSFX : MonoBehaviour
{
    [SerializeField] private string sfxKey = "ui_type";

    private TMP_InputField input;
    private string lastText = "";

    void Awake()
    {
        input = GetComponent<TMP_InputField>();
        input.onSelect.AddListener(PlaySFX);
        input.onValueChanged.AddListener(OnChange);
    }

    void PlaySFX(string _) => AudioController.Instance.PlaySFX(sfxKey, 0.05f);

    void OnChange(string current)
    {
        if (!input.isFocused) return; // evita mudanças programáticas
        AudioController.Instance.PlaySFX(sfxKey, 0.1f);
        lastText = current;
    }
}


