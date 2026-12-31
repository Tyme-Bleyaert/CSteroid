using System.Text.Encodings.Web;
using CSteroid.Nebula;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using MudBlazor.Services;

namespace Nebula.RenderBenchmarks
{
    internal static class NavigationRenderVerification
    {
        internal static async Task RunAsync()
        {
            using var services = new ServiceCollection()
                .AddLogging()
                .AddMudServices()
                .AddNebula()
                .BuildServiceProvider();
            var profile = services.GetRequiredService<INebulaProfile>();
            await using var renderer = new HtmlRenderer(services, NullLoggerFactory.Instance);
            var renderCount = 0;
            var comparisonCount = 0;

            foreach (var encodeContent in new[] { false, true })
            {
                var rows = NavigationBenchmarkData.Create(12, profile, encodeContent);
                var expectedTailwind = await RenderAsync(
                    renderer,
                    rows,
                    NavigationRendererKind.TailwindComponent);
                renderCount++;
                VerifyHrefs(expectedTailwind, rows, NavigationRendererKind.TailwindComponent);
                VerifyNativeNavigation(expectedTailwind, NavigationRendererKind.TailwindComponent);
                if (encodeContent)
                {
                    VerifySpecialCharacterEncoding(expectedTailwind);
                }

                foreach (var kind in new[]
                {
                    NavigationRendererKind.TailwindInline,
                    NavigationRendererKind.TailwindHelper,
                    NavigationRendererKind.TailwindStatic
                })
                {
                    var actual = await RenderAsync(renderer, rows, kind);
                    renderCount++;
                    AssertDomEqual(expectedTailwind, actual, kind.ToString());
                    comparisonCount++;
                }

                var mudBlazor = await RenderAsync(renderer, rows, NavigationRendererKind.MudBlazor);
                renderCount++;
                VerifyHrefs(mudBlazor, rows, NavigationRendererKind.MudBlazor);
                VerifyNativeNavigation(mudBlazor, NavigationRendererKind.MudBlazor);

                var empty = await RenderAsync(renderer, rows, NavigationRendererKind.Empty);
                renderCount++;
                if (empty.Length != 0)
                {
                    throw new InvalidOperationException("The empty navigation renderer produced DOM.");
                }
            }

            var attributeRows = new[]
            {
                NavigationBenchmarkData.CreateRow(profile, null, "Without href"),
                NavigationBenchmarkData.CreateRow(profile, "/items/null-attributes", null)
            };
            var expectedAttributes = await RenderAsync(
                renderer,
                attributeRows,
                NavigationRendererKind.TailwindComponent);
            renderCount++;
            if (expectedAttributes.IndexOf("href=", StringComparison.Ordinal) !=
                expectedAttributes.LastIndexOf("href=", StringComparison.Ordinal))
            {
                throw new InvalidOperationException("A null href was serialized as an attribute.");
            }
            foreach (var kind in new[]
            {
                NavigationRendererKind.TailwindInline,
                NavigationRendererKind.TailwindHelper,
                NavigationRendererKind.TailwindStatic
            })
            {
                var actual = await RenderAsync(renderer, attributeRows, kind);
                renderCount++;
                AssertDomEqual(expectedAttributes, actual, $"null attributes for {kind}");
                comparisonCount++;
            }

            Console.WriteLine(
                $"Verified {comparisonCount} navigation DOM comparisons across {renderCount} renders with zero errors.");
        }

        private static void VerifySpecialCharacterEncoding(string html)
        {
            const string expectedHref =
                "href=\"/items/0?q=rock&#x27;n&#x27;roll&amp;next=%2Fitems%2F0\"";
            const string expectedText =
                "Item 0 &lt;ready&gt; &amp; &quot;quoted&quot; &#x27;single&#x27;</a>";
            if (!html.Contains(expectedHref, StringComparison.Ordinal) ||
                !html.Contains(expectedText, StringComparison.Ordinal))
            {
                throw new InvalidOperationException("Special-character encoding did not match the expected DOM.");
            }
        }

        private static void VerifyHrefs(
            string html,
            NavigationBenchmarkRow[] rows,
            NavigationRendererKind kind)
        {
            var searchStart = 0;
            foreach (var row in rows)
            {
                var expected = $"href=\"{HtmlEncoder.Default.Encode(row.Href!)}\"";
                var position = html.IndexOf(expected, searchStart, StringComparison.Ordinal);
                if (position < 0)
                {
                    throw new InvalidOperationException($"Href '{row.Href}' was not preserved by {kind}.");
                }

                searchStart = position + expected.Length;
            }
        }

        private static void VerifyNativeNavigation(string html, NavigationRendererKind kind)
        {
            if (html.Contains("onclick", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException($"{kind} emitted an onclick handler for native navigation.");
            }
        }

        private static void AssertDomEqual(string expected, string actual, string description)
        {
            if (!string.Equals(expected, actual, StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    $"DOM mismatch for {description}. Expected {expected.Length} chars but got {actual.Length}.");
            }
        }

        private static Task<string> RenderAsync(
            HtmlRenderer renderer,
            NavigationBenchmarkRow[] rows,
            NavigationRendererKind kind)
        {
            var parameters = ParameterView.FromDictionary(new Dictionary<string, object?>
            {
                [nameof(NavigationBenchmarkPage.Kind)] = kind,
                [nameof(NavigationBenchmarkPage.Rows)] = rows
            });
            return renderer.Dispatcher.InvokeAsync(async () =>
            {
                var content = await renderer.RenderComponentAsync<NavigationBenchmarkPage>(parameters);
                return content.ToHtmlString();
            });
        }
    }
}
