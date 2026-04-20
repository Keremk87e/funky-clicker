using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace PulseForge.Clicker.Application.ViewModels;

public abstract class ViewModelBase : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected bool Set<T>(ref T field, T value, [CallerMemberName] string? member = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(member));
        return true;
    }

    protected void Raise([CallerMemberName] string? member = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(member));
}
