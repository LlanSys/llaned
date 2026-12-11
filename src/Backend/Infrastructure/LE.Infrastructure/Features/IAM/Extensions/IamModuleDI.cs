using LE.Application.Features.IAM.ExternalSignIn.Contracts.Interfaces;
using LE.Infrastructure.Features.IAM.ExternalSignIn.Services;
using LE.Application.Features.ControlPlane.Staff;
using LE.Infrastructure.Features.ControlPlane.Staff;
using LE.Domain.Features.IAM.Users.Entities;
using LE.Domain.Features.IAM.Contracts;
using LE.Persistence.Features.IAM.Users.Stores;
using LE.Infrastructure.Configuration;
using LE.Infrastructure.Features.IAM.Users.Contracts.Implementations.Services;
using LE.Infrastructure.Features.Shared.Notifications.Contracts.Implementations.Services;
using LE.Application.Features.IAM.Users.Contracts.Interfaces;
using LE.Application.Features.Shared.Notifications.Contracts.Interfaces;
using LE.Infrastructure.Extensions;
using LE.Infrastructure.Features.IAM.AspNetCoreIdentity.CommandHandlers;
using LE.Infrastructure.Features.IAM.Users.Seeding;
using LE.Infrastructure.Features.IAM.Authorization;
using LE.Persistence.Features.IAM.DataContext;
using LE.Persistence.Features.IAM.Extensions;
using MediatR;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace LE.Infrastructure.Features.IAM.Extensions;

public static class IamModuleDI
{
    public static IServiceCollection AddIamModule(this IServiceCollection services, IConfiguration configuration, IWebHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(environment);

        services.AddIamPersistence(configuration, environment);

        services.Configure<DevelopmentSeedSettings>(configuration.GetSection(DevelopmentSeedSettings.SectionName));

        services.AddIdentity<AppUser, AppRole>(DependencyInjection.ConfigureIdentityOptions)
            .AddEntityFrameworkStores<IamDBContext>()
            .AddUserStore<TenantUserStore>()
            .AddDefaultTokenProviders();

        DependencyInjection.ConfigureAuthentication(services, configuration);

        services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblyContaining<Login>());

        services.AddScoped<IJwtService, JwtService>();
        services.AddScoped<IClaimsService, ClaimsService>();
        services.AddScoped<IamDelegation>();
        services.AddScoped<InvitedLecturerRoles>();
        services.AddScoped<IPlatformStaffService, PlatformStaffService>();
        services.AddScoped<ISignInDirectoryPolicy, SignInDirectoryPolicy>();
        services.AddScoped<ITenantAccountLimitProvider, TenantAccountLimitProvider>();
        services.AddScoped<IAppUserService, AppUserService>();
        services.AddScoped<ISessionService, SessionService>();
        services.AddScoped<ISmsComposer, SmsComposer>();
        services.AddScoped<IUserContextService, UserContextService>();
        services.AddScoped<DevelopmentIdentitySeeder>();

        return services;
    }
}
