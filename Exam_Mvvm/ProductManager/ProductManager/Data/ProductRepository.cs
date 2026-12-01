using Dapper;
using Microsoft.Data.Sqlite;
using ProductManager.Models;

namespace ProductManager.Data
{
    public class ProductRepository(string connStr) : IProductRepository
    {
        //조회.
        public async Task<IReadOnlyList<Product>> GetListAsync(string? keyword, string? category, CancellationToken ct)
        {
            using var conn = new SqliteConnection(connStr);                   
            await conn.OpenAsync();

            const string sql = """
                SELECT CODE, NAME, CATEGORY, PRICE, STOCK, IS_ACTIVE AS IsActive
                  FROM PRODUCT
                WHERE (@Keyword  IS NULL OR NAME LIKE '%' || @Keyword || '%' OR CODE LIKE '%' || @Keyword || '%')
                  AND (@Category IS NULL OR CATEGORY = @Category)
                ORDER BY CODE
                """;

            var rows = await conn.QueryAsync<Product>(
                new CommandDefinition(sql, new { Keyword = keyword, Category = category}, cancellationToken: ct));

            return rows.ToList();
        }
    }
}
