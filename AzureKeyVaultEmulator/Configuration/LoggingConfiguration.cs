
namespace GeekTools
{

    using Microsoft.Extensions.Logging;


    public static class LoggingConfiguration
    {

        public static Microsoft.Extensions.Logging.ILoggingBuilder AddLogging(
            this Microsoft.Extensions.Logging.ILoggingBuilder loggingBuilder
        )
        {
            return loggingBuilder;

#pragma warning disable CS0162 // Unerreichbarer Code wurde entdeckt.
            loggingBuilder.AddConsole();
#if ENABLE_ME
            HtmlScopeLogger.HtmlLoggingExtensions.AddHtmlFile(loggingBuilder,
               new HtmlScopeLogger.HtmlLoggerOptions()
               {
                   LogFilePath = "log.htm",
                   LogLevel = Microsoft.Extensions.Logging.LogLevel.Trace
               }
            );

#endif
            return loggingBuilder;
#pragma warning restore CS0162 // Unerreichbarer Code wurde entdeckt.
        } // End Function AddLogging 


    } // End Class LoggingConfiguration 


} // End Namespace 
