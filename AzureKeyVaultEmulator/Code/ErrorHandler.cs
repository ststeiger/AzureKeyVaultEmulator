
namespace AzureKeyVaultEmulator;


public class ErrorHandler
{


    public static async System.Threading.Tasks.Task HandleError(
        Microsoft.AspNetCore.Http.HttpContext context
    )
    {
        context.Response.StatusCode = 500;

        // You can access the exception details here if needed:
        Microsoft.AspNetCore.Diagnostics.IExceptionHandlerPathFeature?
            pathFeature = context.Features.Get<Microsoft.AspNetCore.Diagnostics
            .IExceptionHandlerPathFeature>();

        // Use GetTypedHeaders() to get the already-parsed and sorted Accept header
        System.Collections.Generic.IList<
            Microsoft.Net.Http.Headers.MediaTypeHeaderValue
            > acceptHeaders = Microsoft.AspNetCore.Http.HeaderDictionaryTypeExtensions
            .GetTypedHeaders(context.Request).Accept
        ;

        // Default to plain text if no specific header is provided
        if (acceptHeaders == null || acceptHeaders.Count == 0)
        {
            await WritePlainText(context, pathFeature);
            return;
        }

        // acceptHeaders is already sorted by quality (q value) by ASP.NET Core
        foreach (Microsoft.Net.Http.Headers.MediaTypeHeaderValue mediaType in acceptHeaders)
        {
            string type = mediaType.MediaType.Value ?? "";

            if (type.Contains("text/html"))
            {
                await WriteHtml(context, pathFeature);
                return;
            }

            if (type.Contains("application/json") || type.Contains("text/json"))
            {
                await WriteJson(context, pathFeature);
                return;
            }
        }

        // Default fallback
        await WritePlainText(context, pathFeature);
    }

    // Helper methods to keep the main logic clean
    private static async System.Threading.Tasks.Task WriteHtml(
        Microsoft.AspNetCore.Http.HttpContext context,
        Microsoft.AspNetCore.Diagnostics.IExceptionHandlerPathFeature? pathFeature
    )
    {
        context.Response.ContentType = "text/html";
        
        await Microsoft.AspNetCore.Http.HttpResponseWritingExtensions.WriteAsync(
            context.Response,
            $"""
            <!DOCTYPE html>
            <html lang="en">
            <head>
                <meta charset="UTF-8" />
                <title>Error 500</title>
            </head>
            <body style="font-family:sans-serif; text-align:center; padding:50px; background-color: #f4f4f9;">
                <div style="background: white; padding: 2rem; border-radius: 8px; box-shadow: 0 4px 6px rgba(0,0,0,0.1);">
                    <h1 style="color: #d9534f;">500 - Internal Server Error</h1>
                    <p>The emulator encountered an unexpected condition.</p>
                    <p>{System.Web.HttpUtility.HtmlEncode(pathFeature?.Error.ToString())}</p>
                </div>
            </body>
            </html>"
            """
        );
    }


    private static async System.Threading.Tasks.Task WriteJson(
        Microsoft.AspNetCore.Http.HttpContext context,
        Microsoft.AspNetCore.Diagnostics.IExceptionHandlerPathFeature? pathFeature
    )
    {
        context.Response.ContentType = "application/json";
        await Microsoft.AspNetCore.Http.HttpResponseJsonExtensions.WriteAsJsonAsync(
            context.Response,
            new ErrorResponse(
                "An internal server error occurred.", 
                "The emulator encountered an unexpected condition.", 
                pathFeature?.Error.ToString()
            )
        );
    }


    private static async System.Threading.Tasks.Task WritePlainText(
        Microsoft.AspNetCore.Http.HttpContext context,
        Microsoft.AspNetCore.Diagnostics.IExceptionHandlerPathFeature? pathFeature
    )
    {
        context.Response.ContentType = "text/plain";
        await Microsoft.AspNetCore.Http.HttpResponseWritingExtensions.WriteAsync(
            context.Response,
            "An internal server error occurred.\r\n\r\n" + pathFeature?.Error.ToString()
        );
    }

    private static async System.Threading.Tasks.Task HandleError2(
        Microsoft.AspNetCore.Http.HttpContext context
    )
    {
        context.Response.StatusCode = 500;
        context.Response.ContentType = "application/json";

        // You can access the exception details here if needed:
        Microsoft.AspNetCore.Diagnostics.IExceptionHandlerPathFeature?
            pathFeature = context.Features.Get<Microsoft.AspNetCore.Diagnostics
            .IExceptionHandlerPathFeature>()
        ;

        await Microsoft.AspNetCore.Http.HttpResponseJsonExtensions
            .WriteAsJsonAsync(
                context.Response,
                new ErrorResponse(
                    "An internal server error occurred.",
                    "The emulator encountered an unexpected condition.",
                    pathFeature?.Error.ToString()
                )
        );
    } // End Task HandleError 


} // End Class ErrorHandler 
