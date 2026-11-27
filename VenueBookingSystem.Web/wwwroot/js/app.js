    function escapeHtml(str) {
        if (str === null || str === undefined) return '';
        return String(str)
            .replace(/&/g, '&amp;')
            .replace(/</g, '&lt;')
            .replace(/>/g, '&gt;')
            .replace(/"/g, '&quot;')
            .replace(/'/g, '&#039;');
    }

//var API_BASE = (window.API_BASE_URL || new URL('/api', window.location.origin).toString()).replace(/\/$/, '');
var API_BASE = (window.API_BASE_URL || '').toString().replace(/\/$/, '');
    function resolveMediaUrl(url) {
        if (!url) return url;
        if (/^https?:\/\//i.test(url) || url.startsWith('data:') || url.startsWith('blob:')) return url;

        const apiRoot = API_BASE.replace(/\/api\/?$/, '');
        return `${apiRoot}${url.startsWith('/') ? url : `/${url}`}`;
    }

    // Safe JSON Response Parser Helper
    async function parseJsonResponse(res) {
        if (res.status === 401 && state.token) {
            handleAutoLogout('Your 10-minute server authentication token has expired.');
        }
        const text = await res.text();
        try {
            return JSON.parse(text);
        } catch (e) {
            return { message: text || `Server HTTP Error (${res.status})` };
        }
    }

    // Safe localStorage JSON Parser Helper
    function getStoredUser() {
        try {
            const item = localStorage.getItem('user');
            if (!item || item === 'undefined' || item === 'null') return null;
            return JSON.parse(item);
        } catch (e) {
            return null;
        }
    }

    // Local Date & Time Format Helpers
    function toLocalInputValue(d) {
        if (!d) return '';
        const date = typeof d === 'string' ? new Date(d) : d;
        if (isNaN(date.getTime())) return '';
        const pad = n => String(n).padStart(2, '0');
        return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}T${pad(date.getHours())}:${pad(date.getMinutes())}`;
    }

    // Enforce Min Date Limits (Disables previous / past dates in date pickers)
    function enforceMinDateLimits() {
        const now = new Date();
        const minDateTimeStr = toLocalInputValue(now);
        const minDateOnlyStr = `${now.getFullYear()}-${String(now.getMonth() + 1).padStart(2, '0')}-${String(now.getDate()).padStart(2, '0')}`;

        document.querySelectorAll('input[type="datetime-local"]').forEach(input => {
            input.setAttribute('min', minDateTimeStr);
        });

        document.querySelectorAll('input[type="date"]').forEach(input => {
            input.setAttribute('min', minDateOnlyStr);
        });
    }

    function onBookingStartDateChange(startInput, endInputId) {
        enforceMinDateLimits();
        if (!startInput || !startInput.value) return;

        const now = new Date();
        const selectedStart = new Date(startInput.value);

        // If selected start date/time is in the past (allowing 1 min grace window)
        if (selectedStart.getTime() < now.getTime() - 60000) {
            showToast('Cannot select a past date or time for room reservations.', 'warning');
            startInput.value = toLocalInputValue(now);
        }

        const targetStart = new Date(startInput.value);
        const endInput = document.getElementById(endInputId)
            || document.getElementById('booking-end-time')
            || document.getElementById('booking-end');

        if (endInput) {
            endInput.min = startInput.value;

            if (!endInput.value || new Date(endInput.value).getTime() <= targetStart.getTime()) {
                endInput.value = toLocalInputValue(new Date(targetStart.getTime() + 60 * 60 * 1000));
            }
        }
    }

    function onBookingEndDateChange(endInput, startInputId) {
        enforceMinDateLimits();
        if (!endInput || !endInput.value) return;

        const startInput = document.getElementById(startInputId)
            || document.getElementById('booking-start-time')
            || document.getElementById('booking-start');

        if (startInput && startInput.value) {
            const startDt = new Date(startInput.value);
            const endDt = new Date(endInput.value);

            if (endDt.getTime() <= startDt.getTime()) {
                showToast('End time must be later than start time.', 'warning');
                endInput.value = toLocalInputValue(new Date(startDt.getTime() + 60 * 60 * 1000));
            }
        }
    }

    function formatDateTime(d) {
        if (!d) return '';
        const date = typeof d === 'string' ? new Date(d) : d;
        if (isNaN(date.getTime())) return String(d);
        return date.toLocaleString(undefined, {
            year: 'numeric',
            month: 'short',
            day: 'numeric',
            hour: 'numeric',
            minute: '2-digit',
            hour12: true
        });
    }

    function formatLocationClean(loc, venueCode, venueName) {
        if (!loc) {
            if (venueCode) return `Classroom ${venueCode}`;
            return venueName || 'Classroom';
        }
        let clean = loc.split(',')[0].replace(/\s*-\s*(Main Campus|Room Complex|Building.*)$/i, '').trim();
        if (!clean.toLowerCase().startsWith('classroom')) {
            const codeMatch = clean.replace(/^(room|venue|classroom)\s*/i, '').trim();
            clean = `Classroom ${codeMatch || venueCode || ''}`.trim();
        }
        return clean;
    }

    // Application State (using var to prevent temporal dead zone initialization errors)
    var state = {
        token: localStorage.getItem('token') || null,
        user: getStoredUser(),
        venues: [],
        features: [],
        selectedFeatures: new Set(),
        documentTypes: [],
        activeTab: 'venues-tab',
        myBookings: []
    };

    // DOM Ready initialization
    document.addEventListener('DOMContentLoaded', () => {
        enforceMinDateLimits();
        initAuthUI();
        Promise.allSettled([loadFeatures(), loadDocumentTypes(), loadVenues(), loadDailyAvailabilityCache()]);
        setupEventListeners();

        if (document.getElementById('admin-bookings-tbody')) {
            if (state.token && state.user && isCurrentUserAdmin()) {
                loadAllBookingsAdmin();
            } else {
                const tbody = document.getElementById('admin-bookings-tbody');
                if (tbody) {
                    tbody.innerHTML = `
                    <tr>
                        <td colspan="7" style="text-align: center; padding: 2rem;">
                            <div style="color: var(--text-muted); margin-bottom: 0.8rem;">\uD83D\uDD12 Administrator authentication required to view system reservations.</div>
                            <button class="btn-primary" onclick="fillCredentials('admin@university.edu', 'Admin@123'); openModal('login-modal');">\uD83D\uDD11 Log In as Administrator</button>
                        </td>
                    </tr>`;
                }
            }
        }

        // Check for verification redirect parameters or auto-open login modal
        const urlParams = new URLSearchParams(window.location.search);
        const actionParam = urlParams.get('action');
        const verificationParam = urlParams.get('verification');
        const emailParam = urlParams.get('email');

        if (actionParam === 'login' || verificationParam === 'success') {
            openModal('login-modal');
            if (emailParam) {
                fillCredentials(emailParam, '');
            }
            if (verificationParam === 'success') {
                showToast('\uD83C\uDF89 Email verified successfully! Please enter your password to sign in.', 'success', 7000);
            }
        } else if (!state.token || !state.user) {
            fillCredentials('admin@university.edu', 'Admin@123');
            openModal('login-modal');
        }
    });

    function fillCredentials(email, password) {
        const emailEl = document.getElementById('login-email');
        const pwEl = document.getElementById('login-password');
        if (emailEl) emailEl.value = email;
        if (pwEl) pwEl.value = password;
    }
    window.fillCredentials = fillCredentials;
    window.fillCredentialsReal = fillCredentials;

    // Toast Helper
    function showToast(message, type = 'info') {
        const container = document.getElementById('toast-container');
        if (!container) return;
        const toast = document.createElement('div');
        toast.className = `toast toast-${type}`;
        let icon = '\u2139\uFE0F';
        if (type === 'success') icon = '\u2705';
        if (type === 'error') icon = '\u26A0\uFE0F';

        const iconElement = document.createElement('span');
        iconElement.textContent = icon;

        const messageElement = document.createElement('span');
        messageElement.textContent = String(message ?? '');

        toast.append(iconElement, document.createTextNode(' '), messageElement);
        container.appendChild(toast);
        setTimeout(() => {
            toast.style.opacity = '0';
            setTimeout(() => toast.remove(), 300);
        }, 4000);
    }

    // Authorization Headers Helper
    function getAuthHeaders(omitContentType = false) {
        const headers = omitContentType ? {} : { 'Content-Type': 'application/json' };
        if (state.token) {
            headers['Authorization'] = `Bearer ${state.token}`;
        }
        return headers;
    }

    function hasPermission(permission) {
        const permissions = state.user?.permissions || state.user?.Permissions || [];
        if (Array.isArray(permissions) && permissions.some(p => String(p).toLowerCase() === String(permission).toLowerCase())) {
            return true;
        }

        const role = (state.user?.roleName || state.user?.RoleName || state.user?.role || state.user?.Role || '').toString();
        return role === 'Administrator';
    }

    function isCurrentUserAdmin() {
        if (!state.user) return false;
        const role = (state.user.roleName || state.user.RoleName || state.user.role || state.user.Role || '').toString().trim().toLowerCase();
        return role === 'administrator' || role === 'junioradmin' || role === 'admin';
    }

    // Auth UI Updates
    function initAuthUI() {
        const userPill = document.getElementById('user-pill');
        const authBtns = document.getElementById('auth-btns');
        const adminTabBtn = document.getElementById('admin-tab-btn');

        if (state.token && state.user) {
            const fn = state.user.firstName || state.user.FirstName || 'User';
            const ln = state.user.lastName || state.user.LastName || '';
            const role = state.user.roleName || state.user.RoleName || state.user.role || state.user.Role || 'User';
            const avatar = resolveMediaUrl(state.user.profileImageUrl || state.user.ProfileImageUrl) || 'https://images.unsplash.com/photo-1534528741775-53994a69daeb?w=100&q=80';

            const isAdmin = isCurrentUserAdmin();
            const adminPortalBtn = isAdmin ? `<button onclick="switchTab('admin-tab')" class="btn-outline" style="padding: 2px 8px; font-size: 0.75rem; border-color: #6366f1; color: #818cf8; margin-left: 2px;">⚙️ Admin Portal</button>` : '';

            userPill.style.display = 'flex';
            userPill.style.alignItems = 'center';
            userPill.style.gap = '8px';
            userPill.innerHTML = `
            <img src="${avatar}" alt="${fn}" style="width: 28px; height: 28px; border-radius: 50%; object-fit: cover; border: 1px solid var(--accent-primary);">
            <span><strong>${fn} ${ln}</strong> <span class="brand-badge" style="font-size: 0.7rem; padding: 2px 6px;">${role}</span></span>
            ${adminPortalBtn}
            <button onclick="openEditProfileModal()" class="btn-outline" style="padding: 2px 8px; font-size: 0.75rem; margin-left: 4px;">\u270F\uFE0F Edit Profile</button>
            <button onclick="openModal('change-password-modal')" class="btn-outline" style="padding: 2px 8px; font-size: 0.75rem;">\uD83D\uDD11 Change Password</button>
            <button onclick="logout()" class="btn-outline" style="padding: 2px 8px; font-size: 0.75rem;">Logout</button>
        `;
            authBtns.style.display = 'none';

            // Keep main navbar buttons matching lecturer style (Explore Rooms, Export Timetable, Bookings)
            if (adminTabBtn) adminTabBtn.style.display = 'none';

            const actionTh = document.getElementById('my-bookings-action-th');
            if (actionTh) actionTh.style.display = isAdmin ? '' : 'none';

            const searchContainer = document.getElementById('my-bookings-search-container');
            const searchInput = document.getElementById('my-bookings-search-input');
            if (searchContainer) searchContainer.style.display = isAdmin ? 'none' : 'flex';
            else if (searchInput) searchInput.style.display = isAdmin ? 'none' : 'inline-block';

            const remindersBtn = document.getElementById('my-bookings-reminders-btn');
            if (remindersBtn) remindersBtn.style.display = isAdmin ? 'inline-flex' : 'none';

            startSessionTimer();
        } else {
            userPill.style.display = 'none';
            authBtns.style.display = 'flex';
            if (adminTabBtn) adminTabBtn.style.display = 'none';

            const actionTh = document.getElementById('my-bookings-action-th');
            if (actionTh) actionTh.style.display = 'none';

            const searchContainer = document.getElementById('my-bookings-search-container');
            const searchInput = document.getElementById('my-bookings-search-input');
            if (searchContainer) searchContainer.style.display = 'flex';
            else if (searchInput) searchInput.style.display = 'inline-block';

            const remindersBtn = document.getElementById('my-bookings-reminders-btn');
            if (remindersBtn) remindersBtn.style.display = 'none';

            stopSessionTimer();
        }
    }

    // User Profile Management Functions
    async function openEditProfileModal() {
        if (!state.token || !state.user) return;

        try {
            const res = await fetch(`${API_BASE}/user/profile`, { headers: getAuthHeaders() });
            const user = await parseJsonResponse(res);

            document.getElementById('profile-firstname').value = user.firstName || state.user.firstName || '';
            document.getElementById('profile-lastname').value = user.lastName || state.user.lastName || '';
            document.getElementById('profile-email').value = user.email || state.user.email || '';

            const avatarUrl = resolveMediaUrl(user.profileImageUrl || state.user.profileImageUrl) || 'https://images.unsplash.com/photo-1534528741775-53994a69daeb?w=200&q=80';
            document.getElementById('profile-avatar-preview').src = avatarUrl;

            openModal('profile-modal');
        } catch (err) {
            showToast('Failed to fetch profile details.', 'error');
        }
    }

    async function handleAvatarUpload(input) {
        if (!input.files || input.files.length === 0) return;

        const file = input.files[0];
        const formData = new FormData();
        formData.append('file', file);

        try {
            const res = await fetch(`${API_BASE}/user/upload-avatar`, {
                method: 'POST',
                headers: { 'Authorization': `Bearer ${state.token}` },
                body: formData
            });
            const data = await parseJsonResponse(res);
            if (!res.ok) throw new Error(data.message || 'Avatar upload failed.');

            document.getElementById('profile-avatar-preview').src = resolveMediaUrl(data.profileImageUrl);
            showToast('Profile photo uploaded!', 'success');
        } catch (err) {
            showToast(err.message, 'error');
        }
    }

    async function saveUserProfile() {
        const firstName = document.getElementById('profile-firstname').value.trim();
        const lastName = document.getElementById('profile-lastname').value.trim();
        const email = document.getElementById('profile-email').value.trim();
        const profileImageUrl = document.getElementById('profile-avatar-preview').src;

        if (!firstName || !lastName || !email) {
            showToast('First name, last name, and email are required.', 'warning');
            return;
        }

        try {
            const res = await fetch(`${API_BASE}/user/profile`, {
                method: 'PUT',
                headers: getAuthHeaders(),
                body: JSON.stringify({ firstName, lastName, email, profileImageUrl })
            });
            const data = await parseJsonResponse(res);
            if (!res.ok) throw new Error(data.message || 'Profile update failed.');

            // Update state and local storage
            state.user.firstName = data.firstName;
            state.user.lastName = data.lastName;
            state.user.email = data.email;
            state.user.profileImageUrl = data.profileImageUrl;
            localStorage.setItem('user', JSON.stringify(state.user));

            initAuthUI();
            closeModal('profile-modal');
            showToast('Profile updated successfully!', 'success');
        } catch (err) {
            showToast(err.message, 'error');
        }
    }

    function submitLogin() {
        const email = (document.getElementById('login-email')?.value || '').trim();
        const password = (document.getElementById('login-password')?.value || '').trim();
        if (!email || !password) {
            showToast('Please enter your email and password.', 'error');
            return;
        }
        handleLogin(email, password);
    }

    function submitRegister() {
        const firstName = (document.getElementById('reg-firstname')?.value || '').trim();
        const lastName = (document.getElementById('reg-lastname')?.value || '').trim();
        const email = (document.getElementById('reg-email')?.value || '').trim();
        const password = (document.getElementById('reg-password')?.value || '').trim();
        const role = (document.getElementById('reg-role')?.value || 'Lecturer').trim();

        if (!firstName || !lastName || !email || !password) {
            showToast('Please fill out all required fields.', 'error');
            return;
        }
        handleRegister(firstName, lastName, email, password, role);
    }

    // API: Login
    async function handleLogin(email, password) {
        try {
            const res = await fetch(`${API_BASE}/Auth/login`, {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ email, password })
            });
            const data = await parseJsonResponse(res);
            if (!res.ok) {
                if (data && (data.isEmailVerified === false || (data.message && data.message.includes('verify your email')))) {
                    showVerificationActionDialog(email, data.verificationUrl);
                }
                throw new Error(data.message || 'Login failed.');
            }

            state.token = data.accessToken || data.token;
            state.user = data.user || {
                id: data.userId,
                email: data.email,
                firstName: data.firstName,
                lastName: data.lastName,
                roleName: data.role
            };

            localStorage.setItem('token', state.token);
            localStorage.setItem('user', JSON.stringify(state.user));
            localStorage.setItem('ais_session_start', Date.now().toString());

            const fn = state.user.firstName || 'User';
            showToast(`Welcome back, ${fn}! (10-minute session started)`, 'success');
            closeModal('login-modal');
            initAuthUI();

            if (state.activeTab === 'my-bookings-tab') loadMyBookings();
            if (state.activeTab === 'admin-tab') { if (isCurrentUserAdmin()) loadAdminDashboard(); else switchTab('venues-tab'); }
        } catch (err) {
            showToast(err.message, 'error');
        }
    }

    async function triggerSsoLogin(provider) {
        const idToken = window.prompt(`Paste the ${provider} ID token returned by the provider:`);
        if (!idToken) return;

        try {
            const res = await fetch(`${API_BASE}/Auth/sso-login`, {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ provider, idToken })
            });
            const data = await parseJsonResponse(res);
            if (!res.ok) throw new Error(data.message || 'SSO login failed.');

            state.token = data.accessToken || data.token;
            state.user = data.user;
            localStorage.setItem('token', state.token);
            localStorage.setItem('user', JSON.stringify(state.user));
            localStorage.setItem('ais_session_start', Date.now().toString());
            closeModal('login-modal');
            initAuthUI();
            showToast(`Welcome back, ${state.user.firstName || 'User'}!`, 'success');

            if (state.activeTab === 'my-bookings-tab') loadMyBookings();
            if (state.activeTab === 'admin-tab') { if (isCurrentUserAdmin()) loadAdminDashboard(); else switchTab('venues-tab'); }
        } catch (err) {
            showToast(err.message, 'error');
        }
    }
    window.triggerSsoLogin = triggerSsoLogin;

    let currentPendingVerificationEmail = '';
    let currentPendingVerificationUrl = '';

    // Show dedicated Verification Modal on Register
    function showVerificationModal(email, verificationUrl, emailPreviewUrl) {
        currentPendingVerificationEmail = email;
        currentPendingVerificationUrl = verificationUrl || '';
        const emailEl = document.getElementById('verify-modal-email');
        if (emailEl) emailEl.textContent = email;

        const linkBtn = document.getElementById('verify-modal-link-btn');
        if (linkBtn) {
            if (verificationUrl) {
                linkBtn.href = verificationUrl;
            } else {
                linkBtn.href = `${API_BASE}/emailverification/verify`;
            }
        }

        const previewBtn = document.getElementById('verify-modal-preview-btn');
        if (previewBtn) {
            if (emailPreviewUrl) {
                previewBtn.href = emailPreviewUrl;
            } else {
                previewBtn.href = '/sent-emails/latest-verification.html';
            }
        }

        openModal('verify-email-modal');
    }
    window.showVerificationModal = showVerificationModal;

    function quickVerifyAccount(email, verificationUrl) {
        if (!verificationUrl) {
            showToast('Open the verification email and use its verification link.', 'warning');
            return;
        }

        window.location.assign(verificationUrl);
    }
    window.quickVerifyAccount = quickVerifyAccount;

    function quickVerifyFromModal() {
        quickVerifyAccount(currentPendingVerificationEmail, currentPendingVerificationUrl);
    }
    window.quickVerifyFromModal = quickVerifyFromModal;

    async function resendVerificationFromModal() {
        if (!currentPendingVerificationEmail) {
            showToast('No pending email address specified.', 'warning');
            return;
        }
        try {
            showToast('Resending verification email...', 'info');
            const res = await fetch(`${API_BASE}/emailverification/resend`, {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ email: currentPendingVerificationEmail })
            });
            const data = await parseJsonResponse(res);
            if (res.ok) {
                showToast(data.message || 'Verification email resent successfully.', 'success');
            } else {
                showToast(data.message || 'Failed to resend verification email.', 'error');
            }
        } catch (err) {
            showToast(err.message || 'Failed to resend verification email.', 'error');
        }
    }
    window.resendVerificationFromModal = resendVerificationFromModal;

    function showVerificationActionDialog(email, verificationUrl) {
        currentPendingVerificationEmail = email;
        currentPendingVerificationUrl = verificationUrl || '';
        let verifyContainer = document.getElementById('login-verification-prompt');
        if (!verifyContainer) {
            const loginForm = document.getElementById('login-modal')?.querySelector('form');
            if (loginForm) {
                verifyContainer = document.createElement('div');
                verifyContainer.id = 'login-verification-prompt';
                verifyContainer.style.margin = '1rem 0';
                verifyContainer.style.padding = '14px';
                verifyContainer.style.borderRadius = '8px';
                verifyContainer.style.background = '#fef2f2';
                verifyContainer.style.border = '1px solid #f87171';
                loginForm.prepend(verifyContainer);
            }
        }
        if (verifyContainer) {
            verifyContainer.style.background = '#fef2f2';
            verifyContainer.style.border = '1px solid #f87171';
            verifyContainer.innerHTML = `
                <div style="font-size: 0.92rem; color: #991b1b; margin-bottom: 8px;">
                    <strong>\u26A0\uFE0F Please verify your email before signing in</strong><br>
                    <span>Account: <b>${escapeHtml(email)}</b></span>
                </div>
                <div style="display: flex; gap: 8px; flex-wrap: wrap; align-items: center;">
                    <button type="button" class="btn-primary" style="padding: 7px 14px; font-size: 0.85rem; background: #16a34a; font-weight: 700; border: none; cursor: pointer; border-radius: 4px;" onclick="quickVerifyAccount('${escapeHtml(email)}', decodeURIComponent('${encodeURIComponent(verificationUrl || '')}'))">
                        \u26A1\uFE0F 1-Click Instant Verify
                    </button>
                    ${verificationUrl ? `
                    <a href="${verificationUrl}" target="_blank" class="btn-outline" style="padding: 7px 14px; font-size: 0.85rem; text-decoration: none; display: inline-block;">
                        \uD83D\uDD17 Open Verification Link
                    </a>` : ''}
                    <a href="/sent-emails/latest-verification.html" target="_blank" class="btn-outline" style="padding: 7px 14px; font-size: 0.85rem; text-decoration: none; display: inline-block; color: #475569;">
                        \uD83D\uDCE8 View Email
                    </a>
                </div>
            `;
        }
    }
    window.showVerificationActionDialog = showVerificationActionDialog;

    // API: Register
    async function handleRegister(firstName, lastName, email, password, role = 'Lecturer') {
        try {
            const res = await fetch(`${API_BASE}/Auth/register`, {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ firstName, lastName, email, password, role })
            });
            const data = await parseJsonResponse(res);
            if (!res.ok) throw new Error(data.message || 'Registration failed.');

            closeModal('register-modal');

            if (data.isEmailVerified) {
                openModal('login-modal');
                fillCredentials(email, '');
                showToast(
                    data.message || 'Registration successful! Your account is active and verified. Please sign in.',
                    'success',
                    7000
                );
            } else {
                showToast(
                    'Registration successful! Please verify your email to activate your account.',
                    'info',
                    8000
                );
                showVerificationModal(email, data.verificationUrl, data.emailPreviewUrl);
            }
        } catch (err) {
            showToast(err.message, 'error');
        }
    }

    // API: Request Password Reset Token (Forgot Password)
    async function submitForgotPassword() {
        const email = (document.getElementById('forgot-email')?.value || '').trim();
        if (!email) {
            showToast('Please enter your registered email address.', 'warning');
            return;
        }

        try {
            showToast('Requesting password reset token...', 'info');
            const res = await fetch(`${API_BASE}/password-reset/request`, {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ email: email })
            });

            const data = await parseJsonResponse(res);
            if (!res.ok) throw new Error(data.message || 'Failed to generate password reset token.');

            showToast(data.message || 'Reset token generated successfully.', 'success');
            const step2 = document.getElementById('forgot-step-2');
            const tokenInput = document.getElementById('reset-token');

            if (step2) step2.style.display = 'block';
            if (tokenInput && data.token) tokenInput.value = data.token;
        } catch (err) {
            showToast(err.message, 'error');
        }
    }

    // API: Reset Password
    async function submitResetPassword() {
        const token = (document.getElementById('reset-token')?.value || '').trim();
        const newPassword = (document.getElementById('reset-new-password')?.value || '').trim();
        const confirmPassword = (document.getElementById('reset-confirm-password')?.value || '').trim();

        if (!token || !newPassword) {
            showToast('Reset token and new password are required.', 'warning');
            return;
        }

        if (newPassword !== confirmPassword) {
            showToast('New password and confirm password do not match.', 'error');
            return;
        }

        try {
            const res = await fetch(`${API_BASE}/password-reset/reset`, {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ token: token, newPassword: newPassword })
            });

            const data = await parseJsonResponse(res);
            if (!res.ok) throw new Error(data.message || 'Password reset failed.');

            showToast(data.message || 'Password reset successfully! Please log in.', 'success');
            closeModal('forgot-password-modal');
            fillCredentials(document.getElementById('forgot-email')?.value || '', newPassword);
            openModal('login-modal');
        } catch (err) {
            showToast(err.message, 'error');
        }
    }

    // API: Change Password (Logged-In User)
    async function submitChangePassword() {
        const currentPassword = (document.getElementById('change-current-pw')?.value || '').trim();
        const newPassword = (document.getElementById('change-new-pw')?.value || '').trim();
        const confirmPassword = (document.getElementById('change-confirm-pw')?.value || '').trim();

        if (!currentPassword || !newPassword) {
            showToast('Current password and new password are required.', 'warning');
            return;
        }

        if (newPassword !== confirmPassword) {
            showToast('New password and confirm password do not match.', 'error');
            return;
        }

        try {
            const res = await fetch(`${API_BASE}/Auth/change-password`, {
                method: 'POST',
                headers: getAuthHeaders(),
                body: JSON.stringify({ currentPassword: currentPassword, newPassword: newPassword })
            });

            const data = await parseJsonResponse(res);
            if (!res.ok) throw new Error(data.message || 'Change password failed.');

            showToast(data.message || 'Password updated successfully!', 'success');
            closeModal('change-password-modal');
            const currentPwInput = document.getElementById('change-current-pw');
            const newPwInput = document.getElementById('change-new-pw');
            const confirmPwInput = document.getElementById('change-confirm-pw');
            if (currentPwInput) currentPwInput.value = '';
            if (newPwInput) newPwInput.value = '';
            if (confirmPwInput) confirmPwInput.value = '';
        } catch (err) {
            showToast(err.message, 'error');
        }
    }

    window.submitForgotPassword = submitForgotPassword;
    window.submitResetPassword = submitResetPassword;
    window.submitChangePassword = submitChangePassword;

    var sessionTimerInterval = null;
    var sessionWarned = false;

    function startSessionTimer() {
        stopSessionTimer();
        let sessionStart = parseInt(localStorage.getItem('ais_session_start') || '0', 10);
        if (!sessionStart) {
            sessionStart = Date.now();
            localStorage.setItem('ais_session_start', sessionStart.toString());
        }

        sessionWarned = false;

        sessionTimerInterval = setInterval(() => {
            if (!state.token || !state.user) {
                stopSessionTimer();
                return;
            }

            const elapsedSec = Math.floor((Date.now() - sessionStart) / 1000);
            const remainingSec = Math.max(0, 600 - elapsedSec); // 10 minutes = 600s

            if (remainingSec <= 60 && remainingSec > 0) {
                if (!sessionWarned) {
                    sessionWarned = true;
                    showToast('\u26A0\uFE0F Auto-logout warning: Your 10-minute session will expire in 60 seconds.', 'error');
                }
            }

            if (remainingSec <= 0) {
                stopSessionTimer();
                handleAutoLogout('Your 10-minute login session has expired.');
            }
        }, 1000);
    }

    function stopSessionTimer() {
        if (sessionTimerInterval) {
            clearInterval(sessionTimerInterval);
            sessionTimerInterval = null;
        }
    }

    function handleAutoLogout(reason) {
        stopSessionTimer();
        state.token = null;
        state.user = null;
        localStorage.removeItem('token');
        localStorage.removeItem('user');
        localStorage.removeItem('ais_session_start');
        initAuthUI();
        switchTab('venues-tab');
        openModal('autologout-modal');
        showToast(`\uD83D\uDD12 ${reason}`, 'error');
    }

    function logout() {
        stopSessionTimer();
        state.token = null;
        state.user = null;
        localStorage.removeItem('token');
        localStorage.removeItem('user');
        localStorage.removeItem('ais_session_start');
        initAuthUI();
        showToast('Logged out successfully.', 'info');
        switchTab('venues-tab');
    }

    function switchTab(tabId) {
        if (tabId === 'admin-tab' && !isCurrentUserAdmin()) {
            showToast('Access restricted: System Administrator login required.', 'warning');
            tabId = 'venues-tab';
        }
        state.activeTab = tabId;

        // Hide all tab contents
        document.querySelectorAll('.tab-content').forEach(tab => {
            tab.classList.remove('active');
            tab.style.display = 'none';
        });

        // Deactivate all nav buttons
        document.querySelectorAll('.nav-btn').forEach(btn => {
            btn.classList.remove('active');
        });

        // Show selected tab content
        const targetTab = document.getElementById(tabId);
        if (targetTab) {
            targetTab.classList.add('active');
            targetTab.style.display = 'block';
        }

        // Highlight corresponding nav button
        document.querySelectorAll(`.nav-btn[onclick*="${tabId}"]`).forEach(btn => {
            btn.classList.add('active');
        });

        // Trigger tab-specific data loading
        if (tabId === 'venues-tab') {
            loadVenues();
        } else if (tabId === 'my-bookings-tab') {
            loadMyBookings();
        } else if (tabId === 'admin-tab') {
            loadAdminDashboard();
        } else if (tabId === 'timetable-export-tab') {
            if (typeof loadExportTabPreview === 'function') loadExportTabPreview();
        }
    }

    window.switchTab = switchTab;
    window.switchTabReal = switchTab;
    if (window.pendingTab) {
        const queuedTab = window.pendingTab;
        delete window.pendingTab;
        switchTab(queuedTab);
    }

    // System Health Monitoring Functions (DevOps)
    function openSystemHealthModal() {
        openModal('health-modal');
        fetchSystemHealth();
    }

    async function fetchSystemHealth() {
        const container = document.getElementById('health-services-container');
        const overallPill = document.getElementById('health-overall-pill');
        const durationEl = document.getElementById('health-duration');

        if (container) {
            container.innerHTML = '<div style="text-align: center; padding: 2rem; color: var(--text-muted);">Querying health check endpoints...</div>';
        }

        try {
            const start = performance.now();
            const res = await fetch(`${window.location.origin}/health`);
            const duration = Math.round(performance.now() - start);
            if (durationEl) durationEl.textContent = `${duration} ms`;

            let data = {};
            try {
                data = await res.json();
            } catch (e) {
                data = { status: 'Unhealthy', services: {} };
            }

            const overallStatus = (data.status || 'Unhealthy').toUpperCase();
            if (overallPill) {
                overallPill.textContent = overallStatus;
                overallPill.className = `health-pill ${overallStatus.toLowerCase()}`;
            }

            if (!container) return;

            const services = data.services || {};
            const serviceKeys = Object.keys(services);

            if (serviceKeys.length === 0) {
                container.innerHTML = `<div class="health-status-box"><p>Status: ${overallStatus}</p></div>`;
                return;
            }

            let html = '';
            const icons = { api: '\uD83D\uDE80', database: '\uD83D\uDDC4\uFE0F', cache: '\u26A1\uFE0F' };
            const labels = { api: 'API Runtime Service', database: 'MySQL Database', cache: 'Caching Service (MemoryCache)' };

            serviceKeys.forEach(key => {
                const svc = services[key];
                const icon = icons[key] || '\uD83D\uDD27';
                const label = labels[key] || key;
                const statusClass = (svc.status || 'Unhealthy').toLowerCase();

                let dataDetails = '';
                if (svc.data) {
                    dataDetails = Object.entries(svc.data)
                        .map(([k, v]) => `<span style="font-size: 0.8rem; background: rgba(255,255,255,0.05); padding: 3px 8px; border-radius: 6px; margin-right: 6px; margin-top: 4px; display: inline-block;"><strong>${k}:</strong> ${v}</span>`)
                        .join('');
                }

                html += `
                <div class="health-status-box">
                    <div class="health-status-header">
                        <div>
                            <strong>${icon} ${label}</strong>
                            <div style="font-size: 0.82rem; color: var(--text-muted); margin-top: 2px;">${svc.description || ''}</div>
                        </div>
                        <span class="health-pill ${statusClass}">${svc.status}</span>
                    </div>
                    ${dataDetails ? `<div style="margin-top: 8px;">${dataDetails}</div>` : ''}
                    ${svc.error ? `<div style="color: #fca5a5; font-size: 0.8rem; margin-top: 6px;">Error: ${svc.error}</div>` : ''}
                </div>
            `;
            });

            container.innerHTML = html;
        } catch (err) {
            if (overallPill) {
                overallPill.textContent = 'UNHEALTHY';
                overallPill.className = 'health-pill unhealthy';
            }
            if (container) {
                container.innerHTML = `<div class="health-status-box" style="border-color: rgba(239,68,68,0.5);"><p style="color:#fca5a5;">Failed to reach health endpoint: ${err.message}</p></div>`;
            }
        }
    }

    // Load Equipment Features
    async function loadFeatures() {
        try {
            const res = await fetch(`${API_BASE}/Feature`);
            const data = await parseJsonResponse(res);
            if (!res.ok) {
                throw new Error(data.message || `Feature request failed with status ${res.status}.`);
            }
            if (!Array.isArray(data)) {
                throw new Error('Feature API returned an invalid response.');
            }
            state.features = data;
            renderFeatureFilters();
        } catch (err) {
            console.error('Error loading features:', err);
        }
    }

    function renderFeatureFilters() {
        const container = document.getElementById('feature-filter-tags');
        if (!container) return;
        container.innerHTML = state.features.map(f => `
        <div class="check-tag ${state.selectedFeatures.has(f.id) ? 'selected' : ''}" onclick="toggleFeatureFilter('${f.id}')">
            <span>${f.name}</span>
        </div>
    `).join('');
    }

    function toggleFeatureFilter(featureId) {
        if (state.selectedFeatures.has(featureId)) {
            state.selectedFeatures.delete(featureId);
        } else {
            state.selectedFeatures.add(featureId);
        }
        renderFeatureFilters();
        loadVenues();
    }

// Load Venues
async function loadVenues() {
    try {
        const search = document.getElementById('search-query')?.value || '';
        const minCapacity = document.getElementById('min-capacity')?.value || '';
        const roomType = document.getElementById('room-type-filter')?.value || '';

            const params = new URLSearchParams();
            if (search) params.append('SearchQuery', search);
            if (minCapacity) params.append('MinCapacity', minCapacity);
            if (roomType && roomType !== 'All') params.append('Type', roomType);
            state.selectedFeatures.forEach(fid => params.append('RequiredFeatureIds', fid));

            const res = await fetch(`${API_BASE}/Venue?${params.toString()}`);
            const data = await parseJsonResponse(res);
            state.venues = Array.isArray(data) ? data : (data.value || data.items || data.data || []);
            renderVenues();
        } catch (err) {
            console.error('Error loading rooms:', err);
            state.venues = [];
            renderVenues();
        }
    }

    // Venue View Mode Variation State ('grid', 'list', 'compact')
    state.venueViewMode = localStorage.getItem('venueViewMode') || 'grid';

    function setVenueViewMode(mode) {
        if (!['grid', 'list', 'compact'].includes(mode)) mode = 'grid';
        state.venueViewMode = mode;
        localStorage.setItem('venueViewMode', mode);

        document.querySelectorAll('.view-mode-toggle button').forEach(btn => btn.classList.remove('active'));
        const activeBtn = document.getElementById(`btn-view-${mode}`);
        if (activeBtn) activeBtn.classList.add('active');

        renderVenues();
    }

    function getRoomDefaultImage(venue) {
        if (venue.imageUrls && venue.imageUrls.length > 0) {
            return resolveMediaUrl(venue.imageUrls[0]);
        }
        // High quality architectural default placeholders based on room type
        const type = (venue.type || '').toLowerCase();
        if (type.includes('auditorium')) return 'https://images.unsplash.com/photo-1540575467063-178a50c2df87?w=600&q=80';
        if (type.includes('lab')) return 'https://images.unsplash.com/photo-1581091226825-a6a2a5aee158?w=600&q=80';
        if (type.includes('conference')) return 'https://images.unsplash.com/photo-1431540015161-0bf868a2d407?w=600&q=80';
        return 'https://images.unsplash.com/photo-1524178232363-1fb2b075b655?w=600&q=80';
    }

    function renderVenues() {
        const container = document.getElementById('venues-grid') || document.getElementById('room-grid');
        if (!container) return;

        const mode = state.venueViewMode || 'grid';

        // Update active button state UI
        document.querySelectorAll('.view-mode-toggle button').forEach(btn => btn.classList.remove('active'));
        const activeBtn = document.getElementById(`btn-view-${mode}`);
        if (activeBtn) activeBtn.classList.add('active');

        if (!state.venues || state.venues.length === 0) {
            container.innerHTML = `<div style="grid-column: 1/-1; text-align: center; color: var(--text-muted); padding: 3rem;">No rooms match your filter criteria. Try adjusting your search filters.</div>`;
            renderCatalogDirectoryTable();
            return;
        }

        if (mode === 'grid') {
            container.className = 'venues-grid';
            container.style.display = 'grid';
            container.style.gridTemplateColumns = 'repeat(auto-fill, minmax(300px, 1fr))';
            container.style.gap = '1.5rem';

            container.innerHTML = state.venues.map(v => {
                const coverImg = getRoomDefaultImage(v);
                const imgCount = v.imageUrls ? v.imageUrls.length : 0;

                return `
            <div class="room-card">
                <div style="position: relative; height: 160px; margin: -1.2rem -1.2rem 1rem -1.2rem; border-radius: 12px 12px 0 0; overflow: hidden; background: #000;">
                    <img src="${coverImg}" alt="${v.name}" style="width: 100%; height: 100%; object-fit: cover; opacity: 0.85; transition: transform 0.3s ease;" onmouseover="this.style.transform='scale(1.05)'" onmouseout="this.style.transform='scale(1)'">
                    
                    <div style="position: absolute; top: 10px; right: 10px; display: flex; gap: 6px;">
                        ${v.isUnderMaintenance ? '<span class="badge badge-warning">\uD83D\uDEE0\uFE0F Maintenance</span>' : '<span class="badge badge-success">\u2705 Available</span>'}
                    </div>

                    ${imgCount > 0 ? `
                    <button onclick="openGalleryLightbox('${v.id}')" style="position: absolute; bottom: 10px; right: 10px; background: rgba(15, 23, 42, 0.85); backdrop-filter: blur(8px); color: #fff; border: 1px solid var(--border-color); border-radius: 20px; padding: 4px 12px; font-size: 0.75rem; font-weight: 600; cursor: pointer;">
                        \uD83D\uDCF7 ${imgCount} Photo${imgCount > 1 ? 's' : ''}
                    </button>` : ''}
                </div>

                <div>
                    <div class="room-header">
                        <div class="room-name">${v.name}</div>
                        <div class="room-code">${v.code}</div>
                    </div>
                    <div class="room-meta">
                        <span>\uD83D\uDCCD ${v.location}</span>
                        <span>\uD83C\uDFE2 ${v.type}</span>
                    </div>
                    <div class="room-tags" style="margin-top: 0.5rem;">
                        ${v.features ? v.features.map(f => `<span class="feature-pill">\u2699\uFE0F ${f.name}</span>`).join('') : ''}
                    </div>
                </div>
                <div style="margin-top: 1rem; display: flex; gap: 8px;">
                    ${imgCount > 0 ? `<button class="btn-outline" style="padding: 6px 12px; font-size: 0.85rem;" onclick="openGalleryLightbox('${v.id}')">\uD83D\uDCF7 Gallery</button>` : ''}
                    <button class="btn-primary" style="flex: 1;" onclick="openBookingModal('${v.id}')" ${v.isUnderMaintenance ? 'disabled style="opacity:0.5; cursor:not-allowed;"' : ''}>
                        \uD83D\uDCC5 Book Room
                    </button>
                </div>
            </div>
        `;
            }).join('');
        } else if (mode === 'list') {
            container.className = '';
            container.style.display = 'flex';
            container.style.flexDirection = 'column';
            container.style.gap = '1rem';

            container.innerHTML = state.venues.map(v => {
                const coverImg = getRoomDefaultImage(v);
                const imgCount = v.imageUrls ? v.imageUrls.length : 0;

                return `
            <div style="display: grid; grid-template-columns: 200px 1fr auto; gap: 1.5rem; background: var(--bg-card); border: 1px solid var(--border-color); border-radius: 12px; padding: 1.2rem; align-items: center; box-shadow: 0 4px 12px rgba(0,0,0,0.15);">
                <div style="position: relative; height: 130px; border-radius: 8px; overflow: hidden; background: #000;">
                    <img src="${coverImg}" alt="${v.name}" style="width: 100%; height: 100%; object-fit: cover; opacity: 0.88;">
                    <div style="position: absolute; top: 6px; left: 6px;">
                        ${v.isUnderMaintenance ? '<span class="badge badge-warning" style="font-size:0.7rem;">\uD83D\uDEE0\uFE0F Maintenance</span>' : '<span class="badge badge-success" style="font-size:0.7rem;">\u2705 Available</span>'}
                    </div>
                    ${imgCount > 0 ? `<button onclick="openGalleryLightbox('${v.id}')" style="position: absolute; bottom: 6px; right: 6px; background: rgba(15, 23, 42, 0.85); color: #fff; border: 1px solid var(--border-color); border-radius: 12px; padding: 2px 8px; font-size: 0.7rem; cursor: pointer;">\uD83D\uDCF7 ${imgCount}</button>` : ''}
                </div>

                <div>
                    <div style="display: flex; align-items: center; gap: 10px; margin-bottom: 6px;">
                        <h3 style="margin: 0; font-size: 1.15rem; color: var(--text-main);">${v.name}</h3>
                        <code style="background: rgba(255,255,255,0.08); padding: 2px 8px; border-radius: 4px; color: var(--accent-primary); font-weight: 700; font-size: 0.85rem;">${v.code}</code>
                    </div>
                    <div style="display: flex; gap: 14px; font-size: 0.88rem; color: var(--text-muted); margin-bottom: 8px;">
                        <span>\uD83D\uDCCD ${v.location}</span>
                        <span>\uD83C\uDFE2 ${v.type}</span>
                    </div>
                    <div style="display: flex; flex-wrap: wrap; gap: 6px;">
                        ${v.features ? v.features.map(f => `<span class="feature-pill" style="font-size: 0.75rem;">\u2699\uFE0F ${f.name}</span>`).join('') : '<span style="color:var(--text-muted); font-size:0.8rem;">Standard classroom features</span>'}
                    </div>
                </div>

                <div style="display: flex; flex-direction: column; gap: 8px; min-width: 140px; text-align: right;">
                    <button class="btn-primary" style="padding: 10px 16px; font-weight: 600;" onclick="openBookingModal('${v.id}')" ${v.isUnderMaintenance ? 'disabled style="opacity:0.5; cursor:not-allowed;"' : ''}>
                        \uD83D\uDCC5 Book Room
                    </button>
                    ${imgCount > 0 ? `<button class="btn-outline" style="padding: 5px 12px; font-size: 0.8rem;" onclick="openGalleryLightbox('${v.id}')">\uD83D\uDCF7 View Photos</button>` : ''}
                </div>
            </div>
            `;
            }).join('');
        } else if (mode === 'compact') {
            container.className = '';
            container.style.display = 'flex';
            container.style.flexDirection = 'column';
            container.style.gap = '8px';

            container.innerHTML = state.venues.map(v => {
                const coverImg = getRoomDefaultImage(v);
                return `
            <div style="display: flex; justify-content: space-between; align-items: center; background: rgba(15, 23, 42, 0.6); border: 1px solid var(--border-color); border-radius: 8px; padding: 10px 16px; gap: 1rem; transition: background 0.2s ease;" onmouseover="this.style.background='rgba(30, 41, 59, 0.8)'" onmouseout="this.style.background='rgba(15, 23, 42, 0.6)'">
                <div style="display: flex; align-items: center; gap: 12px; flex: 1; min-width: 0;">
                    <img src="${coverImg}" alt="${v.name}" style="width: 44px; height: 34px; object-fit: cover; border-radius: 6px; border: 1px solid var(--border-color);" onerror="this.src='https://images.unsplash.com/photo-1524178232363-1fb2b075b655?w=200&q=80'">
                    <div style="min-width: 0;">
                        <strong style="color: var(--text-main); font-size: 0.95rem;">${v.name}</strong>
                        <span style="color: var(--accent-primary); font-weight: 700; font-size: 0.82rem; margin-left: 6px;">[${v.code}]</span>
                        <div style="font-size: 0.8rem; color: var(--text-muted); white-space: nowrap; overflow: hidden; text-overflow: ellipsis;">\uD83D\uDCCD ${v.location} &bull; \uD83C\uDFE2 ${v.type}</div>
                    </div>
                </div>

                <div style="display: flex; align-items: center; gap: 12px;">
                    ${v.isUnderMaintenance ? '<span class="badge badge-warning" style="font-size:0.75rem;">\uD83D\uDEE0\uFE0F Maintenance</span>' : '<span class="badge badge-success" style="font-size:0.75rem;">\u2705 Available</span>'}
                    <button class="btn-primary" style="padding: 6px 14px; font-size: 0.82rem;" onclick="openBookingModal('${v.id}')" ${v.isUnderMaintenance ? 'disabled style="opacity:0.5; cursor:not-allowed;"' : ''}>
                        \uD83D\uDCC5 Book
                    </button>
                </div>
            </div>
            `;
            }).join('');
        }

        renderCatalogDirectoryTable();
    }

    // Cached Daily Availability Matrix Loader
    async function loadDailyAvailabilityCache() {
        try {
            const todayStr = new Date().toISOString().split('T')[0];
            const res = await fetch(`${API_BASE}/Venue/daily-availability?date=${todayStr}`);
            if (!res.ok) return;

            const isHitHeader = res.headers.get('X-Cache-Hit') === 'true';
            const data = await parseJsonResponse(res);

            const statusPill = document.getElementById('cache-status-pill');
            if (statusPill && data) {
                const totalVenues = data.venues ? data.venues.length : 0;
                const hitText = isHitHeader || data.isCacheHit ? '\u26A1\uFE0F Cache Hit' : '\uD83D\uDD04 Cache Rebuilt';
                statusPill.innerHTML = `${hitText} &bull; ${totalVenues} Venues Matrix Cached`;
                statusPill.title = `Daily schedule availability matrix cached at ${new Date(data.cachedAt || Date.now()).toLocaleTimeString()}`;
            }
        } catch (e) {
            console.warn('loadDailyAvailabilityCache error:', e);
        }
    }

    function renderCatalogDirectoryTable() {
        const tbody = document.getElementById('catalog-table-body');
        if (!tbody) return;

    if (!state.venues || state.venues.length === 0) {
        tbody.innerHTML = `<tr><td colspan="7" style="text-align: center; color: var(--text-muted); padding: 1.5rem;">No classroom records match your filter.</td></tr>`;
        return;
    }

        const isAdmin = isCurrentUserAdmin();
        tbody.innerHTML = state.venues.map(v => `
        <tr>
            <td><strong>${escapeHtml(v.name)}</strong></td>
            <td><code style="background: rgba(255,255,255,0.08); padding: 2px 6px; border-radius: 4px; color: var(--accent-primary);">${escapeHtml(v.code)}</code></td>
            <td>${escapeHtml(v.location)}</td>
            <td><span class="brand-badge" style="font-size:0.72rem; padding: 2px 6px;">${escapeHtml(v.type)}</span></td>
            <td>${v.isUnderMaintenance ? '<span class="badge badge-warning">\uD83D\uDEE0\uFE0F Maintenance</span>' : '<span class="badge badge-success">\u2705 Active</span>'}</td>
            <td>
                <div style="display: flex; gap: 6px;">
                    <button class="btn-primary" style="padding: 4px 10px; font-size: 0.78rem;" onclick="openBookingModal('${v.id}')" ${v.isUnderMaintenance ? 'disabled style="opacity:0.5; cursor:not-allowed;"' : ''}>
                        \uD83D\uDCC5 Book
                    </button>
                    ${isAdmin ? `
                        <button class="btn-outline" style="padding: 4px 8px; font-size: 0.78rem;" onclick="openEditRoomModal('${v.id}')">\u270F\uFE0F Edit</button>
                    ` : ''}
                </div>
            </td>
        </tr>
    `).join('');
    }

    // Open Booking Modal & Check Availability
    let currentVenueForBooking = null;

    function openBookingModal(venueId) {
        if (!state.token) {
            showToast('Please log in to book a venue.', 'warning');
            openModal('login-modal');
            return;
        }

        currentVenueForBooking = state.venues.find(v => v.id === venueId);
        if (!currentVenueForBooking) return;

    const bookingIdInput = document.getElementById('booking-id');
    if (bookingIdInput) bookingIdInput.value = '';

    const bookingVenueIdInput = document.getElementById('booking-venue-id');
    if (bookingVenueIdInput) bookingVenueIdInput.value = venueId;

    const bookingVenueName = document.getElementById('booking-venue-name');
    if (bookingVenueName) bookingVenueName.innerText = currentVenueForBooking.name;

    const bookingVenueCode = document.getElementById('booking-venue-code');
    if (bookingVenueCode) bookingVenueCode.innerText = `${currentVenueForBooking.code} (${currentVenueForBooking.location})`;

    const bookingVenueLocation = document.getElementById('booking-venue-location');
    if (bookingVenueLocation) bookingVenueLocation.innerText = currentVenueForBooking.location;

    const bookingVenueCapacity = document.getElementById('booking-venue-capacity');
    if (bookingVenueCapacity) bookingVenueCapacity.innerText = currentVenueForBooking.capacity;

        // Default dates (exact current local time and +1 hour duration)
        const now = new Date();
        const startTimeStr = toLocalInputValue(now);
        const endTimeStr = toLocalInputValue(new Date(now.getTime() + 60 * 60 * 1000));

        const start1 = document.getElementById('booking-start-time');
        const start2 = document.getElementById('booking-start');
        const end1 = document.getElementById('booking-end-time');
        const end2 = document.getElementById('booking-end');

        if (start1) { start1.value = startTimeStr; start1.min = startTimeStr; }
        if (start2) { start2.value = startTimeStr; start2.min = startTimeStr; }
        if (end1) { end1.value = endTimeStr; end1.min = startTimeStr; }
        if (end2) { end2.value = endTimeStr; end2.min = startTimeStr; }

        enforceMinDateLimits();

        const purposeInput = document.getElementById('booking-purpose');
        if (purposeInput) purposeInput.value = '';

        const statusBox = document.getElementById('availability-status-box');
        if (statusBox) statusBox.style.display = 'none';

        const confirmBtn = document.getElementById('confirm-booking-btn') || document.getElementById('submit-booking-btn');
        if (confirmBtn) confirmBtn.innerText = 'Confirm Booking';

        openModal('booking-modal');
    }

    async function checkRoomAvailability() {
        if (!currentVenueForBooking) return;

        const start = document.getElementById('booking-start-time')?.value || document.getElementById('booking-start')?.value;
        const end = document.getElementById('booking-end-time')?.value || document.getElementById('booking-end')?.value;
        const statusBox = document.getElementById('availability-status-box') || document.getElementById('conflict-warning-badge');

        if (!start || !end) {
            showToast('Please select valid start and end times.', 'warning');
            return;
        }

        try {
            const res = await fetch(`${API_BASE}/Booking/check-availability`, {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({
                    venueId: currentVenueForBooking.id,
                    startTime: start,
                    endTime: end
                })
            });
            const data = await parseJsonResponse(res);
            if (statusBox) statusBox.style.display = 'block';

            if (data.isAvailable) {
                if (statusBox) {
                    statusBox.className = 'status-box status-available';
                    statusBox.style.background = 'rgba(16, 185, 129, 0.15)';
                    statusBox.style.border = '1px solid var(--accent-secondary)';
                    statusBox.style.color = '#34d399';
                    statusBox.style.padding = '12px';
                    statusBox.style.borderRadius = '8px';
                    statusBox.style.marginTop = '12px';
            statusBox.innerHTML = `<strong>\u2705 Slot Available!</strong><br><small>${data.reason}</small>`;
                }
            } else {
                if (statusBox) {
                    statusBox.className = 'status-box status-conflict';
                    statusBox.style.background = 'rgba(239, 68, 68, 0.15)';
                    statusBox.style.border = '1px solid var(--accent-danger)';
                    statusBox.style.color = '#f87171';
                    statusBox.style.padding = '12px';
                    statusBox.style.borderRadius = '8px';
                    statusBox.style.marginTop = '12px';
            statusBox.innerHTML = `<strong>\u26A0\uFE0F Conflict Detected (${data.conflictType})</strong><br><small>${data.reason}</small>`;
                }
            }
        } catch (err) {
            showToast('Availability check failed.', 'error');
        }
    }

    function toggleRecurringBookingOptions(isRecurring) {
        const optionsBox = document.getElementById('recurring-booking-options');
        if (optionsBox) {
            optionsBox.style.display = isRecurring ? 'block' : 'none';
        }
    }

    async function confirmBooking() {
        if (!currentVenueForBooking) return;

        const start = document.getElementById('booking-start-time')?.value || document.getElementById('booking-start')?.value;
        const end = document.getElementById('booking-end-time')?.value || document.getElementById('booking-end')?.value;
        const purposeInput = document.getElementById('booking-purpose');
        const purpose = purposeInput ? purposeInput.value.trim() : '';
        const docType = document.getElementById('booking-doc-type')?.value || 'Academic Lecture';
        const isRecurring = document.getElementById('booking-is-recurring')?.checked || false;

        if (!start || !end) {
            showToast('Please specify valid booking start and end times.', 'warning');
            return;
        }

        const now = new Date();
        const startDt = new Date(start);
        const endDt = new Date(end);

        if (isNaN(startDt.getTime()) || isNaN(endDt.getTime())) {
            showToast('Please specify valid booking start and end times.', 'warning');
            return;
        }

        if (startDt.getTime() < now.getTime() - 60000) {
            showToast('Booking start time cannot be in the past. Please select today or a future date.', 'warning');
            enforceMinDateLimits();
            return;
        }

        if (endDt.getTime() <= startDt.getTime()) {
            showToast('End time must be later than start time.', 'warning');
            return;
        }

        if (!purpose) {
            showToast('Please state the purpose of your booking.', 'warning');
            return;
        }

        try {
            if (isRecurring) {
                const repeatWeeks = parseInt(document.getElementById('booking-repeat-weeks')?.value || '12', 10);
                const startDt = new Date(start);
                const endDt = new Date(start);
                endDt.setDate(endDt.getDate() + (repeatWeeks * 7));

                const startTimeStr = startDt.toTimeString().split(' ')[0]; // HH:mm:ss
                const endTimeDt = new Date(end);
                const endTimeStr = endTimeDt.toTimeString().split(' ')[0]; // HH:mm:ss
                const dayOfWeek = startDt.getDay(); // 0=Sun, 1=Mon...

                const payload = {
                    venueId: currentVenueForBooking.id,
                    startDate: startDt.toISOString(),
                    endDate: endDt.toISOString(),
                    startTime: startTimeStr,
                    endTime: endTimeStr,
                    dayOfWeek: dayOfWeek,
                    purpose: purpose,
                    documentType: docType,
                    requiredFeatureIds: []
                };

                const res = await fetch(`${API_BASE}/Booking/recurring`, {
                    method: 'POST',
                    headers: getAuthHeaders(),
                    body: JSON.stringify(payload)
                });

                const data = await parseJsonResponse(res);
                if (!res.ok) throw new Error(data.message || 'Recurring booking creation failed.');

                let msg = `Successfully created ${data.totalBookingsCreated} weekly recurring bookings!`;
                if (data.skippedDates && data.skippedDates.length > 0) {
                    msg += ` (${data.skippedDates.length} conflicting dates skipped)`;
                }

                showToast(msg, 'success');
                closeModal('booking-modal');
                if (state.activeTab === 'my-bookings-tab') loadMyBookings();
                return;
            }

            const res = await fetch(`${API_BASE}/Booking`, {
                method: 'POST',
                headers: getAuthHeaders(),
                body: JSON.stringify({
                    venueId: currentVenueForBooking.id,
                    startTime: start,
                    endTime: end,
                    purpose: purpose,
                    documentType: docType
                })
            });

            const data = await parseJsonResponse(res);
            if (!res.ok) throw new Error(data.message || 'Booking creation failed.');

            showToast('Room booked successfully!', 'success');
            closeModal('booking-modal');
            if (state.activeTab === 'my-bookings-tab') loadMyBookings();
        } catch (err) {
            showToast(err.message, 'error');
        }
    }

    // User Booking History
    async function loadMyBookings() {
        if (!state.token) {
            showToast('Please sign in to view your bookings.', 'warning');
            fillCredentials('lecturer1@university.edu', 'Admin@123');
            openModal('login-modal');
            return;
        }

        const isAdmin = isCurrentUserAdmin();

        const tbody = document.getElementById('my-bookings-tbody');
        if (tbody && (!tbody.innerHTML || tbody.innerHTML.includes('Please log in') || tbody.innerHTML.includes('Loading your bookings') || tbody.innerHTML.includes('Loading reservations'))) {
            tbody.innerHTML = `<tr><td colspan="${isAdmin ? 7 : 6}" style="text-align: center; color: var(--text-muted); padding: 2rem;">\u23F3 Loading reservations...</td></tr>`;
        }

        try {
            const endpoint = isAdmin ? `${API_BASE}/Booking/all` : `${API_BASE}/Booking/my-bookings`;
            const res = await fetch(endpoint, {
                headers: getAuthHeaders()
            });

            if (res.status === 401) {
                showToast('Session expired. Please sign in again.', 'warning');
                logout();
                openModal('login-modal');
                return;
            }

            const rawData = await parseJsonResponse(res);
            if (!res.ok) throw new Error(rawData.message || 'Failed to load bookings.');
            const bookings = Array.isArray(rawData) ? rawData : (rawData.value || rawData.items || []);

            // Strict lecturer isolation: only load bookings for the logged-in lecturer matching their First name, Last name, or Email
            if (!isAdmin && state.user) {
                const uEmail = (state.user.email || '').trim().toLowerCase();
                const uFirst = (state.user.firstName || '').trim().toLowerCase();
                const uLast = (state.user.lastName || '').trim().toLowerCase();
                const uFullName = `${uFirst} ${uLast}`.trim();
                const uId = state.user.id ? String(state.user.id).toLowerCase() : '';
                const emailPrefix = uEmail.includes('@') ? uEmail.split('@')[0] : uEmail;

                state.myBookings = bookings.filter(b => {
                    const bUserId = b.userId ? String(b.userId).toLowerCase() : '';
                    if (uId && bUserId && bUserId === uId) return true;
                    if (uEmail && b.userEmail && b.userEmail.toLowerCase() === uEmail) return true;

                    const purpose = (b.purpose || '').trim();
                    const purposeLower = purpose.toLowerCase();
                    if (!purposeLower) return false;

                    if (uEmail && purposeLower.includes(uEmail)) return true;
                    if (uFullName && uFullName.length >= 4 && purposeLower.includes(uFullName)) return true;

                    const userName = (b.userName || b.lecturerName || '').toLowerCase();
                    if (uFullName && uFullName.length >= 4 && userName.includes(uFullName)) return true;

                    // Check lecturer name inside parentheses at the end of purpose e.g. "Lecture: SOFT708 ... (Havea Fonua)"
                    const lastOpen = purpose.lastIndexOf('(');
                    const lastClose = purpose.lastIndexOf(')');
                    if (lastOpen >= 0 && lastClose > lastOpen) {
                        const lecturerInParen = purpose.substring(lastOpen + 1, lastClose).trim().toLowerCase();
                        if (lecturerInParen.length > 0) {
                            if (uFullName && uFullName.length >= 4 && lecturerInParen.includes(uFullName)) return true;
                            if (uFirst && uFirst.length >= 2 && uLast && uLast.length >= 2 && lecturerInParen.includes(uFirst) && lecturerInParen.includes(uLast)) return true;
                            if (uLast && uLast.length >= 3 && lecturerInParen.includes(uLast)) return true;
                            if (emailPrefix && emailPrefix.length >= 3 && lecturerInParen.includes(emailPrefix)) return true;
                        }
                    }

                    return false;
                });
            } else {
                state.myBookings = bookings;
            }

            renderMyBookings();
        } catch (err) {
            console.error('Error loading bookings:', err);
            showToast(err.message || 'Failed to load your bookings.', 'error');
        }
    }

    function filterMyBookings() {
        renderMyBookings();
    }

    function renderMyBookings() {
        const tbody = document.getElementById('my-bookings-tbody');
        if (!tbody) return;

        const isAdmin = isCurrentUserAdmin();

        // Header Action column: Display for Admin ONLY, remove/hide for Lecturer
        const actionTh = document.getElementById('my-bookings-action-th');
        if (actionTh) {
            actionTh.style.display = isAdmin ? '' : 'none';
        }

        // Small Search container: Display for Lecturer ONLY, hide for Admin
        const searchContainer = document.getElementById('my-bookings-search-container');
        const searchInput = document.getElementById('my-bookings-search-input');
        const searchCount = document.getElementById('my-bookings-search-count');
        if (searchContainer) {
            searchContainer.style.display = isAdmin ? 'none' : 'flex';
        } else if (searchInput) {
            searchInput.style.display = isAdmin ? 'none' : 'inline-block';
        }

        // Scan 24h reminders button: Display for Admin ONLY, hide for Lecturer
        const remindersBtn = document.getElementById('my-bookings-reminders-btn');
        if (remindersBtn) {
            remindersBtn.style.display = isAdmin ? 'inline-flex' : 'none';
        }

        // Query: Lecturer searches by classroom name, lecturer name, purpose, course, status, date/time
        const query = (!isAdmin && searchInput ? searchInput.value : '').trim().toLowerCase();
        const allBookings = state.myBookings || [];

        const filtered = allBookings.filter(b => {
            if (!query) return true;
            const vName = (b.venueName || '').toLowerCase();
            const vCode = (b.venueCode || '').toLowerCase();
            const loc = (b.location || '').toLowerCase();
            const purp = (b.purpose || '').toLowerCase();
            const doc = (b.documentType || '').toLowerCase();
            const stat = (b.status || '').toLowerCase();
            const uName = (b.userName || '').toLowerCase();
            const uEmail = (b.userEmail || '').toLowerCase();
            const lName = (b.lecturerName || '').toLowerCase();
            const startStr = formatDateTime(b.startTime).toLowerCase();
            const endStr = formatDateTime(b.endTime).toLowerCase();

            return vName.includes(query) ||
                   vCode.includes(query) ||
                   loc.includes(query) ||
                   purp.includes(query) ||
                   doc.includes(query) ||
                   stat.includes(query) ||
                   uName.includes(query) ||
                   uEmail.includes(query) ||
                   lName.includes(query) ||
                   startStr.includes(query) ||
                   endStr.includes(query);
        });

        // Update search match count indicator for lecturer
        if (searchCount) {
            if (!isAdmin && query) {
                searchCount.textContent = `${filtered.length} found`;
                searchCount.style.display = 'inline';
            } else {
                searchCount.style.display = 'none';
            }
        }

        // 6 columns for Lecturer (Room, Location, Start Time, End Time, Purpose, Status)
        // 7 columns for Admin (Room, Location, Start Time, End Time, Purpose, Status, Action)
        const colspan = isAdmin ? 7 : 6;

        if (filtered.length === 0) {
            const emptyMsg = query
                ? `No reservations matching "${escapeHtml(query)}".`
                : (isAdmin ? 'No reservation records found in system.' : 'No reservation records found for your account.');
            tbody.innerHTML = `<tr><td colspan="${colspan}" style="text-align: center; color: var(--text-muted); padding: 2rem;">${emptyMsg}</td></tr>`;
            return;
        }

        tbody.innerHTML = filtered.map(b => {
            const now = new Date();
            const start = new Date(b.startTime);
            const hoursUntil = (start - now) / (1000 * 60 * 60);
            const isUpcoming24h = b.status === 'Confirmed' && hoursUntil > 0 && hoursUntil <= 24;

            // Action column ONLY rendered if user is Admin! For Lecturer, it is completely omitted.
            const actionCell = isAdmin ? `
                <td>
                    ${(b.status === 'Confirmed' || b.status === 'Pending') ? `
                        <div style="display: flex; flex-direction: column; gap: 4px;">
                            <div style="display: flex; gap: 4px;">
                                 <button class="btn-outline" style="padding: 4px 8px; font-size: 0.78rem;" onclick="openEditBookingModal('${b.id}', '${b.venueId}')">\u270F\uFE0F Edit</button>
                                 <button class="btn-danger" style="padding: 4px 8px; font-size: 0.78rem;" onclick="cancelBooking('${b.id}')">\u274C Cancel</button>
                            </div>
                            ${b.status === 'Confirmed' ? `
                                <button class="btn-primary" style="padding: 4px 8px; font-size: 0.75rem; background: #4f46e5; display: flex; align-items: center; justify-content: center; gap: 4px;" onclick="triggerBookingReminder('${b.id}')">\uD83D\uDCE9 Send 24h Reminder</button>
                            ` : ''}
                        </div>
                    ` : '-'}
                </td>
            ` : '';

            return `
            <tr ${isUpcoming24h ? 'style="background-color: rgba(79, 70, 229, 0.06);"' : ''}>
                <td><strong>${escapeHtml(b.venueName || '')}</strong> (${escapeHtml(b.venueCode || '')})</td>
                <td>${formatLocationClean(b.location, b.venueCode, b.venueName)}</td>
                <td>
                    ${formatDateTime(b.startTime)}
                        ${isUpcoming24h ? `<br><span style="background: #e0e7ff; color: #3730a3; font-size: 0.72rem; padding: 2px 6px; border-radius: 4px; margin-top: 4px; display: inline-block; font-weight: 600;">\u23F0 Starts in ${Math.round(hoursUntil)}h</span>` : ''}
                </td>
                <td>${formatDateTime(b.endTime)}</td>
                <td>${formatPurposeHtml(b)}</td>
                <td>
                    ${getBadgeHtml(b.status)}
                    ${b.isReminderSent ? `<br><span style="background: #dcfce7; color: #15803d; font-size: 0.72rem; padding: 2px 6px; border-radius: 4px; margin-top: 4px; display: inline-block; font-weight: 600;">\u2705 Reminder Sent</span>` : ''}
                </td>
                ${actionCell}
            </tr>
            `;
        }).join('');
    }

    async function cancelBooking(bookingId) {
        if (!confirm('Are you sure you want to cancel this booking reservation?')) return;

        try {
            const res = await fetch(`${API_BASE}/Booking/${bookingId}/cancel`, {
                method: 'POST',
                headers: getAuthHeaders()
            });
            const data = await parseJsonResponse(res);
            if (!res.ok) throw new Error(data.message || 'Cancellation failed.');

            showToast('Booking cancelled.', 'success');
            loadMyBookings();
            if (state.activeTab === 'admin-tab') loadAllBookingsAdmin();
        } catch (err) {
            showToast(err.message, 'error');
        }
    }

    async function triggerBookingReminder(bookingId) {
        try {
            const res = await fetch(`${API_BASE}/Booking/${bookingId}/send-reminder`, {
                method: 'POST',
                headers: getAuthHeaders()
            });
            const data = await parseJsonResponse(res);
            if (!res.ok) throw new Error(data.message || 'Failed to send reminder.');
            showToast(data.message || '24-Hour booking reminder email sent successfully!', 'success');
            loadMyBookings();
            if (state.allBookings) loadAllBookings();
        } catch (err) {
            showToast(err.message || 'Failed to send reminder email.', 'error');
        }
    }

    async function triggerBatchReminders() {
        try {
            const res = await fetch(`${API_BASE}/Booking/trigger-reminders`, {
                method: 'POST',
                headers: getAuthHeaders()
            });
            const data = await parseJsonResponse(res);
            if (!res.ok) throw new Error(data.message || 'Failed to trigger reminders.');
            showToast(data.message || `Batch scan complete. Sent ${data.count} reminder email(s).`, 'success');
            loadMyBookings();
            if (state.allBookings) loadAllBookings();
        } catch (err) {
            showToast(err.message || 'Failed to trigger batch reminders.', 'error');
        }
    }

    async function openEditBookingModal(bookingId, venueId) {
        try {
            const res = await fetch(`${API_BASE}/Booking/${bookingId}`, { headers: getAuthHeaders() });
            const booking = await res.json();
            if (!res.ok) throw new Error(booking.message || 'Failed to load booking.');

            currentVenueForBooking = state.venues.find(v => v.id === venueId);
            if (!currentVenueForBooking) {
                showToast('Venue not found.', 'error');
                return;
            }

            const bookingIdInput = document.getElementById('booking-id');
            const venueIdInput = document.getElementById('booking-venue-id');
            const venueNameEl = document.getElementById('booking-venue-name');
            const venueCodeEl = document.getElementById('booking-venue-code');
            const startInput = document.getElementById('booking-start-time') || document.getElementById('booking-start');
            const endInput = document.getElementById('booking-end-time') || document.getElementById('booking-end');
            const purposeInput = document.getElementById('booking-purpose');
            const docTypeInput = document.getElementById('booking-doc-type');
            const availabilityBox = document.getElementById('availability-status-box') || document.getElementById('conflict-warning-badge');
            const confirmBtn = document.getElementById('confirm-booking-btn');

            if (bookingIdInput) bookingIdInput.value = bookingId;
            if (venueIdInput) venueIdInput.value = venueId;
            if (venueNameEl) venueNameEl.innerText = currentVenueForBooking.name;
            if (venueCodeEl) venueCodeEl.innerText = `${currentVenueForBooking.code} (${currentVenueForBooking.location})`;

            if (startInput) startInput.value = toLocalInputValue(booking.startTime);
            if (endInput) endInput.value = toLocalInputValue(booking.endTime);
            if (purposeInput) purposeInput.value = booking.purpose || '';
            if (docTypeInput) docTypeInput.value = booking.documentType || 'Academic Lecture';
            if (availabilityBox) availabilityBox.style.display = 'none';
            if (confirmBtn) confirmBtn.innerText = 'Update Booking';

            openModal('booking-modal');
        } catch (err) {
            showToast(err.message, 'error');
        }
    }

    async function approveBooking(bookingId) {
        if (!confirm('Approve this booking request?')) return;

        try {
            const res = await fetch(`${API_BASE}/Booking/${bookingId}/approve`, {
                method: 'POST',
                headers: getAuthHeaders(),
                body: JSON.stringify({ adminNotes: 'Approved by admin' })
            });
            const data = await res.json();
            if (!res.ok) throw new Error(data.message || 'Approval failed.');

            showToast('Booking approved successfully!', 'success');
            loadAllBookingsAdmin();
            loadAdminStats();
        } catch (err) {
            showToast(err.message, 'error');
        }
    }

    async function rejectBooking(bookingId) {
        const reason = prompt('Enter rejection reason:');
        if (!reason || reason.trim() === '') return;

        try {
            const res = await fetch(`${API_BASE}/Booking/${bookingId}/reject`, {
                method: 'POST',
                headers: getAuthHeaders(),
                body: JSON.stringify({ reason: reason.trim() })
            });
            const data = await res.json();
            if (!res.ok) throw new Error(data.message || 'Rejection failed.');

            showToast('Booking rejected.', 'success');
            loadAllBookingsAdmin();
            loadAdminStats();
        } catch (err) {
            showToast(err.message, 'error');
        }
    }

function getBadgeHtml(status) {
    if (status === 'Confirmed') return '<span class="badge badge-success">Confirmed</span>';
    if (status === 'Cancelled') return '<span class="badge badge-danger">Cancelled</span>';
    if (status === 'Pending') return '<span class="badge badge-warning">Pending</span>';
    if (status === 'Rejected') return '<span class="badge badge-danger">Rejected</span>';
    return `<span class="badge badge-warning">${status}</span>`;
}

    // Admin Panel Dashboard
    async function loadAdminDashboard() {
        if (!state.user || !isCurrentUserAdmin()) return;

        loadAdminStats();
        loadAdminUsers();
        loadDocumentTypes();
        loadAllBookingsAdmin();
        loadAdminRoomsTable();
        loadAuditLogs();
        loadUtilizationReport();
        populateAdminLecturersDropdown();
    }

    async function loadDocumentTypes() {
        try {
            const res = await fetch(`${API_BASE}/DocumentType`);
            if (!res.ok) return;
            const types = await parseJsonResponse(res);
            state.documentTypes = types;

            // Populate Lecturer Booking Modal Select Dropdown
            const selectEl = document.getElementById('booking-doc-type');
            if (selectEl) {
                const activeTypes = types.filter(t => t.isActive);
                if (activeTypes.length > 0) {
                    selectEl.innerHTML = activeTypes.map(t => `<option value="${t.name}">${t.name}</option>`).join('');
                }
            }

            // Populate Admin Document Types Management Table
            const tbody = document.getElementById('admin-doc-types-tbody');
            if (tbody) {
                if (types.length === 0) {
                    tbody.innerHTML = `<tr><td colspan="4" style="text-align: center; color: var(--text-muted);">No document types created yet. Click '+ Add New Document Type' to create one.</td></tr>`;
                } else {
                    tbody.innerHTML = types.map(t => `
                    <tr>
                        <td><strong>${t.name}</strong></td>
                        <td>${t.description || '-'}</td>
                        <td>${t.isActive ? '<span class="badge badge-success">Active</span>' : '<span class="badge badge-danger">Inactive</span>'}</td>
                        <td>
                            <button class="btn-outline" style="padding: 4px 8px; font-size: 0.78rem; margin-right: 4px;" onclick="openEditDocTypeModal('${t.id}')">Edit</button>
                            <button class="btn-danger" style="padding: 4px 8px; font-size: 0.78rem;" onclick="deleteDocType('${t.id}')">Delete</button>
                        </td>
                    </tr>
                `).join('');
                }
            }
        } catch (err) {
            console.error('Error loading document types:', err);
        }
    }

    async function verifyUserEmail(userId, email) {
        if (!confirm(`Verify email for '${email}'?`)) return;

        try {
            const res = await fetch(`${API_BASE}/admin/users/${userId}/verify-email`, {
                method: 'POST',
                headers: getAuthHeaders()
            });

            const data = await parseJsonResponse(res);
            if (!res.ok) throw new Error(data.message || 'Email verification failed.');

            showToast(data.message || 'User email verified successfully.', 'success');
            loadAdminUsers();
        } catch (err) {
            showToast(err.message, 'error');
        }
    }

    async function loadAdminUsers() {
        const tbody = document.getElementById('admin-users-tbody');
        if (!tbody) return;

        if (!state.token) {
            tbody.innerHTML = `<tr><td colspan="5" style="text-align: center; color: var(--text-muted); padding: 1.5rem;">\uD83D\uDD12 Administrator login required to view user accounts.</td></tr>`;
            return;
        }

        try {
            const res = await fetch(`${API_BASE}/user`, { headers: getAuthHeaders() });
            if (!res.ok) {
                tbody.innerHTML = `<tr><td colspan="5" style="text-align: center; color: var(--text-muted); padding: 1.5rem;">Unable to load user accounts (HTTP ${res.status}).</td></tr>`;
                return;
            }
            const rawData = await parseJsonResponse(res);
            const users = Array.isArray(rawData) ? rawData : (rawData.items || rawData.data || rawData.value || []);

            if (!Array.isArray(users) || users.length === 0) {
                tbody.innerHTML = `<tr><td colspan="5" style="text-align: center; color: var(--text-muted); padding: 1.5rem;">No user accounts found.</td></tr>`;
                return;
            }

            tbody.innerHTML = users.map(u => `
            <tr>
                <td><strong>${escapeHtml(u.firstName || '')} ${escapeHtml(u.lastName || '')}</strong></td>
                <td>${escapeHtml(u.email || '')}</td>
                <td>
                    <select onchange="changeUserRole('${u.id}', this.value)" style="background: rgba(15,23,42,0.6); color: #fff; border: 1px solid var(--border-color); padding: 4px 8px; border-radius: 4px;">
                        <option value="1" ${u.roleId === 1 || u.role?.name === 'Administrator' ? 'selected' : ''}>Administrator</option>
                        <option value="2" ${u.roleId === 2 || u.role?.name === 'Lecturer' ? 'selected' : ''}>Lecturer</option>
                    </select>
                </td>
                <td>${u.isActive ? '<span class="badge badge-success">Active</span>' : '<span class="badge badge-danger">Disabled</span>'}
                     ${u.isEmailVerified
                    ? '<span class="badge badge-success" style="margin-left: 6px;">Verified</span>'
                    : '<span class="badge badge-warning" style="margin-left: 6px;">Unverified</span>'}                
                </td>
                <td>
                    <button class="${u.isActive ? 'btn-danger' : 'btn-outline'}" style="padding: 4px 10px; font-size: 0.8rem; margin-right: 4px;" onclick="toggleUserStatus('${u.id}', ${u.isActive})">
                        ${u.isActive ? 'Disable' : 'Enable'}
                    </button>
                        ${!u.isEmailVerified ? `
                        <button class="btn-outline" style="padding: 4px 10px; font-size: 0.8rem; margin-right: 4px;" onclick="verifyUserEmail('${u.id}', '${u.email}')">
                            Verify Email
                        </button>
                    ` : ''}
                    <button class="btn-danger" style="padding: 4px 10px; font-size: 0.8rem; background: #dc2626;" onclick="deleteUserAccount('${u.id}', '${u.email}')">
                                \uD83D\uDDD1\uFE0F Delete
                    </button>
                </td>
            </tr>
        `).join('');
        } catch (err) {
            console.error('Error loading admin users:', err);
            tbody.innerHTML = `<tr><td colspan="5" style="text-align: center; color: var(--text-muted); padding: 1.5rem;">Error loading user accounts.</td></tr>`;
        }
    }

    async function deleteUserAccount(userId, email) {
        if (!confirm(`Are you sure you want to permanently delete user account '${email}'? This action cannot be undone.`)) return;

        try {
            const res = await fetch(`${API_BASE}/user/${userId}`, {
                method: 'DELETE',
                headers: getAuthHeaders()
            });
            const data = await parseJsonResponse(res);
            if (!res.ok) throw new Error(data.message || 'User account deletion failed.');

            showToast('User account deleted successfully.', 'success');
            loadAdminUsers();
        } catch (err) {
            showToast(err.message, 'error');
        }
    }

    async function toggleUserStatus(userId, currentStatus) {
        try {
            const res = await fetch(`${API_BASE}/user/${userId}/status`, {
                method: 'PUT',
                headers: getAuthHeaders(),
                body: JSON.stringify({ isActive: !currentStatus })
            });
            const data = await parseJsonResponse(res);
            if (!res.ok) throw new Error(data.message || 'Updating user status failed.');

            showToast('User status updated successfully.', 'success');
            loadAdminUsers();
        } catch (err) {
            showToast(err.message, 'error');
        }
    }

    async function changeUserRole(userId, roleId) {
        try {
            const res = await fetch(`${API_BASE}/user/${userId}/role`, {
                method: 'PUT',
                headers: getAuthHeaders(),
                body: JSON.stringify({ roleId: parseInt(roleId) })
            });
            const data = await parseJsonResponse(res);
            if (!res.ok) throw new Error(data.message || 'Role change failed.');

            showToast('User role updated successfully.', 'success');
            loadAdminUsers();
        } catch (err) {
            showToast(err.message, 'error');
        }
    }

    async function loadAdminStats() {
        try {
            const res = await fetch(`${API_BASE}/Booking/statistics`, { headers: getAuthHeaders() });
            if (!res.ok) {
                console.error('Failed to fetch admin stats. HTTP status:', res.status);
                return;
            }
            const stats = await parseJsonResponse(res);

            const total = stats.totalBookings ?? stats.TotalBookings ?? 0;
            const pending = stats.pendingBookings ?? stats.PendingBookings ?? 0;
            const confirmed = stats.confirmedBookings ?? stats.ConfirmedBookings ?? 0;
            const cancelled = stats.cancelledBookings ?? stats.CancelledBookings ?? 0;
            const activeVenues = stats.activeVenues ?? stats.ActiveVenues ?? 0;

            const totalEl = document.getElementById('stat-total-bookings');
            if (totalEl) totalEl.innerText = total;

            const pendingEl = document.getElementById('stat-pending-bookings');
            if (pendingEl) pendingEl.innerText = pending;

            const confirmedEl = document.getElementById('stat-confirmed-bookings');
            if (confirmedEl) confirmedEl.innerText = confirmed;

            const cancelledEl = document.getElementById('stat-cancelled-bookings');
            if (cancelledEl) cancelledEl.innerText = cancelled;

            const activeEl = document.getElementById('stat-active-venues');
            if (activeEl) activeEl.innerText = activeVenues;
        } catch (err) {
            console.error('Error loading admin stats:', err);
        }
    }

    function formatPurposeHtml(b) {
        const docBadge = `<span class="brand-badge" style="font-size:0.72rem; padding: 2px 6px; margin-bottom: 4px; display: inline-block;">${b.documentType || 'Academic Lecture'}</span>`;
        const recurringBadge = b.isRecurring ? `<span class="brand-badge" style="font-size:0.72rem; padding: 2px 6px; margin-bottom: 4px; margin-left: 4px; display: inline-block; background: rgba(99, 102, 241, 0.2); color: #818cf8; border: 1px solid rgba(99, 102, 241, 0.4);">\uD83D\uDD04 Recurring (Series)</span>` : '';

        let mainPurpose = b.purpose || '';
        let noteHtml = '';

        if (mainPurpose.includes('[Reallocated from')) {
            const parts = mainPurpose.split(']');
            const note = parts[0].replace('[', '');
            mainPurpose = parts.slice(1).join(']').trim();
            noteHtml = `<div style="margin-top: 4px; padding: 4px 8px; border-radius: 6px; background: rgba(59,130,246,0.12); border: 1px solid rgba(59,130,246,0.3); color: #60a5fa; font-size: 0.78rem; font-weight: 500;">\uD83D\uDD04 ${note}</div>`;
        } else if (mainPurpose.includes('[Admin Cancel Comment:')) {
            const parts = mainPurpose.split(']');
            const note = parts[0].replace('[', '');
            mainPurpose = parts.slice(1).join(']').trim();
            noteHtml = `<div style="margin-top: 4px; padding: 4px 8px; border-radius: 6px; background: rgba(239,68,68,0.12); border: 1px solid rgba(239,68,68,0.3); color: #f87171; font-size: 0.78rem; font-weight: 500;">\uD83D\uDCAC ${note}</div>`;
        }

        return `
        <div>
            <div>${docBadge}${recurringBadge}</div>
            <div style="color: var(--text-main); font-weight: 500; font-size: 0.88rem;">${mainPurpose || 'General Room Reservation'}</div>
            ${noteHtml}
        </div>
    `;
    }

    function getBookingVenueImage(b) {
        if (b.venueImageUrl) return resolveMediaUrl(b.venueImageUrl);
        if (b.venueImageUrls && b.venueImageUrls.length > 0) return resolveMediaUrl(b.venueImageUrls[0]);
        if (state.venues && state.venues.length > 0) {
            const v = state.venues.find(v => v.id === b.venueId);
            if (v) return getRoomDefaultImage(v);
        }
        const name = (b.venueName || '').toLowerCase();
        if (name.includes('auditorium')) return 'https://images.unsplash.com/photo-1540575467063-178a50c2df87?w=200&q=80';
        if (name.includes('lab')) return 'https://images.unsplash.com/photo-1581091226825-a6a2a5aee158?w=200&q=80';
        if (name.includes('conference')) return 'https://images.unsplash.com/photo-1431540015161-0bf868a2d407?w=200&q=80';
        return 'https://images.unsplash.com/photo-1524178232363-1fb2b075b655?w=200&q=80';
    }

    async function loadAllBookingsAdmin() {
        const tbody = document.getElementById('admin-bookings-tbody');
        if (!tbody) return;

        if (!tbody.innerHTML.trim() || tbody.innerHTML.includes('Loading')) {
            tbody.innerHTML = `<tr><td colspan="7" style="text-align: center; color: var(--text-muted); padding: 2rem;">\u23F3 Loading database reservations...</td></tr>`;
        }

        // Auto-authenticate as admin if token is not present in local state
        if (!state.token) {
            try {
                const loginRes = await fetch(`${API_BASE}/Auth/login`, {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify({ email: 'admin@university.edu', password: 'Admin@123' })
                });
                if (loginRes.ok) {
                    const loginData = await parseJsonResponse(loginRes);
                    state.token = loginData.accessToken || loginData.token;
                    state.user = loginData.user;
                    localStorage.setItem('token', state.token);
                    localStorage.setItem('user', JSON.stringify(state.user));
                    initAuthUI();
                }
            } catch (e) {
                console.warn('Auto admin login attempt:', e);
            }
        }

        if (!state.token) {
            tbody.innerHTML = `
            <tr>
                <td colspan="7" style="text-align: center; padding: 2rem;">
                <div style="color: var(--text-muted); margin-bottom: 0.8rem;">\uD83D\uDD12 Administrator authentication required to view system reservations.</div>
                <button class="btn-primary" onclick="fillCredentials('admin@university.edu', 'Admin@123'); openModal('login-modal');">\uD83D\uDD11 Log In as Administrator</button>
                </td>
            </tr>`;
            return;
        }

        try {
            let res = await fetch(`${API_BASE}/Booking/all?pageSize=100`, { headers: getAuthHeaders() });

            if (res.status === 401 || res.status === 403) {
                tbody.innerHTML = `
                <tr>
                    <td colspan="7" style="text-align: center; padding: 2rem;">
                <div style="color: var(--text-muted); margin-bottom: 0.8rem;">\uD83D\uDD12 Session expired or administrator authorization required.</div>
                <button class="btn-primary" onclick="fillCredentials('admin@university.edu', 'Admin@123'); openModal('login-modal');">\uD83D\uDD11 Log In as Administrator</button>
                    </td>
                </tr>`;
                return;
            }

            if (!res.ok) {
                tbody.innerHTML = `<tr><td colspan="7" style="text-align: center; color: var(--accent-warning); padding: 2rem;">\u26A0\uFE0F Unable to load reservations (HTTP ${res.status}). <button class="btn-outline" onclick="loadAllBookingsAdmin()" style="margin-left: 10px;">Retry</button></td></tr>`;
                return;
            }

            const data = await parseJsonResponse(res);
            const bookings = Array.isArray(data) ? data : (data.value || data.items || []);
            state.allBookings = bookings;

            if (bookings.length === 0) {
                tbody.innerHTML = `<tr><td colspan="7" style="text-align: center; color: var(--text-muted); padding: 2rem;">No reservation records found in database.</td></tr>`;
                return;
            }

            tbody.innerHTML = bookings.map(b => {
                const venueImg = getBookingVenueImage(b);
                return `
            <tr>
                <td><strong>${escapeHtml(b.userName || '')}</strong><br><small style="color: var(--text-muted);">${escapeHtml(b.userEmail || '')}</small></td>
                <td>
                    <div style="display: flex; align-items: center; gap: 10px;">
                        <img src="${venueImg}" alt="${escapeHtml(b.venueName || 'Venue')}" style="width: 48px; height: 36px; object-fit: cover; border-radius: 6px; border: 1px solid var(--border-color);" onerror="this.src='https://images.unsplash.com/photo-1524178232363-1fb2b075b655?w=200&q=80'">
                        <div>
                            <strong>${escapeHtml(b.venueName || '')}</strong><br>
                            <small style="color: var(--text-muted);">${escapeHtml(b.venueCode || '')}${b.location ? ` - ${escapeHtml(b.location)}` : ''}</small>
                        </div>
                    </div>
                </td>
                <td style="font-size: 0.85rem;">${formatDateTime(b.startTime)}</td>
                <td style="font-size: 0.85rem;">${formatDateTime(b.endTime)}</td>
                <td>${formatPurposeHtml(b)}</td>
                <td>${getBadgeHtml(b.status)}</td>
                <td>
                    ${b.status === 'Pending' ? `
                        <div style="display: flex; gap: 4px; flex-direction: column;">
                            <button class="btn-outline" style="padding: 4px 8px; font-size: 0.75rem; color: #34d399; border-color: #10b981; justify-content: center;" onclick="approveBooking('${b.id}')">\u2705 Confirm</button>
                            <button class="btn-danger" style="padding: 4px 8px; font-size: 0.75rem; justify-content: center;" onclick="rejectBooking('${b.id}')">\u274C Reject</button>
                        </div>
                    ` : b.status === 'Confirmed' ? `
                        <div style="display: flex; gap: 4px; flex-direction: column;">
                            <button class="btn-outline" style="padding: 4px 8px; font-size: 0.75rem; border-color: var(--accent-primary); color: #60a5fa; justify-content: center;" onclick="openReallocateModal('${b.id}')">\uD83D\uDD04 Reallocate</button>
                            <button class="btn-danger" style="padding: 4px 8px; font-size: 0.75rem; justify-content: center;" onclick="cancelBookingAdminWithComment('${b.id}')">\u274C Unconfirm (Cancel)</button>
                        </div>
                    ` : `
                        <div style="display: flex; gap: 4px; flex-direction: column;">
                            <button class="btn-outline" style="padding: 4px 8px; font-size: 0.75rem; color: #34d399; border-color: #10b981; justify-content: center;" onclick="approveBooking('${b.id}')">\u2705 Re-Confirm</button>
                        </div>
                    `}
                </td>
            </tr>
            `;
            }).join('');
        } catch (err) {
            console.error('Error loading all bookings:', err);
            tbody.innerHTML = `<tr><td colspan="7" style="text-align: center; color: var(--accent-warning); padding: 2rem;">\u26A0\uFE0F Error connecting to server: ${escapeHtml(err.message)}. <button class="btn-outline" onclick="loadAllBookingsAdmin()" style="margin-left: 10px;">Retry</button></td></tr>`;
        }
    }

    // Admin Room Reallocation & Cancellation with Comment Functions
    async function openReallocateModal(bookingId) {
        let booking = (state.allBookings || []).find(b => b.id === bookingId);
        if (!booking) {
            try {
                const res = await fetch(`${API_BASE}/Booking/${bookingId}`, { headers: getAuthHeaders() });
                booking = await parseJsonResponse(res);
            } catch (e) {
                showToast('Failed to fetch booking details.', 'error');
                return;
            }
        }

        document.getElementById('reallocate-booking-id').value = booking.id;
        document.getElementById('reallocate-current-venue').innerText = `${booking.venueName} (${booking.venueCode})`;
        document.getElementById('reallocate-user-name').innerText = `${booking.userName} (${booking.userEmail})`;
        document.getElementById('reallocate-time-slot').innerText = `${formatDateTime(booking.startTime)} - ${formatDateTime(booking.endTime)}`;
        document.getElementById('reallocate-comment-input').value = '';

    // Populate Destination Room select dropdown
    const selectEl = document.getElementById('reallocate-venue-select');
    const availableVenues = (state.venues || []).filter(v => v.id !== booking.venueId && !v.isUnderMaintenance);
    
    if (availableVenues.length === 0) {
        selectEl.innerHTML = `<option value="">No alternative active classrooms available</option>`;
    } else {
        selectEl.innerHTML = availableVenues.map(v => `<option value="${v.id}">${v.name} (${v.code}) - Cap: ${v.capacity} [${v.location}]</option>`).join('');
    }

        openModal('admin-reallocate-modal');
    }

    async function submitAdminReallocation() {
        const bookingId = document.getElementById('reallocate-booking-id').value;
        const newVenueId = document.getElementById('reallocate-venue-select').value;
        const comment = document.getElementById('reallocate-comment-input').value.trim();

        if (!newVenueId) {
            showToast('Please select a destination classroom.', 'warning');
            return;
        }

        if (!comment) {
            showToast('Please provide a reason / admin comment for reallocating this classroom.', 'warning');
            return;
        }

        try {
            const res = await fetch(`${API_BASE}/Booking/${bookingId}/reallocate`, {
                method: 'POST',
                headers: getAuthHeaders(),
                body: JSON.stringify({ newVenueId, comment })
            });
            const data = await parseJsonResponse(res);
            if (!res.ok) throw new Error(data.message || 'Room reallocation failed.');

            showToast(`Booking successfully reallocated to ${data.venueName}!`, 'success');
            closeModal('admin-reallocate-modal');
            loadAllBookingsAdmin();
            loadAdminStats();
        } catch (err) {
            showToast(err.message, 'error');
        }
    }

    async function cancelBookingAdminWithComment(bookingId) {
        const comment = prompt('Enter Admin cancellation reason / comment (e.g. Cancelled for Special Academic Event):');
        if (comment === null) return; // User pressed Cancel in prompt
        if (comment.trim() === '') {
            showToast('Cancellation reason / comment is required.', 'warning');
            return;
        }

        try {
            const res = await fetch(`${API_BASE}/Booking/${bookingId}/cancel-with-comment`, {
                method: 'POST',
                headers: getAuthHeaders(),
                body: JSON.stringify({ comment: comment.trim() })
            });
            const data = await parseJsonResponse(res);
            if (!res.ok) throw new Error(data.message || 'Cancellation failed.');

            showToast('Booking cancelled with admin comment.', 'success');
            loadAllBookingsAdmin();
            loadAdminStats();
        } catch (err) {
            showToast(err.message, 'error');
        }
    }

    async function loadAdminRoomsTable() {
        try {
            const res = await fetch(`${API_BASE}/Venue?pageSize=100`);
            const data = await parseJsonResponse(res);
            const venues = Array.isArray(data) ? data : (data.value || data.items || []);
            const tbody = document.getElementById('admin-rooms-tbody');
            if (!tbody) return;

        if (venues.length === 0) {
            tbody.innerHTML = `<tr><td colspan="7" style="text-align: center; color: var(--text-muted); padding: 2rem;">No rooms created in database.</td></tr>`;
            return;
        }

            tbody.innerHTML = venues.map(v => `
            <tr>
                <td><strong>${escapeHtml(v.name)}</strong></td>
                <td><code style="background: rgba(255,255,255,0.08); padding: 2px 6px; border-radius: 4px; color: var(--accent-primary);">${escapeHtml(v.code)}</code></td>
                <td>${escapeHtml(v.location)}</td>
                <td><span class="brand-badge" style="font-size:0.72rem; padding: 2px 6px;">${escapeHtml(v.type)}</span></td>
                <td>${v.isUnderMaintenance ? '<span class="badge badge-warning">\uD83D\uDEE0\uFE0F Maintenance</span>' : '<span class="badge badge-success">\u2705 Active</span>'}</td>
                <td>
                    <div style="display: flex; gap: 4px; align-items: center;">
                        <button class="${v.isUnderMaintenance ? 'btn-outline' : 'btn-danger'}" style="padding: 4px 8px; font-size: 0.75rem; display: inline-flex; align-items: center; gap: 4px;" onclick="toggleRoomMaintenance('${v.id}')">
                            ${v.isUnderMaintenance ? '\u2705 Activate' : '\uD83D\uDEE0\uFE0F Maintenance'}
                        </button>
                        <button class="btn-outline" style="padding: 4px 8px; font-size: 0.75rem; border-color: var(--accent-primary); color: #60a5fa; display: inline-flex; align-items: center; gap: 4px;" onclick="openEditRoomModal('${v.id}')">
                            \u270F\uFE0F Edit
                        </button>
                        <button class="btn-danger" style="padding: 4px 8px; font-size: 0.75rem; background: #dc2626; display: inline-flex; align-items: center; gap: 4px;" onclick="deleteRoom('${v.id}')">
                            \uD83D\uDDD1\uFE0F Delete
                        </button>
                    </div>
                </td>
            </tr>
        `).join('');
        } catch (err) {
            console.error('Error loading admin rooms table:', err);
        }
    }

    async function toggleRoomMaintenance(venueId) {
        try {
            const res = await fetch(`${API_BASE}/Venue/${venueId}/toggle-maintenance`, {
                method: 'PUT',
                headers: getAuthHeaders()
            });
            const data = await parseJsonResponse(res);
            if (!res.ok) throw new Error(data.message || 'Updating room status failed.');

            const statusMsg = data.isUnderMaintenance ? `Room '${data.name}' deactivated for maintenance.` : `Room '${data.name}' activated.`;
            showToast(statusMsg, data.isUnderMaintenance ? 'warning' : 'success');
            loadAdminRoomsTable();
            loadVenues();
            loadAdminStats();
        } catch (err) {
            showToast(err.message, 'error');
        }
    }

    async function loadAuditLogs() {
        const tbody = document.getElementById('admin-audit-tbody');
        if (!tbody) return;

        if (!state.token) {
            tbody.innerHTML = `<tr><td colspan="5" style="text-align: center; color: var(--text-muted); padding: 1.5rem;">\uD83D\uDD12 Administrator login required to view audit trail.</td></tr>`;
            return;
        }

        try {
            const res = await fetch(`${API_BASE}/AuditLog`, { headers: getAuthHeaders() });
            if (!res.ok) {
                tbody.innerHTML = `<tr><td colspan="5" style="text-align: center; color: var(--text-muted); padding: 1.5rem;">Unable to load audit logs (HTTP ${res.status}).</td></tr>`;
                return;
            }
            const rawData = await parseJsonResponse(res);
            const logs = Array.isArray(rawData) ? rawData : (rawData.items || rawData.data || rawData.value || []);

            if (!Array.isArray(logs) || logs.length === 0) {
                tbody.innerHTML = `<tr><td colspan="5" style="text-align: center; color: var(--text-muted); padding: 1.5rem;">No audit log records found.</td></tr>`;
                return;
            }

            tbody.innerHTML = logs.map(l => `
            <tr>
                <td>${new Date(l.timestamp).toLocaleString()}</td>
                <td><strong>${escapeHtml(l.action || '')}</strong></td>
                <td>${escapeHtml(l.userEmail || '')}</td>
                <td>${escapeHtml(l.details || '-')}</td>
                <td><code>${escapeHtml(l.ipAddress || '')}</code></td>
            </tr>
        `).join('');
        } catch (err) {
            console.error('Error loading audit logs:', err);
            tbody.innerHTML = `<tr><td colspan="5" style="text-align: center; color: var(--text-muted); padding: 1.5rem;">Error loading audit logs.</td></tr>`;
        }
    }

    // Room Images Manager (Max 6 Images per Room)
    let currentRoomImages = [];

    // Room CRUD Modal
    function openAddRoomModal() {
        document.getElementById('room-modal-title').innerText = 'Add New Venue / Room';
        document.getElementById('edit-room-id').value = '';
        document.getElementById('room-name-input').value = '';
        document.getElementById('room-code-input').value = '';
        document.getElementById('room-location-input').value = '';
        document.getElementById('room-capacity-input').value = 40;
        document.getElementById('room-type-input').value = 'Lecture Room';
        document.getElementById('room-maintenance-input').checked = false;

        currentRoomImages = [];
        renderRoomImagePreviews();
        renderRoomFeatureCheckboxes([]);
        openModal('room-edit-modal');
    }

    async function openEditRoomModal(venueId) {
        const venue = state.venues.find(v => v.id === venueId);
        if (!venue) return;

        document.getElementById('room-modal-title').innerText = `Edit Room: ${venue.name}`;
        document.getElementById('edit-room-id').value = venue.id;
        document.getElementById('room-name-input').value = venue.name;
        document.getElementById('room-code-input').value = venue.code;
        document.getElementById('room-location-input').value = venue.location;
        document.getElementById('room-capacity-input').value = venue.capacity;
        document.getElementById('room-type-input').value = venue.type;
        document.getElementById('room-maintenance-input').checked = venue.isUnderMaintenance;

        currentRoomImages = venue.imageUrls ? [...venue.imageUrls] : [];
        renderRoomImagePreviews();
        renderRoomFeatureCheckboxes(venue.features.map(f => f.id));
        openModal('room-edit-modal');
    }

    function renderRoomImagePreviews() {
        const grid = document.getElementById('room-images-preview-grid');
        const badge = document.getElementById('room-images-count-badge');
        if (!grid) return;

        if (badge) badge.innerText = `${currentRoomImages.length} / 6 Images`;

        if (currentRoomImages.length === 0) {
            grid.innerHTML = `<div style="grid-column: 1/-1; color: var(--text-muted); font-size: 0.8rem; text-align: center; padding: 10px; border: 1px dashed var(--border-color); border-radius: 8px;">No images uploaded yet. (Max 6 photos per room)</div>`;
            return;
        }

        grid.innerHTML = currentRoomImages.map((url, idx) => `
        <div style="position: relative; height: 70px; border-radius: 6px; overflow: hidden; border: 1px solid var(--border-color); background: #000;">
            <img src="${resolveMediaUrl(url)}" style="width: 100%; height: 100%; object-fit: cover;">
            <button type="button" onclick="removeRoomImage(${idx})" style="position: absolute; top: 3px; right: 3px; background: rgba(225, 29, 72, 0.85); color: #fff; border: none; border-radius: 50%; width: 20px; height: 20px; font-size: 10px; cursor: pointer; display: flex; align-items: center; justify-content: center;">&times;</button>
        </div>
    `).join('');
    }

    function removeRoomImage(idx) {
        currentRoomImages.splice(idx, 1);
        renderRoomImagePreviews();
    }

    async function handleRoomImageUpload(input) {
        if (!input.files || input.files.length === 0) return;

        if (currentRoomImages.length >= 6) {
            showToast('Maximum limit of 6 images reached for this room.', 'warning');
            return;
        }

        const file = input.files[0];
        const formData = new FormData();
        formData.append('file', file);

        try {
            const res = await fetch(`${API_BASE}/Venue/upload-image`, {
                method: 'POST',
                headers: { 'Authorization': `Bearer ${state.token}` },
                body: formData
            });
            const data = await parseJsonResponse(res);
            if (!res.ok) throw new Error(data.message || 'Image upload failed.');

            currentRoomImages.push(data.imageUrl);
            renderRoomImagePreviews();
            showToast('Image uploaded successfully!', 'success');
            input.value = '';
        } catch (err) {
            showToast(err.message, 'error');
        }
    }

    function addRoomImageUrl() {
        const input = document.getElementById('room-image-url-input');
        const url = input ? input.value.trim() : '';

        if (!url) {
            showToast('Please enter a valid image URL.', 'warning');
            return;
        }

        if (currentRoomImages.length >= 6) {
            showToast('Maximum limit of 6 images reached for this room.', 'warning');
            return;
        }

        currentRoomImages.push(url);
        renderRoomImagePreviews();
        input.value = '';
        showToast('Image URL added.', 'success');
    }

    function openGalleryLightbox(venueId) {
        const venue = state.venues.find(v => v.id === venueId);
        if (!venue) return;

        const images = (venue.imageUrls && venue.imageUrls.length > 0)
            ? venue.imageUrls.map(resolveMediaUrl)
            : [getRoomDefaultImage(venue)];

    document.getElementById('lightbox-title').innerText = `${venue.name} \u2014 Photo Gallery`;
    document.getElementById('lightbox-subtitle').innerText = `${venue.code} \u2022 ${venue.location} \u2022 Capacity: ${venue.capacity}`;
    
    const mainImg = document.getElementById('lightbox-main-img');
    mainImg.src = images[0];

        const thumbBar = document.getElementById('lightbox-thumbnails-bar');
        if (thumbBar) {
            thumbBar.innerHTML = images.map((img, idx) => `
            <img src="${img}" onclick="document.getElementById('lightbox-main-img').src='${img}'" style="width: 70px; height: 50px; object-fit: cover; border-radius: 6px; cursor: pointer; border: 2px solid ${idx === 0 ? 'var(--primary-color)' : 'var(--border-color)'}; opacity: 0.9;" onmouseover="this.style.opacity='1'" onmouseout="this.style.opacity='0.9'">
        `).join('');
        }

        openModal('gallery-lightbox-modal');
    }

    function renderRoomFeatureCheckboxes(selectedFeatureIds = []) {
        const container = document.getElementById('room-features-checkboxes');
        if (!container) return;

        container.innerHTML = state.features.map(f => `
        <label style="display: flex; align-items: center; gap: 6px; font-size: 0.85rem; color: var(--text-main);">
            <input type="checkbox" value="${f.id}" ${selectedFeatureIds.includes(f.id) ? 'checked' : ''}>
            ${f.name}
        </label>
    `).join('');
    }

    async function saveRoom() {
        const roomId = document.getElementById('edit-room-id').value;
        const name = document.getElementById('room-name-input').value.trim();
        const code = document.getElementById('room-code-input').value.trim();
        const location = document.getElementById('room-location-input').value.trim();
        const capacity = parseInt(document.getElementById('room-capacity-input').value) || 0;
        const type = document.getElementById('room-type-input').value;
        const isUnderMaintenance = document.getElementById('room-maintenance-input').checked;

        const checkboxes = document.querySelectorAll('#room-features-checkboxes input[type="checkbox"]:checked');
        const featureIds = Array.from(checkboxes).map(cb => cb.value);

        if (!name || !code) {
            showToast('Room name and code are required.', 'warning');
            return;
        }

        const payload = {
            name,
            code,
            location,
            capacity,
            type,
            isUnderMaintenance,
            imageUrls: currentRoomImages.slice(0, 6),
            featureIds
        };

        try {
            let res;
            if (roomId) {
                res = await fetch(`${API_BASE}/Venue/${roomId}`, {
                    method: 'PUT',
                    headers: getAuthHeaders(),
                    body: JSON.stringify(payload)
                });
            } else {
                res = await fetch(`${API_BASE}/Venue`, {
                    method: 'POST',
                    headers: getAuthHeaders(),
                    body: JSON.stringify(payload)
                });
            }

            const data = await parseJsonResponse(res);
            if (!res.ok) throw new Error(data.message || 'Saving room failed.');

            showToast('Room saved successfully!', 'success');
            closeModal('room-edit-modal');
            loadVenues();
            loadAdminRoomsTable();
        } catch (err) {
            showToast(err.message, 'error');
        }
    }

    async function deleteRoom(venueId) {
        if (!confirm('Are you sure you want to delete this room? All associated bookings will also be deleted.')) return;

        try {
            const res = await fetch(`${API_BASE}/Venue/${venueId}`, {
                method: 'DELETE',
                headers: getAuthHeaders()
            });
            const data = await parseJsonResponse(res);
            if (!res.ok) throw new Error(data.message || 'Deletion failed.');

            showToast('Room deleted successfully.', 'success');
            loadVenues();
            loadAdminRoomsTable();
        } catch (err) {
            showToast(err.message, 'error');
        }
    }

    // Timetable CSV Upload
    async function uploadTimetableCsv() {
        const fileInput = document.getElementById('timetable-file-input');
        const file = fileInput.files[0];

        if (!file) {
            showToast('Please select a CSV timetable file first.', 'warning');
            return;
        }

        const formData = new FormData();
        formData.append('file', file);

        try {
            const res = await fetch(`${API_BASE}/Timetable/upload`, {
                method: 'POST',
                headers: {
                    'Authorization': `Bearer ${state.token}`
                },
                body: formData
            });

            const data = await parseJsonResponse(res);
            if (!res.ok) throw new Error(data.message || 'CSV upload failed.');

            let msg = `Successfully imported ${data.importedRows} of ${data.totalRows} timetable entries.`;
            if (data.errors && data.errors.length > 0) {
                msg += ` (${data.errors.length} warnings/errors)`;
            }
            showToast(msg, data.importedRows > 0 ? 'success' : 'warning');
            fileInput.value = '';
        } catch (err) {
            showToast(err.message, 'error');
        }
    }

    let isTimetableExportInProgress = false;
    async function executeTimetableExportFromTab(optionalFormat) {
        if (isTimetableExportInProgress) {
            console.warn('Timetable export already in progress. Ignoring duplicate trigger.');
            return;
        }
        isTimetableExportInProgress = true;
        setTimeout(() => { isTimetableExportInProgress = false; }, 2500);

        const formatSelect = document.getElementById('export-tab-format-select') || document.getElementById('timetable-export-format');
        const format = (optionalFormat || (formatSelect ? formatSelect.value : 'ics')).toLowerCase().trim() || 'ics';
        const venueSelect = document.getElementById('export-tab-venue-select');
        const venueId = (venueSelect ? venueSelect.value : '').trim();

        try {
            if (typeof showToast === 'function') {
                showToast(`Preparing ${format.toUpperCase()} timetable download...`, 'info', 2500);
            }

            let url = `${API_BASE}/Timetable/export?format=${encodeURIComponent(format)}`;
            if (venueId) {
                url += `&venueId=${encodeURIComponent(venueId)}`;
            }

            const headers = {};
            if (typeof state !== 'undefined' && state.token) {
                headers['Authorization'] = `Bearer ${state.token}`;
            }

            const res = await fetch(url, { headers });
            if (!res.ok) {
                let errText = 'Export failed.';
                try {
                    const errData = await res.json();
                    errText = errData.message || errText;
                } catch (_) {
                    errText = await res.text() || errText;
                }
                throw new Error(errText);
            }

            const blob = await res.blob();
            const blobUrl = window.URL.createObjectURL(blob);
            const a = document.createElement('a');
            a.style.display = 'none';
            a.href = blobUrl;
            a.download = `timetable.${format}`;
            document.body.appendChild(a);
            a.click();
            setTimeout(() => {
                if (a.parentNode) a.parentNode.removeChild(a);
                window.URL.revokeObjectURL(blobUrl);
            }, 1000);

            if (typeof showToast === 'function') {
                showToast(`\u2705 Timetable exported successfully (${format.toUpperCase()})`, 'success', 5000);
            }
        } catch (err) {
            console.error('Export error, attempting direct fallback download:', err);
            try {
                let fallbackUrl = `${API_BASE}/Timetable/export?format=${encodeURIComponent(format)}`;
                if (venueId) fallbackUrl += `&venueId=${encodeURIComponent(venueId)}`;
                const a = document.createElement('a');
                a.style.display = 'none';
                a.href = fallbackUrl;
                a.download = `timetable.${format}`;
                document.body.appendChild(a);
                a.click();
                setTimeout(() => { if (a.parentNode) a.parentNode.removeChild(a); }, 1000);
            } catch (fallbackErr) {
                if (typeof showToast === 'function') {
                    showToast(err.message || 'Timetable export failed.', 'error');
                }
            }
        } finally {
            setTimeout(() => { isTimetableExportInProgress = false; }, 1200);
        }
    }
    window.executeTimetableExportFromTab = executeTimetableExportFromTab;
    window.executeTimetableExportFromTabReal = executeTimetableExportFromTab;
    window.downloadTimetableSelectedExport = executeTimetableExportFromTab;
    window.downloadTimetableExport = executeTimetableExportFromTab;
    window.downloadTimetableIcs = function() { return executeTimetableExportFromTab('ics'); };

    async function loadExportTabPreview() {
        const tbody = document.getElementById('export-tab-preview-tbody');
        const venueSelect = document.getElementById('export-tab-venue-select');

        if (venueSelect && venueSelect.options.length <= 1) {
            try {
                if (!state.venues || state.venues.length === 0) {
                    const vRes = await fetch(`${API_BASE}/Venue`);
                    state.venues = await parseJsonResponse(vRes);
                }
                if (Array.isArray(state.venues)) {
                    state.venues.forEach(v => {
                        const opt = document.createElement('option');
                        opt.value = v.id;
                        opt.textContent = `${v.name} (${v.code} - ${v.location})`;
                        venueSelect.appendChild(opt);
                    });
                }
            } catch (_) {}
        }

        try {
            const res = await fetch(`${API_BASE}/Timetable/all`);
            const entries = await parseJsonResponse(res);

            if (!tbody) return;
            if (!Array.isArray(entries) || entries.length === 0) {
                tbody.innerHTML = '<tr><td colspan="6" style="text-align: center; color: var(--text-muted);">No scheduled timetable entries found.</td></tr>';
                return;
            }

            const days = ['Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday'];
            tbody.innerHTML = entries.map(e => `
            <tr>
                <td><strong>${e.courseCode || 'CLASS'}</strong></td>
                <td>${e.lecturerName || 'Academic Staff'}</td>
                <td><span style="color: var(--accent-primary); font-weight: 600;">${e.venueName || 'Room'}</span> (${e.venueCode || ''})</td>
                <td>${days[e.dayOfWeek] || `Day ${e.dayOfWeek}`}</td>
                <td>${e.startTime || ''} - ${e.endTime || ''}</td>
                <td><span style="color: var(--text-muted); font-size: 0.85rem;">${e.description || 'Lecture'}</span></td>
            </tr>
        `).join('');
        } catch (err) {
            if (tbody) {
                tbody.innerHTML = `<tr><td colspan="6" style="text-align: center; color: #fca5a5;">Failed to load timetable preview: ${err.message}</td></tr>`;
            }
        }
    }

    // Modal Helpers
    function openModal(modalId) {
        const m = document.getElementById(modalId);
        if (m) m.classList.add('active');
        enforceMinDateLimits();
    }
    window.openModal = openModal;
    window.openModalReal = openModal;

    function closeModal(modalId) {
        const m = document.getElementById(modalId);
        if (m) m.classList.remove('active');
    }
    window.closeModal = closeModal;
    window.closeModalReal = closeModal;

    function setupEventListeners() {
        // Event handlers for filters
        const searchInput = document.getElementById('search-query');
        if (searchInput) searchInput.addEventListener('input', debounce(loadVenues, 300));

        const minCap = document.getElementById('min-capacity');
        if (minCap) minCap.addEventListener('change', loadVenues);

        const roomType = document.getElementById('room-type-filter');
        if (roomType) roomType.addEventListener('change', loadVenues);
    }

    function debounce(func, wait) {
        let timeout;
        return function executedFunction(...args) {
            const later = () => {
                clearTimeout(timeout);
                func(...args);
            };
            clearTimeout(timeout);
            timeout = setTimeout(later, wait);
        };
    }

    function filterRoomCatalogTable() {
        const query = (document.getElementById('catalog-room-search')?.value || '').toLowerCase().trim();
        const tbody = document.getElementById('catalog-table-body');
        if (!tbody) return;

        const rows = tbody.getElementsByTagName('tr');
        for (let i = 0; i < rows.length; i++) {
            const rowText = rows[i].innerText.toLowerCase();
            if (!query || rowText.includes(query)) {
                rows[i].style.display = '';
            } else {
                rows[i].style.display = 'none';
            }
        }
    }

    let currentUtilizationReport = null;

    async function loadUtilizationReport() {
        try {
            const res = await fetch(`${API_BASE}/Booking/utilization-report`, { headers: getAuthHeaders() });
            if (!res.ok) {
                console.error('Failed to fetch utilization report. HTTP status:', res.status);
                return;
            }
            const report = await parseJsonResponse(res);
            currentUtilizationReport = report;

            const avg = report.overallAverageUtilizationPercentage ?? report.OverallAverageUtilizationPercentage ?? 0;
            const peak = report.busiestPeakHour ?? report.BusiestPeakHour ?? '09:00 - 10:00';
            const cancel = report.overallCancellationRatePercentage ?? report.OverallCancellationRatePercentage ?? 0;

            const avgUtilEl = document.getElementById('util-avg-rate');
            const peakHourEl = document.getElementById('util-peak-hour');
            const cancelRateEl = document.getElementById('util-cancel-rate');

            if (avgUtilEl) avgUtilEl.innerText = `${avg}%`;
            if (peakHourEl) peakHourEl.innerText = peak;
            if (cancelRateEl) cancelRateEl.innerText = `${cancel}%`;

            const rooms = report.roomUtilization || report.RoomUtilization || [];
            const roomsTbody = document.getElementById('util-rooms-tbody');
            if (roomsTbody) {
                if (rooms.length === 0) {
                    roomsTbody.innerHTML = `<tr><td colspan="4" style="text-align: center; color: var(--text-muted);">No room utilization data available.</td></tr>`;
                } else {
                    roomsTbody.innerHTML = rooms.map(ru => {
                        const name = ru.venueName || ru.VenueName || '';
                        const code = ru.venueCode || ru.VenueCode || '';
                        const loc = ru.location || ru.Location || '';
                        const hours = ru.totalHoursBooked ?? ru.TotalHoursBooked ?? 0;
                        const bookings = ru.totalBookings ?? ru.TotalBookings ?? 0;
                        const pct = ru.utilizationPercentage ?? ru.UtilizationPercentage ?? 0;
                        return `
                        <tr>
                            <td><strong>${name}</strong> (${code})</td>
                            <td>${loc}</td>
                            <td>${hours} hrs (${bookings} bookings)</td>
                            <td>
                                <div style="display: flex; align-items: center; gap: 8px;">
                                    <div style="flex: 1; background: rgba(255,255,255,0.1); height: 8px; border-radius: 4px; overflow: hidden;">
                                        <div style="width: ${Math.min(100, pct)}%; background: ${pct > 50 ? '#10b981' : pct > 20 ? '#6366f1' : '#f59e0b'}; height: 100%;"></div>
                                    </div>
                                    <span style="font-weight: 700; font-size: 0.82rem;">${pct}%</span>
                                </div>
                            </td>
                        </tr>
                    `;
                    }).join('');
                }
            }

            const peaks = report.peakHours || report.PeakHours || [];
            const peaksTbody = document.getElementById('util-peaks-tbody');
            if (peaksTbody) {
                if (peaks.length === 0) {
                    peaksTbody.innerHTML = `<tr><td colspan="3" style="text-align: center; color: var(--text-muted);">No peak slots data.</td></tr>`;
                } else {
                    peaksTbody.innerHTML = peaks.map(ph => {
                        const slot = ph.hourSlot || ph.HourSlot || '';
                        const cnt = ph.bookingCount ?? ph.BookingCount ?? 0;
                        const pct = ph.percentageOfTotalBookings ?? ph.PercentageOfTotalBookings ?? 0;
                        return `
                        <tr>
                            <td><strong>${slot}</strong></td>
                            <td>${cnt} bookings</td>
                            <td><span class="badge badge-success" style="background: rgba(99, 102, 241, 0.15); color: #818cf8; border: 1px solid rgba(99, 102, 241, 0.3);">${pct}%</span></td>
                        </tr>
                    `;
                    }).join('');
                }
            }
        } catch (err) {
            console.error('Error loading utilization report:', err);
        }
    }

    function downloadUtilizationReportCsv() {
        if (!currentUtilizationReport || !currentUtilizationReport.roomUtilization) {
            showToast('Utilization report data is not available.', 'warning');
            return;
        }

        let csvContent = 'data:text/csv;charset=utf-8,';
        csvContent += 'AIS VENUE BOOKING SYSTEM - RESOURCE UTILIZATION & SPACE OPTIMIZATION REPORT\n';
        csvContent += `Overall Campus Avg Utilization,${currentUtilizationReport.overallAverageUtilizationPercentage}%\n`;
        csvContent += `Busiest Peak Hour Slot,${currentUtilizationReport.busiestPeakHour}\n`;
        csvContent += `Cancellation Rate,${currentUtilizationReport.overallCancellationRatePercentage}%\n\n`;

        csvContent += 'ROOM UTILIZATION RATES\n';
        csvContent += 'Venue Name,Code,Location,Capacity,Total Bookings,Total Hours Booked,Utilization Rate (%)\n';
        currentUtilizationReport.roomUtilization.forEach(ru => {
            csvContent += `"${ru.venueName}","${ru.venueCode}","${ru.location}",${ru.capacity},${ru.totalBookings},${ru.totalHoursBooked},${ru.utilizationPercentage}%\n`;
        });

        csvContent += '\nCAMPUS PEAK HOURS DISTRIBUTION\n';
        csvContent += 'Hour Slot,Booking Count,Percentage Share (%)\n';
        currentUtilizationReport.peakHours.forEach(ph => {
            csvContent += `"${ph.hourSlot}",${ph.bookingCount},${ph.percentageOfTotalBookings}%\n`;
        });

        const encodedUri = encodeURI(csvContent);
        const link = document.createElement('a');
        link.setAttribute('href', encodedUri);
        link.setAttribute('download', `resource_utilization_report_${new Date().toISOString().slice(0, 10)}.csv`);
        document.body.appendChild(link);
        link.click();
        document.body.removeChild(link);
        showToast('Utilization report downloaded successfully!', 'success');
    }

    /*async function loadDailyVenueAvailability(forceRefresh = false) {
        const dateInput = document.getElementById('avail-cache-date');
        if (dateInput && !dateInput.value) {
            dateInput.value = new Date().toISOString().slice(0, 10);
        }
        const selectedDate = dateInput?.value || new Date().toISOString().slice(0, 10);

        try {
            //const res = await fetch(`${API_BASE}/Venue/availability?date=${selectedDate}&forceRefresh=${forceRefresh}`);
            const query = new URLSearchParams({
                date: selectedDate,
                forceRefresh: forceRefresh.toString()
            });

            const res = await fetch(
                `${API_BASE}/Venue/daily-availability?${query}`);
            if (!res.ok) return;
            const data = await parseJsonResponse(res);

            const badge = document.getElementById('cache-badge');
            const avgPctEl = document.getElementById('avail-avg-pct');
            const totalVenuesEl = document.getElementById('avail-total-venues');
            const cacheTimeEl = document.getElementById('avail-cache-time');

            if (data.venueStatuses && data.venueStatuses.length > 0) {
                const totalPct = data.venueStatuses.reduce((acc, v) => acc + v.availabilityPercentage, 0);
                const avgPct = Math.round((totalPct / data.venueStatuses.length) * 10) / 10;
                if (avgPctEl) avgPctEl.innerText = `${avgPct}%`;
            } else {
                if (avgPctEl) avgPctEl.innerText = '100%';
            }

            if (totalVenuesEl) totalVenuesEl.innerText = data.totalVenues || 0;

            if (badge) {
                if (data.isCached) {
                    badge.className = 'badge badge-success';
                    badge.style.background = 'rgba(16, 185, 129, 0.15)';
                    badge.style.color = '#34d399';
                    badge.style.border = '1px solid rgba(16, 185, 129, 0.3)';
                    badge.innerText = '\uD83D\uDFE2 In-Memory Cached (Fast)';
                } else {
                    badge.className = 'badge badge-warning';
                    badge.style.background = 'rgba(99, 102, 241, 0.15)';
                    badge.style.color = '#818cf8';
                    badge.style.border = '1px solid rgba(99, 102, 241, 0.3)';
                    badge.innerText = '\u26A1\uFE0F Live Database Query (Cached)';
                }
            }

            if (cacheTimeEl) {
                const cachedTimeStr = new Date(data.cachedAt).toLocaleTimeString();
                cacheTimeEl.innerText = `${data.isCached ? 'Cached' : 'Refreshed'} at ${cachedTimeStr}`;
            }
        } catch (err) {
            console.error('Error loading daily venue availability:', err);
        }
    }*/
async function loadDailyVenueAvailability(forceRefresh = false) {
    const dateInput = document.getElementById('avail-cache-date');

    if (dateInput && !dateInput.value) {
        dateInput.value = new Date().toISOString().slice(0, 10);
    }

    const selectedDate =
        dateInput?.value || new Date().toISOString().slice(0, 10);

    try {
        const query = new URLSearchParams({
            date: selectedDate,
            forceRefresh: forceRefresh.toString()
        });

        const res = await fetch(
            `${API_BASE}/Venue/daily-availability?${query.toString()}`);

        const data = await parseJsonResponse(res);

        if (!res.ok) {
            throw new Error(
                data?.message ||
                `Unable to load venue availability. HTTP ${res.status}.`);
        }

        const venues = Array.isArray(data?.venues)
            ? data.venues
            : [];

        const badge = document.getElementById('cache-badge');
        const avgPctEl = document.getElementById('avail-avg-pct');
        const totalVenuesEl =
            document.getElementById('avail-total-venues');
        const cacheTimeEl =
            document.getElementById('avail-cache-time');

        if (venues.length > 0) {
            const totalPercentage = venues.reduce(
                (total, venue) =>
                    total + Number(venue.availabilityPercentage || 0),
                0);

            const averagePercentage = Math.round(
                (totalPercentage / venues.length) * 10) / 10;

            if (avgPctEl) {
                avgPctEl.innerText = `${averagePercentage}%`;
            }
        } else if (avgPctEl) {
            avgPctEl.innerText = '0%';
        }

        if (totalVenuesEl) {
            totalVenuesEl.innerText = venues.length.toString();
        }

        if (badge) {
            if (data?.isCacheHit) {
                badge.className = 'badge badge-success';
                badge.style.background =
                    'rgba(16, 185, 129, 0.15)';
                badge.style.color = '#34d399';
                badge.style.border =
                    '1px solid rgba(16, 185, 129, 0.3)';
                badge.innerText = '🟢 In-Memory Cached (Fast)';
            } else {
                badge.className = 'badge badge-warning';
                badge.style.background =
                    'rgba(99, 102, 241, 0.15)';
                badge.style.color = '#818cf8';
                badge.style.border =
                    '1px solid rgba(99, 102, 241, 0.3)';
                badge.innerText = '⚡ Live Database Query (Cached)';
            }
        }

        if (cacheTimeEl && data?.cachedAt) {
            const cachedTime = new Date(data.cachedAt)
                .toLocaleTimeString();

            cacheTimeEl.innerText =
                `${data.isCacheHit ? 'Cached' : 'Refreshed'} at ${cachedTime}`;
        }
    } catch (err) {
        console.error(
            'Error loading daily venue availability:',
            err);

        const avgPctEl = document.getElementById('avail-avg-pct');
        const totalVenuesEl =
            document.getElementById('avail-total-venues');

        if (avgPctEl) {
            avgPctEl.innerText = 'Unavailable';
        }

        if (totalVenuesEl) {
            totalVenuesEl.innerText = '0';
        }

        showToast(
            err.message || 'Unable to load venue availability.',
            'error');
    }
}
function refreshDailyVenueAvailabilityCache() {
    loadDailyVenueAvailability(true);
    showToast('In-memory daily availability cache refreshed!', 'success');
}

async function importTimetableDocument() {
    if (!state.token) {
        showToast('Please sign in to submit timetable import requests.', 'warning');
        openModal('login-modal');
        return;
    }

    const fileInput = document.getElementById('lecturer-timetable-file-input') || document.getElementById('timetable-file-input');
    if (!fileInput || !fileInput.files || fileInput.files.length === 0) {
        showToast('Please select a timetable document file (.pdf, .docx, .doc, .csv, .txt).', 'warning');
        return;
    }

    const file = fileInput.files[0];
    const formData = new FormData();
    formData.append('file', file);

    try {
        showToast('Submitting timetable import request to Administrator...', 'info');
        const res = await fetch(`${API_BASE}/Timetable/request-import-document`, {
            method: 'POST',
            headers: {
                'Authorization': `Bearer ${state.token}`
            },
            body: formData
        });

        const data = await parseJsonResponse(res);
        if (!res.ok) {
            throw new Error(data.message || 'Failed to submit timetable import request.');
        }

        closeModal('import-timetable-modal');
        fileInput.value = '';
        showToast(`\u2705 Timetable import request for '${escapeHtml(file.name)}' submitted! Status: Admin Access Pending.`, 'success', 6000);

        await loadMyImportRequests();
    } catch (err) {
        console.error('Error submitting timetable import request:', err);
        showToast(err.message || 'Error submitting timetable import request.', 'error');
    }
}
window.importTimetableDocument = importTimetableDocument;

async function requestOriginalSemesterTimetable() {
    if (!state.token) {
        showToast('Please sign in to submit timetable import requests.', 'warning');
        openModal('login-modal');
        return;
    }

    try {
        showToast('Submitting Semester 3 timetable import request for Admin approval...', 'info');
        const res = await fetch(`${API_BASE}/Timetable/request-import-original`, {
            method: 'POST',
            headers: {
                'Authorization': `Bearer ${state.token}`,
                'Content-Type': 'application/json'
            }
        });

        const data = await parseJsonResponse(res);
        if (!res.ok) {
            throw new Error(data.message || 'Failed to submit timetable import request.');
        }

        showToast(`\uD83C\uDF89 Submitted request for Semester 3 2026 Timetable! Status: Admin Access Pending.`, 'success', 6000);

        await loadMyImportRequests();
    } catch (err) {
        console.error('Error submitting original semester timetable request:', err);
        showToast(err.message || 'Error submitting timetable request.', 'error');
    }
}
window.requestOriginalSemesterTimetable = requestOriginalSemesterTimetable;
window.importOriginalSemesterTimetable = requestOriginalSemesterTimetable;

async function loadMyImportRequests() {
    if (!state.token) return;
    const tbody = document.getElementById('my-import-requests-tbody');
    const countBadge = document.getElementById('my-import-requests-count');
    if (!tbody) return;

    try {
        const res = await fetch(`${API_BASE}/Timetable/my-requests`, {
            headers: getAuthHeaders()
        });

        if (!res.ok) return;
        const requests = await parseJsonResponse(res);
        if (!Array.isArray(requests)) return;

        if (countBadge) countBadge.innerText = `${requests.length} Requests`;

        if (requests.length === 0) {
            tbody.innerHTML = `<tr><td colspan="5" style="text-align: center; color: var(--text-muted); padding: 1.2rem;">No timetable import requests submitted yet.</td></tr>`;
            return;
        }

        tbody.innerHTML = requests.map(r => {
            let statusBadge = '';
            if (r.status === 'Pending') {
                statusBadge = `<span class="badge" style="background: rgba(245, 158, 11, 0.2); color: #fbbf24; border: 1px solid rgba(245, 158, 11, 0.4); padding: 3px 8px; border-radius: 12px; font-weight: 600; font-size: 0.78rem;">\u23F3 Admin Access Pending</span>`;
            } else if (r.status === 'Approved') {
                statusBadge = `<span class="badge" style="background: rgba(16, 185, 129, 0.2); color: #34d399; border: 1px solid rgba(16, 185, 129, 0.4); padding: 3px 8px; border-radius: 12px; font-weight: 600; font-size: 0.78rem;">\u2705 Approved (${r.importedRows} entries, ${r.generatedBookings} bookings)</span>`;
            } else {
                statusBadge = `<span class="badge" style="background: rgba(239, 68, 68, 0.2); color: #f87171; border: 1px solid rgba(239, 68, 68, 0.4); padding: 3px 8px; border-radius: 12px; font-weight: 600; font-size: 0.78rem;">\u274C Rejected / Not Accepted</span>`;
            }

            return `
                <tr>
                    <td style="white-space: nowrap; font-size: 0.85rem;">${formatDateTime(r.requestedAt)}</td>
                    <td><strong>${escapeHtml(r.fileName)}</strong></td>
                    <td style="font-size: 0.82rem; color: var(--text-muted);">${escapeHtml(r.requestType)}</td>
                    <td>${statusBadge}</td>
                    <td style="font-size: 0.82rem; color: var(--text-muted);">${escapeHtml(r.adminNotes || (r.processedByAdminName ? `Processed by Admin: ${r.processedByAdminName}` : 'Awaiting Admin Review'))}</td>
                </tr>
            `;
        }).join('');
    } catch (err) {
        console.error('Error loading my import requests:', err);
    }
}
window.loadMyImportRequests = loadMyImportRequests;

async function loadAdminImportRequests() {
    if (!state.token) return;
    const tbody = document.getElementById('admin-import-requests-tbody');
    const countBadge = document.getElementById('admin-pending-import-count');
    if (!tbody) return;

    try {
        const res = await fetch(`${API_BASE}/Timetable/admin/requests`, {
            headers: getAuthHeaders()
        });

        if (!res.ok) return;
        const requests = await parseJsonResponse(res);
        if (!Array.isArray(requests)) return;

        const pendingCount = requests.filter(r => r.status === 'Pending').length;
        if (countBadge) countBadge.innerText = `${pendingCount} Pending`;

        if (requests.length === 0) {
            tbody.innerHTML = `<tr><td colspan="5" style="text-align: center; color: var(--text-muted); padding: 1.5rem;">No timetable import requests found.</td></tr>`;
            return;
        }

        tbody.innerHTML = requests.map(r => {
            let statusBadge = '';
            if (r.status === 'Pending') {
                statusBadge = `<span class="badge" style="background: rgba(245, 158, 11, 0.2); color: #fbbf24; border: 1px solid rgba(245, 158, 11, 0.4); padding: 3px 8px; border-radius: 12px; font-weight: 600; font-size: 0.78rem;">\u23F3 Pending Review</span>`;
            } else if (r.status === 'Approved') {
                statusBadge = `<span class="badge" style="background: rgba(16, 185, 129, 0.2); color: #34d399; border: 1px solid rgba(16, 185, 129, 0.4); padding: 3px 8px; border-radius: 12px; font-weight: 600; font-size: 0.78rem;">\u2705 Approved & Executed</span>`;
            } else {
                statusBadge = `<span class="badge" style="background: rgba(239, 68, 68, 0.2); color: #f87171; border: 1px solid rgba(239, 68, 68, 0.4); padding: 3px 8px; border-radius: 12px; font-weight: 600; font-size: 0.78rem;">\u274C Rejected</span>`;
            }

            let actionsHtml = '';
            if (r.status === 'Pending') {
                actionsHtml = `
                    <div style="display: flex; gap: 6px;">
                        <button class="btn-primary" style="padding: 4px 10px; font-size: 0.78rem; background: linear-gradient(135deg, #10b981 0%, #059669 100%); border: none;" onclick="approveImportRequest('${r.id}')">\u2705 Confirm & Approve</button>
                        <button class="btn-danger" style="padding: 4px 10px; font-size: 0.78rem;" onclick="rejectImportRequest('${r.id}')">\u274C Reject</button>
                    </div>
                `;
            } else {
                actionsHtml = `<span style="font-size: 0.8rem; color: var(--text-muted);">${r.processedByAdminName ? `By ${escapeHtml(r.processedByAdminName)}` : 'Completed'}</span>`;
            }

            return `
                <tr>
                    <td style="white-space: nowrap; font-size: 0.85rem;">${formatDateTime(r.requestedAt)}</td>
                    <td><strong>${escapeHtml(r.lecturerName)}</strong> <div style="font-size: 0.78rem; color: var(--text-muted);">${escapeHtml(r.lecturerEmail)}</div></td>
                    <td><strong>${escapeHtml(r.fileName)}</strong> <span style="font-size: 0.75rem; color: var(--text-muted);">(${escapeHtml(r.requestType)})</span></td>
                    <td>${statusBadge}</td>
                    <td>${actionsHtml}</td>
                </tr>
            `;
        }).join('');
    } catch (err) {
        console.error('Error loading admin import requests:', err);
    }
}
window.loadAdminImportRequests = loadAdminImportRequests;

async function approveImportRequest(id) {
    if (!confirm('Are you sure you want to approve this timetable import request? This will parse the schedule and auto-generate weekly room reservations for the lecturer.')) return;

    try {
        showToast('Approving request and generating room reservations...', 'info');
        const res = await fetch(`${API_BASE}/Timetable/admin/requests/${id}/approve`, {
            method: 'POST',
            headers: getAuthHeaders()
        });

        const data = await parseJsonResponse(res);
        if (!res.ok) throw new Error(data.message || 'Failed to approve import request.');

        showToast(`\uD83C\uDF89 Timetable import request approved! Imported ${data.importedRows} classes & generated ${data.generatedBookings} room bookings.`, 'success', 6000);

        await loadAdminImportRequests();
        if (typeof loadAllBookingsAdmin === 'function') await loadAllBookingsAdmin();
    } catch (err) {
        showToast(err.message || 'Error approving request.', 'error');
    }
}
window.approveImportRequest = approveImportRequest;

async function rejectImportRequest(id) {
    const notes = prompt('Please enter an optional reason for rejecting this timetable import request:', 'Request not accepted by Administrator.');
    if (notes === null) return;

    try {
        const res = await fetch(`${API_BASE}/Timetable/admin/requests/${id}/reject`, {
            method: 'POST',
            headers: getAuthHeaders(),
            body: JSON.stringify({ notes: notes })
        });

        const data = await parseJsonResponse(res);
        if (!res.ok) throw new Error(data.message || 'Failed to reject import request.');

        showToast('Import request rejected.', 'info');
        await loadAdminImportRequests();
    } catch (err) {
        showToast(err.message || 'Error rejecting request.', 'error');
    }
}
window.rejectImportRequest = rejectImportRequest;

async function populateAdminLecturersDropdown() {
    const select = document.getElementById('admin-timetable-lecturer-select');
    if (!select) return;

    let defaultOptionHtml = '<option value="">All Registered Lecturers (Master System Import)</option>';

    try {
        const res = await fetch(`${API_BASE}/user`, { headers: getAuthHeaders() });
        if (!res.ok) {
            select.innerHTML = defaultOptionHtml;
            return;
        }
        const rawUsers = await parseJsonResponse(res);
        const users = Array.isArray(rawUsers) ? rawUsers : (rawUsers.items || rawUsers.data || rawUsers.value || []);

        if (!Array.isArray(users) || users.length === 0) {
            select.innerHTML = defaultOptionHtml;
            return;
        }

        const lecturers = users.filter(u => u.role?.name === 'Lecturer' || u.roleId === 2 || !u.role || u.role?.name === 'Administrator');
        
        let html = defaultOptionHtml;
        html += (lecturers.length > 0 ? lecturers : users).map(u => 
            `<option value="${u.id}">${escapeHtml(u.firstName || '')} ${escapeHtml(u.lastName || '')} (${escapeHtml(u.email || '')})</option>`
        ).join('');
        
        select.innerHTML = html;
    } catch (err) {
        console.error('Error loading registered lecturers for dropdown:', err);
        select.innerHTML = defaultOptionHtml;
    }
}
window.populateAdminLecturersDropdown = populateAdminLecturersDropdown;
window.populateAdminLecturersDropdownReal = populateAdminLecturersDropdown;

async function adminImportTimetableDocument() {
    const lecturerId = document.getElementById('admin-timetable-lecturer-select')?.value;
    const fileInput = document.getElementById('admin-timetable-file-input');

    if (!fileInput || !fileInput.files || fileInput.files.length === 0) {
        showToast('Please select a timetable file (.pdf, .docx, .doc, .csv, .txt).', 'warning');
        return;
    }

    const file = fileInput.files[0];
    const formData = new FormData();
    formData.append('file', file);
    if (lecturerId) formData.append('lecturerId', lecturerId);

    try {
        showToast(`Importing timetable document '${file.name}' into system...`, 'info');
        const res = await fetch(`${API_BASE}/Timetable/admin/import-document`, {
            method: 'POST',
            headers: getAuthHeaders(true),
            body: formData
        });

        const data = await parseJsonResponse(res);
        if (!res.ok) throw new Error(data.message || 'Failed to import timetable document.');

        showToast(`\uD83C\uDF89 Timetable document imported successfully! Created ${data.importedRows} classes & ${data.generatedBookings} room reservations. All lectures now display in Booking Reservations.`, 'success', 6000);
        fileInput.value = '';
        if (typeof loadAllBookingsAdmin === 'function') await loadAllBookingsAdmin();
        if (typeof loadMyBookings === 'function') await loadMyBookings();
    } catch (err) {
        showToast(err.message || 'Error importing timetable document.', 'error');
    }
}
window.adminImportTimetableDocument = adminImportTimetableDocument;
window.adminImportTimetableDocumentReal = adminImportTimetableDocument;
window.adminUploadTimetableDocument = adminImportTimetableDocument;
window.adminUploadTimetableDocumentReal = adminImportTimetableDocument;

async function adminImportOriginalTimetable() {
    const lecturerId = document.getElementById('admin-timetable-lecturer-select')?.value;

    if (!confirm('Import the 45-class Semester 3 timetable and auto-generate weekly room reservations for all lectures across the system?')) return;

    try {
        showToast('Importing Semester 3 Master Timetable & generating room reservations...', 'info');
        const res = await fetch(`${API_BASE}/Timetable/admin/import-original`, {
            method: 'POST',
            headers: getAuthHeaders(),
            body: JSON.stringify({ lecturerId: lecturerId || null })
        });

        const data = await parseJsonResponse(res);
        if (!res.ok) throw new Error(data.message || 'Failed to import Semester 3 timetable.');

        showToast(`\uD83C\uDF89 Semester 3 Master Timetable imported successfully! Created ${data.importedRows} classes & ${data.generatedBookings} room bookings. All lectures now display in Booking Reservations.`, 'success', 6000);
        if (typeof loadAllBookingsAdmin === 'function') await loadAllBookingsAdmin();
        if (typeof loadMyBookings === 'function') await loadMyBookings();
    } catch (err) {
        showToast(err.message || 'Error importing Semester 3 timetable.', 'error');
    }
}
window.adminImportOriginalTimetable = adminImportOriginalTimetable;
window.adminImportOriginalTimetableReal = adminImportOriginalTimetable;

// Global Window Exports
window.submitBooking = confirmBooking;
window.checkBookingAvailabilityState = checkRoomAvailability;
window.onBookingStartDateChange = onBookingStartDateChange;
window.onBookingEndDateChange = onBookingEndDateChange;
window.enforceMinDateLimits = enforceMinDateLimits;
window.triggerSsoLogin = triggerSsoLogin;
window.handleLogin = handleLogin;
window.submitLogin = submitLogin;
window.handleRegister = handleRegister;
window.submitRegister = submitRegister;
window.fillCredentials = fillCredentials;
window.openModal = openModal;
window.closeModal = closeModal;
window.switchTab = switchTab;
window.loadMyBookings = loadMyBookings;
window.filterMyBookings = filterMyBookings;
window.renderMyBookings = renderMyBookings;
window.loadAdminDashboard = loadAdminDashboard;
window.loadAllBookingsAdmin = loadAllBookingsAdmin;
window.populateAdminLecturersDropdown = populateAdminLecturersDropdown;
window.populateAdminLecturersDropdownReal = populateAdminLecturersDropdown;
window.adminImportTimetableDocument = adminImportTimetableDocument;
window.adminImportTimetableDocumentReal = adminImportTimetableDocument;
window.adminUploadTimetableDocument = adminImportTimetableDocument;
window.adminUploadTimetableDocumentReal = adminImportTimetableDocument;
window.adminImportOriginalTimetable = adminImportOriginalTimetable;
window.adminImportOriginalTimetableReal = adminImportOriginalTimetable;
window.applyFilters = loadVenues;
window.executeTimetableExportFromTab = downloadTimetableSelectedExport;
window.loadExportTabPreview = loadExportTabPreview;
window.setVenueViewMode = setVenueViewMode;
window.triggerBatchReminders = triggerBatchReminders;
window.filterMyBookings = filterMyBookings;



