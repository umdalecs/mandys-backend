using Mandys.Api.Services;
using Mandys.Application.Configuration;
using Mandys.Application.Services.Implementations;
using Mandys.Application.Services.Interfaces;
using Mandys.Infrastructure.Persistence.Repositories;

namespace Mandys.Api.Configuration;

public static class EmployeeDiscountConfiguration
{
    public static void ConfigureEmployeeDiscount(this WebApplicationBuilder wab)
    {
        wab.Services.Configure<EmployeeDiscountOptions>(
            wab.Configuration.GetSection(EmployeeDiscountOptions.SectionName));

        wab.Services.AddScoped<IEmployeeDiscountCodeRepository, EmployeeDiscountCodeRepository>();
        wab.Services.AddScoped<IEmployeeDiscountService, EmployeeDiscountService>();
        wab.Services.AddHostedService<EmployeeDiscountCodeRotationService>();
    }
}
