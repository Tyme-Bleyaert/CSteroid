using System;
using System.Linq;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace CSteroid.Nebula
{
    public abstract class NebulaInputBase<T> : InputBase<T>
    {
        private readonly string _inputId = "nebula-input-" + Guid.NewGuid().ToString("N");
        private NebulaClassCache _rootClass;
        private NebulaClassCache _labelClass;
        private NebulaClassCache _inputClass;

        [Inject]
        protected INebulaProfile Profile { get; set; } = default!;

        [Parameter, EditorRequired]
        public string Label { get; set; } = string.Empty;

        [Parameter]
        public string? DescribedBy { get; set; }

        [Parameter]
        public bool Disabled { get; set; }

        [Parameter]
        public string? Class { get; set; }

        [Parameter]
        public string? Style { get; set; }

        [Parameter]
        public string? LabelClass { get; set; }

        [Parameter]
        public string? InputClass { get; set; }

        protected abstract NebulaComponent Component { get; }

        protected string InputId => _inputId;

        protected bool IsInvalid => EditContext?.GetValidationMessages(FieldIdentifier).Any() == true;

        protected NebulaState State
        {
            get
            {
                var state = NebulaState.None;
                if (Disabled)
                {
                    state |= NebulaState.Disabled;
                }

                if (IsInvalid)
                {
                    state |= NebulaState.Invalid;
                }

                return state;
            }
        }

        protected string RootClasses => GetRootClasses(State);

        protected string LabelClasses => GetLabelClasses(State);

        protected string InputClasses => GetInputClasses(State);

        protected string GetRootClasses(NebulaState state) =>
            ResolvePart(ref _rootClass, NebulaPart.Root, Class, state);

        protected string GetLabelClasses(NebulaState state) =>
            ResolvePart(ref _labelClass, NebulaPart.Label, LabelClass, state);

        protected string GetInputClasses(NebulaState state) =>
            ResolvePart(ref _inputClass, NebulaPart.Input, InputClass, state);

        protected override void OnParametersSet()
        {
            base.OnParametersSet();
            if (string.IsNullOrWhiteSpace(Label))
            {
                throw new InvalidOperationException(GetType().Name + " requires a visible Label.");
            }
        }

        private string ResolvePart(
            ref NebulaClassCache cache,
            NebulaPart part,
            string? customClass,
            NebulaState state)
        {
            var key = new NebulaClassKey(
                Component,
                part,
                NebulaVariant.None,
                NebulaSize.Default,
                state);
            return cache.Resolve(Profile, in key, customClass);
        }
    }
}
