(() => {
    const configuredBase = (window.__VBS_API_BASE_URL__ || window.API_BASE_URL || '').trim();
    window.API_BASE_URL = configuredBase
        ? configuredBase.replace(/\/$/, '')
        : '/api';
})();
