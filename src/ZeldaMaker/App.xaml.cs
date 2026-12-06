using System.Windows;

namespace ZeldaMaker;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if (e.Args.Length == 1 && e.Args[0] == "--smoke-test")
        {
            try
            {
                var window = new MainWindow();
                MainWindow = window;
                window.Show();
                window.Dispatcher.Invoke(
                    System.Windows.Threading.DispatcherPriority.ApplicationIdle,
                    new Action(() => { }));
                if (!window.IsLoaded || !window.IsVisible)
                    throw new InvalidOperationException("Foundation window did not load.");
                Shutdown(0);
            }
            catch
            {
                Shutdown(1);
            }
            return;
        }

        if (e.Args.Length != 0)
        {
            Shutdown(2);
            return;
        }

        MainWindow = new MainWindow();
        MainWindow.Show();
    }
}
