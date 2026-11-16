using ApiServer.Auth;
using Application.Factory.FactoryImplementation.Demo;
using Application.Factory.FactoryInterface.Demo;
using Application.Factory.FactoryImplementation.SystemDefaults;
using Application.Factory.FactoryInterface.SystemDefaults;
using Application.Core;
using Domain.Core;
using Domain.IRepository.Demo;
using Infrastructure.Core;
using Infrastructure.Repository.Demo;

namespace ApiServer.StartupConfig;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddProjectServices(this IServiceCollection services)
    {
        #region Core

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddSingleton<JwtService>();
        services.AddHttpContextAccessor();
        services.AddScoped<IUserContextService, UserContextService>();
        services.AddScoped<IRequestContextService, RequestContextService>();
        services.AddScoped<IAppActivityLogger, FileAppActivityLogger>();
        services.AddSingleton<IDbTransactionLogger, FileDbTransactionLogger>();

        #endregion

        #region Factories

        // System defaults (startup seed data, StartupSettings:RunSystemDefaults)
        services.AddScoped<ISystemDefaultFactory, SystemDefaultFactory>();

        // Demo
        services.AddScoped<INotesFactory, NotesFactory>();

        #endregion

        #region Repositories

        // Demo
        services.AddScoped<INotesRepository, NotesRepository>();

        #endregion

        return services;
    }
}
