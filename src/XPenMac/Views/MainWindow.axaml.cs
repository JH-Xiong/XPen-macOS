using Avalonia.Controls;
using XPenMac.ViewModels;

namespace XPenMac.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContext = new MainWindowViewModel();
    }
}
