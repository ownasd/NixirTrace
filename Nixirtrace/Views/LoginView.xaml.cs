using System.Windows;
using System.Windows.Controls;
using Nixirtrace.Core;

namespace Nixirtrace.Views
{
    public partial class LoginView : UserControl
    {
        public LoginView()
        {
            InitializeComponent();
        }

        private void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            var user = DatabaseHelper.AuthenticateUser(TxtUsername.Text, TxtPassword.Password);
            if (user != null)
            {
                AppState.CurrentUser = user;
                if (Window.GetWindow(this) is MainWindow mainWindow)
                {
                    mainWindow.NavigateTo(new DashboardView());
                }
            }
            else
            {
                TxtError.Text = "Invalid Username or Password";
                TxtError.Visibility = Visibility.Visible;
            }
        }
        
        private void BtnSettings_Click(object sender, RoutedEventArgs e)
        {
            var bgColor = System.Windows.Media.Color.FromRgb(0x0F, 0x0F, 0x13);
            var cardColor = System.Windows.Media.Color.FromRgb(0x16, 0x16, 0x1F);
            var borderColor = System.Windows.Media.Color.FromRgb(0x2A, 0x2A, 0x3A);
            var accentColor = System.Windows.Media.Color.FromRgb(0x7C, 0x6A, 0xF7);
            var textColor = System.Windows.Media.Color.FromRgb(0xE8, 0xE8, 0xF0);
            var mutedColor = System.Windows.Media.Color.FromRgb(0x90, 0x90, 0xB0);

            var passwordWindow = new Window
            {
                Title = "Admin Access",
                Width = 380,
                Height = 240,
                MinHeight = 240,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                Background = new System.Windows.Media.SolidColorBrush(bgColor),
                WindowStyle = WindowStyle.ToolWindow,
                ResizeMode = ResizeMode.NoResize
            };

            var outerBorder = new Border
            {
                Background = new System.Windows.Media.SolidColorBrush(cardColor),
                BorderBrush = new System.Windows.Media.SolidColorBrush(borderColor),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Margin = new Thickness(16),
                Padding = new Thickness(24)
            };

            var stack = new StackPanel();

            // Icon + Title row
            var titlePanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 16) };
            titlePanel.Children.Add(new TextBlock
            {
                Text = "🔒",
                FontSize = 20,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 10, 0)
            });
            titlePanel.Children.Add(new TextBlock
            {
                Text = "Admin Access Required",
                Foreground = new System.Windows.Media.SolidColorBrush(textColor),
                FontSize = 16,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center
            });
            stack.Children.Add(titlePanel);

            // Label
            stack.Children.Add(new TextBlock
            {
                Text = "Enter admin password to access settings:",
                Foreground = new System.Windows.Media.SolidColorBrush(mutedColor),
                FontSize = 12,
                Margin = new Thickness(0, 0, 0, 8)
            });

            // Password box
            var passBorder = new Border
            {
                Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0x1C, 0x1C, 0x24)),
                BorderBrush = new System.Windows.Media.SolidColorBrush(borderColor),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(10, 0, 10, 0),
                Margin = new Thickness(0, 0, 0, 16)
            };
            var passBox = new PasswordBox
            {
                Height = 38,
                Background = System.Windows.Media.Brushes.Transparent,
                Foreground = new System.Windows.Media.SolidColorBrush(textColor),
                CaretBrush = new System.Windows.Media.SolidColorBrush(accentColor),
                BorderThickness = new Thickness(0),
                FontSize = 13,
                VerticalContentAlignment = VerticalAlignment.Center
            };
            passBorder.Child = passBox;
            stack.Children.Add(passBorder);

            // Error label (hidden initially)
            var errLabel = new TextBlock
            {
                Text = "❌ Incorrect password. Try again.",
                Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0xFF, 0x55, 0x55)),
                FontSize = 12,
                Margin = new Thickness(0, 0, 0, 10),
                Visibility = Visibility.Collapsed
            };
            stack.Children.Add(errLabel);

            // Button
            var btnBorder = new Border
            {
                Background = new System.Windows.Media.SolidColorBrush(accentColor),
                CornerRadius = new CornerRadius(6)
            };
            var btn = new Button
            {
                Content = "Unlock Settings",
                Height = 38,
                Background = System.Windows.Media.Brushes.Transparent,
                Foreground = System.Windows.Media.Brushes.White,
                BorderThickness = new Thickness(0),
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Cursor = System.Windows.Input.Cursors.Hand
            };
            btn.Click += (s, ev) =>
            {
                if (passBox.Password == SettingsManager.Current.AdminPassword)
                {
                    errLabel.Visibility = Visibility.Collapsed;
                    passwordWindow.DialogResult = true;
                    passwordWindow.Close();
                }
                else
                {
                    errLabel.Visibility = Visibility.Visible;
                    passBox.Clear();
                    passBox.Focus();
                }
            };
            btnBorder.Child = btn;
            stack.Children.Add(btnBorder);

            outerBorder.Child = stack;
            passwordWindow.Content = outerBorder;

            // Allow Enter key to submit
            passBox.KeyDown += (s, ev) =>
            {
                if (ev.Key == System.Windows.Input.Key.Enter)
                    btn.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            };

            if (passwordWindow.ShowDialog() == true)
            {
                if (Window.GetWindow(this) is MainWindow mainWindow)
                {
                    mainWindow.NavigateTo(new SettingsView());
                }
            }
        }
    }
}
