(() => {
    const apiBaseMeta = document.querySelector('meta[name="api-base-url"]');
    const configuredBase = apiBaseMeta?.content?.trim();

    if (configuredBase) {
        window.API_BASE_URL = configuredBase.replace(/\/$/, '');
        return;
    }

    const isLocal = window.location.protocol === 'file:'
        || window.location.hostname === 'localhost'
        || window.location.hostname === '127.0.0.1';

    window.API_BASE_URL = (isLocal
        ? 'https://localhost:7297/api'
        : `${window.location.origin}/api`).replace(/\/$/, '');
})();
