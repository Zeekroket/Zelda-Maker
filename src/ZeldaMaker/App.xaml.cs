using System.Windows;
using System.IO;
using ZeldaMaker.Core;
using ZeldaMaker.GameBoy;

namespace ZeldaMaker;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if (e.Args.Length == 1 && (e.Args[0] is "--smoke-test" or "--smoke-test-installed" or "--smoke-test-portable"))
        {
            try
            {
                var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                var paths = StoragePaths.Resolve(AppContext.BaseDirectory, local);
                if (e.Args[0] == "--smoke-test-portable" &&
                    (paths.Mode != "portable" || paths.Root != Path.GetFullPath(AppContext.BaseDirectory)))
                    throw new InvalidOperationException("Portable mode mismatch.");
                if (e.Args[0] == "--smoke-test-installed" &&
                    (paths.Mode != "installed" || paths.Root != Path.Combine(local, "Zeekroket", "Zelda-Maker")))
                    throw new InvalidOperationException("Installed mode mismatch.");
                // Exercise both published first-party libraries in every packaged smoke test.
                var session = new EditorSession(new ProjectState(new ProjectId(Guid.NewGuid())),
                    LinkAwakeningDxProfile.DefaultEditorRoom);
                if (session.CurrentRoom.Room != 0xA2 || session.CanUndo || session.CanRedo)
                    throw new InvalidOperationException("Editor core initialization failed.");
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

        try
        {
            _ = StoragePaths.Resolve(AppContext.BaseDirectory,
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Zelda Maker", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
            return;
        }
        MainWindow = new MainWindow();
        MainWindow.Show();
    }
}
