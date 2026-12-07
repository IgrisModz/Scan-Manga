using CommunityToolkit.Maui;
using MauiIcons.FontAwesome.Brands;
using MauiIcons.MaterialSymbols.Rounded;
using Plugin.DeviceCharging;
using Scan_Manga.Services;
using Scan_Manga.Pages;
using Scan_Manga.ViewModels;

using Scan_Manga.Controls;
using Microsoft.Maui.Handlers;

#if ANDROID
using Scan_Manga.Platforms.Android;
#elif IOS || MACCATALYST
using Scan_Manga.Platforms.iOS;
#elif WINDOWS
using Scan_Manga.Platforms.Windows;
#endif

using Microsoft.Extensions.Logging;

namespace Scan_Manga;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .UseMauiCommunityToolkit()
            .UseFontAwesomeBrands()
            .UseMaterialSymbolsRounded()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            })
            .ConfigureMauiHandlers(handlers =>
            {
                handlers.AddHandler<CustomWebView, CustomWebViewHandler>();
                handlers.AddHandler<Layout, LayoutHandler>();
            });

        builder.Services.AddDeviceCharging();

        builder.Services.AddSingleton<ISettingsService, SettingsService>();
        builder.Services.AddSingleton<IHistoryService, HistoryService>();
        builder.Services.AddSingleton<IReadingSessionService, ReadingSessionService>();
        builder.Services.AddSingleton<IScreenAwakeService, ScreenAwakeService>();
        builder.Services.AddSingleton<IPageActionService, PageActionService>();
        builder.Services.AddSingleton<ModalNavigationService>();
        builder.Services.AddSingleton<IModalNavigationService>(services => services.GetRequiredService<ModalNavigationService>());
        var diagnosticLogProvider = new LocalFileLoggerProvider();
        builder.Services.AddSingleton<IDiagnosticLogService>(diagnosticLogProvider);

        builder.Services.AddSingleton<MainViewModel>();
        builder.Services.AddTransient<SettingsViewModel>();

        builder.Services.AddTransient<AboutPage>();
        builder.Services.AddTransient<HistoryPage>();
        builder.Services.AddTransient<DonatePage>();
        builder.Services.AddTransient<LegalNoticesPage>();
        builder.Services.AddTransient<PrivacyPolicyPage>();
        builder.Services.AddTransient<SettingsPage>();
        builder.Services.AddTransient<TermsOfUsePage>();

        builder.Services.AddSingleton<MainPage>();

        builder.Logging.ClearProviders();
        builder.Logging.SetMinimumLevel(LogLevel.Warning);
        builder.Logging.AddProvider(diagnosticLogProvider);
#if DEBUG
        builder.Logging.AddDebug();
#endif

        var app = builder.Build();
        AppLogger.Initialize(app.Services.GetRequiredService<ILoggerFactory>());
        return app;
    }
}