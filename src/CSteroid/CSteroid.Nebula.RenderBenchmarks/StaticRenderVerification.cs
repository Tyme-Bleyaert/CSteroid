using CSteroid.Nebula;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Nebula.RenderBenchmarks
{
    internal static class StaticRenderVerification
    {
        internal static async Task RunAsync()
        {
            using var services = new ServiceCollection()
                .AddSingleton<INebulaProfile, RealisticRenderingBenchmarks.RealisticBenchmarkProfile>()
                .BuildServiceProvider();
            await using var renderer = new HtmlRenderer(services, NullLoggerFactory.Instance);
            var profile = services.GetRequiredService<INebulaProfile>();
            var renderCount = 0;
            var comparisonCount = 0;

            foreach (var encodeContent in new[] { false, true })
            {
                var rows = StaticButtonBenchmarkData.Create(profile, 12, encodeContent);
                var expected = await RenderAsync(renderer, rows, StaticButtonRendererKind.NebulaText);
                renderCount++;
                foreach (var kind in new[]
                {
                    StaticButtonRendererKind.Inline,
                    StaticButtonRendererKind.Helper,
                    StaticButtonRendererKind.Static
                })
                {
                    var actual = await RenderAsync(renderer, rows, kind);
                    renderCount++;
                    if (!string.Equals(expected, actual, StringComparison.Ordinal))
                    {
                        throw new InvalidOperationException(
                            $"DOM mismatch for static {kind}, encodeContent={encodeContent}. Expected {expected.Length} chars but got {actual.Length}.");
                    }

                    comparisonCount++;
                }
            }

            Console.WriteLine(
                $"Verified {comparisonCount} static DOM comparisons across {renderCount} renders with zero errors.");
        }

        private static Task<string> RenderAsync(
            HtmlRenderer renderer,
            StaticButtonBenchmarkRow[] rows,
            StaticButtonRendererKind kind)
        {
            var parameters = ParameterView.FromDictionary(new Dictionary<string, object?>
            {
                [nameof(StaticButtonBenchmarkPage.Kind)] = kind,
                [nameof(StaticButtonBenchmarkPage.Rows)] = rows
            });
            return renderer.Dispatcher.InvokeAsync(async () =>
            {
                var content = await renderer.RenderComponentAsync<StaticButtonBenchmarkPage>(parameters);
                return content.ToHtmlString();
            });
        }
    }
}
