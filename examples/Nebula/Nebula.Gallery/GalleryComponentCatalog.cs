using System.Globalization;
using System.Reflection;
using CSteroid.Nebula;
using Microsoft.AspNetCore.Components;
using Nebula.Gallery.Components.Examples;

namespace Nebula.Gallery
{
    internal sealed class GalleryComponentCatalog
    {
        private readonly IReadOnlyDictionary<string, GalleryComponentDescriptor> _bySlug;

        private GalleryComponentCatalog(IReadOnlyList<GalleryComponentDescriptor> components)
        {
            Components = components;
            _bySlug = components.ToDictionary(
                component => component.Slug,
                StringComparer.Ordinal);
        }

        public IReadOnlyList<GalleryComponentDescriptor> Components { get; }

        public GalleryComponentDescriptor? Find(string? slug)
        {
            return slug is not null && _bySlug.TryGetValue(slug, out var component)
                ? component
                : null;
        }

        public static async Task<GalleryComponentCatalog> CreateAsync()
        {
            var definitions = new[]
            {
                ("alert", "Alert", "Communicate success, information, or warnings without interrupting the workflow.", typeof(NebulaAlert), typeof(AlertExample)),
                ("badge", "Badge", "Label status and categories with compact variants and sizes.", typeof(NebulaBadge), typeof(BadgeExample)),
                ("button", "Button", "Trigger actions with variants, sizes, busy state, and native button behavior.", typeof(NebulaButton), typeof(ButtonExample)),
                ("card", "Card", "Group related content with optional header and footer regions.", typeof(NebulaCard), typeof(CardExample)),
                ("checkbox", "Checkbox", "Bind a boolean choice with an associated visible label.", typeof(NebulaCheckbox), typeof(CheckboxExample)),
                ("disclosure", "Disclosure", "Show and hide supporting content through an accessible trigger.", typeof(NebulaDisclosure), typeof(DisclosureExample)),
                ("modal", "Modal", "Present focused dialog content with Escape and backdrop dismissal.", typeof(NebulaModal), typeof(ModalExample)),
                ("navigation-link", "Navigation link", "Style native navigation as a button without adding click handlers.", typeof(NebulaNavigationLink), typeof(NavigationLinkExample)),
                ("progress", "Progress", "Display determinate or indeterminate progress with an accessible label.", typeof(NebulaProgress), typeof(ProgressExample)),
                ("radio", "Radio", "Bind one option from a named radio group.", typeof(NebulaRadio), typeof(RadioExample)),
                ("select", "Select", "Bind a native select with a label and optional placeholder.", typeof(NebulaSelect), typeof(SelectExample)),
                ("spinner", "Spinner", "Show busy state while preserving an accessible loading label.", typeof(NebulaSpinner), typeof(SpinnerExample)),
                ("switch", "Switch", "Toggle a boolean setting with switch semantics.", typeof(NebulaSwitch), typeof(SwitchExample)),
                ("tabs", "Tabs", "Switch between labeled panels with keyboard navigation.", typeof(NebulaTabs), typeof(TabsExample)),
                ("text-area", "Text area", "Edit multiline text with two-way binding and descriptive labels.", typeof(NebulaTextArea), typeof(TextAreaExample)),
                ("text-input", "Text input", "Edit text with two-way binding, labels, and validation integration.", typeof(NebulaTextInput), typeof(TextInputExample)),
                ("tooltip", "Tooltip", "Add contextual help to a focusable trigger.", typeof(NebulaTooltip), typeof(TooltipExample))
            };

            var components = new List<GalleryComponentDescriptor>(definitions.Length);
            foreach (var definition in definitions)
            {
                components.Add(new GalleryComponentDescriptor(
                    definition.Item1,
                    definition.Item2,
                    definition.Item3,
                    definition.Item4,
                    definition.Item5,
                    await ReadParametersAsync(definition.Item4)));
            }

            return new GalleryComponentCatalog(components);
        }

        private static async Task<IReadOnlyList<GalleryParameterDescriptor>> ReadParametersAsync(Type componentType)
        {
            var instance = Activator.CreateInstance(componentType)
                ?? throw new InvalidOperationException($"Could not inspect {componentType.Name}.");
            try
            {
                return componentType
                    .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                    .Select(property => new
                    {
                        Property = property,
                        Parameter = property.GetCustomAttribute<ParameterAttribute>()
                    })
                    .Where(item => item.Parameter is not null)
                    .OrderBy(item => item.Property.Name, StringComparer.Ordinal)
                    .Select(item => new GalleryParameterDescriptor(
                        item.Property.Name,
                        FormatType(item.Property.PropertyType),
                        FormatDefault(item.Property.GetValue(instance), item.Property.PropertyType),
                        item.Property.IsDefined(typeof(EditorRequiredAttribute)),
                        item.Parameter!.CaptureUnmatchedValues))
                    .ToArray();
            }
            finally
            {
                if (instance is IAsyncDisposable asyncDisposable)
                {
                    await asyncDisposable.DisposeAsync();
                }
                else if (instance is IDisposable disposable)
                {
                    disposable.Dispose();
                }
            }
        }

        private static string FormatType(Type type)
        {
            var nullable = Nullable.GetUnderlyingType(type);
            if (nullable is not null)
            {
                return FormatType(nullable) + "?";
            }

            if (type.IsArray)
            {
                return FormatType(type.GetElementType()!) + "[]";
            }

            if (!type.IsGenericType)
            {
                return type.Name;
            }

            var name = type.Name;
            var tick = name.IndexOf('`');
            if (tick >= 0)
            {
                name = name.Substring(0, tick);
            }

            return name + "<" + string.Join(", ", type.GetGenericArguments().Select(FormatType)) + ">";
        }

        private static string FormatDefault(object? value, Type type)
        {
            switch (value)
            {
                case null:
                    return "null";
                case string text:
                    return "\"" + text + "\"";
                case bool boolean:
                    return boolean ? "true" : "false";
                case Enum enumValue:
                    return enumValue.ToString();
                case Array { Length: 0 }:
                    return "[]";
            }

            if (type.IsValueType && value.Equals(Activator.CreateInstance(type)))
            {
                return "default";
            }

            return Convert.ToString(value, CultureInfo.InvariantCulture) ?? "null";
        }
    }

    internal sealed record GalleryComponentDescriptor(
        string Slug,
        string Name,
        string Description,
        Type ComponentType,
        Type ExampleType,
        IReadOnlyList<GalleryParameterDescriptor> Parameters);

    internal sealed record GalleryParameterDescriptor(
        string Name,
        string Type,
        string DefaultValue,
        bool Required,
        bool CapturesUnmatchedValues);
}
