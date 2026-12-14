using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using PasswordGen;
using WinForms = System.Windows.Forms;

namespace ClickTest;

/// <summary>
/// Безоконная проверка кликабельности строк: продирается в визуальное дерево
/// MainWindow и поднимает MouseLeftButtonDown на первой строке вариантов и истории,
/// затем сверяет буфер обмена.
/// </summary>
public static class Program
{
    [STAThread]
    public static int Main()
    {
        // Отключаем трей/мьютекс в OnStartup: иначе при уже запущенном приложении
        // проверка единственности вызывает Shutdown() и роняет тест.
        PasswordGen.App.SuppressStartupForTests = true;

        var app = new PasswordGen.App();
        app.InitializeComponent();

        var window = new MainWindow();
        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.Left = -32000; window.Top = -32000; // полностью за пределами экранов
        window.Show();
        window.UpdateLayout();

        // Диспетчер берём у окна, а не у Application.Current: тот может стать null,
        // если приложение решит завершиться.
        var dispatcher = window.Dispatcher;

        int failed = 0;

        // 1. Клик по первой строке списка вариантов должен скопировать пароль.
        WinForms.Clipboard.SetText("SEN-1");
        var batchRow = FindFirstBorderIn(window, "BatchList", dispatcher);
        if (batchRow == null) { Console.WriteLine("FAIL: строка вариантов не найдена"); return 1; }
        RaiseClick(batchRow);
        string clip1 = WinForms.Clipboard.GetText();
        bool ok1 = clip1 != "SEN-1" && clip1.Length >= 4;
        Console.WriteLine((ok1 ? "PASS" : "FAIL") + $": клик по варианту → буфер [{Trunc(clip1)}]");
        if (!ok1) failed++;

        // 2. Клик по строке истории должен снова положить тот же пароль в буфер.
        WinForms.Clipboard.SetText("SEN-2");
        var historyRow = FindFirstBorderIn(window, "HistoryList", dispatcher);
        if (historyRow == null) { Console.WriteLine("FAIL: строка истории не найдена"); return 1; }
        RaiseClick(historyRow);
        string clip2 = WinForms.Clipboard.GetText();
        bool ok2 = clip2 == clip1;
        Console.WriteLine((ok2 ? "PASS" : "FAIL") + $": клик по истории → буфер [{Trunc(clip2)}]");
        if (!ok2) failed++;

        Console.WriteLine(failed == 0 ? "ВСЁ ЗЕЛЁНОЕ" : $"ПРОВАЛОВ: {failed}");
        return failed;
    }

    private static void RaiseClick(Border border)
    {
        Console.WriteLine($"   border: dataContext={border.DataContext?.GetType().Name ?? "<null>"}");
        var mouse = Mouse.PrimaryDevice;
        var args = new MouseButtonEventArgs(mouse, Environment.TickCount, MouseButton.Left)
        {
            RoutedEvent = UIElement.MouseLeftButtonDownEvent,
            Source = border,
        };
        border.RaiseEvent(args);
        Console.WriteLine($"   handled={args.Handled}");
    }

    private static Border? FindFirstBorderIn(DependencyObject root, string itemsControlName, System.Windows.Threading.Dispatcher dispatcher)
    {
        var list = FindByName(root, itemsControlName);
        if (list == null) return null;

        // Прокачиваем Dispatcher, пока контейнеры элементов не появятся в дереве.
        for (int attempt = 0; attempt < 200; attempt++)
        {
            var border = FindRealizedItemBorder(list);
            if (border != null) return border;
            dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.Background);
            (list as ItemsControl)?.UpdateLayout();
        }
        return null;
    }

    /// <summary>Ищет Border, являющийся элементом DataTemplate (его DataContext — данные строки).</summary>
    private static Border? FindRealizedItemBorder(DependencyObject root)
    {
        int count = VisualTreeHelper.GetChildrenCount(root);
        for (int i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is Border b && b.DataContext is Candidate or HistoryEntry) return b;
            if (FindRealizedItemBorder(child) is { } found) return found;
        }
        return null;
    }

    private static FrameworkElement? FindByName(DependencyObject root, string name)
    {
        int count = VisualTreeHelper.GetChildrenCount(root);
        for (int i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is FrameworkElement fe && fe.Name == name) return fe;
            if (FindByName(child, name) is { } found) return found;
        }
        return null;
    }

    private static string Trunc(string s) => s.Length <= 20 ? s : s[..20] + "…";
}
