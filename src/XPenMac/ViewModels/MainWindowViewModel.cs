using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Avalonia.Platform.Storage;

namespace XPenMac.ViewModels;

/// <summary>
/// Top-level view model for the main XPen window.
/// Commands are stubs during Phase 1; they will delegate to Controller
/// once the shared Controller is wired up in Phase 3.
/// </summary>
public class MainWindowViewModel : INotifyPropertyChanged
{
    // ── Observable state ─────────────────────────────────────────────────────

    private string _statusText = "Ready";
    public string StatusText
    {
        get => _statusText;
        set { _statusText = value; OnPropertyChanged(); }
    }

    private string? _selectedCourse;
    public string? SelectedCourse
    {
        get => _selectedCourse;
        set { _selectedCourse = value; OnPropertyChanged(); }
    }

    public ObservableCollection<string> Courses { get; } = new();

    public MapCanvasViewModel MapCanvasViewModel { get; } = new();

    // ── Commands ─────────────────────────────────────────────────────────────

    public ICommand NewEventCommand   => new RelayCommand(OnNewEvent);
    public ICommand OpenFileCommand   => new RelayCommand(OnOpenFile);
    public ICommand SaveCommand       => new RelayCommand(OnSave,    () => MapCanvasViewModel.HasMap);
    public ICommand SaveAsCommand     => new RelayCommand(OnSaveAs,  () => MapCanvasViewModel.HasMap);
    public ICommand UndoCommand       => new RelayCommand(OnUndo,    () => MapCanvasViewModel.HasMap);
    public ICommand RedoCommand       => new RelayCommand(OnRedo,    () => MapCanvasViewModel.HasMap);
    public ICommand ZoomInCommand     => new RelayCommand(OnZoomIn,  () => MapCanvasViewModel.HasMap);
    public ICommand ZoomOutCommand    => new RelayCommand(OnZoomOut, () => MapCanvasViewModel.HasMap);
    public ICommand FitMapCommand     => new RelayCommand(OnFitMap,  () => MapCanvasViewModel.HasMap);
    public ICommand PrintCommand      => new RelayCommand(OnPrint,   () => MapCanvasViewModel.HasMap);
    public ICommand ExportPdfCommand  => new RelayCommand(OnExportPdf, () => MapCanvasViewModel.HasMap);

    // ── Command implementations (Phase 1 stubs) ───────────────────────────────

    private void OnNewEvent()   => StatusText = "New event – not yet implemented";
    private void OnOpenFile()   => OpenFileAsync();
    private void OnSave()       => StatusText = "Save – not yet implemented";
    private void OnSaveAs()     => StatusText = "Save As – not yet implemented";
    private void OnUndo()       => StatusText = "Undo – not yet implemented";
    private void OnRedo()       => StatusText = "Redo – not yet implemented";
    private void OnZoomIn()     => MapCanvasViewModel.ZoomBy(1.25);
    private void OnZoomOut()    => MapCanvasViewModel.ZoomBy(0.8);
    private void OnFitMap()     => MapCanvasViewModel.FitMap();
    private void OnPrint()      => StatusText = "Print – not yet implemented";
    private void OnExportPdf()  => StatusText = "Export PDF – not yet implemented";

    private async void OpenFileAsync()
    {
        // Avalonia file picker – will work on macOS, Windows, Linux.
        var topLevel = Avalonia.Application.Current?.ApplicationLifetime is
            Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime dt
            ? dt.MainWindow
            : null;

        if (topLevel == null) return;

        var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Open XPen / Purple Pen event",
            AllowMultiple = false,
            FileTypeFilter =
            [
                new FilePickerFileType("XPen / Purple Pen event")
                {
                    Patterns = ["*.xpen", "*.ppen"],
                },
                new FilePickerFileType("All files") { Patterns = ["*"] },
            ]
        });

        if (files.Count == 0) return;

        var path = files[0].TryGetLocalPath();
        if (path == null) return;

        StatusText = $"Opening {System.IO.Path.GetFileName(path)}…";

        // Phase 1: hand off to MapCanvasViewModel for rendering validation.
        // Phase 3: delegate to Controller.OpenFile().
        await MapCanvasViewModel.LoadFileAsync(path);
        StatusText = $"Opened: {System.IO.Path.GetFileName(path)}";
    }

    // ── INotifyPropertyChanged ────────────────────────────────────────────────

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

/// <summary>Minimal ICommand implementation for ViewModel commands.</summary>
internal sealed class RelayCommand : ICommand
{
    private readonly Action _execute;
    private readonly Func<bool>? _canExecute;

    public RelayCommand(Action execute, Func<bool>? canExecute = null)
    {
        _execute    = execute;
        _canExecute = canExecute;
    }

    public bool CanExecute(object? parameter) => _canExecute?.Invoke() ?? true;
    public void Execute(object? parameter)    => _execute();
    public event EventHandler? CanExecuteChanged;
    public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}
