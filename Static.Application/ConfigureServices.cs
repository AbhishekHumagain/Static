#define DISABLE_CACHING_BEHAVIOUR // Only for local testing (Comment to Enable)

using Static.Application.Backoffice.Moderation;
using Static.Application.Common.Features;
using Static.Application.Common.Notifications.Delivery;
using Static.Application.Backoffice.Moderation.Commands;
using System.Reflection;
using FluentValidation;
using Static.Application.Common.CurrentUserService;
using Static.MediatR.Behaviours.AntiXss;
using Static.MediatR.Behaviours.Cache;
using Static.MediatR.Behaviours.Cache.KeyGenerator;
using Static.MediatR.Behaviours.Logging;
using Static.MediatR.Behaviours.Performance;
using Static.MediatR.Behaviours.UnhandledException;
using Static.MediatR.Behaviours.Validation;
using Static.QueryUtils.Pagination.Validators;
using Static.UserSession.CurrentUser;
using Static.UserSession.CurrentUser.Guid;
using Microsoft.Extensions.DependencyInjection;
using Static.Application.Common.Behaviours;
using Static.Application.Common.UserSync;

namespace Static.Application;

public static class ConfigureServices
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddAutoMapper(cfg => { }, Assembly.GetExecutingAssembly());

        services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly());

        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(Assembly.GetExecutingAssembly());
            cfg.AddOpenBehavior(typeof(LoggingBehaviour<,>));
            cfg.AddOpenBehavior(typeof(UnhandledExceptionBehaviour<,>));
            cfg.AddOpenBehavior(typeof(AntiXssBehaviour<,>));
            cfg.AddOpenBehavior(typeof(ValidationBehaviour<,>));
            cfg.AddOpenBehavior(typeof(PerformanceBehaviour<,>));
#if !(DEBUG && DISABLE_CACHING_BEHAVIOUR)
            cfg.AddOpenBehavior(typeof(CachingBehaviour<,>));
#endif
            // Outside the unit of work, so it runs once the transaction is settled.
            cfg.AddOpenBehavior(typeof(DeferredNotificationBehaviour<,>));
            cfg.AddOpenBehavior(typeof(UnitOfWorkBehavior<,>));
        });

        services.AddPaginatedQueryValidators();
        
        services.AddCurrentUserService();
        services.AddBaseCurrentUserService();
        services.AddGuidBasedCurrentUserService();
        
        services.AddCacheKeyGenerator();

        services.AddUserSyncService();

        // Feature flags: the settings are cached across requests, the access check is per request.
        services.AddSingleton<FeatureFlagCache>();
        services.AddScoped<IFeatureAccess, FeatureAccess>();

        // Content moderation: one view over every feature's content, and the actions on it.
        services.AddScoped<ModerationSources>();
        services.AddScoped<ContentModerator>();

        return services;
    }
}