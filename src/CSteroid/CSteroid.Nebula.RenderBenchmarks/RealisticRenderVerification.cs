using CSteroid.Nebula;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Nebula.RenderBenchmarks
{
    internal static class RealisticRenderVerification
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

            foreach (var update in Enum.GetValues<ButtonUpdateKind>())
            {
                foreach (var alternate in new[] { false, true })
                {
                    var expected = await RenderAsync(renderer, profile, RealisticButtonRendererKind.Nebula, update, alternate);
                    renderCount++;
                    foreach (var kind in new[] { RealisticButtonRendererKind.Inline, RealisticButtonRendererKind.Helper })
                    {
                        var actual = await RenderAsync(renderer, profile, kind, update, alternate);
                        renderCount++;
                        if (!string.Equals(expected, actual, StringComparison.Ordinal))
                        {
                            throw new InvalidOperationException(
                                $"DOM mismatch for {kind}, {update}, alternate={alternate}. Expected {expected.Length} chars but got {actual.Length}.");
                        }

                        comparisonCount++;
                    }
                }
            }

            Console.WriteLine($"Verified {comparisonCount} DOM comparisons across {renderCount} renders with zero errors.");
        }

        private static Task<string> RenderAsync(
            HtmlRenderer renderer,
            INebulaProfile profile,
            RealisticButtonRendererKind kind,
            ButtonUpdateKind update,
            bool alternate)
        {
            var parameters = ParameterView.FromDictionary(new Dictionary<string, object?>
            {
                [nameof(RealisticButtonBenchmarkPage.Profile)] = profile,
                [nameof(RealisticButtonBenchmarkPage.Kind)] = kind,
                [nameof(RealisticButtonBenchmarkPage.Update)] = update,
                [nameof(RealisticButtonBenchmarkPage.ItemCount)] = 12,
                [nameof(RealisticButtonBenchmarkPage.StartAlternate)] = alternate
            });
            return renderer.Dispatcher.InvokeAsync(async () =>
            {
                var content = await renderer.RenderComponentAsync<RealisticButtonBenchmarkPage>(parameters);
                return content.ToHtmlString();
            });
        }

    }
}
