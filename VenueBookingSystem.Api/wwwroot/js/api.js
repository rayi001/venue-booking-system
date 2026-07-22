const API = 'http://localhost:5298/api';

async function apiPost(path, body) {
  const res = await fetch(`${API}${path}`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(body)
  });
  const data = await res.json().catch(() => ({}));
  if (!res.ok) throw new Error(data || `Error ${res.status}`);
  return data;
}

function saveSession(user) { localStorage.setItem('ais_user', JSON.stringify(user)); }
function getSession()      { return JSON.parse(localStorage.getItem('ais_user') || 'null'); }
function clearSession()    { localStorage.removeItem('ais_user'); }
function requireAuth()     { if (!getSession()) location.href = 'login.html'; }
