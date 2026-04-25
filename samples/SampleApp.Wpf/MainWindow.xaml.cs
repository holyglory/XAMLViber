using System.Windows;

namespace SampleApp.Wpf;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;

    public MainWindow()
    {
        InitializeComponent();
        _viewModel = new MainViewModel();
        DataContext = _viewModel;
        GreetButton.Click += GreetButton_Click;
    }

    private void GreetButton_Click(object sender, RoutedEventArgs e)
    {
        var greeting = $"Hello, {_viewModel.Name}!";
        _viewModel.Greeting = greeting;
        _viewModel.History.Add(greeting);
    }
}
