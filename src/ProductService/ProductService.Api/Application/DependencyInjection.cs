namespace ProductService.Api.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.Scan(scan => scan
            .FromAssemblies(typeof(DependencyInjection).Assembly)
            .AddClasses(c => c.Where(t => t.Name == "Handler" || t.Name.EndsWith("Handler")))
            .AsSelf()
            .WithScopedLifetime()
        );

        return services;
    }
}