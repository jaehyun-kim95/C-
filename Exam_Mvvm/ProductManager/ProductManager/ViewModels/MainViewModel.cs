

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Data.Sqlite;
using ProductManager.Data;
using ProductManager.Models;
using ProductManager.Service;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Printing;
using System.Windows;
using System.Windows.Controls;
using System.Xml.XPath;

namespace ProductManager.ViewModels
{
    public partial class MainViewModel : ObservableObject
    {

        private readonly IProductRepository _productRepository;
        private readonly IDialogService _dialogService;
        public ObservableCollection<Product> Products { get; } = new ObservableCollection<Product>();

        [ObservableProperty] public partial string Keyword { get; set; } = "";
        public IReadOnlyList<string> Categories { get; } = ["전체","음료","원두","소모품"];
        public IReadOnlyList<string> EditCategories { get; } = ["음료", "원두", "소모품"];
        [ObservableProperty] public partial string SelectedCategory { get; set; } = "전체";
        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(DeleteCommand))]
        public partial Product? SelectedProduct { get; set; }
        [ObservableProperty] public partial ProductForm? Editing { get; set; }

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(CancelEditCommand))]
        [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
        public partial bool IsDirty { get; set; }

        [ObservableProperty] 
        [NotifyPropertyChangedFor(nameof(IsCodeReadOnly))]
        [NotifyCanExecuteChangedFor(nameof(DeleteCommand))]
        public partial bool IsNew { get; set; }
        [ObservableProperty]
        public partial string StatusMessage { get; set; } = "준비";

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(NewCommand))]
        [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
        [NotifyCanExecuteChangedFor(nameof(CancelEditCommand))]
        [NotifyCanExecuteChangedFor(nameof(DeleteCommand))]
        [NotifyCanExecuteChangedFor(nameof(LoadCommand))]
        [NotifyPropertyChangedFor(nameof(IsNotBusy))]
        public partial bool IsBusy { get; set; }


        //생상자 - 레포 연결.
        public MainViewModel(IProductRepository repository, IDialogService dialogService)
        {
            _productRepository = repository;
            _dialogService = dialogService;
        }

        //화면에 표현할 리스트.
        [RelayCommand(IncludeCancelCommand = true, CanExecute = (nameof(CanLoad)))]
        private async Task LoadAsync(CancellationToken ct)
        {
            string? key;
            string? category;

            IsBusy = true;
            try
            {
                if (String.IsNullOrWhiteSpace(Keyword.Trim()))
                {
                    key = null;
                }
                else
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
            finally
            {
                IsBusy = false;
            }            
        }

        private bool CanLoad()
        {
            return !IsBusy;
        }

        partial void OnSelectedProductChanged(Product? value)
        {
            Editing = value is null ? null : ProductForm.Form(value);
            if (value is not null) IsNew = false;
            StatusMessage = value is null ? "준비" : $"{value.Code} 선택";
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
            return IsDirty && !IsBusy;
        }

        [RelayCommand(CanExecute = (nameof(CanCannelEdit)))]
        private void CancelEdit()
        {
            if (SelectedProduct is null)
            {
                Editing = null;
                IsNew = false;
                return;
            }
            Editing = ProductForm.Form(SelectedProduct);
        }

        [RelayCommand(CanExecute = (nameof(CanNew)))]
        private void New()
        {
            if (IsDirty) {
                var result = _dialogService.Confirm("변경 내용을 버리고 새로 만들까요?", "신규 확인"); 
                if (!result) { return; }
            }
            SelectedProduct = null;
            Editing = new ProductForm { IsActive = true, Category = "음료" };
            IsNew = true;
        }

        private bool CanNew()
        {
            return !IsBusy;
        }

        public bool IsCodeReadOnly => !IsNew;        

        [RelayCommand(CanExecute = (nameof(CanSave)))]
        private async Task SaveAsync(CancellationToken ct)
        {
            IsBusy = true;
            try
            {
                if (Editing is null) return;

                var saved = Editing.ToProduct();
                try
                {
                    if (IsNew)
                    {
                        await _productRepository.InsertAsync(saved, ct);
                    }
                    else
                    {
                        await _productRepository.UpdateAsync(saved, ct);
                    }

                    if (IsNew)
                    {
                        Products.Add(saved);
                    }
                    else
                    {
                        var index = Products.IndexOf(SelectedProduct!);
                        Products[index] = saved;
                    }

                    SelectedProduct = saved;
                    IsNew = false;
                    StatusMessage = $"저장됨: {saved.Code}";

                }
                catch (InvalidOperationException ex)
                {
                    StatusMessage = ex.Message;
                    return;
                }
                catch (SqliteException ex)
                {
                    StatusMessage = ex.Message;
                    return;
                }
            }
            finally
            {
                IsBusy = false;
            }
            
        }

        private bool CanSave() {
            return Editing is not null && !Editing.HasErrors;
        }

        [RelayCommand(CanExecute = (nameof(IsDeleteActive)))]
        private async Task Delete(CancellationToken ct)
        {
            IsBusy = true;
            try
            {
                if (SelectedProduct is null) return;
                var target = SelectedProduct;
                var code = target.Code;
                try
                {
                    var isConf = _dialogService.Confirm("삭제하시겠습니까?","삭제 확인");
                    if (!isConf) return;
                    await _productRepository.DeleteAsync(code, ct);
                }
                catch (InvalidOperationException ex)
                {
                    StatusMessage = ex.Message;
                    return;
                }

                Products.Remove(target);
                StatusMessage = $"삭제됨: {code}";
            }
            finally
            {
                IsBusy = false;
            }
            
        }
       
        private bool IsDeleteActive()
        {
            if (SelectedProduct is null || (IsNew) || (IsBusy)) return false;
            return true;            
        }

        public bool IsNotBusy
        {
            get { return !IsBusy; }
        }

        public bool CanClose()
        {
            if (IsBusy) { return false; }
            if (!IsDirty) { return true; }
            return _dialogService.Confirm("저장하지 않은 변경 내용이 있습니다. 닫을까요?", "창 닫기");
        }
    }
}
