using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;


[MemoryDiagnoser]
public class OrmBenchmarker
{
    [Params(100_000)]
    public int NumProducts ;
    private string _connectionString => "Server=(localdb)\\mssqllocaldb;Database=ProductsDb;Trusted_Connection=True;ConnectRetryCount=0";

    [GlobalSetup]
    public async Task Setup()
    {
        using var context = new ProductContext();
        await context.Database.EnsureDeletedAsync();
        await context.Database.EnsureCreatedAsync();
        await context.SeedData(NumProducts);

    }

    public class ProductContext : DbContext
    {
       
        public DbSet<Product> Products { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
            => optionsBuilder.UseSqlServer(@"Server=(localdb)\mssqllocaldb;Database=ProductsDb;Trusted_Connection=True;ConnectRetryCount=0");

        public async Task SeedData(int numPrducts)
        {
            Products.AddRange(
                Enumerable.Range(0, numPrducts).Select(
                    i => new Product
                    {
                        Name = $"Product {i}",
                        Price = i * 1.5m,
                        Description = $"Description for product {i}"
                        
                    }));
            await SaveChangesAsync();
        }
    }

    public class Product
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public decimal Price { get; set; }
        public string Description { get; set; }
    }
    [Benchmark]
    public async Task<List<Product>> AdoNet_GetAllProducts()
    {
        var products = new List<Product>(NumProducts); // Pre-allocate capacity
        using (var connection = new SqlConnection(_connectionString))
        {
            await connection.OpenAsync();
            using (var command = new SqlCommand("SELECT Id, Name, Price, Description FROM Products", connection))
            {
                using (var reader = await command.ExecuteReaderAsync(System.Data.CommandBehavior.SequentialAccess))
                {
                    while (await reader.ReadAsync())
                    {
                        products.Add(new Product
                        {
                            Id = reader.GetInt32(0),
                            Name = reader.GetString(1),
                            Price = reader.GetDecimal(2),
                            Description = reader.GetString(3)
                        });
                    }
                }
            }
        }
        return products;
    }

    [Benchmark]
    public async Task<List<Product>> Dapper_GetAllProducts()
    {
        using (var connection = new SqlConnection(_connectionString))
        {
            return (await connection.QueryAsync<Product>("SELECT * FROM Products")).AsList();
        }
    }

    [Benchmark]
    public async Task<List<Product>> EfCore_GetAllProducts()
    {
        using (var context = new ProductContext())
        {
            return await context.Products.ToListAsync();
        }
    }

    [Benchmark]
    public async Task<List<Product>> EfCore_GetAllProducts_NoTracking()
    {
        using (var context = new ProductContext())
        {
            return await context.Products.AsNoTracking().ToListAsync();
        }
    }
    [Benchmark]
    public List<Product> AdoNet_GetAllProducts_Sync()
    {
        var products = new List<Product>(NumProducts);
        using (var connection = new SqlConnection(_connectionString))
        {
            connection.Open();
            using (var command = new SqlCommand("SELECT Id, Name, Price, Description FROM Products", connection))
            using (var reader = command.ExecuteReader(System.Data.CommandBehavior.SequentialAccess))
            {
                while (reader.Read())
                {
                    products.Add(new Product
                    {
                        Id = reader.GetInt32(0),
                        Name = reader.GetString(1),
                        Price = reader.GetDecimal(2),
                        Description = reader.GetString(3)
                    });
                }
            }
        }
        return products;
    }
}

