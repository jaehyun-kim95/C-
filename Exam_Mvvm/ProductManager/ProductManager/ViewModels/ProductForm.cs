using CommunityToolkit.Mvvm.ComponentModel;
using ProductManager.Models;

namespace ProductManager.ViewModels
{
    public partial class ProductForm : ObservableObject
    {
        [ObservableProperty] public partial string Code { get; set; } = "";
        [ObservableProperty] public partial string Name { get; set; } = "";
        [ObservableProperty] public partial string Category { get; set; } = "";
        [ObservableProperty] public partial decimal Price { get; set; } = 0;
        [ObservableProperty] public partial int Stock { get; set; } = 0;
        [ObservableProperty] public partial bool IsActive { get; set; } = false;

        public static ProductForm Form(Product P)
        {
            return new ProductForm { Code = P.Code, Name = P.Name, Category = P.Category, Price = P.Price, Stock = P.Stock, IsActive = P.IsActive };
        }
    }
}
