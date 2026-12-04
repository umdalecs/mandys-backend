using Carter;
using FluentValidation;
using Mandys.Api.Validators;
using Mandys.Application.DTOs;
using Mandys.Application.Services;
using Mandys.Application.Services.Interfaces;
using Mandys.Domain;
using Microsoft.AspNetCore.Mvc;

namespace Mandys.Api.Handlers;

public class CustomerHandler : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var customerRoutes = app.MapGroup("/customers")
            .WithTags("Customers");

        customerRoutes.MapPost("", RegisterCustomer);

        customerRoutes.MapGet("", GetCustomers)
            .RequireAuthorization(policy => policy.RequireRole(
                Roles.Administrator,
                Roles.Cashier,
                Roles.BranchChief,
                Roles.OpChief));

        customerRoutes.MapGet("/by-email", GetCustomerByEmail)
            .RequireAuthorization(policy => policy.RequireRole(
                Roles.Administrator,
                Roles.Cashier,
                Roles.BranchChief,
                Roles.OpChief));

        customerRoutes.MapGet("/{id:int}", GetCustomerById)
            .RequireAuthorization(policy => policy.RequireRole(
                Roles.Administrator,
                Roles.Cashier,
                Roles.BranchChief,
                Roles.OpChief));

        customerRoutes.MapPut("/{id:int}", UpdateCustomer)
            .RequireAuthorization(policy => policy.RequireRole(
                Roles.Administrator,
                Roles.Cashier,
                Roles.Customer,
                Roles.BranchChief));

        customerRoutes.MapDelete("/{id:int}", DeleteCustomer)
            .RequireAuthorization(policy => policy.RequireRole(
                Roles.Administrator,
                Roles.Cashier));
    }

    private static async Task<IResult> GetCustomers(
        ICustomerService customerService,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null,
        [FromQuery] string? email = null,
        [FromQuery] string? orderBy = null)
    {
        return Results.Ok(await customerService.GetCustomersAsync(page, pageSize, search, email, orderBy));
    }

    private static async Task<IResult> GetCustomerByEmail(
        [FromQuery] string? email,
        ICustomerService customerService)
    {
        try
        {
            return Results.Ok(await customerService.GetByEmailAsync(email ?? string.Empty));
        }
        catch (ServiceException ex)
        {
            return MapCustomerError(ex);
        }
    }

    private static async Task<IResult> GetCustomerById(
        int id,
        ICustomerService customerService)
    {
        try
        {
            return Results.Ok(await customerService.GetByIdAsync(id));
        }
        catch (ServiceException ex)
        {
            return MapCustomerError(ex);
        }
    }

    private static async Task<IResult> RegisterCustomer(
        [FromBody] RegisterCustomerRequest request,
        IValidator<RegisterCustomerRequest> validator,
        ICustomerService customerService)
    {
        try
        {
            RequestValidation.ThrowIfInvalid(validator.Validate(request));

            var created = await customerService.RegisterAsync(request);
            return Results.Created($"/customers/{created.Id}", created);
        }
        catch (ServiceException ex)
        {
            return MapCustomerError(ex);
        }
    }

    private static async Task<IResult> UpdateCustomer(
        int id,
        [FromBody] UpdateCustomerRequest request,
        IValidator<UpdateCustomerRequest> validator,
        ICustomerService customerService)
    {
        try
        {
            RequestValidation.ThrowIfInvalid(validator.Validate(request));

            return Results.Ok(await customerService.UpdateAsync(id, request));
        }
        catch (ServiceException ex)
        {
            return MapCustomerError(ex);
        }
    }

    private static async Task<IResult> DeleteCustomer(
        int id,
        ICustomerService customerService)
    {
        try
        {
            await customerService.DeleteAsync(id);
            return Results.NoContent();
        }
        catch (ServiceException ex)
        {
            return MapCustomerError(ex);
        }
    }

    private static IResult MapCustomerError(ServiceException ex) =>
        ex.StatusCode switch
        {
            StatusCodes.Status400BadRequest => Results.BadRequest(new { message = ex.Message }),
            StatusCodes.Status404NotFound => Results.NotFound(new { message = ex.Message }),
            StatusCodes.Status409Conflict => Results.Conflict(new { message = ex.Message }),
            _ => Results.Unauthorized()
        };
}
