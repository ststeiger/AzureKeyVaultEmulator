
namespace GeekTools
{

    using Microsoft.AspNetCore.Builder;


    public static class HttpsRedirectionExtension
    {

        public static Microsoft.AspNetCore.Builder.IApplicationBuilder UseHttpsRedirectionIf(
            this Microsoft.AspNetCore.Builder.IApplicationBuilder builder,
            System.Func<Microsoft.AspNetCore.Http.HttpContext, bool> condition)
        {
            return builder.UseWhen(
                delegate (Microsoft.AspNetCore.Http.HttpContext context) { return condition(context); },
                delegate (Microsoft.AspNetCore.Builder.IApplicationBuilder appBuilder)
                {
                    appBuilder.UseHttpsRedirection();
                }
            );
        } // End Function UseHttpsRedirectionIf 


    } // End static Class HttpsRedirectionExtension 


} // End Namespace 
