using System.Runtime.Serialization.DataContracts;
using System.Security.Cryptography.X509Certificates;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using ProductManager.Data;
using ProductManager.Service;
using ProductManager.ViewModels;
using ProductManager.Views;

namespace ProductManager
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        public static IServiceProvider di;

        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            const string connStr = "Data Source=products.db";

            await new DbInitializer(connStr).InitializeAsync();

            var services = new ServiceCollection();
            services.AddSingleton<IProductRepository>(sp => new ProductRepository(connStr));
            services.AddTransient<MainViewModel>();
            services.AddTransient<MainWindow>();
            services.AddSingleton<IDialogService, DialogService>();
            di = services.BuildServiceProvider();


            var window = di.GetRequiredService<MainWindow>();
            window.Show();            
            if (window.DataContext is MainViewModel mv) await mv.LoadCommand.ExecuteAsync(null); 

            //var repo = new ProductRepository(connStr);
            //var vm = new MainViewModel(repo);
            //var vm = di.GetRequiredService<MainViewModel>();
            //var window = new MainWindow { DataContext = vm };
            //window.Show();
            //await vm.LoadCommand.ExecuteAsync(null);
        }
    }

}
