using FluentValidation;
using Mandys.Api.Validators;
using Mandys.Application.Configuration;
using Mandys.Application.DTOs;
using Mandys.Application.Services.Implementations;
using Mandys.Application.Services.Interfaces;
using Mandys.Infrastructure.Persistence.Repositories;

namespace Mandys.Api.Configuration;

public static class CashRegisterConfiguration
{
    public static void ConfigureCashRegisters(this WebApplicationBuilder wab)
    {
        wab.Services.Configure<CashRegisterOptions>(wab.Configuration.GetSection(CashRegisterOptions.SectionName));

        wab.Services.AddScoped<ICashRegisterReconciliationRepository, CashRegisterReconciliationRepository>();
        wab.Services.AddScoped<ICashRegisterService, CashRegisterService>();

        wab.Services.AddScoped<IValidator<CreateCashRegisterReconciliationRequest>, CreateCashRegisterReconciliationRequestValidator>();
        wab.Services.AddScoped<IValidator<ReconcileCashRegisterReasonRequest>, ReconcileCashRegisterReasonRequestValidator>();
    }
}
