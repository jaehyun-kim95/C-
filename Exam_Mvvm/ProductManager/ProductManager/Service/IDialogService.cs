namespace ProductManager.Service
{
    public interface IDialogService
    {
        bool Confirm(string message, string title);
    }
}
