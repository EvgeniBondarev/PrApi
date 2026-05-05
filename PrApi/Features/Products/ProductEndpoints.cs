using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.EntityFrameworkCore;
using PrApi.Data;
using Swashbuckle.AspNetCore.Annotations;

namespace PrApi.Features.Products;

public static class ProductEndpoints
{
    private const int CandidateLimit = 350;
    private const int BrandCandidateLimit = 220;
    private const int DefaultResultLimit = 30;
    private const int MaxResultLimit = 100;
    private static readonly MemoryCacheEntryOptions SearchCacheOptions = new()
    {
        AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(30)
    };
    private static readonly MemoryCacheEntryOptions ProductCacheOptions = new()
    {
        AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(2)
    };

    public static RouteGroupBuilder MapMnkProductEndpoints(this RouteGroupBuilder group)
    {
        group.MapGet("/products/search", SearchProductsAsync)
            .WithName("SearchMnkProducts")
            .WithSummary("Поиск товаров по артикулу и бренду")
            .WithDescription("""
                Возвращает список товаров с ранжированием по релевантности.
                Количество записей в ответе: от 0 до take (по умолчанию 30, максимум 100).
                
                Структура ответа:
                - includeDetails=false (по умолчанию): массив объектов { id, article, brand { id, name } }.
                - includeDetails=true: массив полных карточек товара с полями:
                  id, article, vendorCode, barcode, isOriginal, createdAt, updatedAt, brand, category, attributes, oems, crosses.
                
                Возможные ошибки:
                - 400: некорректные параметры запроса (например, отсутствует article, отрицательный skip, take <= 0).
                - 500: внутренняя ошибка сервера.
                """)
            .Produces<IReadOnlyList<ProductSearchLiteDto>>(StatusCodes.Status200OK)
            .Produces<IReadOnlyList<ProductDetailsDto>>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status500InternalServerError);

