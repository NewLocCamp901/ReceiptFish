using Microsoft.Extensions.DependencyInjection;
using ReceiptFish.Web.Application.Companies;
using ReceiptFish.Web.Application.Onboarding;
using ReceiptFish.Web.Application.Users;
using ReceiptFish.Web.Application.Uploads;
using ReceiptFish.Web.Application.SearchEdit;
using ReceiptFish.Web.Application.Reports;
using ReceiptFish.Web.Application.IntakeStatus;

namespace ReceiptFish.Web.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IOnboardingService, OnboardingService>();
        services.AddScoped<ICompaniesService, CompaniesService>();
        services.AddScoped<IUsersService, UsersService>();
        services.AddScoped<IUploadsService, UploadsService>();
        services.AddScoped<ISearchEditService, SearchEditService>();
        services.AddScoped<IReportsService, ReportsService>();
        services.AddScoped<IIntakeStatusService, IntakeStatusService>();

        return services;
    }
}
