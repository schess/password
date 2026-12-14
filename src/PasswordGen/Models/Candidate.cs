using System.ComponentModel;

namespace PasswordGen;

/// <summary>Один вариант пароля в списке; Copied подсвечивает тот, что ушёл в буфер.</summary>
public class Candidate : INotifyPropertyChanged
{
    private bool _copied;

    public Candidate(string value) => Value = value;

    public string Value { get; }

    public bool Copied
    {
        get => _copied;
        set
        {
            _copied = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Copied)));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}
