

using System.Windows;

namespace ProductManager.Service
{
    public class DialogService : IDialogService
    {
        public bool Confirm(string message, string title)
        {
            var result = MessageBox.Show(message,title, MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes)
            {
                return true;
            } else
            {
                return false;
            }
        }
    }
}
