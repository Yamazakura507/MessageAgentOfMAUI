using CollectionLib.Handlers;
using LottieAgent.Controls;
using LottieAgent.Extensions;
using SkiaSharp.Views.Maui.Controls.Hosting;
using SkiaSharp.Views.Maui.Handlers;
using MessageAgent.Controls.Provider;
using MessageAgent.Services;
using MessageAgent.Services.Factory;
using MessageAgent.Services.Handlers;
using MessageAgent.Services.Interfaces;
using MessageAgent.Services.Resolvers;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace MessageAgent.Extensions;

/// <summary>
/// Registers MessageAgent and all dependencies, including LottieAgent.
/// The consuming MauiProgram only needs to call AddMessageAgentControls().
/// </summary>
public static class MessageAgentControlsServiceCollectionExtensions
{
    /// <summary>
    /// Registers MessageAgent services, SkiaSharp handlers and the derived LottieView handler
    /// on a MAUI application builder. This is the preferred entry point for MAUI applications.
    /// </summary>
    /// <param name="builder">The MAUI application builder to configure.</param>
    /// <returns>The supplied builder for chained configuration.</returns>
    public static MauiAppBuilder AddMessageAgentControls(this MauiAppBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.UseSkiaSharp();
        builder.ConfigureMauiHandlers(handlers => handlers.AddHandler<LottieView, SKCanvasViewHandler>());
        builder.Services.AddMessageAgentControls();

        return builder;
    }

    /// <summary>
    /// Registers MessageAgent services in a service collection.
    /// A MAUI application must additionally register the native Lottie handlers through
    /// the <see cref="AddMessageAgentControls(MauiAppBuilder)"/> overload.
    /// </summary>
    /// <param name="services">The service collection to configure.</param>
    /// <returns>The supplied collection for chained registration.</returns>
    public static IServiceCollection AddMessageAgentControls(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddLottieAgent();

        HandlerAction.Progress = new MessageAgentHandlerProgress();

        services.TryAddEnumerable(ServiceDescriptor.Singleton<IVisualValueHandler, ImageVisualValueHandler>());
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IVisualValueHandler, LottieVisualValueHandler>());
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IVisualValueHandler, ElementVisualValueHandler>());

        services.TryAddSingleton<IVisualValueViewFactory, VisualValueViewFactory>();
        services.TryAddSingleton<IStatusBorderColorResolver, StatusBorderColorResolver>();
        services.TryAddSingleton<IMessagePresentationService, MessagePresentationService>();

        #if WINDOWS
            services.TryAddSingleton<IMessageNotificationService, WindowsMessageNotificationService>();
        #elif ANDROID
            services.TryAddSingleton<IMessageNotificationService, AndroidMessageNotificationService>();
        #endif

        services.TryAddTransient<IMessageLabelAnimator, MessageLabelAnimator>();
        services.TryAddTransient<IMessageAutoHideService, MessageAutoHideService>();
        services.TryAddTransient<IMessageDetailsPageFactory, MessageDetailsPageFactory>();

        services.AddTransient<MessageProvider>();

        return services;
    }
}
