using System.Windows;
using System.Windows.Controls;
using Nixirtrace.Core;

namespace Nixirtrace.Views
{
    public partial class SettingsView : UserControl
    {
        public SettingsView()
        {
            InitializeComponent();
            LoadSettings();
            LoadUsers();
        }

        private void LoadSettings()
        {
            TxtFirebaseUrl.Text = SettingsManager.Current.FirebaseUrl;
            TxtIrCode.Text = SettingsManager.Current.IrValidationCode;
            TxtIndCode.Text = SettingsManager.Current.IndicationValidationCode;
            TxtCamCode.Text = SettingsManager.Current.CameraValidationCode;
            TxtAdminPass.Password = SettingsManager.Current.AdminPassword;
            TxtMinQrLen.Text = SettingsManager.Current.MinQrLength.ToString();
            TxtMaxQrLen.Text = SettingsManager.Current.MaxQrLength.ToString();
        }

        private void LoadUsers()
        {
            DataGridUsers.ItemsSource = DatabaseHelper.GetAllUsers();
        }

        private void BtnBack_Click(object sender, RoutedEventArgs e)
        {
            if (Window.GetWindow(this) is MainWindow mainWindow)
            {
                mainWindow.NavigateTo(new LoginView());
            }
        }

        private void BtnSaveUrl_Click(object sender, RoutedEventArgs e)
        {
            SettingsManager.Current.FirebaseUrl = TxtFirebaseUrl.Text;
            SettingsManager.Save();
            TxtUrlStatus.Text = "Saved!";
            TxtUrlStatus.Visibility = Visibility.Visible;
        }

        private void BtnSaveQR_Click(object sender, RoutedEventArgs e)
        {
            SettingsManager.Current.IrValidationCode = TxtIrCode.Text.Trim();
            SettingsManager.Current.IndicationValidationCode = TxtIndCode.Text.Trim();
            SettingsManager.Current.CameraValidationCode = TxtCamCode.Text.Trim();
            SettingsManager.Save();
            TxtQRStatus.Text = "QR Settings Saved!";
            TxtQRStatus.Visibility = Visibility.Visible;
        }

        private void BtnUpdatePass_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(TxtAdminPass.Password))
            {
                TxtPassStatus.Text = "Password cannot be empty!";
                TxtPassStatus.Foreground = System.Windows.Media.Brushes.Red;
                TxtPassStatus.Visibility = Visibility.Visible;
                return;
            }

            SettingsManager.Current.AdminPassword = TxtAdminPass.Password;
            SettingsManager.Save();
            TxtPassStatus.Text = "Admin Password Updated!";
            TxtPassStatus.Foreground = System.Windows.Media.Brushes.LightGreen;
            TxtPassStatus.Visibility = Visibility.Visible;
        }

        private void BtnSaveLengths_Click(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(TxtMinQrLen.Text, out int minLen) || minLen < 1)
            {
                TxtLenStatus.Text = "Invalid Min length!";
                TxtLenStatus.Foreground = System.Windows.Media.Brushes.Red;
                TxtLenStatus.Visibility = Visibility.Visible;
                return;
            }
            if (!int.TryParse(TxtMaxQrLen.Text, out int maxLen) || maxLen < minLen)
            {
                TxtLenStatus.Text = "Invalid Max length (must be >= Min)!";
                TxtLenStatus.Foreground = System.Windows.Media.Brushes.Red;
                TxtLenStatus.Visibility = Visibility.Visible;
                return;
            }

            SettingsManager.Current.MinQrLength = minLen;
            SettingsManager.Current.MaxQrLength = maxLen;
            SettingsManager.Save();
            TxtLenStatus.Text = $"Saved! QR must be {minLen}–{maxLen} chars.";
            TxtLenStatus.Foreground = System.Windows.Media.Brushes.LightGreen;
            TxtLenStatus.Visibility = Visibility.Visible;
        }

        private async void BtnMigrateData_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show("Are you sure you want to migrate old records to the new format? This will cleanup underscored keys in Firebase.", 
                "Confirm Migration", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;

            BtnMigrate.IsEnabled = false;
            TxtMigrateStatus.Text = "Migrating... Please wait.";
            TxtMigrateStatus.Foreground = System.Windows.Media.Brushes.Yellow;
            TxtMigrateStatus.Visibility = Visibility.Visible;

            string[] nodes = { AppState.ModeIRPcba, AppState.ModeIRIndication, AppState.ModeCameraSubAssy };
            int totalMigrated = 0;
            int totalFailed = 0;

            foreach (var node in nodes)
            {
                var (migrated, failed) = await FirebaseHelper.MigrateNodeDataAsync(node);
                totalMigrated += migrated;
                totalFailed += failed;
            }

            TxtMigrateStatus.Text = $"Migration Finished! {totalMigrated} moved, {totalFailed} failed.";
            TxtMigrateStatus.Foreground = System.Windows.Media.Brushes.LightGreen;
            BtnMigrate.IsEnabled = true;
        }

        private void BtnAddUser_Click(object sender, RoutedEventArgs e)
        {
            string username = TxtNewUsername.Text.Trim();
            string password = TxtNewPassword.Password;
            string role = (CmbNewRole.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Operator";

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                TxtUserStatus.Text = "Fields cannot be empty";
                TxtUserStatus.Foreground = System.Windows.Media.Brushes.Red;
                TxtUserStatus.Visibility = Visibility.Visible;
                return;
            }

            try
            {
                DatabaseHelper.AddUser(username, password, role);
                TxtUserStatus.Text = "User Added!";
                TxtUserStatus.Foreground = System.Windows.Media.Brushes.LightGreen;
                TxtUserStatus.Visibility = Visibility.Visible;
                
                TxtNewUsername.Clear();
                TxtNewPassword.Clear();
                LoadUsers();
            }
            catch (System.Exception ex)
            {
                TxtUserStatus.Text = "Error: " + ex.Message;
                TxtUserStatus.Foreground = System.Windows.Media.Brushes.Red;
                TxtUserStatus.Visibility = Visibility.Visible;
            }
        }

        private void BtnDeleteUser_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.CommandParameter is int id)
            {
                DatabaseHelper.DeleteUser(id);
                LoadUsers();
            }
        }
    }
}
