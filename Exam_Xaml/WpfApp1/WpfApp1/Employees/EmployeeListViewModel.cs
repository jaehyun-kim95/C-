using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Printing;

namespace WpfApp1.Employee
{
    internal partial class EmployeeListViewModel:ObservableObject
    {
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(SelectionText))]
        [NotifyCanExecuteChangedFor(nameof(DeleteSelectedCommand))]
        [NotifyCanExecuteChangedFor(nameof(ChangedNameCommand))]
        private Employee? _selectedEmployee;

        [ObservableProperty]
        string _keyword = "";

        public ObservableCollection<Employee> Employees { get; } = new ObservableCollection<Employee>();
        private readonly List<Employee> _all = new();

        public EmployeeListViewModel()
        {
            _all.Add(new Employee { EmployeeNo = "E-2026-0042", Name = "김민수", Department= "개발1팀", HireDate = new DateTime(2026, 3, 2), Email = "minsu@naver.com"});
            _all.Add(new Employee { EmployeeNo = "E-2025-0031", Name = "박지영", Department = "인사팀", HireDate = new DateTime(2025, 7, 14), Email = "jiyoung@naver.com" });
            _all.Add(new Employee { EmployeeNo = "E-2024-0018", Name = "이서준", Department = "개발2팀", HireDate = new DateTime(2024, 1, 8), Email = "seojun@naver.com" });
            _all.Add(new Employee { EmployeeNo = "E-2023-0007", Name = "최유진", Department = "개발1팀", HireDate = new DateTime(2023, 9, 25), Email = "yujin@naver.com" });
            _all.Add(new Employee { EmployeeNo = "E-2022-0102", Name = "정하늘", Department = "인사팀", HireDate = new DateTime(2022, 4, 11), Email = "haneil@naver.com" });
            _all.Add(new Employee { EmployeeNo = "E-2021-0056", Name = "한도윤", Department = "개발2팀", HireDate = new DateTime(2021, 11, 2), Email = "doyun@naver.com" });
            foreach(Employee emp in _all)
            {
                Employees.Add(emp);
            }
        }

        [RelayCommand]
        private void Add()
        {
            var emp = new Employee { EmployeeNo = "E-2027-0001", Name = "신규 직원", Department = "개발2팀", HireDate = new DateTime(2027, 1, 1), Email = "new@naver.com" };
            Employees.Add(emp);
            _all.Add(emp);
            SelectedEmployee = emp;
        }

        [RelayCommand(CanExecute = nameof(IsSelected))]
        private void DeleteSelected()
        {
            if (SelectedEmployee is null) return;
            Employees.Remove(SelectedEmployee);
            _all.Remove(SelectedEmployee);
        }

        private bool IsSelected()
        {
            return SelectedEmployee is not null;
        }

        [RelayCommand]
        private void Delete(Employee? employee) {
            if (employee is null) return;
            Employees.Remove(employee);
            _all.Remove(employee);
        }

        [RelayCommand(CanExecute = nameof(IsSelected))]
        private void ChangedName() {
            if (SelectedEmployee is null) return;
            SelectedEmployee.Name += "*";
        }

        public string SelectionText
        {                     
            get => SelectedEmployee is null ? "선택 없음" : $"선택: {SelectedEmployee.Name} ({SelectedEmployee.EmployeeNo})";
        }

        partial void OnSelectedEmployeeChanged(Employee? oldValue, Employee? newValue)
        {
            if (oldValue is not null) oldValue.PropertyChanged -= SelectedEmployee_PropertyChanged;
            if (newValue is not null) newValue.PropertyChanged += SelectedEmployee_PropertyChanged;
        }

        private void SelectedEmployee_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            OnPropertyChanged(nameof(SelectionText));
        }

        [RelayCommand(IncludeCancelCommand = true)]
        private async Task SearchAsync(CancellationToken ct)
        {
            await Task.Delay(3000,ct);
            var list = _all.Where(w => w.Name.Contains(Keyword, StringComparison.OrdinalIgnoreCase) || w.EmployeeNo.Contains(Keyword, StringComparison.OrdinalIgnoreCase)).ToList();
            Employees.Clear();
            foreach(var item in list)
            {
                Employees.Add(item);
            }
        }

    }
}
