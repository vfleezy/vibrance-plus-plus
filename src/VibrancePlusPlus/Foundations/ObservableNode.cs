using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace VibrancePlusPlus.Foundations;

public abstract class ObservableNode : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected void Notify([CallerMemberName] string? member = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(member));

    protected bool Assign<T>(ref T slot, T candidate, [CallerMemberName] string? member = null)
    {
        if (EqualityComparer<T>.Default.Equals(slot, candidate)) return false;

        slot = candidate;
        Notify(member);
        return true;
    }
}

public sealed class RelayAction : ICommand
{
    private readonly Action<object?> _run;
    private readonly Func<object?, bool>? _allowed;

    public RelayAction(Action<object?> run, Func<object?, bool>? allowed = null)
    {
        _run = run;
        _allowed = allowed;
    }

    public RelayAction(Action run, Func<bool>? allowed = null)
        : this(_ => run(), allowed is null ? null : _ => allowed()) { }

    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }

    public bool CanExecute(object? parameter) => _allowed?.Invoke(parameter) ?? true;

    public void Execute(object? parameter) => _run(parameter);
}
