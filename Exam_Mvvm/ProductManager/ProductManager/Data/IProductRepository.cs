using System;
using System.Collections.Generic;
using System.Text;

namespace ProductManager.Data
{
    public interface IProductRepository
    {
        Task<IReadOnlyList<Models.Product>> GetListAsync(string? keyword, string? category, CancellationToken ct);
    }
}
