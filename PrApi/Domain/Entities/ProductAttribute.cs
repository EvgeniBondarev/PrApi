namespace PrApi.Domain.Entities;

public class ProductAttribute
{
    public long Id { get; set; }
    public long ProductId { get; set; }
    public long AttributeId { get; set; }
    public string? Value { get; set; }

    public Product Product { get; set; } = null!;
    public MnkAttribute Attribute { get; set; } = null!;
}
