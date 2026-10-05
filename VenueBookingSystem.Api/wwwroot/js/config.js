(() => {
    const apiBaseMeta = document.querySelector('meta[name="api-base-url"]');
    const configuredBase = apiBaseMeta?.content?.trim();
    if (configuredBase && !configuredBase.includes('7297')) {
        window.API_BASE_URL = configuredBase.replace(/\/$/, '');
    } else {
        window.API_BASE_URL = 'http://localhost:5298/api';
    }

    // Safety Early Window Function Guards to prevent ReferenceErrors if HTML buttons are clicked before app.js completes load
    window.switchTab = window.switchTab || function(tabId) {
        if (typeof window.switchTabReal === 'function') {
            return window.switchTabReal(tabId);
        }
        window.pendingTab = tabId;
    };

    window.openModal = window.openModal || function(modalId) {
        if (typeof window.openModalReal === 'function') {
            return window.openModalReal(modalId);
        }
    };

    window.closeModal = window.closeModal || function(modalId) {
        if (typeof window.closeModalReal === 'function') {
            return window.closeModalReal(modalId);
        }
    };

    window.fillCredentials = window.fillCredentials || function(email, password) {
        if (typeof window.fillCredentialsReal === 'function') {
            return window.fillCredentialsReal(email, password);
        }
    };

    window.triggerSsoLogin = window.triggerSsoLogin || function(provider) {
        if (typeof window.triggerSsoLoginReal === 'function') {
            return window.triggerSsoLoginReal(provider);
        }
    };

    window.adminImportTimetableDocument = window.adminImportTimetableDocument || function() {
        if (typeof window.adminImportTimetableDocumentReal === 'function') {
            return window.adminImportTimetableDocumentReal();
        }
    };

    window.adminUploadTimetableDocument = window.adminUploadTimetableDocument || function() {
        if (typeof window.adminUploadTimetableDocumentReal === 'function') {
            return window.adminUploadTimetableDocumentReal();
        }
    };

    window.adminImportOriginalTimetable = window.adminImportOriginalTimetable || function() {
        if (typeof window.adminImportOriginalTimetableReal === 'function') {
            return window.adminImportOriginalTimetableReal();
        }
    };

    window.populateAdminLecturersDropdown = window.populateAdminLecturersDropdown || function() {
        if (typeof window.populateAdminLecturersDropdownReal === 'function') {
            return window.populateAdminLecturersDropdownReal();
        }
    };
})();
