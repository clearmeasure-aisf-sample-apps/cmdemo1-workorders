namespace ClearMeasure.Bootcamp.UI.Server.Middleware;

/// <summary>Adds browser hardening headers to every response: nosniff and a deny-framing policy.</summary>
public sealed class SecurityHeadersMiddleware(RequestDelegate next)
{
    /// <summary>Sets the headers, then invokes the next middleware.</summary>
    public async Task InvokeAsync(HttpContext context)
    {
        var headers = context.Response.Headers;
        headers["X-Content-Type-Options"] = "nosniff";
        headers["X-Frame-Options"] = "DENY";
        headers["Content-Security-Policy"] = "frame-ancestors 'none'";
        await next(context);
    }
}
