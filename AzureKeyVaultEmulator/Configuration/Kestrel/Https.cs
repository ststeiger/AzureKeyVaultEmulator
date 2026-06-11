
using Microsoft.AspNetCore.Connections; // for listenOptions.Use
using Microsoft.Extensions.DependencyInjection; // for GetRequiredService 


namespace GeekTools.Configuration.Kestrel
{


    // https://github.com/ffMathy/FluffySpoon.AspNet.EncryptWeMust
    public static class Https
    {


        public static void ConfigureEndpointDefaults(Microsoft.AspNetCore.Server.Kestrel.Core.ListenOptions listenOptions)
        {
            Microsoft.Extensions.Logging.ILogger<Program> logger =
                listenOptions.ApplicationServices.GetRequiredService<Microsoft.Extensions.Logging.ILogger<Program>>();

            listenOptions.Use(async (connectionContext, next) =>
            {
                await ProxyProtocol.ProxyProtocol.ProcessAsync(connectionContext, next, logger);
            });

        } // End Sub ConfigureEndpointDefaults 


        public static void HttpsDefaults(
              Microsoft.AspNetCore.Server.Kestrel.Core.KestrelServerOptions kestrelOptions
            , Microsoft.AspNetCore.Server.Kestrel.Https.HttpsConnectionAdapterOptions listenOptions
            , System.IO.FileSystemWatcher watcher
            )
        {
            bool isNotWindows = !System.Runtime.InteropServices.RuntimeInformation.IsOSPlatform(System.Runtime.InteropServices.OSPlatform.Windows);


            LetsEncryptCertificateService certificateService =
                kestrelOptions.ApplicationServices.GetRequiredService<LetsEncryptCertificateService>();

            // watcher.Filters.Add("localhost.yml");
            // watcher.Filters.Add("example.com.yaml");
            // watcher.Filters.Add("sub.example.com.yaml");

            System.IO.FileSystemEventHandler onChange = delegate (object sender, System.IO.FileSystemEventArgs e)
            {
                CertificateFileChanged(certificateService.SniCertificateStore, sender, e);
            };


            watcher.Changed += new System.IO.FileSystemEventHandler(onChange);
            watcher.Created += new System.IO.FileSystemEventHandler(onChange);
            watcher.Deleted += new System.IO.FileSystemEventHandler(onChange);
            // watcher.Renamed += new System.IO.RenamedEventHandler(OnRenamed);

            if (!System.Runtime.InteropServices.RuntimeInformation.IsOSPlatform(System.Runtime.InteropServices.OSPlatform.Windows))
                watcher.EnableRaisingEvents = true;



            listenOptions.ServerCertificateSelector =
                      delegate (Microsoft.AspNetCore.Connections.ConnectionContext connectionContext, string name)
                      {
                          return ServerCertificateSelector(certificateService.SniCertificateStore, connectionContext, name);
                      };




#if NO_NGINX_FUCKUP
            listenOptions.OnAuthenticate =
                delegate (Microsoft.AspNetCore.Connections.ConnectionContext connectionContext, System.Net.Security.SslServerAuthenticationOptions sslOptions)
                {
                    // not supported on Windoze 
                    if (isNotWindows)
                    {
                        sslOptions.CipherSuitesPolicy = new System.Net.Security.CipherSuitesPolicy(
                           new System.Net.Security.TlsCipherSuite[]
                           {
                                System.Net.Security.TlsCipherSuite.TLS_ECDHE_ECDSA_WITH_AES_128_GCM_SHA256,
                                System.Net.Security.TlsCipherSuite.TLS_ECDHE_ECDSA_WITH_AES_256_GCM_SHA384,
                                System.Net.Security.TlsCipherSuite.TLS_CHACHA20_POLY1305_SHA256,
                               // ...
                           });
                    } // End if (!isWindows) 

                } // End Delegate 
            ; // End OnAuthenticate 
#endif
        } // End Sub HttpsDefaults 


        public static void CertificateFileChanged(
              System.Collections.Concurrent.ConcurrentDictionary<string, LetsEncryptData> certs
            , object sender
            , System.IO.FileSystemEventArgs e
            )
        {
            System.Console.WriteLine(e.FullPath.ToString() + " is changed!");
            // TODO: Swap certificate...
            // certs["localhost"] = localhostCert;
        } // End Sub CertificateFileChanged 


        public static System.Security.Cryptography.X509Certificates.X509Certificate2 ServerCertificateSelector(
              System.Collections.Concurrent.ConcurrentDictionary<string, LetsEncryptData> certs
            , Microsoft.AspNetCore.Connections.ConnectionContext connectionContext
            , string name)
        {
            if (certs != null && certs.Count > 0)
            {
                if (string.IsNullOrEmpty(name))
                {
                    System.Net.IPEndPoint ipe = (System.Net.IPEndPoint)connectionContext.LocalEndPoint;
                    if (ipe.Address.IsIPv4MappedToIPv6)
                        name = ipe.Address.MapToIPv4().ToString();
                    else
                        name = ipe.Address.ToString();
                }

                if (certs.ContainsKey(name))
                    return certs[name].Certificate;

                foreach (System.Collections.Generic.KeyValuePair<string, LetsEncryptData> kvp 
                    in certs)
                {
                    string altname = kvp.Key;

                    // https://serverfault.com/questions/104160/wildcard-ssl-certificate-for-second-level-subdomain/946120
                    // According to the RFC 6125, only a single wildcard is allowed in the most left fragment.
                    // Valid:
                    //   - *.sub.domain.tld
                    //   - *.domain.tld

                    // Invalid:
                    // sub.*.domain.tld
                    // *.*.domain.tld
                    // domain.*
                    // *.tld
                    // f*.com
                    // sub.*.*

                    // Also, note that 
                    // *.domain.com does not cover domain.com

                    if (altname.StartsWith("*"))
                    {
                        altname = altname.Substring(1); // .foo.int from *.foo.int 
                        if (name.EndsWith(altname, System.StringComparison.InvariantCultureIgnoreCase))
                            return kvp.Value.Certificate;

                        altname = altname.Substring(1); // foo.int from *.foo.int 
                        if (altname.Equals(name, System.StringComparison.InvariantCultureIgnoreCase))
                            return kvp.Value.Certificate;
                    }
                }

                // throw new System.IO.InvalidDataException("No certificate for name \"" + name + "\".");
                return null;
            } // End if (certs != null && certs.Count > 0) 

            throw new System.IO.InvalidDataException("No certificate for name \"" + name + "\".");
        } // End Function ServerCertificateSelector 


    } // End Class Https 


} // End Namespace HomepageDaniel.Configuration.Kestrel 
