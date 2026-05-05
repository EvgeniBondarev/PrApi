using Swashbuckle.AspNetCore.Annotations;

namespace PrApi.Features.Ozon;

public sealed record OzonProductDto(
    [property: SwaggerSchema("Идентификатор товара в ST2.Products.")]
    int Id,
    [property: SwaggerSchema("Исходный артикул товара.")]
    string? Article,
    [property: SwaggerSchema("Очищенный артикул: часть до '=' и без спецсимволов.")]
    string CleanArticle,
    [property: SwaggerSchema("Идентификатор товара в Ozon.")]
    string? OzonProductId,
    [property: SwaggerSchema("SKU FBO в Ozon.")]
    string? FboOzonSkuId,
    [property: SwaggerSchema("SKU FBS в Ozon.")]
    string? FbsOzonSkuId,
    [property: SwaggerSchema("Коммерческая категория.")]
    string? CommercialCategory,
    [property: SwaggerSchema("URL изображения товара.")]
    string? ImageUrl,
    [property: SwaggerSchema("Штрихкод товара.")]
    string? Barcode,
    [property: SwaggerSchema("Объем товара.")]
    double? Volume,
    [property: SwaggerSchema("Объемный вес.")]
    double? VolumetricWeight,
    [property: SwaggerSchema("Вес товара.")]
    decimal? Weight,
    [property: SwaggerSchema("ID товара-замены в этой же таблице.")]
    int? ReplacementProductId);
