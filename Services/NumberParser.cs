using System.Globalization;

namespace ControlMantenimientoAutomotriz.Services;

internal static class NumberParser
{
    // El odómetro se captura como entero: separadores de miles nunca se interpretan como decimales.
    public static bool TryParseKilometers(string? text, out double value)
    {
        var raw = (text ?? string.Empty).Trim().Replace(" ", "");
        value = 0;
        if (raw.Length == 0 || raw.Any(c => !char.IsDigit(c) && c is not ',' and not '.')) return false;
        var groups = raw.Split(new[] { ',', '.' });
        if (groups.Length > 1 && (groups[0].Length == 0 || groups.Skip(1).Any(group => group.Length != 3))) return false;
        var digits = string.Concat(groups);
        return double.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out value);
    }

    public static bool TryParseDecimal(string? text, out double value)
    {
        var raw = (text ?? string.Empty).Trim().Replace("$", "").Replace(" ", "");
        value = 0;
        if (raw.Length == 0) return false;
        var lastComma = raw.LastIndexOf(',');
        var lastDot = raw.LastIndexOf('.');
        var decimalSeparator = Math.Max(lastComma, lastDot);
        if (decimalSeparator >= 0 && raw.Length - decimalSeparator - 1 == 3)
            raw = raw.Replace(",", "").Replace(".", "");
        else if (decimalSeparator >= 0)
        {
            var integer = raw[..decimalSeparator].Replace(",", "").Replace(".", "");
            raw = integer + "." + raw[(decimalSeparator + 1)..];
        }
        return double.TryParse(raw, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign,
            CultureInfo.InvariantCulture, out value);
    }
}
