using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace CSteroid.Nebula
{
    public sealed partial class NebulaTabs : NebulaStyledComponent, IAsyncDisposable
    {
        private const string ModulePath = "./_content/CSteroid.Nebula/NebulaTabs.razor.js";
        private readonly string _id = "nebula-tabs-" + Guid.NewGuid().ToString("N");
        private readonly SemaphoreSlim _browserGate = new(1, 1);
        private readonly CancellationTokenSource _disposeCancellation = new();
        private NebulaClassCache _rootClass;
        private NebulaClassCache _listClass;
        private NebulaClassCache _panelClass;
        private NebulaClassCache[] _tabClasses = Array.Empty<NebulaClassCache>();
        private ElementReference[] _tabElements = Array.Empty<ElementReference>();
        private ElementReference _tabList;
        private string[] _tabIds = Array.Empty<string>();
        private string[] _panelIds = Array.Empty<string>();
        private Func<Task>[] _selectCallbacks = Array.Empty<Func<Task>>();
        private IJSObjectReference? _module;
        private Task? _disposeTask;
        private int _selectedIndex = -1;
        private int? _focusIndex;
        private bool _browserAttached;
        private bool _disposeRequested;

        [Parameter, EditorRequired]
        public string Label { get; set; } = string.Empty;

        [Parameter]
        public IReadOnlyList<NebulaTabItem> Items { get; set; } = Array.Empty<NebulaTabItem>();

        [Parameter]
        public int SelectedIndex { get; set; }

        [Parameter]
        public EventCallback<int> SelectedIndexChanged { get; set; }

        [Parameter]
        public string? ListClass { get; set; }

        [Parameter]
        public string? TabClass { get; set; }

        [Parameter]
        public string? PanelClass { get; set; }

        [Inject]
        private IJSRuntime JavaScript { get; set; } = default!;

        protected override NebulaComponent Component => NebulaComponent.Tabs;

        private string RootClasses => ResolvePart(ref _rootClass, NebulaPart.Root, Class);

        private string ListClasses => ResolvePart(ref _listClass, NebulaPart.List, ListClass);

        private string PanelClasses => ResolvePart(ref _panelClass, NebulaPart.Panel, PanelClass);

        protected override void OnParametersSet()
        {
            if (string.IsNullOrWhiteSpace(Label))
            {
                throw new InvalidOperationException("NebulaTabs requires an accessible Label.");
            }

            if (Items is null)
            {
                throw new InvalidOperationException("NebulaTabs requires an Items collection.");
            }

            if (_tabElements.Length != Items.Count)
            {
                _tabElements = new ElementReference[Items.Count];
                _tabClasses = new NebulaClassCache[Items.Count];
                _tabIds = new string[Items.Count];
                _panelIds = new string[Items.Count];
                _selectCallbacks = new Func<Task>[Items.Count];
                for (var index = 0; index < Items.Count; index++)
                {
                    var tabIndex = index;
                    _tabIds[index] = _id + "-tab-" + index.ToString(System.Globalization.CultureInfo.InvariantCulture);
                    _panelIds[index] = _id + "-panel-" + index.ToString(System.Globalization.CultureInfo.InvariantCulture);
                    _selectCallbacks[index] = () => SelectAsync(tabIndex);
                }
            }

            if (Items.Count == 0)
            {
                _selectedIndex = -1;
                return;
            }

            if (SelectedIndex < 0 || SelectedIndex >= Items.Count)
            {
                throw new InvalidOperationException("NebulaTabs requires SelectedIndex to identify an existing tab.");
            }

            if (Items[SelectedIndex].Disabled)
            {
                throw new InvalidOperationException("NebulaTabs cannot select a disabled tab.");
            }

            _selectedIndex = SelectedIndex;
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (_disposeRequested || (_browserAttached && _focusIndex is null))
            {
                return;
            }

            try
            {
                await ReconcileBrowserAsync();
            }
            catch (Exception error) when (_disposeRequested && IsTeardownException(error))
            {
            }
        }

        public ValueTask DisposeAsync()
        {
            _disposeTask ??= DisposeCoreAsync();
            return new ValueTask(_disposeTask);
        }

        private async Task ReconcileBrowserAsync()
        {
            await _browserGate.WaitAsync(_disposeCancellation.Token);
            try
            {
                if (_disposeRequested)
                {
                    return;
                }

                if (!_browserAttached)
                {
                    _module ??= await JavaScript.InvokeAsync<IJSObjectReference>(
                        "import",
                        _disposeCancellation.Token,
                        ModulePath);
                    if (_disposeRequested)
                    {
                        return;
                    }

                    await _module.InvokeVoidAsync(
                        "attach",
                        _disposeCancellation.Token,
                        _tabList);
                    _browserAttached = true;
                }

                if (_focusIndex is int index)
                {
                    _focusIndex = null;
                    if ((uint)index < (uint)_tabElements.Length)
                    {
                        await _tabElements[index].FocusAsync();
                    }
                }
            }
            finally
            {
                _browserGate.Release();
            }
        }

        private string TabClasses(int index, NebulaTabItem item, bool selected)
        {
            return ResolvePart(ref _tabClasses[index], NebulaPart.Tab, TabClass, TabState(item, selected));
        }

        private string ResolvePart(
            ref NebulaClassCache cache,
            NebulaPart part,
            string? customClass,
            NebulaState state = NebulaState.None)
        {
            var key = new NebulaClassKey(
                NebulaComponent.Tabs,
                part,
                NebulaVariant.None,
                NebulaSize.Default,
                state);
            return cache.Resolve(Profile, in key, customClass);
        }

        private static NebulaState TabState(NebulaTabItem item, bool selected)
        {
            return item.Disabled ? NebulaState.Disabled : selected ? NebulaState.Selected : NebulaState.None;
        }

        private string TabId(int index) => _tabIds[index];

        private string PanelId(int index) => _panelIds[index];

        private Func<Task> SelectCallback(int index) => _selectCallbacks[index];

        private async Task SelectAsync(int index)
        {
            if (index == _selectedIndex || index < 0 || index >= Items.Count || Items[index].Disabled)
            {
                return;
            }

            SelectedIndex = index;
            _selectedIndex = index;
            await SelectedIndexChanged.InvokeAsync(index);
        }

        private async Task HandleKeyDownAsync(KeyboardEventArgs args)
        {
            if (Items.Count == 0)
            {
                return;
            }

            var target = args.Key switch
            {
                "ArrowRight" => FindEnabled(_selectedIndex, 1),
                "ArrowLeft" => FindEnabled(_selectedIndex, -1),
                "Home" => FindEnabled(-1, 1),
                "End" => FindEnabled(0, -1),
                _ => -1
            };
            if (target < 0)
            {
                return;
            }

            _focusIndex = target;
            await SelectAsync(target);
        }

        private int FindEnabled(int start, int step)
        {
            for (var offset = 1; offset <= Items.Count; offset++)
            {
                var index = (start + step * offset) % Items.Count;
                if (index < 0)
                {
                    index += Items.Count;
                }

                if (!Items[index].Disabled)
                {
                    return index;
                }
            }

            return -1;
        }

        private async Task DisposeCoreAsync()
        {
            _disposeRequested = true;
            _disposeCancellation.Cancel();
            await _browserGate.WaitAsync();
            try
            {
                if (_module is not null)
                {
                    try
                    {
                        await _module.InvokeVoidAsync("detach", CancellationToken.None, _tabList);
                    }
                    catch (Exception error) when (IsTeardownException(error))
                    {
                    }

                    try
                    {
                        await _module.DisposeAsync();
                    }
                    catch (Exception error) when (IsTeardownException(error))
                    {
                    }
                }

                _browserAttached = false;
            }
            finally
            {
                _browserGate.Release();
                _disposeCancellation.Dispose();
            }
        }

        private static bool IsTeardownException(Exception error)
        {
            return error is OperationCanceledException or ObjectDisposedException or JSDisconnectedException;
        }
    }
}
