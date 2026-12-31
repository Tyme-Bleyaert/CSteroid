using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace CSteroid.Nebula
{
    public sealed partial class NebulaModal : NebulaStyledComponent, IAsyncDisposable
    {
        private const string ModulePath = "./_content/CSteroid.Nebula/NebulaModal.razor.js";
        private readonly NebulaModalContext _context;
        private readonly SemaphoreSlim _transitionGate = new(1, 1);
        private readonly CancellationTokenSource _disposeCancellation = new();
        private NebulaClassCache _rootClass;
        private NebulaClassCache _backdropClass;
        private NebulaClassCache _dialogClass;
        private ElementReference _dialog;
        private IJSObjectReference? _module;
        private TransitionPhase _phase;
        private bool _disposeRequested;
        private Task? _disposeTask;

        public NebulaModal()
        {
            _context = new NebulaModalContext(this);
        }

        [Parameter, EditorRequired]
        public string AccessibleName { get; set; } = string.Empty;

        [Parameter]
        public bool Open { get; set; }

        [Parameter]
        public EventCallback<bool> OpenChanged { get; set; }

        [Parameter]
        public bool CloseOnEscape { get; set; } = true;

        [Parameter]
        public bool CloseOnBackdrop { get; set; } = true;

        [Parameter]
        public string? BackdropClass { get; set; }

        [Parameter]
        public string? DialogClass { get; set; }

        [Parameter]
        public RenderFragment<NebulaModalContext>? ChildContent { get; set; }

        [Inject]
        private IJSRuntime JavaScript { get; set; } = default!;

        protected override NebulaComponent Component => NebulaComponent.Modal;

        private NebulaState State => Open ? NebulaState.Open : NebulaState.None;

        private string RootClasses => ResolveClass(
            ref _rootClass,
            NebulaPart.Root,
            NebulaVariant.None,
            NebulaSize.Default,
            State,
            Class);

        private string BackdropClasses => ResolveClass(
            ref _backdropClass,
            NebulaPart.Backdrop,
            NebulaVariant.None,
            NebulaSize.Default,
            State,
            BackdropClass);

        private string DialogClasses => ResolveClass(
            ref _dialogClass,
            NebulaPart.Dialog,
            NebulaVariant.None,
            NebulaSize.Default,
            State,
            DialogClass);

        protected override void OnParametersSet()
        {
            base.OnParametersSet();
            if (string.IsNullOrWhiteSpace(AccessibleName))
            {
                throw new InvalidOperationException("NebulaModal requires an AccessibleName.");
            }
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (_disposeRequested ||
                (!Open && _phase == TransitionPhase.Closed) ||
                (Open && _phase == TransitionPhase.Open))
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

        internal Task CloseFromTemplateAsync()
        {
            return _disposeRequested ? Task.CompletedTask : InvokeAsync(RequestCloseAsync);
        }

        public ValueTask DisposeAsync()
        {
            _disposeTask ??= DisposeCoreAsync();
            return new ValueTask(_disposeTask);
        }

        private async Task ReconcileBrowserAsync()
        {
            await _transitionGate.WaitAsync(_disposeCancellation.Token);
            try
            {
                while (!_disposeRequested)
                {
                    if (Open && _phase == TransitionPhase.Closed)
                    {
                        _phase = TransitionPhase.Opening;
                        try
                        {
                            _module ??= await JavaScript.InvokeAsync<IJSObjectReference>(
                                "import",
                                _disposeCancellation.Token,
                                ModulePath);
                            if (_disposeRequested || !Open)
                            {
                                _phase = TransitionPhase.Closed;
                                continue;
                            }

                            await _module.InvokeVoidAsync(
                                "attach",
                                _disposeCancellation.Token,
                                _dialog);
                            _phase = TransitionPhase.Open;
                        }
                        catch
                        {
                            if (!_disposeRequested)
                            {
                                _phase = TransitionPhase.Closed;
                            }

                            throw;
                        }

                        continue;
                    }

                    if (!Open && _phase == TransitionPhase.Open)
                    {
                        _phase = TransitionPhase.Closing;
                        try
                        {
                            await _module!.InvokeVoidAsync(
                                "detach",
                                _disposeCancellation.Token,
                                _dialog);
                            _phase = TransitionPhase.Closed;
                        }
                        catch
                        {
                            if (!_disposeRequested)
                            {
                                _phase = TransitionPhase.Open;
                            }

                            throw;
                        }

                        continue;
                    }

                    break;
                }
            }
            finally
            {
                _transitionGate.Release();
            }
        }

        private Task HandleBackdropClickAsync()
        {
            return CloseOnBackdrop ? RequestCloseAsync() : Task.CompletedTask;
        }

        private Task HandleKeyDownAsync(KeyboardEventArgs args)
        {
            return CloseOnEscape && string.Equals(args.Key, "Escape", StringComparison.Ordinal)
                ? RequestCloseAsync()
                : Task.CompletedTask;
        }

        private async Task RequestCloseAsync()
        {
            if (!Open || _disposeRequested)
            {
                return;
            }

            Open = false;
            StateHasChanged();
            await OpenChanged.InvokeAsync(false);
        }

        private async Task DisposeCoreAsync()
        {
            _disposeRequested = true;
            _disposeCancellation.Cancel();
            await _transitionGate.WaitAsync();
            try
            {
                if (_module is not null)
                {
                    try
                    {
                        await _module.InvokeVoidAsync("detach", CancellationToken.None, _dialog);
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

                _phase = TransitionPhase.Disposed;
            }
            finally
            {
                _transitionGate.Release();
                _disposeCancellation.Dispose();
            }
        }

        private static bool IsTeardownException(Exception error)
        {
            return error is OperationCanceledException or ObjectDisposedException or JSDisconnectedException;
        }

        private enum TransitionPhase
        {
            Closed,
            Opening,
            Open,
            Closing,
            Disposed
        }
    }
}
