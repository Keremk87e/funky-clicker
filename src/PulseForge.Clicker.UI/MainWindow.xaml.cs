using System.Windows;
using PulseForge.Clicker.Application.ViewModels;

namespace PulseForge.Clicker.UI;

public partial class MainWindow : Window
{
    public MainWindow(MainViewModel vm)
    {
        InitializeComponent();
        DataContext = vm;
    }
}