        group.MapGet("/products/{id:long}", GetProductByIdAsync)
            .WithName("GetMnkProductById")
            .WithSummary("Получить полную карточку товара по ID")
            .WithDescription("""
                Возвращает одну полную карточку товара по идентификатору.
                Структура ответа: объект ProductDetailsDto с брендом, категорией, атрибутами, OEM-кодами и кроссами.
                
                Возможные ошибки:
                - 404: товар с указанным id не найден.
                - 500: внутренняя ошибка сервера.
                """)
            .Produces<ProductDetailsDto>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status500InternalServerError);

        return group;
    }

    private static async Task<IResult> SearchProductsAsync(
        [SwaggerParameter("Артикул для поиска. Обязательный параметр.")]
        string article,
        [SwaggerParameter("Бренд для дополнительного ранжирования результатов. Необязательный параметр.")]
        string? brand,
        [SwaggerParameter("Смещение в результирующем наборе. По умолчанию 0.")]
        int? skip,
        [SwaggerParameter("Количество элементов в ответе. По умолчанию 30, максимум 100. Фактически вернется не больше найденных записей.")]
        int? take,
        [SwaggerParameter("true — вернуть полную карточку; false — вернуть облегченный ответ (id/article/brand). По умолчанию false.")]
        bool? includeDetails,
        IMemoryCache cache,
        MnkDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var useDetails = includeDetails.GetValueOrDefault(false);

        var validationErrors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(article))
        {
            validationErrors[nameof(article)] = ["Article is required."];
        }

        var normalizedSkip = skip.GetValueOrDefault(0);
        if (normalizedSkip < 0)
        {
            validationErrors[nameof(skip)] = ["Skip must be greater than or equal to 0."];
        }

        var normalizedTake = take.GetValueOrDefault(DefaultResultLimit);
        if (normalizedTake <= 0)
        {
            validationErrors[nameof(take)] = ["Take must be greater than 0."];
        }
        else if (normalizedTake > MaxResultLimit)
        {
            normalizedTake = MaxResultLimit;
        }

        if (validationErrors.Count > 0)
        {
            return TypedResults.ValidationProblem(validationErrors);
        }

        var cacheKey = BuildSearchCacheKey(
            article,
            brand,
            normalizedSkip,
            normalizedTake,
            useDetails);

        if (cache.TryGetValue(cacheKey, out object? cached))
        {
            return cached switch
            {
                IReadOnlyList<ProductDetailsDto> details => TypedResults.Ok(details),
                IReadOnlyList<ProductSearchLiteDto> lite => TypedResults.Ok(lite),
                _ => TypedResults.Ok<IReadOnlyList<ProductSearchLiteDto>>([])
            };
        }

        var articleInput = article.Trim();
        var brandInput = brand?.Trim();
        var normalizedArticle = NormalizeForSearch(articleInput);
        var normalizedBrand = NormalizeForSearch(brandInput);
        var articleSeed = GetSeedToken(articleInput, normalizedArticle);
        var brandSeed = GetSeedToken(brandInput, normalizedBrand);

        var candidateQuery = dbContext.Products
            .AsNoTracking()
            .Select(p => new
            {
                p.Id,
                p.Article,
                BrandId = p.Brand.Id,
                BrandName = p.Brand.Name
            });

        if (!string.IsNullOrEmpty(articleSeed))
        {
            candidateQuery = candidateQuery.Where(p => p.Article.Contains(articleSeed));
        }

        if (!string.IsNullOrEmpty(brandSeed))
        {
            // Keep fuzzy behavior, but cheaply narrow the set using first brand character.
            var firstBrandChar = brandSeed[..1];
            candidateQuery = candidateQuery.Where(p => p.BrandName.StartsWith(firstBrandChar));
        }

        var effectiveCandidateLimit = string.IsNullOrEmpty(brandSeed) ? CandidateLimit : BrandCandidateLimit;

        var candidateRows = await candidateQuery
            .OrderBy(p => p.Id)
            .Take(effectiveCandidateLimit)
            .ToListAsync(cancellationToken);

        var candidates = candidateRows
            .Select(x => new SearchCandidate(x.Id, x.Article, x.BrandId, x.BrandName))
            .ToList();

        if (candidates.Count == 0)
        {
            if (useDetails)
            {
                var empty = Array.Empty<ProductDetailsDto>();
                cache.Set(cacheKey, empty, SearchCacheOptions);
                return TypedResults.Ok<IReadOnlyList<ProductDetailsDto>>(empty);
            }

            var emptyLite = Array.Empty<ProductSearchLiteDto>();
            cache.Set(cacheKey, emptyLite, SearchCacheOptions);
            return TypedResults.Ok<IReadOnlyList<ProductSearchLiteDto>>(emptyLite);
        }

        var scoredCandidates = candidates
            .Select(c => new
            {
                c.Id,
                Score = CalculateScore(
                    normalizedArticle,
                    normalizedBrand,
                    NormalizeForSearch(c.Article),
                    NormalizeForSearch(c.BrandName))
            })
            .OrderBy(x => x.Score)
            .ThenBy(x => x.Id)
            .Skip(normalizedSkip)
            .Take(normalizedTake)
            .ToList();

        var selectedIds = scoredCandidates.Select(x => x.Id).ToArray();
        var rankById = scoredCandidates
            .Select((item, index) => new { item.Id, Rank = index })
            .ToDictionary(x => x.Id, x => x.Rank);

        if (!useDetails)
        {
            var orderedLite = scoredCandidates
                .Join(
                    candidates,
                    scored => scored.Id,
                    candidate => candidate.Id,
                    (scored, candidate) => new { scored.Id, candidate.Article, candidate.BrandId, candidate.BrandName })
                .OrderBy(x => rankById.GetValueOrDefault(x.Id, int.MaxValue))
                .Select(x => new ProductSearchLiteDto(
                    x.Id,
                    x.Article,
                    new ProductBrandDto(x.BrandId, x.BrandName)))
                .ToList();

            cache.Set(cacheKey, orderedLite, SearchCacheOptions);
            return TypedResults.Ok<IReadOnlyList<ProductSearchLiteDto>>(orderedLite);
        }

        var detailsProducts = await dbContext.Products
            .AsNoTracking()
            .AsSplitQuery()
            .Where(p => selectedIds.Contains(p.Id))
            .Select(ProductQueries.DetailsProjection)
            .ToListAsync(cancellationToken);

        var orderedDetails = detailsProducts
            .OrderBy(p => rankById.GetValueOrDefault(p.Id, int.MaxValue))
            .ToList();

        cache.Set(cacheKey, orderedDetails, SearchCacheOptions);
        return TypedResults.Ok<IReadOnlyList<ProductDetailsDto>>(orderedDetails);
    }

    private static async Task<Results<Ok<ProductDetailsDto>, NotFound>> GetProductByIdAsync(
        [SwaggerParameter("Идентификатор товара в таблице products.")]
        long id,
        IMemoryCache cache,
        MnkDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var cacheKey = $"mnk:product:{id}";
        if (cache.TryGetValue(cacheKey, out ProductDetailsDto? cachedProduct))
        {
            return TypedResults.Ok(cachedProduct);
        }

        var product = await dbContext.Products
            .AsNoTracking()
            .AsSplitQuery()
            .Where(p => p.Id == id)
            .Select(ProductQueries.DetailsProjection)
            .FirstOrDefaultAsync(cancellationToken);

        if (product is not null)
        {
            cache.Set(cacheKey, product, ProductCacheOptions);
        }

        return product is null ? TypedResults.NotFound() : TypedResults.Ok(product);
    }

    private static string BuildSearchCacheKey(string article, string? brand, int skip, int take, bool includeDetails)
    {
        return $"mnk:search:{NormalizeForSearch(article)}:{NormalizeForSearch(brand)}:{skip}:{take}:{includeDetails}";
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

    private static string GetSeedToken(string? rawInput, string normalizedInput)
    {
        if (string.IsNullOrWhiteSpace(rawInput))
        {
            return string.Empty;
        }

        var tokens = rawInput
            .Split([' ', '-', '_', '/', '\\', '.', ',', ';', ':', '|'], StringSplitOptions.RemoveEmptyEntries)
            .Where(t => t.Length >= 2)
            .OrderByDescending(t => t.Length)
            .ToArray();

        if (tokens.Length > 0)
        {
            return tokens[0];
        }

        return normalizedInput.Length >= 3 ? normalizedInput[..3] : normalizedInput;
    }

    private static int CalculateScore(
        string normalizedArticleInput,
        string normalizedBrandInput,
        string normalizedArticleCandidate,
        string normalizedBrandCandidate)
    {
        var articleScore = StringSimilarityScore(normalizedArticleInput, normalizedArticleCandidate);
        var brandScore = string.IsNullOrEmpty(normalizedBrandInput)
            ? 0
            : StringSimilarityScore(normalizedBrandInput, normalizedBrandCandidate);

        return articleScore * 4 + brandScore;
    }

    private static int StringSimilarityScore(string query, string candidate)
    {
        if (string.IsNullOrEmpty(query) && string.IsNullOrEmpty(candidate))
        {
            return 0;
        }

        if (query == candidate)
        {
            return 0;
        }

        if (!string.IsNullOrEmpty(query) && candidate.StartsWith(query, StringComparison.Ordinal))
        {
            return 1;
        }

        if (!string.IsNullOrEmpty(query) && candidate.Contains(query, StringComparison.Ordinal))
        {
            return 2;
        }

        if (query.Length > 16 || candidate.Length > 16)
        {
            // Avoid expensive distance calculations for very long strings.
            return 3 + Math.Abs(query.Length - candidate.Length);
        }

        var distance = LevenshteinDistance(query, candidate);
        return 3 + distance;
    }

    private static int LevenshteinDistance(string source, string target)
    {
        if (source.Length == 0)
        {
            return target.Length;
        }

        if (target.Length == 0)
        {
            return source.Length;
        }

        var previous = new int[target.Length + 1];
        var current = new int[target.Length + 1];

        for (var j = 0; j <= target.Length; j++)
        {
            previous[j] = j;
        }

        for (var i = 1; i <= source.Length; i++)
        {
            current[0] = i;
            for (var j = 1; j <= target.Length; j++)
            {
                var cost = source[i - 1] == target[j - 1] ? 0 : 1;
                current[j] = Math.Min(
                    Math.Min(current[j - 1] + 1, previous[j] + 1),
                    previous[j - 1] + cost);
            }

            (previous, current) = (current, previous);
        }

        return previous[target.Length];
    }

    private sealed record SearchCandidate(long Id, string Article, long BrandId, string BrandName);
}
