using Microsoft.EntityFrameworkCore;
using OpenPOS.Server.Data;
using OpenPOS.Server.Models;

namespace OpenPOS.Server.Endpoints;

public static class ProductEndpoints
{
    public static IEndpointRouteBuilder MapProductEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/products").WithTags("Products");

        group.MapGet("/", async (
            OpenPosDbContext db,
            string? search,
            bool? includeInactive,
            int? limit,
            CancellationToken cancellationToken) =>
        {
            var query = db.Products.AsNoTracking().Include(x => x.Category).AsQueryable();

            if (includeInactive != true)
                query = query.Where(x => x.IsActive);

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(x =>
                    x.Name.Contains(term) ||
                    x.Sku.Contains(term) ||
                    (x.Barcode != null && x.Barcode.Contains(term)));
            }

            var take = Math.Clamp(limit ?? 50, 1, 200);
            var products = await query
                .OrderBy(x => x.Name)
                .Take(take)
                .Select(x => new ProductResponse(
                    x.Id, x.Sku, x.Name, x.Description, x.Barcode,
                    x.UnitPrice, x.TaxRate, x.IsActive, x.CategoryId,
                    x.Category == null ? null : x.Category.Name,
                    x.CreatedAt, x.UpdatedAt))
                .ToListAsync(cancellationToken);

            return Results.Ok(products);
        }).WithName("ListProducts");

        group.MapGet("/{id:guid}", async (Guid id, OpenPosDbContext db, CancellationToken cancellationToken) =>
        {
            var product = await db.Products.AsNoTracking()
                .Where(x => x.Id == id)
                .Select(x => new ProductResponse(
                    x.Id, x.Sku, x.Name, x.Description, x.Barcode,
                    x.UnitPrice, x.TaxRate, x.IsActive, x.CategoryId,
                    x.Category == null ? null : x.Category.Name,
                    x.CreatedAt, x.UpdatedAt))
                .SingleOrDefaultAsync(cancellationToken);

            return product is null ? Results.NotFound() : Results.Ok(product);
        }).WithName("GetProduct");

        group.MapPost("/", async (CreateProductRequest request, OpenPosDbContext db, CancellationToken cancellationToken) =>
        {
            var validation = Validate(request);
            if (validation is not null)
                return Results.ValidationProblem(validation);

            var sku = request.Sku.Trim();
            var barcode = NormalizeOptional(request.Barcode);

            if (await db.Products.AnyAsync(x => x.Sku == sku, cancellationToken))
                return Results.Conflict(new { error = "A product with this SKU already exists." });

            if (barcode is not null && await db.Products.AnyAsync(x => x.Barcode == barcode, cancellationToken))
                return Results.Conflict(new { error = "A product with this barcode already exists." });

            if (request.CategoryId is not null &&
                !await db.Categories.AnyAsync(x => x.Id == request.CategoryId, cancellationToken))
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["categoryId"] = ["The selected category does not exist."]
                });

            var now = DateTimeOffset.UtcNow;
            var product = new Product
            {
                Sku = sku,
                Name = request.Name.Trim(),
                Description = NormalizeOptional(request.Description),
                Barcode = barcode,
                UnitPrice = request.UnitPrice,
                TaxRate = request.TaxRate,
                CategoryId = request.CategoryId,
                CreatedAt = now,
                UpdatedAt = now
            };

            db.Products.Add(product);
            await db.SaveChangesAsync(cancellationToken);

            return Results.Created($"/api/v1/products/{product.Id}", ToResponse(product));
        }).WithName("CreateProduct");

        group.MapPut("/{id:guid}", async (
            Guid id,
            CreateProductRequest request,
            OpenPosDbContext db,
            CancellationToken cancellationToken) =>
        {
            var validation = Validate(request);
            if (validation is not null)
                return Results.ValidationProblem(validation);

            var product = await db.Products.Include(x => x.Category)
                .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
            if (product is null)
                return Results.NotFound();

            var sku = request.Sku.Trim();
            var barcode = NormalizeOptional(request.Barcode);

            if (await db.Products.AnyAsync(x => x.Id != id && x.Sku == sku, cancellationToken))
                return Results.Conflict(new { error = "A product with this SKU already exists." });

            if (barcode is not null &&
                await db.Products.AnyAsync(x => x.Id != id && x.Barcode == barcode, cancellationToken))
                return Results.Conflict(new { error = "A product with this barcode already exists." });

            if (request.CategoryId is not null &&
                !await db.Categories.AnyAsync(x => x.Id == request.CategoryId, cancellationToken))
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["categoryId"] = ["The selected category does not exist."]
                });

            product.Sku = sku;
            product.Name = request.Name.Trim();
            product.Description = NormalizeOptional(request.Description);
            product.Barcode = barcode;
            product.UnitPrice = request.UnitPrice;
            product.TaxRate = request.TaxRate;
            product.CategoryId = request.CategoryId;
            product.UpdatedAt = DateTimeOffset.UtcNow;

            await db.SaveChangesAsync(cancellationToken);
            return Results.Ok(ToResponse(product));
        }).WithName("UpdateProduct");

        group.MapDelete("/{id:guid}", async (
            Guid id,
            OpenPosDbContext db,
            CancellationToken cancellationToken) =>
        {
            var product = await db.Products.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
            if (product is null)
                return Results.NotFound();

            // Archive instead of deleting so historical sales can retain references.
            product.IsActive = false;
            product.UpdatedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(cancellationToken);
            return Results.NoContent();
        }).WithName("ArchiveProduct");

        return endpoints;
    }

    private static ProductResponse ToResponse(Product product) => new(
        product.Id, product.Sku, product.Name, product.Description, product.Barcode,
        product.UnitPrice, product.TaxRate, product.IsActive, product.CategoryId,
        product.Category?.Name, product.CreatedAt, product.UpdatedAt);

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static Dictionary<string, string[]>? Validate(CreateProductRequest request)
    {
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(request.Sku) || request.Sku.Trim().Length > 64)
            errors["sku"] = ["SKU is required and must be 64 characters or fewer."];

        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 180)
            errors["name"] = ["Name is required and must be 180 characters or fewer."];

        if (request.Description?.Length > 1000)
            errors["description"] = ["Description must be 1000 characters or fewer."];

        if (request.Barcode?.Length > 64)
            errors["barcode"] = ["Barcode must be 64 characters or fewer."];

        if (request.UnitPrice < 0 || request.UnitPrice > 9999999999.99m)
            errors["unitPrice"] = ["Unit price must be a non-negative amount within the supported range."];

        if (request.TaxRate < 0 || request.TaxRate > 100)
            errors["taxRate"] = ["Tax rate must be between 0 and 100."];

        return errors.Count == 0 ? null : errors;
    }
}

public sealed record CreateProductRequest(
    string Sku,
    string Name,
    string? Description,
    string? Barcode,
    decimal UnitPrice,
    decimal TaxRate,
    Guid? CategoryId);

public sealed record ProductResponse(
    Guid Id,
    string Sku,
    string Name,
    string? Description,
    string? Barcode,
    decimal UnitPrice,
    decimal TaxRate,
    bool IsActive,
    Guid? CategoryId,
    string? CategoryName,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
