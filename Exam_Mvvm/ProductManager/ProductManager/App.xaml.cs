using System.Runtime.Serialization.DataContracts;
using System.Windows;
using ProductManager.Data;
using ProductManager.ViewModels;
using ProductManager.Views;

namespace ProductManager
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            const string connStr = "Data Source=products.db";

            await new DbInitializer(connStr).InitializeAsync();
            var repo = new ProductRepository(connStr);
            var vm = new MainViewModel(repo);
            var window = new MainWindow { DataContext = vm };
            window.Show();

            await vm.LoadCommand.ExecuteAsync(null);
        }
    }

}
