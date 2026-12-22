// Keeps the agenda's current line in view inside the agenda's own scroll, without moving the page.
export function keepInView(element) {
    if (element && element.scrollIntoView) {
        element.scrollIntoView({ block: 'nearest' });
    }
}
