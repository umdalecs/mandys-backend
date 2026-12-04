using Carter;
using Mandys.Application.Services;
using Mandys.Application.Services.Interfaces;
using Mandys.Domain;

namespace Mandys.Api.Handlers;

public class EmployeeDiscountHandler : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var routes = app.MapGroup("/employee-discount-code")
            .WithTags("EmployeeDiscount")
            .RequireAuthorization();

        routes.MapGet("", GetCurrentCode)
            .RequireAuthorization(policy => policy.RequireRole(Roles.Employees));

        routes.MapPost("/rotate", RotateCode)
            .RequireAuthorization(policy => policy.RequireRole(Roles.Administrator));
    }

    private static async Task<IResult> GetCurrentCode(
        IEmployeeDiscountService employeeDiscountService,
        CancellationToken ct)
    {
        try
        {
            return Results.Ok(await employeeDiscountService.GetCurrentCodeAsync(ct));
        }
        catch (ServiceException ex)
        {
            return MapError(ex);
        }
    }

    private static async Task<IResult> RotateCode(
        IEmployeeDiscountService employeeDiscountService,
        CancellationToken ct)
    {
        try
        {
            return Results.Ok(await employeeDiscountService.RotateCodeAsync(ct));
        }
        catch (ServiceException ex)
        {
            return MapError(ex);
        }
    }

    private static IResult MapError(ServiceException ex) =>
        ex.StatusCode switch
        {
            StatusCodes.Status400BadRequest => Results.BadRequest(new { message = ex.Message }),
            StatusCodes.Status404NotFound => Results.NotFound(new { message = ex.Message }),
            StatusCodes.Status409Conflict => Results.Conflict(new { message = ex.Message }),
            _ => Results.Unauthorized()
        };
}
