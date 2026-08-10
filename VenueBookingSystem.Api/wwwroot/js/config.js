(() => {
    const apiBaseMeta = document.querySelector('meta[name="api-base-url"]');
    const configuredBase = apiBaseMeta?.content?.trim();

    if (configuredBase && configuredBase !== 'https://localhost:7297/api') {
        window.API_BASE_URL = configuredBase.startsWith('http')
            ? configuredBase.replace(/\/$/, '')
            : `${window.location.origin}${configuredBase}`.replace(/\/$/, '');
        return;
    }

    if (window.location.protocol.startsWith('http')) {
        window.API_BASE_URL = `${window.location.origin}/api`.replace(/\/$/, '');
    } else {
        window.API_BASE_URL = 'http://localhost:5000/api';
    }
})();
