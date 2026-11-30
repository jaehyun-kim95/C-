using CommunityToolkit.Mvvm.ComponentModel;

namespace WpfApp1.Employee
{
    internal partial class Employee : ObservableObject
    {
        [ObservableProperty] public partial string EmployeeNo { get; set; } = "";
        [ObservableProperty] public partial string Name { get; set; } = "";
        [ObservableProperty] public partial string Department { get; set; } = "";
        [ObservableProperty] public partial DateTime? HireDate { get; set; }
        [ObservableProperty] public partial string Email { get; set; } = "";

    }
}
