using System.ComponentModel;

namespace PasswordGen;

/// <summary>Запись истории скопированных паролей; Newest — самая свежая (верхняя).</summary>
public class HistoryEntry : INotifyPropertyChanged
{
    private bool _newest;

    public HistoryEntry(string value) => Value = value;

    public string Value { get; }

    public bool Newest
    {
        get => _newest;
        set
        {
            _newest = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Newest)));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}
