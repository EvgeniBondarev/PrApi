namespace PrApi.Domain.Entities;

public class Product
{
    public long Id { get; set; }
    public string Article { get; set; } = string.Empty;
    public long BrandId { get; set; }
    public string VendorCode { get; set; } = string.Empty;
    public long? VendorCategoryId { get; set; }
    public string? Barcode { get; set; }
    public bool IsOriginal { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public Brand Brand { get; set; } = null!;
    public VendorCategory? VendorCategory { get; set; }
    public ICollection<ProductAttribute> Attributes { get; set; } = new List<ProductAttribute>();
    public ICollection<ProductOem> Oems { get; set; } = new List<ProductOem>();
    public ICollection<ProductCross> CrossesAsAnalog { get; set; } = new List<ProductCross>();
    public ICollection<ProductCross> CrossesAsOriginal { get; set; } = new List<ProductCross>();
}
