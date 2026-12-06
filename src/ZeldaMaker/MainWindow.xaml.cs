using System.Windows;

namespace ZeldaMaker;

public partial class MainWindow : Window
{
    public MainWindow() => InitializeComponent();

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
