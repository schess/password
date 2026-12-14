using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace PasswordGen;

public partial class MainWindow : Window
{
    private const int HotkeyId = 0xC0DE;
    private const int WmHotkey = 0x0312; // WM_HOTKEY
    private const uint ModAlt = 0x0001;
    private const uint ModControl = 0x0002;

    private const int MinPasswordLength = 4;
    private const int MaxPasswordLength = 128;
    private const int BatchSize = 10;
    private const int HistorySize = 5;

    private readonly AppSettings _settings = AppSettingsStore.Settings;
    private readonly ObservableCollection<Candidate> _batch = new();
    private readonly ObservableCollection<HistoryEntry> _history = new();

    private bool _ready;
    private bool _suppressStartupEvent;
    private IntPtr _hwnd = IntPtr.Zero;
    private DispatcherTimer? _statusTimer;
    private DispatcherTimer? _saveTimer;

    /// <summary>Если true — закрытие окна завершает работу приложения (выход из трея).</summary>
    public bool AllowClose { get; set; }

    public MainWindow()
    {
        InitializeComponent();
        BatchList.ItemsSource = _batch;
        HistoryList.ItemsSource = _history;

        ChkDigits.IsChecked = _settings.Digits;
        ChkUpper.IsChecked = _settings.Upper;
        ChkLower.IsChecked = _settings.Lower;
        ChkSpecial.IsChecked = _settings.Special;
        LengthBox.Text = Math.Clamp(_settings.Length, MinPasswordLength, MaxPasswordLength).ToString();

        _suppressStartupEvent = true;
        StartupToggle.IsChecked = SafeStartupEnabled();
        _suppressStartupEvent = false;

        _ready = true;
        Generate();
    }

    // ---------- Генерация и копирование ----------

