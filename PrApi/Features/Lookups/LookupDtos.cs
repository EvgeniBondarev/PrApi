using Swashbuckle.AspNetCore.Annotations;
namespace PrApi.Features.Lookups;

public sealed record BrandLookupDto(
    [property: SwaggerSchema("Идентификатор бренда.")]
    long Id,
    [property: SwaggerSchema("Название бренда.")]
    string Name,
    [property: SwaggerSchema("Внешний идентификатор JC. Может быть null.")]
    int? JcId,
    [property: SwaggerSchema("Внешний идентификатор TD. Может быть null.")]
    int? TdId);

public sealed record VendorCategoryLookupDto(
    [property: SwaggerSchema("Идентификатор категории поставщика.")]
    long Id,
    [property: SwaggerSchema("Название категории поставщика.")]
    string Name,
    [property: SwaggerSchema("Код категории у поставщика.")]
    string VendorCode,
    [property: SwaggerSchema("Идентификатор родительской категории. Может быть null.")]
    long? ParentId);

public sealed record AttributeLookupDto(
    [property: SwaggerSchema("Идентификатор атрибута.")]
    long Id,
    [property: SwaggerSchema("Название атрибута.")]
    string Name);

public sealed record OemCodeLookupDto(
    [property: SwaggerSchema("Идентификатор OEM-кода.")]
    long Id,
    [property: SwaggerSchema("Код OEM.")]
    string Code,
    [property: SwaggerSchema("Марка OEM. Может быть null.")]
    string? Mark);
