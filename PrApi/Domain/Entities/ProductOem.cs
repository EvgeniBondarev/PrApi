namespace PrApi.Domain.Entities;

public class ProductOem
{
    public long ProductId { get; set; }
    public long OemId { get; set; }

    public Product Product { get; set; } = null!;
    public OemCode OemCode { get; set; } = null!;
}
