(() => {
    'use strict';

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

    if (window.Blazor) {
        window.Blazor.addEventListener('enhancedload', initializeCodeCopy);
    }

    initializeCodeCopy();
})();
