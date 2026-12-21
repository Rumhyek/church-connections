// PROTOTYPE: left and right arrow keys cycle the navigation variant.
window.prototypeSwitcher = {
    ref: null,
    bound: false,
    register(dotnetRef) {
        this.ref = dotnetRef;
        if (!this.bound) {
            document.addEventListener('keydown', this.onKey);
            this.bound = true;
        }
    },
    unregister() {
        this.ref = null;
    },
    onKey(e) {
        const self = window.prototypeSwitcher;
        if (!self.ref) return;
        if (e.key !== 'ArrowLeft' && e.key !== 'ArrowRight') return;
        if (e.altKey || e.ctrlKey || e.metaKey || e.shiftKey) return;
        const el = document.activeElement;
        if (el && (el.isContentEditable || ['INPUT', 'TEXTAREA', 'SELECT'].includes(el.tagName))) return;
        e.preventDefault();
        self.ref.invokeMethodAsync('Cycle', e.key === 'ArrowLeft' ? -1 : 1);
    }
};
