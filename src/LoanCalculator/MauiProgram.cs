using CommunityToolkit.Maui;
using LoanCalculator.Core.Models.ViewModels.PrimaryModels;
using LoanCalculator.Core.Services;
using LoanCalculator.Core.Themes;
using LoanCalculatorMaui.Controls;
using LoanCalculatorMaui.Services;
using LoanCalculatorMaui.View;
using Microsoft.Extensions.Logging;
using SkiaSharp.Views.Maui.Controls.Hosting;
using Syncfusion.Maui.Core.Hosting;

namespace LoanCalculatorMaui
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                 .UseMauiApp<App>()
                 .UseSkiaSharp();

            // Crash reporting is a user choice (Settings > Anonymous crash reports). When it is off,
            // Sentry is never initialised, so nothing is collected or sent. See SharedServiceCore.GetCrashReportsEnabled.
            if (SharedServiceCore.GetCrashReportsEnabled())
            {
                builder.UseSentry(options =>
                 {
                     // The DSN is the only required setting.
                     options.Dsn = "https://16ef66602415c605019107b0a5bd0978@o4508789158445056.ingest.de.sentry.io/4508789160280144";

                     // Use debug mode if you want to see what the SDK is doing.
                     // Debug messages are written to stdout with Console.Writeline,
                     // and are viewable in your IDE's debug console or with 'adb logcat', etc.
                     // This option is not recommended when deploying your application.
#if DEBUG
                     options.Debug = true;
#else
                     options.Debug = false;
#endif


                     // Set TracesSampleRate to 1.0 to capture 100% of transactions for tracing.
                     // We recommend adjusting this value in production.
                     options.TracesSampleRate = 1.0F;

                     // Privacy: crash reports must never carry the user's identity or what they typed.
                     // The store listing and privacy policy promise the financial figures stay on the device.
                     options.SendDefaultPii = false;
                     options.AttachScreenshot = false;
                     options.MaxBreadcrumbs = 20;
                 });
            }

            builder
                .UseMauiCommunityToolkit()
                .ConfigureSyncfusionCore()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("Lato-Regular.ttf", "Lato");
                    // Bold face for the default font. Every UI font otherwise ships Regular only, so
                    // FontAttributes="Bold" had no bold face to select and rendered regular on iOS.
                    fonts.AddFont("Lato-Bold.ttf", "LatoBold");
                    fonts.AddFont("Nunito-Regular.ttf", "Nunito");
                    fonts.AddFont("Quicksand-Regular.ttf", "Quicksand");
                    fonts.AddFont("Raleway-Regular.ttf", "Raleway");
                    fonts.AddFont("Merriweather-Regular.ttf", "Merriweather");
                    fonts.AddFont("SourceSerif4-Regular.ttf", "SourceSerif4");
                    fonts.AddFont("PlayfairDisplay-Regular.ttf", "PlayfairDisplay");
                    fonts.AddFont("Pacifico-Regular.ttf", "Pacifico");
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                    fonts.AddFont("NotoSans-Regular.ttf", "NotoSans");
                    fonts.AddFont("NotoSans-Italic.ttf", "NotoSansItatic");
                    fonts.AddFont("NotoSans-Bold.ttf", "NotoSansBold");
                });

            builder.Services.AddSingleton<IErrorHandlingService, ErrorHandlingService>();
            builder.Services.AddSingleton<IAlertService, AlertService>();
            builder.Services.AddSingleton<IFontUnicodeProvider, MauiFontUnicodeProvider>();

#if ANDROID
            builder.Services.AddSingleton<IAppInformation, LoanCalculatorMaui.Platforms.Android.Services.AndroidAppInformation>();
                        builder.Services.AddSingleton<ILocalStorage, LoanCalculatorMaui.Platforms.Android.Services.AndroidLocalStorageService>();
#elif IOS
                        builder.Services.AddSingleton<IAppInformation, LoanCalculatorMaui.Platforms.iOS.Services.iOSAppInformation>();
                        builder.Services.AddSingleton<ILocalStorage, LoanCalculatorMaui.Platforms.iOS.Services.iOSLocalStorageService>();
#elif MACCATALYST
                        builder.Services.AddSingleton<IAppInformation, LoanCalculatorMaui.Platforms.iOS.Services.iOSAppInformation>();
                        builder.Services.AddSingleton<ILocalStorage, LoanCalculatorMaui.Platforms.iOS.Services.iOSLocalStorageService>();
#elif WINDOWS
                        builder.Services.AddSingleton<IAppInformation, LoanCalculatorMaui.Platforms.Windows.Services.WindowsAppInformation>();
                        builder.Services.AddSingleton<ILocalStorage, LoanCalculatorMaui.Platforms.Windows.Services.WindowsLocalStorageService>();
#endif

            builder.Services.AddTransient<PopupDisclaimerView>();
            builder.Services.AddSingleton<INameValueDataService, NameValueDataService>();
            builder.Services.AddSingleton<LoanViewModel>();
            builder.Services.AddSingleton<ExpenseViewModel>();
            builder.Services.AddSingleton<IncomeViewModel>();
            builder.Services.AddSingleton<SettingsViewModel>();
            builder.Services.AddSingleton<PopupDisclaimerViewModel>();
            builder.Services.AddSingleton<InAppPurchaseViewModel>();
            builder.Services.AddSingleton<IThemeHandler, ThemeHandler>();
            builder.Services.AddSingleton<IInAppPurchaseService, InAppPurchaseService>();
            builder.Services.AddTransient<SettingsView>();
            // Transient: the wizard is a modal that is pushed, completed and discarded, so each
            // launch gets fresh input state and a fresh completion signal.
            builder.Services.AddTransient<WizardViewModel>();
            builder.Services.AddTransient<LoanDetailsPage>();
            builder.Services.AddTransient<TransactionEntryPage>();
            builder.Services.AddTransient<PremiumPromptPage>();
            builder.Services.AddTransient<UpfrontCostsPage>();
            // Transient, so each scenario opened gets a fresh Completion signal. One page class
            // hosts all nine scenarios; the content is chosen by Configure(WhatIfScenario).
            builder.Services.AddTransient<ScenarioPage>();
            builder.Services.AddTransient<AmortisationPage>();
            // One store for the whole app: its SemaphoreSlim is what serialises writes to savedloans.json.
            builder.Services.AddSingleton(sp => new SavedLoanStore(
                Path.Combine(Path.GetDirectoryName(sp.GetRequiredService<ILocalStorage>().DefaultDataFilePath)!, "savedloans.json")));
            builder.Services.AddTransient<SavedLoansPage>();
            builder.Services.AddTransient<CompareLoansPage>();
            builder.Services.AddSingleton<WhatIfViewModel>();
            builder.Services.AddSingleton<WhatIfView>();
            builder.Services.AddSingleton<BudgetViewModel>();
            builder.Services.AddSingleton<BudgetView>();
            builder.Services.AddSingleton<LoanView>();
            builder.Services.AddSingleton<SplashPage>();
            builder.Services.AddSingleton<AppShell>();

#if DEBUG
            builder.Logging.AddDebug();
#endif
            var serviceProvider = builder.Build();

            return serviceProvider;
        }
    }
}
