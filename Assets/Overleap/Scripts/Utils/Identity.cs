using System;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

public static class Identity
{
    public static string NormalizePhoneToE164(string input, string defaultCountryCode = "+55")
    {
        var digits = Regex.Replace(input ?? "", @"\D+", "");
        if (digits.StartsWith("55") && (digits.Length == 12 || digits.Length == 13)) return "+" + digits;
        if (digits.Length == 10 || digits.Length == 11) return defaultCountryCode + digits;
        return defaultCountryCode + digits;
    }

    public static string GenerateCode(int length = 4)
    {
        const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        var rnd = new System.Random();
        return new string(Enumerable.Repeat(chars, length).Select(s => s[rnd.Next(s.Length)]).ToArray());
    }

    public static string ColorToHex(Color c) => ColorUtility.ToHtmlStringRGBA(c);
    public static bool TryHexToColor(string hex, out Color col) => ColorUtility.TryParseHtmlString(hex, out col);
}
