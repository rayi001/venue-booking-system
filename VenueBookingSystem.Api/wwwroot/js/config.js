(() => {
    const apiBaseMeta = document.querySelector('meta[name="api-base-url"]');
    const configuredBase = apiBaseMeta?.content?.trim();

    if (window.location.hostname === 'localhost' || window.location.hostname === '127.0.0.1') {
        window.API_BASE_URL = 'https://localhost:7297/api';
        return;
    }

    if (configuredBase) {
        window.API_BASE_URL = configuredBase.startsWith('http')
            ? configuredBase.replace(/\/$/, '')
            : `${window.location.origin}${configuredBase}`.replace(/\/$/, '');
        return;
    }

    window.API_BASE_URL = `${window.location.origin}/api`.replace(/\/$/, '');
})();
