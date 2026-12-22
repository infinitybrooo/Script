using Microsoft.Extensions.Logging;

namespace InfinityScript.Mobile;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("InstrumentSans-Regular.ttf", "InstrumentSans");
                fonts.AddFont("InstrumentSans-Medium.ttf", "InstrumentSansMedium");
                fonts.AddFont("InstrumentSans-SemiBold.ttf", "InstrumentSansSemiBold");
                fonts.AddFont("InstrumentSans-Bold.ttf", "InstrumentSansBold");
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
			});

#if DEBUG
		builder.Logging.AddDebug();
#endif

		StudioPaint.MapNative();
		return builder.Build();
	}
}
