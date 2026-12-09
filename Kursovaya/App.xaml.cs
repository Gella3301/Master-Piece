using System.Configuration;
using System.Data;
using System.Windows;

namespace Kursovaya
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            ShutdownMode = ShutdownMode.OnExplicitShutdown;

            LoginWindow loginWin = new LoginWindow();
            bool? result = loginWin.ShowDialog();

            if (result == true)
            {
                MainWindow mainWin = new MainWindow();
                this.MainWindow = mainWin;                      // назначаем главное окно приложения
                ShutdownMode = ShutdownMode.OnMainWindowClose;  // выходим, когда закроют главное окно
                mainWin.Show();
            }
            else
            {
                Shutdown();
            }
        }
    }

}
