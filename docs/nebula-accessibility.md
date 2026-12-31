# Nebula accessibility review

Nebula owns component semantics and keyboard behavior. Applications still own meaningful labels, content, contrast, page structure, and override CSS. Automated checks do not establish WCAG conformance.

## Automated evidence

The gallery runs on .NET 8 and .NET 10 in Chromium, Firefox, and WebKit with Plain, Bootstrap 5, Tailwind 4, and Bulma 1. It checks asset loading, computed styles, forms, keyboard interaction, modal focus, and selected Axe scans. The .NET 10 Chromium gallery also has twelve Windows visual baselines covering desktop, mobile, and open-modal states.

The trimmed WebAssembly smoke exercises button activation and modal focus, Escape dismissal, and two-way state. These are regression checks for the paths they execute.

## Manual release status

**Not signed off.** No manual screen-reader pass has been performed or recorded. Automated keyboard and Axe results are not a substitute for this review.

Complete the checklist with the packed release candidate. Record the package version and commit under test. Any failure blocks the accessibility release gate until it is fixed or explicitly documented as an application-owned limitation.

| Field | Record |
|---|---|
| Reviewer | Pending |
| Date | Pending |
| Package and commit | Pending |
| Operating system and browser | Pending |
| Screen reader and version | Pending |
| .NET runtime | Pending |
| Adapters reviewed | Pending |
| Result and issue links | Pending |

Use at least one real screen-reader and browser pairing supported by the selected Blazor runtime. NVDA with Firefox or Chromium is the expected Windows pass. A VoiceOver and Safari pass is also required before claiming macOS or iOS screen-reader coverage.

## Overlay and keyboard checklist

Repeat the visual and keyboard checks for Plain, Bootstrap 5, Tailwind 4, and Bulma 1. CSS adapters must not change the canonical DOM or behavior.

### Modal

- [ ] Reach the opener using only the keyboard and activate it with Enter and Space.
- [ ] Confirm that focus moves into the dialog when it opens.
- [ ] Confirm that a screen reader announces the dialog role, its `AccessibleName`, and the focused control in a sensible order.
- [ ] Tab and Shift+Tab through every enabled dialog control. Confirm that focus wraps and never enters the obscured page.
- [ ] Confirm that background content is not exposed as interactive content while the modal is open.
- [ ] Close with Escape when `CloseOnEscape` is enabled. Confirm that the opener regains focus and the screen reader returns to a sensible location.
- [ ] Verify the configured backdrop-close behavior without assuming that backdrop and Escape policies are linked.
- [ ] When automatic close policies are disabled, confirm that the typed close action still works and remains keyboard accessible.
- [ ] Repeat at a mobile viewport and 200 percent zoom. Keep the dialog, focused control, and close action visible and usable.

### Disclosure, tabs, and tooltip

- [ ] Operate Disclosure with Enter and Space. Confirm that its expanded state and controlled content are announced consistently.
- [ ] Operate Tabs with Arrow keys, Home, End, and Tab. Confirm that selection, focus, and the active panel remain synchronized.
- [ ] Reach Tooltip by keyboard focus as well as hover. Confirm that its descriptive text is available without obscuring the focused control or trapping focus.

### Forms and navigation

- [ ] Confirm that every input announces its visible label, current value or checked state, and disabled state where applicable.
- [ ] Change Checkbox, Radio, Select, Switch, TextArea, and TextInput values using only the keyboard.
- [ ] Confirm that NavigationLink has a meaningful name and exposes the current-page state when applicable.
- [ ] Review focus visibility and reading order at desktop and mobile widths. Application overrides must not remove the visible focus indicator.

## Sign-off

A reviewer completes this section only after running the manual pass. Do not infer a pass from CI, Axe, screenshots, or browser automation.

```text
Reviewer:
Date:
Package and commit:
Environment:
Adapters and scenarios:
Failures and linked issues:
Release decision:
```
