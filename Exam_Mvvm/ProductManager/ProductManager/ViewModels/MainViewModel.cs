

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ProductManager.Data;
using System.Collections.ObjectModel;
using ProductManager.Models;

namespace ProductManager.ViewModels
{
    public partial class MainViewModel : ObservableObject
    {

        private readonly IProductRepository _productRepository;
        public ObservableCollection<Product> Products { get; } = new ObservableCollection<Product>();

        //생상자 - 레포 연결.
        public MainViewModel(IProductRepository repository)
        {
            _productRepository = repository;
        }

        //화면에 표현할 리스트.
        [RelayCommand(IncludeCancelCommand = true)]
        private async Task LoadAsync(CancellationToken ct)
        {
            var list = await _productRepository.GetListAsync(null, null, ct);
            Products.Clear();
            foreach (var p in list) Products.Add(p);
        }
    }
}
