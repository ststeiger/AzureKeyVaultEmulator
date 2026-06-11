namespace GeekTools
{
    using Microsoft.AspNetCore.Builder; // for AddResponseCompression 
    using Microsoft.AspNetCore.Mvc.RazorPages;
    using Microsoft.Extensions.DependencyInjection; // for Add*
    // using Microsoft.Extensions.DependencyInjection; // AddRazorPages 

    public static class ServiceConfiguration
    {

        public static string ExamplePostgreCS()
        {
            Npgsql.NpgsqlConnectionStringBuilder csb = new Npgsql.NpgsqlConnectionStringBuilder();

            csb.Host = "127.0.0.1";
            csb.Database = "issue_tracker";
            csb.Username = "issue_tracker_web_service";
            csb.Password = "TOP_SECRET";
            csb.Port = 5432;
            csb.Pooling = false;
            csb.Encoding = "utf-8"; // Optional (UTF-8 is default in Npgsql)
            csb.SslMode = Npgsql.SslMode.Disable;
            csb.ApplicationName = "GeekTools";
            csb.Timeout = 15;
            csb.ConnectionIdleLifetime = 300;


            csb.TcpKeepAlive = true;
            csb.KeepAlive = 60; // Seconds between keepalive packets


            // csb.Pooling = true; // Critical for performance
            // csb.MinPoolSize = 2;
            // csb.MaxPoolSize = 20;

            return csb.ConnectionString;
        }


        public static void Add(
            this Microsoft.Extensions.DependencyInjection.IServiceCollection services,
            Microsoft.Extensions.Configuration.IConfiguration configuration
        )
        {
            // libWebAppBasics.Database.IConnectionFactory factory = ConfigHelper.GetFactory();

            // Add services to the container.
            // builder.Services.AddAuthorization();
            // services.AddSingleton(factory);



            // string? connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
            string? connectionString = Microsoft.Extensions.Configuration.ConfigurationExtensions.GetConnectionString(configuration, "DefaultConnection");
            
            // Register SqlConnection
            // services.AddScoped<System.Data.IDbConnection>(sp => new Microsoft.Data.SqlClient.SqlConnection(connectionString));
            services.AddScoped<System.Data.IDbConnection>(sp => new Npgsql.NpgsqlConnection(connectionString));



            // For use in _layout.cs
            services.AddTransient<GeekTools.Model.Navigation.MainNavigationData>();

            services.AddSingleton<Microsoft.Extensions.Options.IConfigureOptions<Microsoft.AspNetCore.Server.Kestrel.Core.KestrelServerOptions>, KestrelOptionsSetup>(); // Why transient ? 

            services.AddSingleton<LetsEncryptCertificateService>();


            // https://dotnetcoretutorials.com/2017/01/24/using-gzip-compression-asp-net-core/
            // services.AddResponseCompression();
            services.AddResponseCompression(options =>
            {
                options.EnableForHttps = true;

                options.Providers.Add(new BrotliCompressionProvider());
                options.Providers.Add(new GzipCompressionProvider());
                options.Providers.Add(new DeflateCompressionProvider());

                options.MimeTypes = new string[] {
                   "text/plain", "text/html",  "text/javascript" , "text/css", "text/xml", "text/json"
                  ,"application/javascript", "application/json", "application/xml"
                  
                  ,"image/x-icon", "image/png", "image/gif", "image/jpeg", "image/webp", "image/tiff", "image/svg+xml"
              };
            });
            
            
            
            // Add services to the container.
            // services.AddRazorPages();


            // Add services to the container.
            services.AddControllersWithViews();


            /*
            services.AddAuthorization(options =>
            {

                // The DefaultPolicy is the authorization policy that gets applied automatically
                // when an [Authorize] attribute is present on an endpoint but no specific policy is mentioned.
                options.DefaultPolicy = Policies.Authenticated.Policy;

                // The FallbackPolicy is applied to endpoints that do not have any [Authorize] attributes defined on them.
                // If no authorization is specified on a particular route, this policy will kick in.
                // https://scottsauber.com/2020/01/20/globally-require-authenticated-users-by-default-using-fallback-policies-in-asp-net-core/
                // Conceptually, you can think of this as adding an [Authorize] attribute by default to every single Controller and Razor Page ONLY WHEN no other attribute is specified o
                options.FallbackPolicy = Policies.Authenticated.Policy;

                // Some handlers may not just check conditions but may also trigger side effects,
                // such as logging, which you'd still want to happen even if the requirement fails early.
                // options.InvokeHandlersAfterFailure = false; // default: true 

                foreach (ApplicationPolicy<PolicyNames> policyToAdd in Policies.GetPolicies())
                {
                    options.AddPolicy(policyToAdd.Name, policyToAdd.Policy);
                } // Next policyToAdd 

            });
            */

            ApplicationHttpsRedirectPolicy.ConfigureHttpsRedirection(services, configuration);




            // Add services to the container.
            // services.AddRazorPages();
            // Customize how Razor Pages behave. Though direct influence on session is indirect, this sets the tone
            services.Configure<RazorPagesOptions>(options =>
            {
                // No specific options directly disable session, but this configures Razor Pages setup
            });

            services.AddRazorPages(options =>
            {
                // options.Conventions.ConfigureFilter(new IgnoreAntiforgeryTokenAttribute());
            });


            // CORS policy for development
            services.AddCors(options =>
            {
                options.AddPolicy("AllowAnyOrigin", policy =>
                {
                    policy.AllowAnyOrigin()
                          .AllowAnyMethod()
                          .AllowAnyHeader()
                    // .AllowCredentials() // why not working
                    ;
                });

                options.AddPolicy("AllowExampleOrigins", policy =>
                {
                    policy.WithOrigins("https://example1.com", "https://example2.com") // Only these origins
                          .AllowAnyMethod() // (Optional) Allow all HTTP methods (GET, POST, etc.)
                          .AllowAnyHeader() // (Optional) Allow all headers
                          .AllowCredentials() // (Optional) Allow cookies/auth headers (if needed)
                    ;
                });

                options.AddPolicy("AllowExampleSubdomains", policy =>
                {
                    policy.SetIsOriginAllowed(
                            delegate (string origin)
                            {
                                return new System.Uri(origin).Host.EndsWith(".example.com", System.StringComparison.OrdinalIgnoreCase)
                                // Optional: Allow root domain too 
                                || origin.Equals("https://example.com", System.StringComparison.OrdinalIgnoreCase);
                            }
                        )
                        .AllowAnyMethod()
                        .AllowAnyHeader()
                        .AllowCredentials() // (Optional) Allow cookies/auth headers (if needed)
                    ;
                });

            });

            // Add authentication
            services.AddAuthentication("JwtCookie")
                .AddScheme<Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions, Authentication.JwtCookieAuthenticationHandler>("JwtCookie", _ => { });

            //builder.Services.AddAntiforgery(options =>
            //{
            //    options.Cookie.Name = "i wanna disabpe you"; // Disable the anti-forgery cookie
            //    options.SuppressXFrameOptionsHeader = true; // Optional: Suppress X-Frame-Options header
            //});

            // The "last registration wins" rule applies to all service registrations
            // in the ASP.NET Core dependency injection (DI) container, including AddSession().
            // This means that if you register a service multiple times,
            // the last registration will be the one used when the service is resolved.

            services.AddSession(options =>
            {
                options.Cookie.Name = "ASP.NET_SessionId"; // Set a dummy name
                options.IdleTimeout = System.TimeSpan.FromSeconds(-1); // Set a very short timeout
                options.Cookie.MaxAge = System.TimeSpan.FromSeconds(-1); // Expire immediately
            });

            // Register your custom session store AFTER AddSession
            services.AddSingleton<Microsoft.AspNetCore.Session.ISessionStore, CustomSessionStore>();

            // Replace the default anti-forgery service with your custom implementation
            // Last Registration Wins: The DI container uses the last registered implementation of a service, so order matters.
            //  Always register your custom IAntiforgery implementation after calling AddRazorPages() to ensure it overrides the default registration
            services.AddSingleton<Microsoft.AspNetCore.Antiforgery.IAntiforgery, DisableAntiforgery>();
        } // End Sub Add 


    } // End Class ServiceConfiguration 


} // End Namespace 
