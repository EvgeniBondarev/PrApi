using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PrApi.Data;
using Swashbuckle.AspNetCore.Annotations;

namespace PrApi.Features.Ozon;

public static class OzonEndpoints
{
    private const int CandidateLimit = 500;
    private const int DefaultTake = 30;
    private const int MaxTake = 100;
    private static readonly MemoryCacheEntryOptions SearchCacheOptions = new()
    {
        AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(30)
    };
    private static readonly MemoryCacheEntryOptions ProductCacheOptions = new()
    {
        AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(2)
    };

    public static RouteGroupBuilder MapOzonEndpoints(this RouteGroupBuilder group)
    {
        group.MapGet("/products/search", SearchProductsAsync)
            .WithName("SearchOzonProducts")
            .WithSummary("Поиск товаров ST2 по артикулу и/или штрихкоду")
            .WithDescription("""
                Возвращает список товаров из ST2.Products.
                Можно искать по article, barcode или query (общая строка).
                Количество записей в ответе: от 0 до take (по умолчанию 30, максимум 100).
                Поле CurrentPriceWithDiscount намеренно не возвращается.
                
                Возможные ошибки:
                - 400: если не передан ни один поисковый параметр (article/barcode/query), либо некорректны skip/take.
                - 500: внутренняя ошибка сервера.
                """)
            .Produces<IReadOnlyList<OzonProductDto>>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status500InternalServerError);

