(() => {
    const apiBaseMeta = document.querySelector('meta[name="api-base-url"]');
    const configuredBase = apiBaseMeta?.content?.trim();

    if (window.location.hostname === 'localhost' || window.location.hostname === '127.0.0.1') {
        window.API_BASE_URL = 'https://localhost:7297/api';
        return;
    }

    window.API_BASE_URL = configuredBase || `${window.location.origin}/api`.replace(/\/$/, '');
})();
