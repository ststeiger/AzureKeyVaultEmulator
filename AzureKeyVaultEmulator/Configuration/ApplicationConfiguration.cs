
namespace GeekTools
{

    using Microsoft.Extensions.Configuration;


    public class ApplicationConfiguration
    {


        public static void Add(Microsoft.Extensions.Configuration.IConfigurationManager configuration, bool isWindows)
        {
            string launchSettings = System.IO.Path.Combine(System.IO.Directory.GetCurrentDirectory(), "Properties", "launchSettings.json");
            configuration.AddJsonFile(launchSettings, optional: true);

            // Specify the path to your JSON configuration file
            // string jsonPath = @"D:\MyApp.json";
            // jsonPath = @"D:\lolbot\MyApp";

            // Add custom configuration
            // configuration.AddCrossPlatformSecrets("MySecrets", jsonPath, @"SOFTWARE\COR\MyApp", false, delegate (string input) { return input; });

            bool usesIIS = (isWindows && System.Environment.GetEnvironmentVariable("APP_POOL_ID") is string) ? true : false;
            bool useKestrel = usesIIS ? false : true;

            // this is wrong - i can use kestrel on windows
            if (useKestrel)
                configuration.AddJsonFile("hosting.json", optional: true, reloadOnChange: true);
        } // End Sub Add 


    } // End Class ApplicationConfiguration 


} // End Namespace 
