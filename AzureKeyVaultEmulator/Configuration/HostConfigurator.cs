
namespace GeekTools
{

    using Microsoft.AspNetCore.Hosting;


    public class HostConfigurator
    {


        private static void ConfigureHost(Microsoft.Extensions.Hosting.IHostBuilder hostBuilder)
        {
            Microsoft.Extensions.Hosting.SystemdHostBuilderExtensions.UseSystemd(hostBuilder);
        } // End Sub ConfigureHost 


        private static void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder webHostBuilder, bool isWindows)
        {
            if (isWindows)
            {
                // webHostBuilder.UseIIS();
                webHostBuilder.UseIISIntegration();
            }
            else
            {
                webHostBuilder.UseKestrel();
                //webHostBuilder.UseKestrel(
                //    delegate (Microsoft.AspNetCore.Server.Kestrel.Core.KestrelServerOptions options)
                //    {
                //        options.Limits.MaxConcurrentConnections = 100;
                //        options.Limits.MaxConcurrentUpgradedConnections = 100;
                //        options.Limits.MaxRequestBodySize = 52428800;
                //        options.AddServerHeader = false;
                //        options.AllowSynchronousIO = false;
                //    }
                //);

            }
            // webHostBuilder.UseContentRoot(System.AppContext.BaseDirectory);
            // webHostBuilder.UseWebRoot("wwwroot");

            // useStartup is not supported anymore
            // webHostBuilder.UseStartup(typeof(MyStartup).Assembly.FullName!);
            // webHostBuilder.UseStartup<MyStartup>();

            webHostBuilder.UseUrls();
        } // End Sub ConfigureWebHost 


        public static void Configure(Microsoft.AspNetCore.Builder.WebApplicationBuilder builder, bool isWindows)
        {
            // https://developers.redhat.com/blog/2018/07/24/improv-net-core-kestrel-performance-linux/
            // https://github.com/redhat-developer/kestrel-linux-transport
            // webBuilder.UseLinuxTransport();

            ConfigureHost(builder.Host);
            ConfigureWebHost(builder.WebHost, isWindows);
        } // End Sub Configure 


    } // End Class HostConfigurator 


} // End Namespace 
