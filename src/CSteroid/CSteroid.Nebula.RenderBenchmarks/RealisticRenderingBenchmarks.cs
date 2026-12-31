using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;
using CSteroid.Nebula;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.RenderTree;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Nebula.RenderBenchmarks
{
    [MemoryDiagnoser]
    [SimpleJob(RuntimeMoniker.Net10_0, warmupCount: 5, iterationCount: 15)]
    public class RealisticRenderingBenchmarks
    {
        private RealisticButtonBenchmarkPage _page = default!;
        private ImmediateRenderer _renderer = default!;
        private ServiceProvider _services = default!;
        private int _expectedUpdatedComponents;
        private long _operations;

        [Params(
            RealisticButtonRendererKind.Nebula,
            RealisticButtonRendererKind.NebulaText,
            RealisticButtonRendererKind.Inline,
            RealisticButtonRendererKind.Helper)]
        public RealisticButtonRendererKind Kind { get; set; }

        [Params(100, 1000, 10000)]
        public int ItemCount { get; set; }

        [ParamsAllValues]
        public ButtonUpdateKind Update { get; set; }

        [GlobalSetup]
        public void Setup()
        {
            _services = new ServiceCollection()
                .AddSingleton<INebulaProfile, RealisticBenchmarkProfile>()
                .BuildServiceProvider();
            _renderer = new ImmediateRenderer(_services);
            _page = new RealisticButtonBenchmarkPage();
            var rootId = _renderer.Attach(_page);
            var parameters = ParameterView.FromDictionary(new Dictionary<string, object?>
            {
                [nameof(RealisticButtonBenchmarkPage.Profile)] = _services.GetRequiredService<INebulaProfile>(),
                [nameof(RealisticButtonBenchmarkPage.Kind)] = Kind,
                [nameof(RealisticButtonBenchmarkPage.ItemCount)] = ItemCount,
                [nameof(RealisticButtonBenchmarkPage.Update)] = Update
            });
            _renderer.Dispatcher.InvokeAsync(() => _renderer.RenderInitialAsync(rootId, parameters)).GetAwaiter().GetResult();
            _expectedUpdatedComponents = GetExpectedUpdatedComponents();
            for (var index = 0; index < 5; index++)
            {
                _renderer.Dispatcher.InvokeAsync(AdvanceAndVerify).GetAwaiter().GetResult();
            }
        }

        [Benchmark]
        public Task Render() => _renderer.Dispatcher.InvokeAsync(AdvanceAndVerify);

        private int GetExpectedUpdatedComponents()
        {
            if (Kind == RealisticButtonRendererKind.Nebula)
            {
                return ItemCount + 1;
            }

            if (Kind != RealisticButtonRendererKind.NebulaText)
            {
                return 1;
            }

            return Update switch
            {
                ButtonUpdateKind.AllText => ItemCount + 1,
                ButtonUpdateKind.OneText => 2,
                ButtonUpdateKind.ToggleDisabled => 2,
                _ => 1
            };
        }

        private void AdvanceAndVerify()
        {
            _page.Advance();
            _operations++;
            if (_renderer.LastUpdatedComponentCount != _expectedUpdatedComponents)
            {
                throw new InvalidOperationException(
                    $"Expected {_expectedUpdatedComponents} updated components but rendered {_renderer.LastUpdatedComponentCount}.");
            }
        }

        [GlobalCleanup]
        public void Cleanup()
        {
            if (_page.StateVersion != _operations)
            {
                throw new InvalidOperationException("A render operation did not run.");
            }

            Console.WriteLine(
                $"Verified {_operations} {Update} updates for {ItemCount} {Kind} buttons with zero errors.");
            _renderer.Dispose();
            _services.Dispose();
        }

        private sealed class ImmediateRenderer : Renderer
        {
            public ImmediateRenderer(IServiceProvider services)
                : base(services, NullLoggerFactory.Instance)
            {
            }

            public override Dispatcher Dispatcher { get; } = Dispatcher.CreateDefault();

            public int LastUpdatedComponentCount { get; private set; }

            public int Attach(IComponent component) => AssignRootComponentId(component);

            public Task RenderInitialAsync(int componentId, ParameterView parameters) =>
                RenderRootComponentAsync(componentId, parameters);

            protected override Task UpdateDisplayAsync(in RenderBatch renderBatch)
            {
                LastUpdatedComponentCount = renderBatch.UpdatedComponents.Count;
                return Task.CompletedTask;
            }

            protected override void HandleException(Exception exception)
            {
                throw new InvalidOperationException("Rendering failed.", exception);
            }
        }

        internal sealed class RealisticBenchmarkProfile : INebulaProfile
        {
            public NebulaFramework Framework => NebulaFramework.Plain;

            public string StylesheetPath => "unused.css";

            public string ResolveClass(in NebulaClassKey key, string? customClass)
            {
                var classes = key.Variant switch
                {
                    NebulaVariant.Danger => "nebula-button nebula-button--danger",
                    _ => "nebula-button nebula-button--primary"
                };
                if (key.Size == NebulaSize.Large)
                {
                    classes += " nebula-button--large";
                }

                if (key.State == NebulaState.Disabled)
                {
                    classes += " is-disabled";
                }

                return string.IsNullOrEmpty(customClass) ? classes : classes + " " + customClass;
            }
        }
    }
}
