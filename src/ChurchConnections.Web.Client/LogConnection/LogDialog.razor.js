// The Log dialog's script. It does the three things Blazor cannot do from the server: cancel a link's navigation before the
// router sees it, open the platform's modal dialog, and hear that the dialog closed by itself.

const attached = new WeakMap();

// A click on a link to /log, on a wide window, opens the dialog instead of navigating. The listener is on the capture phase of
// the document so it runs before Blazor's own link handling, and it leaves alone anything the person meant otherwise: a new
// tab, a download, a link to another site.
export function attach(dialog, dotNetReference, minimumWidth) {
    const onClick = (event) => {
        if (event.defaultPrevented || event.button !== 0 || event.metaKey || event.ctrlKey || event.shiftKey || event.altKey) {
            return;
        }

        const link = event.target instanceof Element ? event.target.closest('a[href]') : null;
        if (!link || (link.target && link.target !== '_self') || link.hasAttribute('download')) {
            return;
        }

        const url = new URL(link.href, location.href);
        if (url.origin !== location.origin || !isLog(url.pathname) || isLog(location.pathname) || window.innerWidth < minimumWidth) {
            return;
        }

        event.preventDefault();
        event.stopImmediatePropagation();
        dotNetReference.invokeMethodAsync('OpenAsync', url.pathname + url.search);
    };

    // Selecting the dimmed page, which is the dialog's own backdrop, closes it.
    const onBackdrop = (event) => {
        if (event.target === dialog) {
            dialog.close();
        }
    };

    // Fires for the Close button, the Escape key and the backdrop alike.
    const onClose = () => dotNetReference.invokeMethodAsync('ClosedAsync');

    document.addEventListener('click', onClick, true);
    dialog.addEventListener('click', onBackdrop);
    dialog.addEventListener('close', onClose);
    attached.set(dialog, { onClick, onBackdrop, onClose });
}

export function detach(dialog) {
    const handlers = attached.get(dialog);
    if (!handlers) {
        return;
    }

    document.removeEventListener('click', handlers.onClick, true);
    dialog.removeEventListener('click', handlers.onBackdrop);
    dialog.removeEventListener('close', handlers.onClose);
    attached.delete(dialog);
}

export function show(dialog) {
    if (!dialog.open) {
        dialog.showModal();
    }
}

export function close(dialog) {
    if (dialog.open) {
        dialog.close();
    }
}

function isLog(pathname) {
    return pathname.replace(/\/+$/, '').toLowerCase() === '/log';
}
