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

    window.filterMyBookings = window.filterMyBookings || function() {
        if (typeof window.filterMyBookingsReal === 'function') {
            return window.filterMyBookingsReal();
        }
    };

    window.renderMyBookings = window.renderMyBookings || function() {
        if (typeof window.renderMyBookingsReal === 'function') {
            return window.renderMyBookingsReal();
        }
    };

    window.loadExportTabPreview = window.loadExportTabPreview || function() {
        if (typeof window.loadExportTabPreviewReal === 'function') {
            return window.loadExportTabPreviewReal();
        }
    };

    let isEarlyExportInProgress = false;
    window.executeTimetableExportFromTab = async function(optionalFormat) {
        if (typeof window.executeTimetableExportFromTabReal === 'function') {
            return window.executeTimetableExportFromTabReal(optionalFormat);
        }
        if (isEarlyExportInProgress) {
            console.warn('Early timetable export already in progress. Ignoring duplicate trigger.');
            return;
        }
        isEarlyExportInProgress = true;
        setTimeout(function() { isEarlyExportInProgress = false; }, 2000);

        const formatSelect = document.getElementById('export-tab-format-select') || document.getElementById('timetable-export-format');
        const format = (optionalFormat || (formatSelect ? formatSelect.value : 'ics')).toLowerCase().trim() || 'ics';
        const venueSelect = document.getElementById('export-tab-venue-select');
        const venueId = (venueSelect ? venueSelect.value : '').trim();

        const base = (window.API_BASE_URL || 'http://localhost:5298/api').replace(/\/$/, '');
        let url = `${base}/Timetable/export?format=${encodeURIComponent(format)}`;
        if (venueId) {
            url += `&venueId=${encodeURIComponent(venueId)}`;
        }

        const a = document.createElement('a');
        a.style.display = 'none';
        a.href = url;
        a.download = `timetable.${format}`;
        document.body.appendChild(a);
        a.click();
        setTimeout(function() {
            if (a.parentNode) a.parentNode.removeChild(a);
        }, 1000);
    };
    window.downloadTimetableSelectedExport = window.executeTimetableExportFromTab;
    window.downloadTimetableExport = window.executeTimetableExportFromTab;
    window.downloadTimetableIcs = function() { return window.executeTimetableExportFromTab('ics'); };
})();
