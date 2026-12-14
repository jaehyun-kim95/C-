using System;
using System.Collections.Generic;
using System.Text;
using ProductManager.Models;

namespace ProductManager.Data
{
    public interface IProductRepository
    {        
        Task<IReadOnlyList<Product>> GetListAsync(string? keyword, string? category, CancellationToken ct);
        Task UpdateAsync(Product p, CancellationToken ct);
        Task InsertAsync(Product p, CancellationToken ct);
        Task DeleteAsync(string code, CancellationToken ct);
    }
}
