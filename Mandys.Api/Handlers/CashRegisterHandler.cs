using System.Security.Claims;
using Carter;
using FluentValidation;
using Mandys.Api.Validators;
using Mandys.Application.Common;
using Mandys.Application.DTOs;
using Mandys.Application.Services;
using Mandys.Application.Services.Interfaces;
using Mandys.Domain;
using Microsoft.AspNetCore.Mvc;

namespace Mandys.Api.Handlers;

public class CashRegisterHandler : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var branchCashRegisterRoutes = app.MapGroup("/branches/{branchId:int}")
            .WithTags("CashRegisters")
            .RequireAuthorization(policy => policy.RequireRole(
                Roles.Administrator,
                Roles.OpChief));

        branchCashRegisterRoutes.MapGet("/cash-registers", GetBranchCashRegisters);
        branchCashRegisterRoutes.MapGet(
            "/cash-registers/{userId:int}/reconciliation/status",
            GetBranchCashRegisterReconciliationStatus);
        branchCashRegisterRoutes.MapGet(
            "/cash-registers/{userId:int}/orders",
            GetBranchCashRegisterOrders);

        var adminReconciliationRoutes = app.MapGroup("/branches/{branchId:int}")
            .WithTags("CashRegisters")
            .RequireAuthorization(policy => policy.RequireRole(Roles.Administrator));

        adminReconciliationRoutes.MapPost(
            "/cash-registers/{userId:int}/reconciliation",
            CreateBranchCashRegisterReconciliation);
        adminReconciliationRoutes.MapPut(
            "/cash-registers/{userId:int}/reconciliations/{reconciliationId:int}/reason",
            ReconcileBranchCashRegisterDiscrepancy);

        var ownCashRegisterRoutes = app.MapGroup("/cash-registers")
            .WithTags("CashRegisters")
            .RequireAuthorization(policy => policy.RequireRole(Roles.BranchChief));

        ownCashRegisterRoutes.MapGet("", GetOwnBranchCashRegisters);
        ownCashRegisterRoutes.MapGet(
            "/{userId:int}/reconciliation/status",
            GetOwnBranchCashRegisterReconciliationStatus);
        ownCashRegisterRoutes.MapGet(
            "/{userId:int}/orders",
            GetOwnBranchCashRegisterOrders);
        ownCashRegisterRoutes.MapPost(
            "/{userId:int}/reconciliation",
            CreateOwnBranchCashRegisterReconciliation);
        ownCashRegisterRoutes.MapPut(
            "/{userId:int}/reconciliations/{reconciliationId:int}/reason",
            ReconcileOwnBranchCashRegisterDiscrepancy);
    }

    private static async Task<IResult> GetBranchCashRegisters(
        int branchId,
        ClaimsPrincipal claimsPrincipal,
        ICashRegisterService cashRegisterService)
    {
        try
        {
            var (_, userRole, userBranchId) = ExtractUserContext(claimsPrincipal);
            return Results.Ok(await cashRegisterService.GetBranchCashRegistersAsync(branchId, userRole, userBranchId));
        }
        catch (ServiceException ex)
        {
            return MapError(ex);
        }
    }

    private static async Task<IResult> GetOwnBranchCashRegisters(
        ClaimsPrincipal claimsPrincipal,
        ICashRegisterService cashRegisterService)
    {
        try
        {
            var (_, userRole, userBranchId) = ExtractUserContext(claimsPrincipal);
            if (!userBranchId.HasValue)
            {
                throw ServiceException.BadRequest("El usuario actual no tiene una sucursal asignada.");
            }

            return Results.Ok(await cashRegisterService.GetBranchCashRegistersAsync(
                userBranchId.Value, userRole, userBranchId));
        }
        catch (ServiceException ex)
        {
            return MapError(ex);
        }
    }

    private static async Task<IResult> GetBranchCashRegisterReconciliationStatus(
        int branchId,
        int userId,
        ClaimsPrincipal claimsPrincipal,
        ICashRegisterService cashRegisterService)
    {
        try
        {
            var (_, userRole, userBranchId) = ExtractUserContext(claimsPrincipal);
            return Results.Ok(await cashRegisterService.GetReconciliationStatusAsync(
                branchId, userId, userRole, userBranchId));
        }
        catch (ServiceException ex)
        {
            return MapError(ex);
        }
    }

    private static async Task<IResult> GetOwnBranchCashRegisterReconciliationStatus(
        int userId,
        ClaimsPrincipal claimsPrincipal,
        ICashRegisterService cashRegisterService)
    {
        try
        {
            var (_, userRole, userBranchId) = ExtractUserContext(claimsPrincipal);
            if (!userBranchId.HasValue)
            {
                throw ServiceException.BadRequest("El usuario actual no tiene una sucursal asignada.");
            }

            return Results.Ok(await cashRegisterService.GetReconciliationStatusAsync(
                userBranchId.Value, userId, userRole, userBranchId));
        }
        catch (ServiceException ex)
        {
            return MapError(ex);
        }
    }

    private static async Task<IResult> GetBranchCashRegisterOrders(
        int branchId,
        int userId,
        ClaimsPrincipal claimsPrincipal,
        ICashRegisterService cashRegisterService,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? status = null,
        [FromQuery] string? orderBy = null)
    {
        try
        {
            var (_, userRole, userBranchId) = ExtractUserContext(claimsPrincipal);
            return Results.Ok(await cashRegisterService.GetCashRegisterOrdersAsync(
                branchId, userId, userRole, userBranchId, status, page, pageSize, orderBy));
        }
        catch (ServiceException ex)
        {
            return MapError(ex);
        }
    }

    private static async Task<IResult> GetOwnBranchCashRegisterOrders(
        int userId,
        ClaimsPrincipal claimsPrincipal,
        ICashRegisterService cashRegisterService,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? status = null,
        [FromQuery] string? orderBy = null)
    {
        try
        {
            var (_, userRole, userBranchId) = ExtractUserContext(claimsPrincipal);
            if (!userBranchId.HasValue)
            {
                throw ServiceException.BadRequest("El usuario actual no tiene una sucursal asignada.");
            }

            return Results.Ok(await cashRegisterService.GetCashRegisterOrdersAsync(
                userBranchId.Value, userId, userRole, userBranchId, status, page, pageSize, orderBy));
        }
        catch (ServiceException ex)
        {
            return MapError(ex);
        }
    }

    private static async Task<IResult> CreateBranchCashRegisterReconciliation(
        int branchId,
        int userId,
        [FromBody] CreateCashRegisterReconciliationRequest request,
        IValidator<CreateCashRegisterReconciliationRequest> validator,
        ClaimsPrincipal claimsPrincipal,
        ICashRegisterService cashRegisterService)
    {
        try
        {
            RequestValidation.ThrowIfInvalid(validator.Validate(request));
            var (requesterId, userRole, userBranchId) = ExtractUserContext(claimsPrincipal);
            var created = await cashRegisterService.CreateReconciliationAsync(
                branchId, userId, request, requesterId, userRole, userBranchId);
            return Results.Created(
                $"/branches/{branchId}/cash-registers/{userId}/reconciliations/{created.Id}",
                created);
        }
        catch (ServiceException ex)
        {
            return MapError(ex);
        }
    }

    private static async Task<IResult> ReconcileBranchCashRegisterDiscrepancy(
        int branchId,
        int userId,
        int reconciliationId,
        [FromBody] ReconcileCashRegisterReasonRequest request,
        IValidator<ReconcileCashRegisterReasonRequest> validator,
        ClaimsPrincipal claimsPrincipal,
        ICashRegisterService cashRegisterService)
    {
        try
        {
            RequestValidation.ThrowIfInvalid(validator.Validate(request));
            var (requesterId, userRole, userBranchId) = ExtractUserContext(claimsPrincipal);
            var updated = await cashRegisterService.ReconcileDiscrepancyAsync(
                branchId, userId, reconciliationId, request, requesterId, userRole, userBranchId);
            return Results.Ok(updated);
        }
        catch (ServiceException ex)
        {
            return MapError(ex);
        }
    }

    private static async Task<IResult> CreateOwnBranchCashRegisterReconciliation(
        int userId,
        [FromBody] CreateCashRegisterReconciliationRequest request,
        IValidator<CreateCashRegisterReconciliationRequest> validator,
        ClaimsPrincipal claimsPrincipal,
        ICashRegisterService cashRegisterService)
    {
        try
        {
            RequestValidation.ThrowIfInvalid(validator.Validate(request));
            var (requesterId, userRole, userBranchId) = ExtractUserContext(claimsPrincipal);
            if (!userBranchId.HasValue)
            {
                throw ServiceException.BadRequest("El usuario actual no tiene una sucursal asignada.");
            }

            var created = await cashRegisterService.CreateReconciliationAsync(
                userBranchId.Value, userId, request, requesterId, userRole, userBranchId);
            return Results.Created(
                $"/cash-registers/{userId}/reconciliations/{created.Id}",
                created);
        }
        catch (ServiceException ex)
        {
            return MapError(ex);
        }
    }

    private static async Task<IResult> ReconcileOwnBranchCashRegisterDiscrepancy(
        int userId,
        int reconciliationId,
        [FromBody] ReconcileCashRegisterReasonRequest request,
        IValidator<ReconcileCashRegisterReasonRequest> validator,
        ClaimsPrincipal claimsPrincipal,
        ICashRegisterService cashRegisterService)
    {
        try
        {
            RequestValidation.ThrowIfInvalid(validator.Validate(request));
            var (requesterId, userRole, userBranchId) = ExtractUserContext(claimsPrincipal);
            if (!userBranchId.HasValue)
            {
                throw ServiceException.BadRequest("El usuario actual no tiene una sucursal asignada.");
            }

            var updated = await cashRegisterService.ReconcileDiscrepancyAsync(
                userBranchId.Value, userId, reconciliationId, request, requesterId, userRole, userBranchId);
            return Results.Ok(updated);
        }
        catch (ServiceException ex)
        {
            return MapError(ex);
        }
    }

    private static (int UserId, string UserRole, int? UserBranchId) ExtractUserContext(ClaimsPrincipal claimsPrincipal)
    {
        var userId = claimsPrincipal.GetUserId()
            ?? throw ServiceException.Unauthorized();
        var userRole = claimsPrincipal.GetUserRole()
            ?? throw ServiceException.Unauthorized();
        var userBranchId = claimsPrincipal.GetBranchId();
        return (userId, userRole, userBranchId);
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
