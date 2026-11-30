using Avalonia.Controls;
using Avalonia.Input;
using Wdc.Cube;
using WdcStore.I18n;
using WdcStore.Presentation.Modules;
using WdcStore.Scopes;

namespace WdcStore.Avalonia.Views;

/// <summary>The window: the application's scope, with no navigation bar; Alt+←/→ still walk the in-memory history.</summary>
public sealed partial class MainWindow : Window
{
    private readonly MemoryHistoryManager _history;

    public MainWindow()
        : this(null!, new MemoryHistoryManager())
    {
    }

    public MainWindow(RootPresenter presenter, MemoryHistoryManager history)
    {
        InitializeComponent();
        Title = $"{Messages.Current.Text(Texts.CommonAppName())} · Cube Avalonia";
        _history = history;
        Body.Content = presenter?.Scope;
        KeyDown += OnKey;
    }

    private void OnKey(object? sender, KeyEventArgs e)
    {
        if (e.KeyModifiers == KeyModifiers.Alt && e.Key is Key.Left or Key.Right)
        {
            _ = e.Key == Key.Left ? _history.GoBack() : _history.GoForward();
            e.Handled = true;
        }
    }
}
