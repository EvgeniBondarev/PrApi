namespace PrApi.Domain.Entities;

public class MnkAttribute
{
    public long Id { get; set; }
    public string Name { get; set; } = string.Empty;

    public ICollection<ProductAttribute> ProductAttributes { get; set; } = new List<ProductAttribute>();
}
