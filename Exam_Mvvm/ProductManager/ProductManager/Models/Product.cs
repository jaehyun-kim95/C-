namespace ProductManager.Models
{
    public class Product
    {
        public string Code { get; set; } = "";
        public string Name { get; set; }  = "";
        public string Category { get; set; } = "";
        public decimal Price { get; set; } = 0;
        public int Stock { get; set; } = 0;
        public bool IsActive { get; set; } = false;
    }
}
