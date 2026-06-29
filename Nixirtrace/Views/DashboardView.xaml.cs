using System.Windows;
using System.Windows.Controls;
using Nixirtrace.Core;

namespace Nixirtrace.Views
{
    public partial class DashboardView : UserControl
    {
        public DashboardView()
        {
            InitializeComponent();
            TxtUser.Text = $"Logged in as: {AppState.CurrentUser?.Username}";
        }

        private void BtnLogout_Click(object sender, RoutedEventArgs e)
        {
            AppState.CurrentUser = null;
            if (Window.GetWindow(this) is MainWindow mainWindow)
            {
                mainWindow.NavigateTo(new LoginView());
            }
        }

        private void BtnMode1_Click(object sender, RoutedEventArgs e)
        {
            AppState.CurrentMode = AppState.ModeIRAndIndication;
            NavigateToScan();
        }

        private void BtnMode3_Click(object sender, RoutedEventArgs e)
        {
            AppState.CurrentMode = AppState.ModeCameraSubAssy;
            NavigateToScan();
        }

        private void BtnReports_Click(object sender, RoutedEventArgs e)
        {
            if (Window.GetWindow(this) is MainWindow mw)
                mw.NavigateTo(new ReportsView());
        }

        private void NavigateToScan()
        {
            if (Window.GetWindow(this) is MainWindow mainWindow)
                mainWindow.NavigateTo(new ScanView());
        }
    }
}
