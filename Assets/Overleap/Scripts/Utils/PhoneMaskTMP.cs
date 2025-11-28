using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;

[RequireComponent(typeof(TMP_InputField))]
public class PhoneMaskTMP : MonoBehaviour
{
    [Header("Aparência")]
    [SerializeField] Color validColor = new Color(0.04f, 0.30f, 0.49f); // #0A4C7D
    [SerializeField] Color invalidColor = new Color(1.00f, 0.34f, 0.35f); // #FF5659
    [SerializeField] bool warnWhenEmpty = false;
    [SerializeField] bool formatOnBlur = true;

    TMP_InputField input;
    string digits = "";   // sempre só números (DDD+9)
    bool hasFocus = false;

    public bool IsValid
    {
        get { return digits.Length >= 10 && digits[2] == '9'; }
    }

    public string NormalizedE164
    {
        get { return IsValid ? "+55" + digits : null; }
    }

    void Awake()
    {
        input = GetComponent<TMP_InputField>();
        // No Inspector, deixe:
        // Content Type: Custom | Character Validation: Digit | Character Limit: 11
        input.onSelect.AddListener(OnFocusGained);
        input.onDeselect.AddListener(OnFocusLost);
        input.onValueChanged.AddListener(OnChanged);

        // estado inicial (se veio algo do prefab)
        digits = ExtractDigits(input.text);
        ApplyColor();
        if (!input.isFocused && formatOnBlur)
            input.SetTextWithoutNotify(FormatMask(digits));
    }

    void OnDestroy()
    {
        input.onSelect.RemoveListener(OnFocusGained);
        input.onDeselect.RemoveListener(OnFocusLost);
        input.onValueChanged.RemoveListener(OnChanged);
    }

    void OnFocusGained(string _)
    {
        hasFocus = true;
        // volta para apenas dígitos (edição fácil)
        input.SetTextWithoutNotify(digits);
        input.caretPosition = input.text.Length;
        input.stringPosition = input.caretPosition;
    }

    void OnFocusLost(string _)
    {
        hasFocus = false;
        if (formatOnBlur)
            input.SetTextWithoutNotify(FormatMask(digits)); // aplica máscara só ao sair
        ApplyColor();
    }

    void OnChanged(string raw)
    {
        // sempre guarda só os dígitos; corta "55" colado e limita a 11
        string d = ExtractDigits(raw);
        if (d.StartsWith("55") && d.Length > 11) d = d.Substring(2);
        if (d.Length > 11) d = d.Substring(0, 11);
        digits = d;

        // enquanto digita, mantemos só dígitos (não reescreve caret com máscara)
        if (hasFocus && input.text != digits)
        {
            int caret = Mathf.Clamp(input.caretPosition, 0, input.text.Length);
            input.SetTextWithoutNotify(digits);
            input.caretPosition = Mathf.Min(caret, input.text.Length);
            input.stringPosition = input.caretPosition;
        }

        ApplyColor();
    }

    void ApplyColor()
    {
        bool empty = string.IsNullOrEmpty(digits);
        Color c = (!empty || warnWhenEmpty) && !IsValid ? invalidColor : validColor;

        if (input.textComponent) input.textComponent.color = c;
        input.caretColor = c;
        var sel = input.selectionColor; sel.a = 0.25f; sel.r = c.r; sel.g = c.g; sel.b = c.b;
        input.selectionColor = sel;
    }

    static string ExtractDigits(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        return Regex.Replace(s, @"\D", "");
    }

    static string FormatMask(string d)
    {
        if (string.IsNullOrEmpty(d)) return "";
        if (d.Length <= 2) return "(" + d;
        string ddd = d.Substring(0, 2);
        string num = d.Substring(2);
        if (num.Length <= 5) return "(" + ddd + ") " + num; // até 9____
        if (num.Length <= 9) return "(" + ddd + ") " + num.Substring(0, 5) + "-" + num.Substring(5);
        return "(" + ddd + ") " + num.Substring(0, 5) + "-" + num.Substring(5, 4);
    }
}