    /// <summary>Генерирует новую партию из 10 вариантов.</summary>
    public void Generate()
    {
        _batch.Clear();

        if (HasAnySet())
        {
            int length = ParseLength();
            for (int i = 0; i < BatchSize; i++)
            {
                _batch.Add(new Candidate(PasswordService.Generate(
                    length,
                    ChkDigits.IsChecked == true,
                    ChkUpper.IsChecked == true,
                    ChkLower.IsChecked == true,
                    ChkSpecial.IsChecked == true)));
            }
        }

        UpdateEmptyHint();

        var flash = new DoubleAnimation(0.35, 1.0, TimeSpan.FromMilliseconds(160))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
        };
        BatchScroll.BeginAnimation(OpacityProperty, flash);
    }

    /// <summary>Генерирует партию и копирует первый пароль. Возвращает true, если удалось.</summary>
    public bool GenerateAndCopyLatest()
    {
        Generate();
        if (_batch.Count == 0) return false;
        Copy(_batch[0]);
        return true;
    }

    private void CopyFirst()
    {
        if (_batch.Count > 0) Copy(_batch[0]);
    }

    /// <summary>Копирует вариант в буфер и добавляет его в историю копирований.</summary>
    private void Copy(Candidate candidate)
    {
        ClipboardUtil.SetText(candidate.Value);

        foreach (var item in _batch)
            item.Copied = ReferenceEquals(item, candidate);

        AddHistory(candidate.Value);
        ShowStatus("Скопировано ✓");
    }

    /// <summary>Ставит пароль наверх истории; в памяти держим последние HistorySize записей.</summary>
    private void AddHistory(string value)
    {
        var existing = _history.FirstOrDefault(h => h.Value == value);
        if (existing != null) _history.Remove(existing);

        _history.Insert(0, new HistoryEntry(value));
        while (_history.Count > HistorySize) _history.RemoveAt(_history.Count - 1);

        for (int i = 0; i < _history.Count; i++)
            _history[i].Newest = i == 0;

        UpdateHistoryHint();
    }

    // ---------- Окно: показать / спрятать ----------

    public void ToggleWindow()
    {
        if (IsVisible)
        {
            Hide();
        }
        else
        {
            Show();
            Activate();
            Topmost = true;
            Topmost = false;
            Focus();
        }
    }

    // ---------- Обработчики UI ----------

    private void GenerateButton_Click(object sender, RoutedEventArgs e) => Generate();

    private void Candidate_Click(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: Candidate candidate })
        {
            e.Handled = true;
            Copy(candidate);
        }
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Hide();

    private void HistoryRow_Click(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: HistoryEntry entry })
        {
            e.Handled = true;
            ClipboardUtil.SetText(entry.Value);
            AddHistory(entry.Value);
            ShowStatus("Скопировано ✓");
        }
    }

    private void ClearHistory_Click(object sender, RoutedEventArgs e)
    {
        _history.Clear();
        UpdateHistoryHint();
    }

    private void StartupToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (!_ready || _suppressStartupEvent) return;

        bool enable = StartupToggle.IsChecked == true;
        try
        {
            StartupUtil.Set(enable);
            ShowStatus(enable ? "Автозапуск включён ✓" : "Автозапуск выключен");
        }
        catch
        {
            _suppressStartupEvent = true;
            StartupToggle.IsChecked = !enable;
            _suppressStartupEvent = false;
            ShowStatus("Не удалось изменить автозапуск");
        }
    }

    private static bool SafeStartupEnabled()
    {
        try { return StartupUtil.IsEnabled(); }
        catch { return false; }
    }

    private void LengthBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        e.Handled = !int.TryParse(e.Text, out _);
    }

    private void LengthBox_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            CommitLength();
            Keyboard.ClearFocus();
            e.Handled = true;
        }
    }

    private void LengthBox_LostFocus(object sender, RoutedEventArgs e) => CommitLength();

    private void Set_Changed(object sender, RoutedEventArgs e)
    {
        if (!_ready) return;
        SaveSettingsSoon();
        Generate();
    }

    private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
        {
            try { DragMove(); }
            catch (InvalidOperationException) { }
        }
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Hide();
            e.Handled = true;
        }
        else if (e.OriginalSource is not TextBox &&
                 (e.Key == Key.Enter ||
                  (e.Key == Key.C && Keyboard.Modifiers == ModifierKeys.Control)))
        {
            CopyFirst();
            e.Handled = true;
        }
    }

    private void Window_Deactivated(object? sender, EventArgs e)
    {
        if (_settings.HideOnBlur && IsVisible) Hide();
    }

    private void Window_Closing(object sender, CancelEventArgs e)
    {
        SaveSettings();
        if (!AllowClose)
        {
            e.Cancel = true;
            Hide();
            return;
        }

        if (_hwnd != IntPtr.Zero) UnregisterHotKey(_hwnd, HotkeyId);
    }

    // ---------- Глобальная горячая клавиша Ctrl+Alt+P ----------

    private void Window_SourceInitialized(object? sender, EventArgs e)
    {
        _hwnd = new WindowInteropHelper(this).Handle;
        RegisterHotKey(_hwnd, HotkeyId, ModControl | ModAlt, 0x50); // 'P'
        if (HwndSource.FromHwnd(_hwnd) is { } source)
            source.AddHook(WndProc);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WmHotkey && wParam.ToInt32() == HotkeyId)
        {
            ToggleWindow();
            handled = true;
        }
        return IntPtr.Zero;
    }

    [DllImport("user32.dll")]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    // ---------- Служебное ----------

    private bool HasAnySet()
    {
        return ChkDigits.IsChecked == true || ChkUpper.IsChecked == true
            || ChkLower.IsChecked == true || ChkSpecial.IsChecked == true;
    }

    private int ParseLength()
    {
        return int.TryParse(LengthBox.Text, out int length)
            ? Math.Clamp(length, MinPasswordLength, MaxPasswordLength)
            : _settings.Length;
    }

    private void CommitLength()
    {
        int length = ParseLength();
        LengthBox.Text = length.ToString();
        if (length != _settings.Length)
        {
            SaveSettingsSoon();
            Generate();
        }
    }

    private void UpdateEmptyHint()
    {
        if (_batch.Count == 0)
        {
            EmptyListText.Text = HasAnySet()
                ? "Нет вариантов — нажмите «Создать»"
                : "Выберите хотя бы один набор символов";
        }
        EmptyListText.Visibility = _batch.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void UpdateHistoryHint()
    {
        EmptyHistoryText.Visibility = _history.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void ShowStatus(string message)
    {
        StatusText.Text = message;
        StatusText.Visibility = Visibility.Visible;

        if (_statusTimer == null)
        {
            _statusTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1600) };
            _statusTimer.Tick += (s, _) =>
            {
                if (s is DispatcherTimer t) t.Stop();
                StatusText.Visibility = Visibility.Collapsed;
            };
        }
        _statusTimer.Stop();
        _statusTimer.Start();
    }

    private void SaveSettingsSoon()
    {
        if (_saveTimer == null)
        {
            _saveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
            _saveTimer.Tick += (s, _) =>
            {
                if (s is DispatcherTimer t) t.Stop();
                SaveSettings();
            };
        }
        _saveTimer.Stop();
        _saveTimer.Start();
    }

    private void SaveSettings()
    {
        if (!_ready) return;
        _settings.Length = ParseLength();
        _settings.Digits = ChkDigits.IsChecked == true;
        _settings.Upper = ChkUpper.IsChecked == true;
        _settings.Lower = ChkLower.IsChecked == true;
        _settings.Special = ChkSpecial.IsChecked == true;
        AppSettingsStore.Save();
    }
}