        group.MapGet("/products/{id:int}", GetProductByIdAsync)
            .WithName("GetOzonProductById")
            .WithSummary("Получить карточку товара ST2 по ID")
            .WithDescription("""
                Возвращает один товар из ST2.Products по идентификатору.
                Поле CurrentPriceWithDiscount намеренно не возвращается.
                
                Возможные ошибки:
                - 404: товар не найден.
                - 500: внутренняя ошибка сервера.
                """)
            .Produces<OzonProductDto>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status500InternalServerError);

        return group;
    }

    private static async Task<IResult> SearchProductsAsync(
        [SwaggerParameter("Артикул для умного поиска (включая варианты со спецсимволами).")]
        string? article,
        [SwaggerParameter("Штрихкод для поиска.")]
        string? barcode,
        [SwaggerParameter("Общая поисковая строка. Применяется к article и barcode.")]
        string? query,
        [SwaggerParameter("Смещение результатов. По умолчанию 0.")]
        int? skip,
        [SwaggerParameter("Количество записей в ответе. По умолчанию 30, максимум 100.")]
        int? take,
        IMemoryCache cache,
        St2DbContext dbContext,
        CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();
        var normalizedSkip = skip.GetValueOrDefault(0);
        if (normalizedSkip < 0)
        {
            errors[nameof(skip)] = ["Skip must be greater than or equal to 0."];
        }

        var normalizedTake = take.GetValueOrDefault(DefaultTake);
        if (normalizedTake <= 0)
        {
            errors[nameof(take)] = ["Take must be greater than 0."];
        }
        else if (normalizedTake > MaxTake)
        {
            normalizedTake = MaxTake;
        }

        var articleInput = article?.Trim();
        var barcodeInput = barcode?.Trim();
        var queryInput = query?.Trim();
        if (string.IsNullOrWhiteSpace(articleInput) &&
            string.IsNullOrWhiteSpace(barcodeInput) &&
            string.IsNullOrWhiteSpace(queryInput))
        {
            errors[nameof(query)] = ["At least one of article, barcode or query must be provided."];
        }

        if (errors.Count > 0)
        {
            return TypedResults.ValidationProblem(errors);
        }

        var cacheKey = BuildSearchCacheKey(articleInput, barcodeInput, queryInput, normalizedSkip, normalizedTake);
        if (cache.TryGetValue(cacheKey, out IReadOnlyList<OzonProductDto>? cached))
        {
            return TypedResults.Ok(cached);
        }

        var articleSeed = GetSeedToken(articleInput);
        var querySeed = GetSeedToken(queryInput);

        var candidateQuery = dbContext.Products
            .AsNoTracking()
            .Select(x => new
            {
                x.Id,
                x.Article,
                x.Barcode
            });

        if (!string.IsNullOrWhiteSpace(articleSeed))
        {
            candidateQuery = candidateQuery.Where(x => x.Article != null && x.Article.Contains(articleSeed));
        }

        if (!string.IsNullOrWhiteSpace(barcodeInput))
        {
            candidateQuery = candidateQuery.Where(x => x.Barcode != null && x.Barcode.Contains(barcodeInput));
        }

        if (!string.IsNullOrWhiteSpace(querySeed))
        {
            candidateQuery = candidateQuery.Where(x =>
                (x.Article != null && x.Article.Contains(querySeed)) ||
                (x.Barcode != null && x.Barcode.Contains(querySeed)));
        }

        var candidates = await candidateQuery
            .OrderBy(x => x.Id)
            .Take(CandidateLimit)
            .ToListAsync(cancellationToken);

        if (candidates.Count == 0)
        {
            var empty = Array.Empty<OzonProductDto>();
            cache.Set(cacheKey, empty, SearchCacheOptions);
            return TypedResults.Ok<IReadOnlyList<OzonProductDto>>(empty);
        }

        var normalizedArticle = NormalizeForSearch(ExtractCleanArticle(articleInput));
        var normalizedBarcode = NormalizeForSearch(barcodeInput);
        var normalizedQuery = NormalizeForSearch(ExtractCleanArticle(queryInput));

        var scored = candidates
            .Select(c =>
            {
                var cleanArticle = ExtractCleanArticle(c.Article);
                var normalizedCleanArticle = NormalizeForSearch(cleanArticle);
                var normalizedArticleRaw = NormalizeForSearch(c.Article);
                var normalizedBarcodeCandidate = NormalizeForSearch(c.Barcode);

                var scoreArticle = string.IsNullOrEmpty(normalizedArticle)
                    ? 0
                    : ScoreSimilarity(normalizedArticle, normalizedCleanArticle, normalizedArticleRaw);
                var scoreBarcode = string.IsNullOrEmpty(normalizedBarcode)
                    ? 0
                    : ScoreSimilarity(normalizedBarcode, normalizedBarcodeCandidate, normalizedBarcodeCandidate);
                var scoreQuery = string.IsNullOrEmpty(normalizedQuery)
                    ? 0
                    : Math.Min(
                        ScoreSimilarity(normalizedQuery, normalizedCleanArticle, normalizedArticleRaw),
                        ScoreSimilarity(normalizedQuery, normalizedBarcodeCandidate, normalizedBarcodeCandidate));

                return new
                {
                    c.Id,
                    Score = scoreArticle * 5 + scoreBarcode * 4 + scoreQuery * 3
                };
            })
            .OrderBy(x => x.Score)
            .ThenBy(x => x.Id)
            .Skip(normalizedSkip)
            .Take(normalizedTake)
            .ToList();

        var selectedIds = scored.Select(x => x.Id).ToArray();
        var rankById = scored
            .Select((item, index) => new { item.Id, Rank = index })
            .ToDictionary(x => x.Id, x => x.Rank);

        var productRows = await dbContext.Products
            .AsNoTracking()
            .Where(x => selectedIds.Contains(x.Id))
            .Select(x => new OzonProductRow(
                x.Id,
                x.Article,
                x.OzonProductId,
                x.FboOzonSkuId,
                x.FbsOzonSkuId,
                x.CommercialCategory,
                x.ImageUrl,
                x.Barcode,
                x.Volume,
                x.VolumetricWeight,
                x.Weight,
                x.ReplacementProductId))
            .ToListAsync(cancellationToken);

        var ordered = productRows
            .Select(MapRowToDto)
            .OrderBy(x => rankById.GetValueOrDefault(x.Id, int.MaxValue))
            .ToList();

        cache.Set(cacheKey, ordered, SearchCacheOptions);
        return TypedResults.Ok<IReadOnlyList<OzonProductDto>>(ordered);
    }

    private static async Task<Results<Ok<OzonProductDto>, NotFound>> GetProductByIdAsync(
        [SwaggerParameter("Идентификатор товара в ST2.Products.")]
        int id,
        IMemoryCache cache,
        St2DbContext dbContext,
        CancellationToken cancellationToken)
    {
        var cacheKey = $"st2:product:{id}";
        if (cache.TryGetValue(cacheKey, out OzonProductDto? cached))
        {
            return TypedResults.Ok(cached);
        }

        var productRow = await dbContext.Products
            .AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new OzonProductRow(
                x.Id,
                x.Article,
                x.OzonProductId,
                x.FboOzonSkuId,
                x.FbsOzonSkuId,
                x.CommercialCategory,
                x.ImageUrl,
                x.Barcode,
                x.Volume,
                x.VolumetricWeight,
                x.Weight,
                x.ReplacementProductId))
            .FirstOrDefaultAsync(cancellationToken);

        if (productRow is null)
        {
            return TypedResults.NotFound();
        }

        var product = MapRowToDto(productRow);
        cache.Set(cacheKey, product, ProductCacheOptions);
        return TypedResults.Ok(product);
    }

    private static OzonProductDto MapRowToDto(OzonProductRow row) => new(
        row.Id,
        row.Article,
        ExtractCleanArticle(row.Article),
        row.OzonProductId,
        row.FboOzonSkuId,
        row.FbsOzonSkuId,
        row.CommercialCategory,
        row.ImageUrl,
        row.Barcode,
        row.Volume,
        row.VolumetricWeight,
        row.Weight,
        row.ReplacementProductId);

    private static int ScoreSimilarity(string query, string cleanArticleCandidate, string rawCandidate)
    {
        if (string.IsNullOrEmpty(query))
        {
            return 0;
        }

        if (query == cleanArticleCandidate || query == rawCandidate)
        {
            return 0;
        }

        if (!string.IsNullOrEmpty(cleanArticleCandidate) && cleanArticleCandidate.StartsWith(query, StringComparison.Ordinal))
        {
            return 1;
        }

        if (!string.IsNullOrEmpty(rawCandidate) && rawCandidate.StartsWith(query, StringComparison.Ordinal))
        {
            return 2;
        }

        if (!string.IsNullOrEmpty(cleanArticleCandidate) && cleanArticleCandidate.Contains(query, StringComparison.Ordinal))
        {
            return 3;
        }

        if (!string.IsNullOrEmpty(rawCandidate) && rawCandidate.Contains(query, StringComparison.Ordinal))
        {
            return 4;
        }

        return 10 + Math.Abs(query.Length - cleanArticleCandidate.Length);
    }

    private static string ExtractCleanArticle(string? article)
    {
        if (string.IsNullOrWhiteSpace(article))
        {
            return string.Empty;
        }

        var value = article.Trim();
        var equalIndex = value.IndexOf('=');
        if (equalIndex >= 0)
        {
            value = value[..equalIndex];
        }

        return value.Trim();
    }

    private static string NormalizeForSearch(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        Span<char> buffer = stackalloc char[value.Length];
        var written = 0;
        foreach (var ch in value)
        {
            if (char.IsLetterOrDigit(ch))
            {
                buffer[written++] = char.ToLowerInvariant(ch);
            }
        }

        return written == 0 ? string.Empty : new string(buffer[..written]);
    }

    private static string GetSeedToken(string? rawInput)
    {
        var baseValue = ExtractCleanArticle(rawInput);
        if (string.IsNullOrWhiteSpace(baseValue))
        {
            return string.Empty;
        }

        var tokens = baseValue
            .Split([' ', '-', '_', '/', '\\', '.', ',', ';', ':', '|', '[', ']', '(', ')'], StringSplitOptions.RemoveEmptyEntries)
            .Where(x => x.Length >= 2)
            .OrderByDescending(x => x.Length)
            .ToArray();

        if (tokens.Length > 0)
        {
            return tokens[0];
        }

        return baseValue.Length >= 3 ? baseValue[..3] : baseValue;
    }

    private static string BuildSearchCacheKey(string? article, string? barcode, string? query, int skip, int take)
    {
        return $"st2:search:{NormalizeForSearch(article)}:{NormalizeForSearch(barcode)}:{NormalizeForSearch(query)}:{skip}:{take}";
    }

    private sealed record OzonProductRow(
        int Id,
        string? Article,
        string? OzonProductId,
        string? FboOzonSkuId,
        string? FbsOzonSkuId,
        string? CommercialCategory,
        string? ImageUrl,
        string? Barcode,
        double? Volume,
        double? VolumetricWeight,
        decimal? Weight,
        int? ReplacementProductId);
}
