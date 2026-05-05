namespace PrApi.Domain.Entities;

public class OemCode
{
    public long Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string? Mark { get; set; }

    public ICollection<ProductOem> ProductOems { get; set; } = new List<ProductOem>();
}
