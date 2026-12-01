
using Dapper;
using Microsoft.Data.Sqlite;

namespace ProductManager.Data
{
    public class DbInitializer(string connStr)
    {
        public async Task InitializeAsync()
        {
            using var conn = new SqliteConnection(connStr);
            await conn.OpenAsync();

            await conn.ExecuteAsync("""
                CREATE TABLE IF NOT EXISTS PRODUCT (
                    CODE      TEXT    PRIMARY KEY,
                    NAME      TEXT    NOT NULL,
                    CATEGORY  TEXT    NOT NULL,
                    PRICE     NUMERIC NOT NULL,
                    STOCK     INTEGER NOT NULL,
                    IS_ACTIVE INTEGER NOT NULL
                );                
                """);

            var count = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM PRODUCT");
            if (count > 0) return;

            var seeds = new[] 
            { 
                new { Code = "P-1001", Name = "콜드브루 원액", Category = "음료", Price = 12800m, Stock = 34, IsActive = true},
                new { Code = "P-1002", Name = "드립백 커피", Category = "음료", Price = 15900m, Stock = 8, IsActive = true},
                new { Code = "P-1003", Name = "원두 과테말라", Category = "원두", Price = 21000m, Stock = 120, IsActive = true},
                new { Code = "P-1004", Name = "원두 에티오피아", Category = "원두", Price = 23500m, Stock = 0, IsActive = true},
                new { Code = "P-1005", Name = "커피 필터", Category = "소모품", Price = 3200m, Stock = 300, IsActive = false},
                new { Code = "P-1006", Name = "머그컵", Category = "소모품", Price = 9900m, Stock = 45, IsActive = true},
            };

            await conn.ExecuteAsync("""
                INSERT INTO PRODUCT (CODE, NAME, CATEGORY, PRICE, STOCK, IS_ACTIVE)
                VALUES (@Code, @Name, @Category, @Price, @Stock, @IsActive)
                """, seeds);
        }
    }
}
