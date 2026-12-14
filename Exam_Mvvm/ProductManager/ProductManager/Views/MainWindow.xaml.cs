
using ProductManager.ViewModels;
using System.Printing;
using System.Runtime.Intrinsics.X86;
using System.Windows;

namespace ProductManager.Views
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private MainViewModel mainViewModel;
        public MainWindow(MainViewModel _vm)
        {
            InitializeComponent();
            DataContext = _vm;
            mainViewModel = _vm;
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            var isClose = mainViewModel.CanClose();
            e.Cancel = !isClose;
        }
    }
}