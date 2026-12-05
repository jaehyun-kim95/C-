using CommunityToolkit.Mvvm.ComponentModel;
using ProductManager.Models;
using System.ComponentModel.DataAnnotations;
using System.Runtime.CompilerServices;

namespace ProductManager.ViewModels
{
    public partial class ProductForm : ObservableValidator
    {
        [ObservableProperty] 
        [NotifyDataErrorInfo]
        [RegularExpression(@"^P-\d{4}$", ErrorMessage = "형식은 P-숫자 4자리입니다.")]
        public partial string Code { get; set; } = "";


        [ObservableProperty]
        [NotifyDataErrorInfo]
        [Required(ErrorMessage = "상품명을 입력하세요.")]
        [MaxLength(50, ErrorMessage = "50자 이내로 입력하세요.")]
        public partial string Name { get; set; } = "";
        [ObservableProperty]
        [NotifyDataErrorInfo]
        [Required(ErrorMessage = "분류는 필수 입력입니다.")]
        public partial string Category { get; set; } = "";
        [ObservableProperty]
        [NotifyDataErrorInfo]
        [Range(0,10_000_000, ErrorMessage = "단가는 0이상이여야 합니다.")]
        [RegularExpression(@"^\d+$", ErrorMessage = "단가는 0 이상의 숫자여야 합니다.")]
        public partial decimal Price { get; set; } = 0;
        [ObservableProperty] public partial int Stock { get; set; } = 0;
        [ObservableProperty] public partial bool IsActive { get; set; } = false;

        public static ProductForm Form(Product P)
        {
            return new ProductForm { Code = P.Code, Name = P.Name, Category = P.Category, Price = P.Price, Stock = P.Stock, IsActive = P.IsActive };
        }

        public Product ToProduct()
        {
            return new Product { Code = Code, Name = Name, Category = Category, Price = Price, Stock = Stock, IsActive = IsActive };
        }
    }
}
