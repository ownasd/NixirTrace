using System.Windows;
using Nixirtrace.Core;

namespace Nixirtrace
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            
            // Initialize Core Systems
            SettingsManager.Load();
            DatabaseHelper.InitializeDatabase();
        }
    }
}
