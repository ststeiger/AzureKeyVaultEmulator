
namespace GeekTools
{


    internal class KestrelOptionsSetup
        : Microsoft.Extensions.Options.IConfigureOptions<Microsoft.AspNetCore.Server.Kestrel.Core.KestrelServerOptions>
    {

        protected readonly Microsoft.Extensions.Logging.ILogger<KestrelOptionsSetup> m_logger;
        protected System.IO.FileSystemWatcher m_watcher;

        public KestrelOptionsSetup(Microsoft.Extensions.Logging.ILogger<KestrelOptionsSetup> logger)
        {
            this.m_logger = logger;
            this.m_watcher = new System.IO.FileSystemWatcher();
        } // End Constructor 


        ~KestrelOptionsSetup()
        {
            if (this.m_watcher != null)
            {
                this.m_watcher.Dispose();
                this.m_watcher = null;
            } // End if (this.m_watcher != null) 

        } // End Destructor 


        void Microsoft.Extensions.Options.IConfigureOptions<Microsoft.AspNetCore.Server.Kestrel.Core.KestrelServerOptions>.Configure(
            Microsoft.AspNetCore.Server.Kestrel.Core.KestrelServerOptions options)
        {
            options.AddServerHeader = false;
            options.AllowSynchronousIO = false;

            options.Limits.MaxConcurrentConnections = 100;
            options.Limits.MaxConcurrentUpgradedConnections = 100;
            options.Limits.MaxRequestBodySize = 52428800;
            
            // with HAproxy, it must be here ? 
            options.ConfigureEndpointDefaults(Configuration.Kestrel.Https.ConfigureEndpointDefaults);

            options.ConfigureHttpsDefaults(
                delegate (Microsoft.AspNetCore.Server.Kestrel.Https.HttpsConnectionAdapterOptions listenOptions)
                {
                    Configuration.Kestrel.Https.HttpsDefaults(options, listenOptions, this.m_watcher);
                }
            );

            // with NGINX, it must be HERE:
            // options.ConfigureEndpointDefaults(Configuration.Kestrel.Https.ConfigureEndpointDefaults);

        } // End Sub Configure 


    } // End Class KestrelOptionsSetup 


} // End Namespace TestApplicationHttps 
