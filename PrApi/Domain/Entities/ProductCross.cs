namespace PrApi.Domain.Entities;

public class ProductCross
{
    public long ProductId { get; set; }
    public long OriginalId { get; set; }

    public Product Product { get; set; } = null!;
    public Product Original { get; set; } = null!;
}
