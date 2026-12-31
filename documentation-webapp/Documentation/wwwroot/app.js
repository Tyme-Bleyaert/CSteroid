(() => {
    'use strict';

    const THEME_STORAGE_KEY = 'csteroid-theme';
    const THEME_ORDER = ['system', 'light', 'dark'];
    const THEME_LABELS = {
        system: 'System',
        light: 'Light',
        dark: 'Dark'
    };

    const readStoredTheme = () => {
        try {
            const stored = window.localStorage.getItem(THEME_STORAGE_KEY);
            if (stored === 'light' || stored === 'dark') {
                return stored;
            }
        } catch {
            // Ignore storage errors in restricted browsing contexts.
        }

        return 'system';
    };

    const saveTheme = (mode) => {
        try {
            if (mode === 'system') {
                window.localStorage.removeItem(THEME_STORAGE_KEY);
            } else {
                window.localStorage.setItem(THEME_STORAGE_KEY, mode);
            }
        } catch {
            // Ignore storage errors in restricted browsing contexts.
        }
    };

    const applyTheme = (mode) => {
        const root = document.documentElement;
        if (mode === 'light' || mode === 'dark') {
            root.dataset.theme = mode;
        } else {
            delete root.dataset.theme;
        }

        const colorSchemeMeta = document.querySelector('meta[name="color-scheme"]');
        if (colorSchemeMeta) {
            colorSchemeMeta.setAttribute('content', mode === 'system' ? 'light dark' : mode);
        }
    };

    const nextTheme = (mode) => {
        const index = THEME_ORDER.indexOf(mode);
        return THEME_ORDER[(index + 1) % THEME_ORDER.length];
    };

    const syncThemeButtons = (mode) => {
        const labelText = THEME_LABELS[mode] ?? THEME_LABELS.system;
        const upcomingLabel = THEME_LABELS[nextTheme(mode)];

        document.querySelectorAll('[data-theme-toggle]').forEach((button) => {
            button.dataset.themeMode = mode;
            button.setAttribute('aria-label', `Theme: ${labelText}. Switch to ${upcomingLabel} theme`);
            button.setAttribute('title', `Theme: ${labelText} (switch to ${upcomingLabel})`);

            const label = button.querySelector('[data-theme-label]');
            if (label) {
                label.textContent = labelText;
            }

            button.querySelectorAll('[data-theme-icon]').forEach((icon) => {
                icon.hidden = icon.dataset.themeIcon !== mode;
            });
        });
    };

    const initializeThemeToggle = () => {
        const currentMode = readStoredTheme();
        applyTheme(currentMode);

        document.querySelectorAll('[data-theme-toggle]:not([data-theme-initialized])').forEach((button) => {
            button.dataset.themeInitialized = 'true';
            button.hidden = false;
            button.addEventListener('click', () => {
                const updated = nextTheme(readStoredTheme());
                saveTheme(updated);
                applyTheme(updated);
                syncThemeButtons(updated);
            });
        });

        syncThemeButtons(currentMode);
    };

    const legacyCopy = (text) => {
        const textarea = document.createElement('textarea');
        textarea.value = text;
        textarea.setAttribute('readonly', '');
        textarea.style.position = 'fixed';
        textarea.style.opacity = '0';
        document.body.appendChild(textarea);
        textarea.select();

        let copied = false;
        try {
            copied = document.execCommand('copy');
        } catch {
            copied = false;
        } finally {
            textarea.remove();
        }

        return copied;
    };

    const copyText = async (text) => {
        if (navigator.clipboard && window.isSecureContext) {
            try {
                await navigator.clipboard.writeText(text);
                return true;
            } catch {
                // Permission policies can reject the modern API. Try the local fallback.
            }
        }

        return legacyCopy(text);
    };

    const initializeCodeCopy = () => {
        document.querySelectorAll('[data-code-copy]:not([data-copy-initialized])').forEach((button) => {
            const code = button.closest('.code-block')?.querySelector('pre code');
            if (!code) {
                return;
            }

            button.dataset.copyInitialized = 'true';
            button.hidden = false;
            button.addEventListener('click', async () => {
                const label = button.querySelector('[data-copy-label]');
                const originalLabel = label?.textContent ?? 'Copy';
                button.disabled = true;

                const copied = await copyText(code.textContent ?? '');
                if (label) {
                    label.textContent = copied ? 'Copied' : 'Copy failed';
                }

                window.setTimeout(() => {
                    if (label) {
                        label.textContent = originalLabel;
                    }
                    button.disabled = false;
                }, 1800);
            });
        });
    };

    const initializePage = () => {
        initializeThemeToggle();
        initializeCodeCopy();
    };

    if (window.Blazor) {
        window.Blazor.addEventListener('enhancedload', initializePage);
    }

    initializePage();
})();
