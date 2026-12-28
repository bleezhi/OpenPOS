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

        group.MapPost("/", async (CreateCategoryRequest request, OpenPosDbContext db, CancellationToken cancellationToken) =>
        {
            if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 120)
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["name"] = ["Category name is required and must be 120 characters or fewer."]
                });

            var name = request.Name.Trim();
            if (request.Description?.Length > 500)
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["description"] = ["Description must be 500 characters or fewer."]
                });

            if (await db.Categories.AnyAsync(x => x.Name == name, cancellationToken))
                return Results.Conflict(new { error = "A category with this name already exists." });

            var category = new Category
            {
                Name = name,
                Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
                CreatedAt = DateTimeOffset.UtcNow
            };

            db.Categories.Add(category);
            await db.SaveChangesAsync(cancellationToken);

            return Results.Created($"/api/v1/categories/{category.Id}",
                new CategoryResponse(category.Id, category.Name, category.Description, category.CreatedAt));
        }).WithName("CreateCategory");

        return endpoints;
    }
}

public sealed record CreateCategoryRequest(string Name, string? Description);
public sealed record CategoryResponse(Guid Id, string Name, string? Description, DateTimeOffset CreatedAt);
