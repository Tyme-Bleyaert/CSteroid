# Nebula usage and support

Nebula provides 17 Blazor components with one behavioral contract across Bootstrap 5, Tailwind 4, Bulma 1, and Plain CSS. Plain is the application-owned custom-CSS path. The components are Alert, Badge, Button, Card, Checkbox, Disclosure, Modal, NavigationLink, Progress, Radio, Select, Spinner, Switch, Tabs, TextArea, TextInput, and Tooltip.

The runtime package targets .NET 8 and .NET 10. A host selects one CSS family at build time. Runtime switching is not supported.

## Component and override contract

Nebula owns semantic markup, behavior, accessibility relationships, and stable `data-nebula-component`, `data-nebula-part`, and `data-nebula-state` hooks. Adapters supply classes for those hooks. They do not replace the component markup or load framework JavaScript.

Applications can customize components through five seams.

1. `Class` customizes the root. Named parameters such as `InputClass`, `DialogClass`, `TabClass`, and `ContentClass` customize exposed parts.
2. `Style` and Nebula CSS variables adjust presentation without replacing behavior. The stable part and state hooks also support ordinary application CSS.
3. Typed content parameters customize content inside the canonical structure. For example, Disclosure and Modal expose contexts with typed close operations. Templates do not replace the trigger, dialog, focus, or keyboard behavior.
4. Plain preserves semantic Nebula classes for applications that want to own most of the visual design.
5. Unmatched HTML attributes such as `data-*` and `title` render on the canonical root. Nebula-owned attributes, including `class`, `style`, semantic hooks, state, and behavior attributes, take precedence. Input components place these attributes on their wrapper root rather than the native input. Continue to use `Class` and `Style` for styling overrides. Components without additional attributes retain unchanged-render skipping. Components with them render conservatively because the supplied dictionary can be mutable.

```razor
<NebulaModal @bind-Open="_open"
             AccessibleName="Edit customer"
             Class="customer-modal"
             DialogClass="customer-modal__dialog"
             Style="--nebula-modal-radius: 12px">
    <ChildContent Context="dialog">
        <button type="button" @onclick="dialog.CloseAsync">Done</button>
    </ChildContent>
</NebulaModal>
```

```razor
<NebulaButton Text="Save"
              Class="save-action"
              data-testid="save-button"
              title="Save changes" />
```

Normal CSS cascade, specificity, and asset ordering still apply. Put the framework stylesheet first, `NebulaStyles` second, and application overrides last.

### Class merging

Plain, Bootstrap, and Bulma trim and append custom classes. Tailwind passes the combined classes through `TailwindMerge.NET`, so a later custom utility can replace a conflicting adapter utility.

```razor
<NebulaButton Text="Save" Class="px-8 text-gray-950" />
```

Class order alone does not change CSS specificity. Tailwind merging changes the emitted class string; it does not compile new CSS. Custom utilities must exist in the application stylesheet or in Nebula's precompiled subset.

Nebula's Tailwind asset uses its standalone theme. It does not automatically adopt an application's `@theme`. Exact application-theme integration remains post-v1 work.

## Adapter support

| Adapter | Tested framework range | Nebula asset | Browser floor |
|---|---|---|---|
| Plain | No external framework | `nebula.plain.css` | Browsers supported by the selected Blazor runtime |
| Bootstrap | 5.3 | `nebula.bootstrap5.css` | The intersection of Bootstrap 5.3 and Blazor supported browsers |
| Tailwind | 4.0 through 4.3 | `nebula.tailwind4.css` | Chrome 111, Safari 16.4, Firefox 128, or newer compatible browsers |
| Bulma | 1.0 | `nebula.bulma1.css` | The intersection of Bulma 1 and Blazor supported browsers |

The application must supply Bootstrap, Tailwind, or Bulma. An explicitly declared adapter with missing evidence or an unsupported major fails the build. Nebula does not silently substitute Plain.

Automated gallery checks run on .NET 8 and .NET 10 in Chromium, Firefox, and WebKit for all four profiles. They cover asset responses, computed styles, forms, keyboard interaction, modal focus, and selected Axe scans. The trimmed publish smoke currently runs in Chromium. These checks do not establish support for every browser version above a floor.

New adapter minors enter the tested range only after catalog generation, component tests, packed consumers, and browser checks pass. A new major requires a separately versioned adapter contract. Tailwind updates must also remain compatible with the referenced `TailwindMerge.NET` version. See `catalog/nebula.catalog.json` for the machine-readable ranges and limitations.

## Accessibility

Applications must provide meaningful visible labels and accessible names. Inputs require `Label`. Modal requires `AccessibleName`. Tabs require `Label` and valid tab items. Tooltip requires descriptive `Text`.

Implemented keyboard behavior includes:

- Modal moves focus into the dialog, traps Tab and Shift+Tab, closes on Escape when enabled, and restores focus to the opener. Backdrop closing is configurable. Typed close actions remain available when automatic close policies are disabled.
- Tabs support Arrow keys, Home, and End while preserving Tab navigation into the active panel.
- Tooltips appear on hover and keyboard focus.
- Spinner, Progress, Tooltip, and Switch animations honor reduced-motion preferences in the shipped styles.

Applications remain responsible for meaningful content, contrast, usable override CSS, and accessible surrounding page structure. Axe scans and keyboard scripts do not prove WCAG conformance. The [accessibility review guide](nebula-accessibility.md) records the manual overlay and screen-reader checklist. That manual pass is not signed off yet.

## Runtime support policy

Use a Microsoft-supported .NET runtime. Nebula v1 tests and ships `net8.0` and `net10.0`; it does not provide extended support for a runtime after Microsoft retires it. Removing an end-of-support target requires a deliberate package release and release notes.

Stable fixes target the current stable Nebula release line. Preview and milestone packages are validation builds, not long-term support branches. Security fixes ship as package updates rather than runtime downloads or framework switching.

The Native AOT smoke covers generated registration and class resolution in Minimal API hosts only. It does not make Blazor component hosting Native AOT-compatible. See `nebula-performance.md` for the measured scope.

## Installation and troubleshooting

The repository root `README.md` contains the package quickstart for Blazor Web App, standalone WebAssembly, and Auto solutions. See `nebula-detection.md` for selection precedence and diagnostic repairs. See `nebula-reliability.md` for the implemented lifecycle analyzer and its limits.
