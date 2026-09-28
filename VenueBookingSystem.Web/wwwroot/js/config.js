(() => {
    const apiBaseMeta = document.querySelector('meta[name="api-base-url"]');
    const configuredBase = apiBaseMeta?.content?.trim();
    if (configuredBase && !configuredBase.includes('7297')) {
        window.API_BASE_URL = configuredBase.replace(/\/$/, '');
    } else {
        window.API_BASE_URL = 'http://localhost:5298/api';
    }
})();

