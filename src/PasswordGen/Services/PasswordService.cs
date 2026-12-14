using System.Collections.Generic;
using System.Security.Cryptography;

namespace PasswordGen;

/// <summary>
/// Криптостойкая генерация паролей. Наборы символов — как на onlinepasswordgenerator.ru.
/// </summary>
public static class PasswordService
{
    public const string Digits = "0123456789";
    public const string Upper = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
    public const string Lower = "abcdefghijklmnopqrstuvwxyz";

    /// <summary>
    /// «Безопасные» спецсимволы — принимаются практически всеми сайтами и приложениями.
    /// Исключены конфликтующие: * ? (маски и URL), % (URL-кодирование), ~ (ряд приложений),
    /// а также кавычки, &lt;, &gt;, \, |, пробел и прочие проблемные символы.
    /// </summary>
    public const string Special = "!@#$()[]-_";

    public static string Generate(int length, bool digits, bool upper, bool lower, bool special)
    {
        var pools = new List<string>();
        if (digits) pools.Add(Digits);
        if (upper) pools.Add(Upper);
        if (lower) pools.Add(Lower);
        if (special) pools.Add(Special);
        if (pools.Count == 0) return string.Empty;

        var all = string.Concat(pools);
        var chars = new char[length];

        for (int i = 0; i < length; i++)
            chars[i] = all[RandomNumberGenerator.GetInt32(all.Length)];

        // Гарантируем минимум один символ из каждого выбранного набора.
        for (int i = 0; i < pools.Count && i < length; i++)
            chars[i] = pools[i][RandomNumberGenerator.GetInt32(pools[i].Length)];

        Shuffle(chars);
        return new string(chars);
    }

    private static void Shuffle(char[] a)
    {
        for (int i = a.Length - 1; i > 0; i--)
        {
            int j = RandomNumberGenerator.GetInt32(i + 1);
            (a[i], a[j]) = (a[j], a[i]);
        }
    }
}
