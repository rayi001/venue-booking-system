(() => {
    const apiBaseMeta = document.querySelector('meta[name="api-base-url"]');
    const configuredBase = apiBaseMeta?.content?.trim();

    if (configuredBase && configuredBase !== 'https://localhost:7297/api') {
        window.API_BASE_URL = configuredBase.startsWith('http')
            ? configuredBase.replace(/\/$/, '')
            : `${window.location.origin}${configuredBase}`.replace(/\/$/, '');
        return;
    }

    if (window.location.hostname === 'localhost' || window.location.hostname === '127.0.0.1') {
        window.API_BASE_URL = `${window.location.protocol}//${window.location.hostname}:5298/api`;
    } else {
        window.API_BASE_URL = `${window.location.origin}/api`.replace(/\/$/, '');
    }
})();
