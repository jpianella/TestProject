export function buildUrl(path) {
    return '#/' + path.split('/').map(encodeURIComponent).join('/');
}

export function getPathFromUrl() {
    const hash = location.hash.replace(/^#\/?/, '');
    return decodeURIComponent(hash);
}

export function goToRoot() {
    location.hash = '#/';
}

export function onRouteChange(handler) {
    window.addEventListener('hashchange', handler);
}
