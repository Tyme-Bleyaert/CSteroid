(() => {
    'use strict';

    try {
        const stored = window.localStorage.getItem('csteroid-theme');
        if (stored === 'light' || stored === 'dark') {
            document.documentElement.dataset.theme = stored;
            const meta = document.querySelector('meta[name="color-scheme"]');
            if (meta) {
                meta.setAttribute('content', stored);
            }
        }
    } catch {
        // Ignore storage errors in restricted browsing contexts.
    }
})();
