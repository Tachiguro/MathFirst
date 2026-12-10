using Microsoft.Extensions.Logging;
using MathFirst.Application;
using MathFirst.Application.Copy;
using MathFirst.Application.Gameplay;
using MathFirst.Application.Lifecycle;
using MathFirst.Application.Navigation;
using MathFirst.Application.Persistence;
using MathFirst.Application.Practice;
using MathFirst.Application.Telemetry;
using MathFirst.App.Services;
using MathFirst.Infrastructure.Sqlite;
using MathFirst.Infrastructure.Sqlite.Gameplay;

namespace MathFirst.App;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
			});

		builder.Services.AddMauiBlazorWebView();

#if ANDROID
		Microsoft.AspNetCore.Components.WebView.Maui.BlazorWebViewHandler.BlazorWebViewMapper.AppendToMapping(
			"StartupSurfaceBackground",
			(handler, _) =>
			{
				handler.PlatformView.SetBackgroundColor(Android.Graphics.Color.ParseColor("#176B4D"));
			});
#endif

		builder.Services.AddSingleton<MauiPreferenceStore>();
		builder.Services.AddSingleton<IPreferenceStore>(
			sp => sp.GetRequiredService<MauiPreferenceStore>());
		builder.Services.AddSingleton<ICyberDefenseModePreferences>(
			sp => sp.GetRequiredService<MauiPreferenceStore>());
		builder.Services.AddSingleton<ICyberDefenseTutorialPreferences>(
			sp => sp.GetRequiredService<MauiPreferenceStore>());
		builder.Services.AddSingleton<ICyberDefenseSoundPreferences>(
			sp => sp.GetRequiredService<MauiPreferenceStore>());
		builder.Services.AddSingleton<ICyberDefensePcmOutput, MauiCombatSoundDriver>();
		builder.Services.AddSingleton<ICyberDefenseSoundDriver, CyberDefenseAudioDriver>();
		builder.Services.AddSingleton<CyberDefenseSoundFeedback>();
		builder.Services.AddSingleton<CyberDefenseSessionState>();
		builder.Services.AddSingleton<ICyberDefenseTutorialReplayRequests>(
			sp => sp.GetRequiredService<CyberDefenseSessionState>());
		builder.Services.AddSingleton<ICyberDefenseSubmissionConsumer, CyberDefenseSubmissionConsumer>();
		builder.Services.AddSingleton<CyberDefenseSubmissionConsumer>();
		builder.Services.AddSingleton<ICyberDefenseCombatCoordinator, CyberDefenseCombatCoordinator>();
		builder.Services.AddSingleton(_ => new CyberDefensePresentationSequence());
		builder.Services.AddSingleton<CyberDefenseCombatCoordinator>();
		builder.Services.AddSingleton<IThemeService, ThemeService>();
		builder.Services.AddSingleton<ILocalizationService, LocalizationService>();
		builder.Services.AddSingleton<IHapticDriver, MauiHapticDriver>();
		builder.Services.AddSingleton<IHapticFeedbackService, HapticFeedbackService>();
		builder.Services.AddSingleton<IAppBackNavigationCoordinator, AppBackNavigationCoordinator>();
		builder.Services.AddTransient<MainPage>();
		builder.Services.AddSingleton<AppBuildInfo>();
		builder.Services.AddSingleton<IAppBuildInfo>(
			sp => sp.GetRequiredService<AppBuildInfo>());
		builder.Services.AddSingleton<IInstallationIdStore, MauiInstallationIdStore>();
		builder.Services.AddSingleton<IInstallationIdProvider, PreferenceInstallationIdProvider>();
		builder.Services.AddSingleton<ITelemetryShareCacheCleaner, MauiTelemetryShareCacheCleaner>();
		builder.Services.AddSingleton<IAppResetCoordinator, AppResetCoordinator>();
		builder.Services.AddSingleton<TimeProvider>(TimeProvider.System);

#if MATHFIRST_TESTER_DIAGNOSTICS
		builder.Services.AddSingleton<IAppPlatformInfo, MauiAppPlatformInfo>();
		builder.Services.AddSingleton<IClipboardService, MauiClipboardService>();
		builder.Services.AddSingleton<ITelemetryJsonSerializer, TelemetryJsonSerializer>();
		builder.Services.AddSingleton<ITelemetryShareService, MauiTelemetryShareService>();
		builder.Services.AddSingleton<TelemetryExportCoordinator>();
#endif

		var dbPath = Path.Combine(FileSystem.AppDataDirectory, "mathfirst_learner.db");
		builder.Services.AddSingleton<ILearnerStore>(_ => new SqliteLearnerStore(dbPath));
		var gameplayDbPath = Path.Combine(FileSystem.AppDataDirectory, "mathfirst_gameplay.db");
		builder.Services.AddSingleton<IGameplayStore>(_ => new SqliteGameplayStore(gameplayDbPath));
		builder.Services.AddSingleton<ICyberDefenseAchievementReader>(sp =>
		{
			var store = sp.GetRequiredService<IGameplayStore>();
			if (store is ICyberDefenseAchievementReader reader)
			{
				return reader;
			}

			throw new InvalidOperationException(
				$"Registered {nameof(IGameplayStore)} instance does not implement {nameof(ICyberDefenseAchievementReader)}.");
		});
		builder.Services.AddSingleton<IClock>(_ => MonotonicClock.Instance);
		builder.Services.AddSingleton<AdaptivePracticeSelector>();
		builder.Services.AddSingleton<TrainingSession>();
		builder.Services.AddSingleton<IPracticeCopyLibrary, PracticeCopyLibrary>();
		builder.Services.AddSingleton<PracticeCopySelector>();
		builder.Services.AddSingleton<PracticeGateCopyState>();

#if DEBUG
		builder.Services.AddBlazorWebViewDeveloperTools();
		builder.Logging.AddDebug();
#endif

		return builder.Build();
	}
}
