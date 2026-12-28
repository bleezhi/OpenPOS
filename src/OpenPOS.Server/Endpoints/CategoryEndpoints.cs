using Microsoft.EntityFrameworkCore;
using OpenPOS.Server.Data;
using OpenPOS.Server.Models;

namespace OpenPOS.Server.Endpoints;

public static class CategoryEndpoints
{
    public static IEndpointRouteBuilder MapCategoryEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/categories").WithTags("Categories");

        group.MapGet("/", async (OpenPosDbContext db, CancellationToken cancellationToken) =>
        {
            var categories = await db.Categories.AsNoTracking()
                .OrderBy(x => x.Name)
                .Select(x => new CategoryResponse(x.Id, x.Name, x.Description, x.CreatedAt))
                .ToListAsync(cancellationToken);

            return Results.Ok(categories);
        }).WithName("ListCategories");

        group.MapGet("/{id:guid}", async (
            Guid id,
            OpenPosDbContext db,
            CancellationToken cancellationToken) =>
        {
            var category = await db.Categories.AsNoTracking()
                .Where(x => x.Id == id)
                .Select(x => new CategoryResponse(x.Id, x.Name, x.Description, x.CreatedAt))
                .SingleOrDefaultAsync(cancellationToken);

            return category is null ? Results.NotFound() : Results.Ok(category);
        }).WithName("GetCategory");

        group.MapPost("/", async (
            CreateCategoryRequest request,
            OpenPosDbContext db,
            CancellationToken cancellationToken) =>
        {
            var validation = Validate(request);
            if (validation is not null)
                return Results.ValidationProblem(validation);

            var name = request.Name.Trim();
            if (await db.Categories.AnyAsync(x => x.Name == name, cancellationToken))
                return Results.Conflict(new { error = "A category with this name already exists." });

            var category = new Category
            {
                Name = name,
                Description = NormalizeOptional(request.Description),
                CreatedAt = DateTimeOffset.UtcNow
            };

            db.Categories.Add(category);
            await db.SaveChangesAsync(cancellationToken);

            return Results.Created($"/api/v1/categories/{category.Id}", ToResponse(category));
        }).WithName("CreateCategory");

        group.MapPut("/{id:guid}", async (
            Guid id,
            CreateCategoryRequest request,
            OpenPosDbContext db,
            CancellationToken cancellationToken) =>
        {
            var validation = Validate(request);
            if (validation is not null)
                return Results.ValidationProblem(validation);

            var category = await db.Categories.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
            if (category is null)
                return Results.NotFound();

            var name = request.Name.Trim();
            if (await db.Categories.AnyAsync(x => x.Id != id && x.Name == name, cancellationToken))
                return Results.Conflict(new { error = "A category with this name already exists." });

            category.Name = name;
            category.Description = NormalizeOptional(request.Description);
            await db.SaveChangesAsync(cancellationToken);

            return Results.Ok(ToResponse(category));
        }).WithName("UpdateCategory");

        group.MapDelete("/{id:guid}", async (
            Guid id,
            OpenPosDbContext db,
            CancellationToken cancellationToken) =>
        {
            var category = await db.Categories.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
            if (category is null)
                return Results.NotFound();

            // Product.CategoryId is configured with SetNull, so products remain.
            db.Categories.Remove(category);
            await db.SaveChangesAsync(cancellationToken);
            return Results.NoContent();
        }).WithName("DeleteCategory");

        return endpoints;
    }

    private static CategoryResponse ToResponse(Category category) =>
        new(category.Id, category.Name, category.Description, category.CreatedAt);

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static Dictionary<string, string[]>? Validate(CreateCategoryRequest request)
    {
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 120)
            errors["name"] = ["Category name is required and must be 120 characters or fewer."];

        if (request.Description?.Length > 500)
            errors["description"] = ["Description must be 500 characters or fewer."];

        return errors.Count == 0 ? null : errors;
    }
}

public sealed record CreateCategoryRequest(string Name, string? Description);
public sealed record CategoryResponse(Guid Id, string Name, string? Description, DateTimeOffset CreatedAt);
