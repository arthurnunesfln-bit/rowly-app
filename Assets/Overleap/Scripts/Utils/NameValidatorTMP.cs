using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;

[RequireComponent(typeof(TMP_InputField))]
public class NameValidatorTMP : MonoBehaviour
{
    [Header("Regras")]
    [SerializeField] int minLetters = 5;

    [Header("Cores")]
    [SerializeField] string validHex = "#0A4C7D"; // azul
    [SerializeField] string invalidHex = "#FF5659"; // vermelho
    [SerializeField] bool warnWhenEmpty = false;

    TMP_InputField _input;
    Color _valid, _invalid;

    public string NormalizedName => (_input?.text ?? "").Trim();
    public bool IsValid(out string reason)
    {
        reason = null;
        var letters = Regex.Matches(NormalizedName, @"\p{L}").Count; // conta somente letras (com acento)
        if (letters >= minLetters) return true;
        reason = $"Use pelo menos {minLetters} letras.";
        return false;
    }

    void Awake()
    {
        _input = GetComponent<TMP_InputField>();
        ColorUtility.TryParseHtmlString(validHex, out _valid);
        ColorUtility.TryParseHtmlString(invalidHex, out _invalid);

        _input.onValueChanged.AddListener(_ => ApplyColor());
        _input.onEndEdit.AddListener(_ => ApplyColor());
        ApplyColor();
    }

    void OnDestroy()
    {
        _input.onValueChanged.RemoveAllListeners();
        _input.onEndEdit.RemoveAllListeners();
    }

    void ApplyColor()
    {
        bool ok = IsValid(out _);
        bool empty = string.IsNullOrWhiteSpace(NormalizedName);
        var color = (!empty || warnWhenEmpty) && !ok ? _invalid : _valid;

        if (_input.textComponent) _input.textComponent.color = color;
        _input.caretColor = color;
        var sel = _input.selectionColor; sel.a = 0.25f; sel.r = color.r; sel.g = color.g; sel.b = color.b;
        _input.selectionColor = sel;
    }
}
