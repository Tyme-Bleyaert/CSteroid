using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;
using CSteroid.Nebula;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.RenderTree;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using MudBlazor.Services;

namespace Nebula.RenderBenchmarks
{
    [MemoryDiagnoser]
    [SimpleJob(RuntimeMoniker.Net10_0, warmupCount: 5, iterationCount: 15)]
    public class NavigationRenderingBenchmarks
    {
        private NavigationBenchmarkPage _page = default!;
        private ImmediateRenderer _renderer = default!;
        private ServiceProvider _services = default!;
        private NavigationBenchmarkRow[] _rows = default!;
        private ParameterView _parameters;
        private int _rootId;
        private long _operations;

        [Params(
            NavigationRendererKind.Empty,
            NavigationRendererKind.TailwindComponent,
            NavigationRendererKind.TailwindInline,
            NavigationRendererKind.TailwindHelper,
            NavigationRendererKind.TailwindStatic,
            NavigationRendererKind.MudBlazor)]
        public NavigationRendererKind Kind { get; set; }

        [Params(100, 1000, 10000)]
        public int ItemCount { get; set; }

        [GlobalSetup]
        public void Setup()
        {
            _services = new ServiceCollection()
                .AddLogging()
                .AddMudServices()
                .AddNebula()
                .BuildServiceProvider();
            _rows = NavigationBenchmarkData.Create(
                ItemCount,
                _services.GetRequiredService<INebulaProfile>());
            _parameters = ParameterView.FromDictionary(new Dictionary<string, object?>
            {
                [nameof(NavigationBenchmarkPage.Kind)] = Kind,
                [nameof(NavigationBenchmarkPage.Rows)] = _rows
            });
        }

        [IterationSetup(Target = nameof(InitialRender))]
        public void SetupInitialRender()
        {
            CreateRenderer();
        }

        [IterationSetup(Target = nameof(ReRender))]
        public void SetupReRender()
        {
            CreateRenderer();
            _renderer.Dispatcher.InvokeAsync(RenderInitialCore).GetAwaiter().GetResult();
            for (var index = 0; index < 5; index++)
            {
                _renderer.Dispatcher.InvokeAsync(ReRenderCore).GetAwaiter().GetResult();
            }
        }

        [Benchmark]
        public Task InitialRender() => _renderer.Dispatcher.InvokeAsync(() =>
        {
            RenderInitialCore();
            _operations++;
        });

        [Benchmark]
        public Task ReRender() => _renderer.Dispatcher.InvokeAsync(() =>
        {
            ReRenderCore();
            _operations++;
        });

        private void CreateRenderer()
        {
            _renderer = new ImmediateRenderer(_services);
            _page = new NavigationBenchmarkPage();
            _rootId = _renderer.Attach(_page);
        }

        private void RenderInitialCore()
        {
            _renderer.RenderInitialAsync(_rootId, _parameters).GetAwaiter().GetResult();
            var expected = Kind is NavigationRendererKind.TailwindComponent or NavigationRendererKind.MudBlazor
                ? ItemCount + 1
                : 1;
            VerifyUpdatedComponents(expected);
        }

        private void ReRenderCore()
        {
            var previousVersion = _page.StateVersion;
            _page.RenderAgain();
            if (_page.StateVersion != previousVersion + 1)
            {
                throw new InvalidOperationException("The parent render did not run.");
            }

            var expected = Kind == NavigationRendererKind.MudBlazor ? ItemCount + 1 : 1;
            VerifyUpdatedComponents(expected);
        }

        private void VerifyUpdatedComponents(int expected)
        {
            if (_renderer.LastUpdatedComponentCount != expected)
            {
                throw new InvalidOperationException(
                    $"Expected {expected} updated components but rendered {_renderer.LastUpdatedComponentCount}.");
            }
        }

        [IterationCleanup]
        public void CleanupIteration()
        {
            _renderer.Dispose();
        }

        [GlobalCleanup]
        public void Cleanup()
        {
            if (_operations == 0)
            {
                throw new InvalidOperationException("No render operation ran.");
            }

            Console.WriteLine(
                $"Verified {_operations} navigation {Kind} operations for {ItemCount} links with zero errors.");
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
    }
}
