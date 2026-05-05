using Microsoft.EntityFrameworkCore;
using PrApi.Data;
using Swashbuckle.AspNetCore.Annotations;

namespace PrApi.Features.Lookups;

public static class LookupEndpoints
{
    public static RouteGroupBuilder MapMnkLookupEndpoints(this RouteGroupBuilder group)
    {
        group.MapGet("/brands", GetBrandsAsync)
            .WithName("GetMnkBrands")
            .WithSummary("Справочник брендов")
            .WithDescription("""
                Возвращает список брендов.
                Количество записей: от 0 до take (по умолчанию 50, максимум 200).
                Структура элемента: { id, name, jcId, tdId }.
                
                Возможные ошибки:
                - 500: внутренняя ошибка сервера.
                """)
            .Produces<IReadOnlyList<BrandLookupDto>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status500InternalServerError);

        group.MapGet("/categories", GetCategoriesAsync)
            .WithName("GetMnkCategories")
            .WithSummary("Справочник категорий поставщика")
            .WithDescription("""
                Возвращает список категорий поставщика.
                Количество записей: от 0 до take (по умолчанию 50, максимум 200).
                Структура элемента: { id, name, vendorCode, parentId }.
                
                Возможные ошибки:
                - 500: внутренняя ошибка сервера.
                """)
            .Produces<IReadOnlyList<VendorCategoryLookupDto>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status500InternalServerError);

        group.MapGet("/attributes", GetAttributesAsync)
            .WithName("GetMnkAttributes")
            .WithSummary("Справочник атрибутов")
            .WithDescription("""
                Возвращает список атрибутов.
                Количество записей: от 0 до take (по умолчанию 50, максимум 200).
                Структура элемента: { id, name }.
                
                Возможные ошибки:
                - 500: внутренняя ошибка сервера.
                """)
            .Produces<IReadOnlyList<AttributeLookupDto>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status500InternalServerError);

        group.MapGet("/oem-codes", GetOemCodesAsync)
            .WithName("GetMnkOemCodes")
            .WithSummary("Справочник OEM-кодов")
            .WithDescription("""
                Возвращает список OEM-кодов.
                Количество записей: от 0 до take (по умолчанию 50, максимум 200).
                Структура элемента: { id, code, mark }.
                
                Возможные ошибки:
                - 500: внутренняя ошибка сервера.
                """)
            .Produces<IReadOnlyList<OemCodeLookupDto>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status500InternalServerError);

        return group;
    }

    private static async Task<IReadOnlyList<BrandLookupDto>> GetBrandsAsync(
        MnkDbContext dbContext,
        [SwaggerParameter("Поисковая подстрока по названию бренда.")]
        string? q,
        [SwaggerParameter("Количество элементов в ответе. По умолчанию 50, максимум 200.")]
        int take = 50,
        CancellationToken cancellationToken = default)
    {
        take = NormalizeTake(take);

        var query = dbContext.Brands.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(x => x.Name.Contains(term));
        }

        return await query
            .OrderBy(x => x.Name)
            .Select(x => new BrandLookupDto(x.Id, x.Name, x.JcId, x.TdId))
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    private static async Task<IReadOnlyList<VendorCategoryLookupDto>> GetCategoriesAsync(
        MnkDbContext dbContext,
        [SwaggerParameter("Идентификатор родительской категории для фильтрации.")]
        long? parentId,
        [SwaggerParameter("Поисковая подстрока по названию категории.")]
        string? q,
        [SwaggerParameter("Количество элементов в ответе. По умолчанию 50, максимум 200.")]
        int take = 50,
        CancellationToken cancellationToken = default)
    {
        take = NormalizeTake(take);

        var query = dbContext.VendorCategories.AsNoTracking();
        if (parentId.HasValue)
        {
            query = query.Where(x => x.ParentId == parentId);
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(x => x.Name.Contains(term));
        }

        return await query
            .OrderBy(x => x.Name)
            .Select(x => new VendorCategoryLookupDto(x.Id, x.Name, x.VendorCode, x.ParentId))
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    private static async Task<IReadOnlyList<AttributeLookupDto>> GetAttributesAsync(
        MnkDbContext dbContext,
        [SwaggerParameter("Поисковая подстрока по названию атрибута.")]
        string? q,
        [SwaggerParameter("Количество элементов в ответе. По умолчанию 50, максимум 200.")]
        int take = 50,
        CancellationToken cancellationToken = default)
    {
        take = NormalizeTake(take);

        var query = dbContext.Attributes.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(x => x.Name.Contains(term));
        }

        return await query
            .OrderBy(x => x.Name)
            .Select(x => new AttributeLookupDto(x.Id, x.Name))
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    private static async Task<IReadOnlyList<OemCodeLookupDto>> GetOemCodesAsync(
        MnkDbContext dbContext,
        [SwaggerParameter("Поисковая подстрока по полям code и mark.")]
        string? q,
        [SwaggerParameter("Количество элементов в ответе. По умолчанию 50, максимум 200.")]
        int take = 50,
        CancellationToken cancellationToken = default)
    {
        take = NormalizeTake(take);

        var query = dbContext.OemCodes.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(x => x.Code.Contains(term) || (x.Mark != null && x.Mark.Contains(term)));
        }

        return await query
            .OrderBy(x => x.Code)
            .ThenBy(x => x.Mark)
            .Select(x => new OemCodeLookupDto(x.Id, x.Code, x.Mark))
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    private static int NormalizeTake(int take) => take switch
    {
        <= 0 => 50,
        > 200 => 200,
        _ => take
    };
}
