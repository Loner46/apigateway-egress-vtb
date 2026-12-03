using Serilog;
using Serilog.Core;
using Serilog.Events;
using Serilog.Exceptions;
using System.Text;

namespace PsVTBOutService.Configurators;

public static class LoggerConfigurator
{
    private const string ConsoleTemplate =
        "[{LocalTimestamp:yyyy-MM-dd HH:mm:ss.fff zzz}] [{Level:u3}] [{TraceId}] {Message:lj}{NewLine}{Exception}";
    private const string FileTemplate =
        "[{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz}] [{Level:u3}] [{TraceId}] {Message:lj}{NewLine}{Exception}";
    // Сколько суточных файлов хранить (ротация по дню).
    private const int RetainedDays = 31;

    public static IHostBuilder ConfigureLogger(this IHostBuilder hostBuilder)
    {
        return hostBuilder.UseSerilog((context, logger) =>
        {
            // Сдвиг времени +5 часов
            var utcPlus5 = TimeSpan.FromHours(5);

            logger
                .MinimumLevel.Debug()
                .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
                .MinimumLevel.Override("System", LogEventLevel.Warning)
                .MinimumLevel.Override("Microsoft.Hosting.Lifetime", LogEventLevel.Information)
                .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
                .Enrich.FromLogContext()
                .Enrich.WithMachineName()
                .Enrich.WithThreadId()
                .Enrich.WithProcessId()
                .Enrich.WithExceptionDetails()
                .Enrich.WithProperty("Application", "ps-VTB-out-service")
                .Enrich.With(new LocalTimestampEnricher(utcPlus5)) // Добавляем локальную метку времени (UTC+5)
                // В шаблоне используем LocalTimestamp вместо стандартного Timestamp
                //.WriteTo.Console(restrictedToMinimumLevel: LogEventLevel.Information,outputTemplate: ConsoleTemplate)
                .WriteTo.Console(outputTemplate: ConsoleTemplate)
                .WriteTo.Logger(lc => lc
                    .Filter.ByIncludingOnly(e => e.Level < LogEventLevel.Error));

            // Основной файл — Debug + Information + Warning вместе; ошибки — в отдельный файл.
            AddFile(logger, "logs/app-.log", e => e.Level < LogEventLevel.Error);    // Verbose, Debug, Information, Warning
            AddFile(logger, "logs/error-.log", e => e.Level >= LogEventLevel.Error); // Error, Fatal
        });
    }

    // Энрайчер, добавляющий локальную метку времени (DateTimeOffset.Now) к каждому событию логирования.
    internal class LocalTimestampEnricher : ILogEventEnricher
    {
        private readonly TimeSpan _offset;

        public LocalTimestampEnricher(TimeSpan offset)
        {
            _offset = offset;
        }

        public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
        {
            var local = logEvent.Timestamp.ToOffset(_offset);
            var prop = propertyFactory.CreateProperty("LocalTimestamp", local);
            logEvent.AddOrUpdateProperty(prop);
        }
    }
    private static void AddFile(LoggerConfiguration logger, string path, Func<LogEvent, bool> onlyLevels)
    {
        logger.WriteTo.Logger(lc => lc
            .Filter.ByIncludingOnly(onlyLevels)
            .WriteTo.File(
                path: path,
                rollingInterval: RollingInterval.Day,
                outputTemplate: FileTemplate,
                fileSizeLimitBytes: 100L * 1024 * 1024,
                rollOnFileSizeLimit: true,
                retainedFileCountLimit: RetainedDays,
                shared: true,
                flushToDiskInterval: TimeSpan.FromSeconds(1),
                encoding: Encoding.UTF8));
    }
}
