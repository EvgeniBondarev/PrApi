namespace PrApi.Domain.Entities;

public class Brand
{
    public long Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int? JcId { get; set; }
    public int? TdId { get; set; }

    public ICollection<Product> Products { get; set; } = new List<Product>();
}
