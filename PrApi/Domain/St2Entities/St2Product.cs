namespace PrApi.Domain.St2Entities;

public class St2Product
{
    public int Id { get; set; }
    public string? Article { get; set; }
    public string? OzonProductId { get; set; }
    public string? FboOzonSkuId { get; set; }
    public string? FbsOzonSkuId { get; set; }
    public string? CommercialCategory { get; set; }
    public string? ImageUrl { get; set; }
    public string? Barcode { get; set; }
    public double? Volume { get; set; }
    public double? VolumetricWeight { get; set; }
    public decimal? Weight { get; set; }
    public decimal? CurrentPriceWithDiscount { get; set; }
    public int? ReplacementProductId { get; set; }

    public St2Product? ReplacementProduct { get; set; }
    public ICollection<St2Product> ReplacementForProducts { get; set; } = new List<St2Product>();
}
