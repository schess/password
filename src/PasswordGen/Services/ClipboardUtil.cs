using System.Threading;
using System.Windows;

namespace PasswordGen;

/// <summary>
/// Запись в буфер обмена с повторными попытками (буфер часто бывает занят другими процессами).
/// </summary>
public static class ClipboardUtil
{
    public static void SetText(string text)
    {
        for (int attempt = 0; attempt < 6; attempt++)
        {
            try
            {
                Clipboard.SetDataObject(text, true);
                return;
            }
            catch
            {
                Thread.Sleep(40);
            }
        }
    }
}
