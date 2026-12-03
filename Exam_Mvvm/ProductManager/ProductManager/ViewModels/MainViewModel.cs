

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ProductManager.Data;
using ProductManager.Models;
using System.Collections.ObjectModel;
using System.ComponentModel;

namespace ProductManager.ViewModels
{
    public partial class MainViewModel : ObservableObject
    {

        private readonly IProductRepository _productRepository;
        public ObservableCollection<Product> Products { get; } = new ObservableCollection<Product>();

        [ObservableProperty] public partial string Keyword { get; set; } = "";
        public IReadOnlyList<string> Categories { get; } = ["전체","음료","원두","소모품"];
        public IReadOnlyList<string> EditCategories { get; } = ["음료", "원두", "소모품"];
        [ObservableProperty] public partial string SelectedCategory { get; set; } = "전체";
        [ObservableProperty] public partial Product? SelectedProduct { get; set; }
        [ObservableProperty] public partial ProductForm? Editing { get; set; }
        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(CancelEditCommand))]
        public partial bool IsDirty { get; set; }

        //생상자 - 레포 연결.
        public MainViewModel(IProductRepository repository)
        {
            _productRepository = repository;
        }

        //화면에 표현할 리스트.
        [RelayCommand(IncludeCancelCommand = true)]
        private async Task LoadAsync(CancellationToken ct)
        {
            string? key;
            string? category; 

            if (String.IsNullOrWhiteSpace(Keyword.Trim())) {
                key = null;
            } else
            {
                key = Keyword.Trim();
            }

            if (SelectedCategory == "전체")
            {
                category = null;
            }
            else
            {
                category = SelectedCategory;
            }

            var list = await _productRepository.GetListAsync(key, category, ct);
            Products.Clear();
            foreach (var p in list) Products.Add(p);
        }

        partial void OnSelectedProductChanged(Product? value)
        {
            Editing = value is null ? null : ProductForm.Form(value);
        }

        partial void OnEditingChanged(ProductForm? oldValue, ProductForm? newValue)
        {
            if (oldValue != null) oldValue.PropertyChanged -= Editing_PropertyChanged;
            if (newValue != null) newValue.PropertyChanged += Editing_PropertyChanged;
            IsDirty = false;
        }
        private void Editing_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            IsDirty = true;
        }

        private bool CanCannelEdit()
        {
            return IsDirty;
        }

        [RelayCommand(CanExecute = (nameof(CanCannelEdit)))]
        private void CancelEdit()
        {
            if (SelectedProduct is null) return;
            Editing = ProductForm.Form(SelectedProduct);
        }
    }
}
