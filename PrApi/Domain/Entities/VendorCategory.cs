namespace PrApi.Domain.Entities;

public class VendorCategory
{
    public long Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string VendorCode { get; set; } = string.Empty;
    public long? ParentId { get; set; }

    public VendorCategory? Parent { get; set; }
    public ICollection<VendorCategory> Children { get; set; } = new List<VendorCategory>();
    public ICollection<Product> Products { get; set; } = new List<Product>();
}
