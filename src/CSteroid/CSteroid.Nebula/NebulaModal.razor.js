const stack = [];
const states = new WeakMap();
let previousOverflow = "";

function focusableElements(dialog) {
    return [...dialog.querySelectorAll(
        "a[href], button:not([disabled]), input:not([disabled]), select:not([disabled]), textarea:not([disabled]), [tabindex]:not([tabindex='-1'])"
    )].filter(element => element.getClientRects().length > 0 && element.getAttribute("aria-hidden") !== "true");
}

function focusDialog(dialog, useAutofocus = false) {
    const target = useAutofocus
        ? focusableElements(dialog).find(element => element.hasAttribute("autofocus")) ?? dialog
        : dialog;
    target.focus();
}

function topState() {
    return stack[stack.length - 1];
}

function onKeyDown(event) {
    if (event.key !== "Tab" || stack.length === 0) {
        return;
    }

    const state = topState();
    const focusable = focusableElements(state.dialog);
    if (focusable.length === 0) {
        event.preventDefault();
        state.dialog.focus();
        return;
    }

    const active = document.activeElement;
    const first = focusable[0];
    const last = focusable[focusable.length - 1];
    if (event.shiftKey && (active === first || !state.dialog.contains(active))) {
        event.preventDefault();
        last.focus();
    } else if (!event.shiftKey && (active === last || !state.dialog.contains(active))) {
        event.preventDefault();
        first.focus();
    }
}

function onFocusIn(event) {
    const state = topState();
    if (state && !state.dialog.contains(event.target)) {
        focusDialog(state.dialog);
    }
}

export function attach(dialog) {
    if (states.has(dialog)) {
        return;
    }

    const state = { dialog, opener: document.activeElement };
    states.set(dialog, state);
    if (stack.length === 0) {
        previousOverflow = document.body.style.overflow;
        document.addEventListener("keydown", onKeyDown, true);
        document.addEventListener("focusin", onFocusIn, true);
    }

    stack.push(state);
    document.body.style.overflow = "hidden";
    focusDialog(dialog, true);
}

export function detach(dialog) {
    const state = states.get(dialog);
    if (!state) {
        return;
    }

    const index = stack.indexOf(state);
    const wasTop = index === stack.length - 1;
    stack.splice(index, 1);
    states.delete(dialog);

    if (stack.length === 0) {
        document.removeEventListener("keydown", onKeyDown, true);
        document.removeEventListener("focusin", onFocusIn, true);
        document.body.style.overflow = previousOverflow;
    }

    if (wasTop) {
        if (state.opener?.isConnected) {
            state.opener.focus();
        } else if (stack.length > 0) {
            focusDialog(topState().dialog);
        }
    }
}
