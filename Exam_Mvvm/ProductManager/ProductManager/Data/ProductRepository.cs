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

        public async Task InsertAsync(Product p, CancellationToken ct)
        {
            try
            {
                await Task.Delay(3000,ct);
                using var conn = new SqliteConnection(connStr);
                await conn.OpenAsync();

                const string sql = """
                INSERT INTO PRODUCT(CODE, NAME, CATEGORY, PRICE, STOCK, IS_ACTIVE) 
                VALUES(@Code, @Name, @Category, @Price, @Stock, @IsActive)
                """;
                var rowCount = await conn.ExecuteAsync(new CommandDefinition(sql, p, cancellationToken: ct));
                if (rowCount == 0)
                {
                    throw new InvalidOperationException("저장 중 오류가 발생했습니다.");
                }
            }
            catch
            {
                throw new SqliteException("저장 중 오류가 발생했습니다.", 1);
            }
        }

        public async Task UpdateAsync(Product p, CancellationToken ct)
        {
            using var conn = new SqliteConnection(connStr);
            await conn.OpenAsync();

            const string sql = """
                Update PRODUCT
                   SET NAME = @Name
                      ,CATEGORY = @Category
                      ,PRICE = @Price
                      ,STOCK = @Stock
                      ,IS_ACTIVE = @IsActive
                 WHERE CODE = @Code
                """;
            var rowCount = await conn.ExecuteAsync(new CommandDefinition(sql,p,
                                                                         cancellationToken: ct));
            if (rowCount == 0)
            {
                throw new InvalidOperationException($"상품 {p.Code}을(를) 찾을 수 없습니다. 다른 곳에서 삭제되었을 수 있습니다.");
            }
        }

        public async Task DeleteAsync(string code, CancellationToken ct)
        {
            using var conn = new SqliteConnection(connStr);
            await conn.OpenAsync(ct);

            var sql = """
                DELETE FROM PRODUCT WHERE CODE = @Code
                """;

            int rowCount = await conn.ExecuteAsync(new CommandDefinition(sql, new {Code = code}, cancellationToken: ct));
            if (rowCount == 0) {
                throw new InvalidOperationException("삭제 할 항목을 찾을 수 없습니다.");
            }
        }
    }
}
