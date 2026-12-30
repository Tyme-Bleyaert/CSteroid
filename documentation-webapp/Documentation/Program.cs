using System.Text;
using System.Xml;
using System.Xml.Linq;
using CSteroid.Documentation.Components;
using CSteroid.Documentation.Content;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(options =>
{
    options.AddServerHeader = false;
    options.Limits.MaxRequestBodySize = 16 * 1024;
    options.Limits.MaxRequestLineSize = 4096;
    options.Limits.MaxRequestHeadersTotalSize = 16 * 1024;
});

builder.Services.AddRazorComponents();

var app = builder.Build();

var canonicalRoutes = DocumentationCatalog.SearchEntries
    .Select(entry => entry.Url)
    .Append("/search")
    .ToDictionary(url => url, url => url, StringComparer.OrdinalIgnoreCase);

var sitemapXml = BuildSitemapXml();

app.Use(async (context, next) =>
{
    context.Response.OnStarting(() =>
    {
        var headers = context.Response.Headers;
        headers["Content-Security-Policy"] =
            "default-src 'self'; script-src 'self'; style-src 'self'; img-src 'self'; font-src 'self'; connect-src 'self'; frame-src 'none'; object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'";
        headers["X-Content-Type-Options"] = "nosniff";
        headers["X-Frame-Options"] = "DENY";
        headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
        headers["Permissions-Policy"] =
            "accelerometer=(), autoplay=(), camera=(), display-capture=(), geolocation=(), gyroscope=(), magnetometer=(), microphone=(), payment=(), usb=()";
        headers["Cross-Origin-Opener-Policy"] = "same-origin";
        headers["Cross-Origin-Resource-Policy"] = IsPublicImagePath(context.Request.Path)
            ? "cross-origin"
            : "same-origin";
        headers["X-Permitted-Cross-Domain-Policies"] = "none";
        return Task.CompletedTask;
    });

    await next();
});

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error", createScopeForErrors: true);
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);

app.Use(async (context, next) =>
{
    if (HttpMethods.IsGet(context.Request.Method) || HttpMethods.IsHead(context.Request.Method))
    {
        var rawPath = context.Request.Path.Value;
        if (!string.IsNullOrEmpty(rawPath) && rawPath.Length > 1 && !rawPath.StartsWith("//", StringComparison.Ordinal))
        {
            var trimmed = rawPath.TrimEnd('/');
            if (canonicalRoutes.TryGetValue(trimmed, out var canonicalPath) &&
                !string.Equals(rawPath, canonicalPath, StringComparison.Ordinal))
            {
                var location = string.Equals(canonicalPath, "/search", StringComparison.Ordinal) && context.Request.QueryString.HasValue
                    ? canonicalPath + context.Request.QueryString.Value
                    : canonicalPath;

                context.Response.StatusCode = StatusCodes.Status301MovedPermanently;
                context.Response.Headers.Location = location;
                return;
            }
        }
    }

    await next();
});

app.MapStaticAssets();
app.UseAntiforgery();

var readOnlyMethods = new[] { HttpMethods.Get, HttpMethods.Head };

app.MapMethods("/healthz", readOnlyMethods, (HttpContext context) =>
{
    context.Response.Headers.CacheControl = "no-store";
    context.Response.Headers["X-Robots-Tag"] = "noindex, nofollow";
    return Results.Ok(new { status = "healthy" });
});

app.MapMethods("/sitemap.xml", readOnlyMethods, (HttpContext context) =>
{
    context.Response.Headers.CacheControl = "public, max-age=3600";
    return Results.Text(sitemapXml, "application/xml; charset=utf-8", Encoding.UTF8);
});

app.MapRazorComponents<App>().Add(endpointBuilder =>
{
    for (var i = 0; i < endpointBuilder.Metadata.Count; i++)
    {
        if (endpointBuilder.Metadata[i] is HttpMethodMetadata methodMetadata &&
            methodMetadata.HttpMethods.Contains(HttpMethods.Get, StringComparer.OrdinalIgnoreCase) &&
            !methodMetadata.HttpMethods.Contains(HttpMethods.Head, StringComparer.OrdinalIgnoreCase))
        {
            endpointBuilder.Metadata[i] = new HttpMethodMetadata(
                methodMetadata.HttpMethods.Append(HttpMethods.Head),
                methodMetadata.AcceptCorsPreflight);
        }
    }
});

app.Run();

static bool IsPublicImagePath(PathString path)
{
    var value = path.Value;
    if (string.IsNullOrEmpty(value))
    {
        return false;
    }

    return value.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ||
           value.EndsWith(".svg", StringComparison.OrdinalIgnoreCase) ||
           value.EndsWith(".ico", StringComparison.OrdinalIgnoreCase);
}

static string BuildSitemapXml()
{
    XNamespace sitemap = "http://www.sitemaps.org/schemas/sitemap/0.9";
    var urls = new[] { "/" }
        .Concat(DocumentationCatalog.SearchEntries.Select(entry => entry.Url))
        .Distinct(StringComparer.Ordinal)
        .OrderBy(url => url, StringComparer.Ordinal);

    var document = new XDocument(
        new XDeclaration("1.0", "utf-8", null),
        new XElement(
            sitemap + "urlset",
            urls.Select(url => new XElement(
                sitemap + "url",
                new XElement(sitemap + "loc", DocumentationCatalog.SiteBaseUrl + url)))));

    var settings = new XmlWriterSettings
    {
        Encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
        Indent = true,
        OmitXmlDeclaration = false
    };

    using var stream = new MemoryStream();
    using (var writer = XmlWriter.Create(stream, settings))
    {
        document.Save(writer);
    }

    return Encoding.UTF8.GetString(stream.ToArray());
}
