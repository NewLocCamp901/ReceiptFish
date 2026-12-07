using Microsoft.Extensions.DependencyInjection;

namespace ReceiptFish.Web.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        return services;
    }
}
