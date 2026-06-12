
namespace AzureKeyVaultEmulator;


using Microsoft.Extensions.DependencyInjection;


public class SwaggerConfig
{


    internal static void ConfigureSwaggerUI(
        Swashbuckle.AspNetCore.SwaggerUI.SwaggerUIOptions c)
    {
        Microsoft.AspNetCore.Builder.SwaggerUIOptionsExtensions.SwaggerEndpoint(
            c,
            "/swagger/v1/swagger.json",
            "Azure KeyVault Emulator v1"
        );
    } // End Sub ConfigureSwaggerUI 


    internal static void ConfigureSwaggerGenService(
        Swashbuckle.AspNetCore.SwaggerGen.SwaggerGenOptions c
    )
    {
        c.SwaggerDoc(
            "v1",
            new Microsoft.OpenApi.Models.OpenApiInfo()
            {
                Title = "Azure KeyVault Emulator",
                Version = "v1"
            }
        ); // End SwaggerDoc 

        c.AddSecurityDefinition(
            "JWT",
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme()
            {
                Name = "Authorization",
                In = Microsoft.OpenApi.Models.ParameterLocation.Header,
                Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
                Scheme = Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerDefaults.AuthenticationScheme,
                Description = "JWT Bearer token. Use any valid-looking JWT – signature validation is disabled."
            }
        ); // End AddSecurityDefinition 

        c.AddSecurityRequirement(
            new Microsoft.OpenApi.Models.OpenApiSecurityRequirement()
            {
                    {
                        new Microsoft.OpenApi.Models.OpenApiSecurityScheme()
                        {
                            Reference = new Microsoft.OpenApi.Models.OpenApiReference()
                            {
                                Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                                Id = "JWT"
                            }
                        },
                        System.Array.Empty<string>()
                    }
            }
        ); // End AddSecurityRequirement 

    } // End Sub ConfigureSwaggerGen 


} // End Class SwaggerConfig 
