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
    public class RenderingBenchmarks
    {
        private ButtonBenchmarkPage _page = default!;
        private ImmediateRenderer _renderer = default!;
        private ServiceProvider _services = default!;
        private int _expectedUpdatedComponents;
        private long _operations;

        [Params(ButtonRendererKind.Nebula, ButtonRendererKind.Literal, ButtonRendererKind.Inline)]
        public ButtonRendererKind Kind { get; set; }

        [GlobalSetup]
        public void Setup()
        {
            _services = new ServiceCollection()
                .AddSingleton<INebulaProfile, BenchmarkProfile>()
                .BuildServiceProvider();
            _renderer = new ImmediateRenderer(_services);
            _page = new ButtonBenchmarkPage { Kind = Kind };
            var rootId = _renderer.Attach(_page);
            _renderer.Dispatcher.InvokeAsync(() => _renderer.RenderInitialAsync(rootId)).GetAwaiter().GetResult();
            _expectedUpdatedComponents = Kind == ButtonRendererKind.Inline ? 1 : 101;
            for (var index = 0; index < 5; index++)
            {
                _renderer.Dispatcher.InvokeAsync(AdvanceAndVerify).GetAwaiter().GetResult();
            }
        }

        [Benchmark]
        public Task Render() => _renderer.Dispatcher.InvokeAsync(AdvanceAndVerify);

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
            if (_page.Revision != _operations)
            {
                throw new InvalidOperationException("A render operation did not run.");
            }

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

            public Task RenderInitialAsync(int componentId) => RenderRootComponentAsync(componentId);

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

        private sealed class BenchmarkProfile : INebulaProfile
        {
            public NebulaFramework Framework => NebulaFramework.Plain;

            public string StylesheetPath => "unused.css";

            public string ResolveClass(in NebulaClassKey key, string? customClass)
            {
                return string.IsNullOrEmpty(customClass)
                    ? "nebula-button nebula-button--primary"
                    : $"nebula-button nebula-button--primary {customClass}";
            }
        }
    }
}
