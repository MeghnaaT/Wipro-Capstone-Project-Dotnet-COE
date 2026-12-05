using Microsoft.Extensions.DependencyInjection;
using XYZEvents.Application.Interfaces;
using XYZEvents.Application.Services;

namespace XYZEvents.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<IEventService, EventService>();
        return services;
    }
}
