// Scrolls a group into view after a figure at the top has opened it, and keeps the page where it is when the user prefers less motion.
export function scrollToGroup(id) {
    const element = document.getElementById(id);
    if (!element) {
        return;
    }

    const reduce = window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    element.scrollIntoView({ behavior: reduce ? 'auto' : 'smooth', block: 'start' });
    const summary = element.querySelector('summary');
    if (summary) {
        summary.focus({ preventScroll: true });
    }
}
