using System.Linq.Expressions;
using PrApi.Domain.Entities;
using Swashbuckle.AspNetCore.Annotations;

namespace PrApi.Features.Products;

public sealed record ProductDetailsDto(
    [property: SwaggerSchema("Уникальный идентификатор товара в таблице products.")]
    long Id,
    [property: SwaggerSchema("Артикул товара.")]
    string Article,
    [property: SwaggerSchema("Код товара у поставщика.")]
    string VendorCode,
    [property: SwaggerSchema("Штрихкод товара, если заполнен.")]
    string? Barcode,
    [property: SwaggerSchema("Признак оригинала: true — оригинал, false — аналог.")]
    bool IsOriginal,
    [property: SwaggerSchema("Дата и время создания записи товара.")]
    DateTime CreatedAt,
    [property: SwaggerSchema("Дата и время последнего обновления записи товара.")]
    DateTime UpdatedAt,
    [property: SwaggerSchema("Информация о бренде товара.")]
    ProductBrandDto Brand,
    [property: SwaggerSchema("Категория поставщика. Может быть null, если не задана.")]
    ProductCategoryDto? Category,
    [property: SwaggerSchema("Список атрибутов товара (ключ-значение).")]
    IReadOnlyList<ProductAttributeDto> Attributes,
    [property: SwaggerSchema("Список OEM-кодов, связанных с товаром.")]
    IReadOnlyList<ProductOemDto> Oems,
    [property: SwaggerSchema("Список кроссов (связи аналог -> оригинал).")]
    IReadOnlyList<ProductCrossDto> Crosses);

public sealed record ProductBrandDto(
    [property: SwaggerSchema("Идентификатор бренда.")]
    long Id,
    [property: SwaggerSchema("Название бренда.")]
    string Name);

public sealed record ProductCategoryDto(
    [property: SwaggerSchema("Идентификатор категории поставщика.")]
    long Id,
    [property: SwaggerSchema("Название категории поставщика.")]
    string Name,
    [property: SwaggerSchema("Код категории у поставщика.")]
    string VendorCode,
    [property: SwaggerSchema("Идентификатор родительской категории. Может быть null.")]
    long? ParentId);

public sealed record ProductAttributeDto(
    [property: SwaggerSchema("Идентификатор атрибута.")]
    long AttributeId,
    [property: SwaggerSchema("Название атрибута.")]
    string AttributeName,
    [property: SwaggerSchema("Значение атрибута.")]
    string? Value);

public sealed record ProductOemDto(
    [property: SwaggerSchema("Идентификатор OEM-кода.")]
    long OemId,
    [property: SwaggerSchema("Значение OEM-кода.")]
    string Code,
    [property: SwaggerSchema("Марка/контекст OEM-кода. Может быть null.")]
    string? Mark);

public sealed record ProductCrossDto(
    [property: SwaggerSchema("Идентификатор оригинального товара.")]
    long OriginalId,
    [property: SwaggerSchema("Артикул оригинального товара.")]
    string OriginalArticle,
    [property: SwaggerSchema("Бренд оригинального товара.")]
    string OriginalBrand,
    [property: SwaggerSchema("Флаг, что связанный товар является оригиналом.")]
    bool IsOriginal);

public sealed record ProductSearchLiteDto(
    [property: SwaggerSchema("Уникальный идентификатор товара.")]
    long Id,
    [property: SwaggerSchema("Артикул товара.")]
    string Article,
    [property: SwaggerSchema("Бренд товара.")]
    ProductBrandDto Brand);

public static class ProductQueries
{
    public static readonly Expression<Func<Product, ProductSearchLiteDto>> LiteProjection = product =>
        new ProductSearchLiteDto(
            product.Id,
            product.Article,
            new ProductBrandDto(product.Brand.Id, product.Brand.Name));

    public static readonly Expression<Func<Product, ProductDetailsDto>> DetailsProjection = product =>
        new ProductDetailsDto(
            product.Id,
            product.Article,
            product.VendorCode,
            product.Barcode,
            product.IsOriginal,
            product.CreatedAt,
            product.UpdatedAt,
            new ProductBrandDto(product.Brand.Id, product.Brand.Name),
            product.VendorCategory == null
                ? null
                : new ProductCategoryDto(
                    product.VendorCategory.Id,
                    product.VendorCategory.Name,
                    product.VendorCategory.VendorCode,
                    product.VendorCategory.ParentId),
            product.Attributes
                .OrderBy(a => a.Attribute.Name)
                .Select(a => new ProductAttributeDto(a.AttributeId, a.Attribute.Name, a.Value))
                .ToList(),
            product.Oems
                .OrderBy(o => o.OemCode.Code)
                .Select(o => new ProductOemDto(o.OemId, o.OemCode.Code, o.OemCode.Mark))
                .ToList(),
            product.CrossesAsAnalog
                .Select(c => new ProductCrossDto(
                    c.OriginalId,
                    c.Original.Article,
                    c.Original.Brand.Name,
                    c.Original.IsOriginal))
                .ToList());
}
