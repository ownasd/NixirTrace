using System.Windows;
using System.Windows.Controls;
using Nixirtrace.Views;

namespace Nixirtrace
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            NavigateTo(new LoginView());
        }

        public void NavigateTo(UserControl view)
        {
            MainContent.Content = view;
        }
    }
}