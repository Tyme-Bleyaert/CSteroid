const listeners = new WeakMap();
const navigationKeys = new Set(["ArrowLeft", "ArrowRight", "Home", "End"]);

export function attach(tabList) {
    if (listeners.has(tabList)) {
        return;
    }

    const listener = event => {
        if (navigationKeys.has(event.key)) {
            event.preventDefault();
        }
    };
    tabList.addEventListener("keydown", listener);
    listeners.set(tabList, listener);
}

export function detach(tabList) {
    const listener = listeners.get(tabList);
    if (!listener) {
        return;
    }

    tabList.removeEventListener("keydown", listener);
    listeners.delete(tabList);
}
