let API = 'http://localhost:5298/api';
(() => {
let API = 'https://localhost:7297/api';
const API = (() => {
  const configuredBase = (window.API_BASE_URL || '').trim();
  if (configuredBase) {
    return configuredBase.replace(/\/$/, '');
  }

  if (window.location.protocol.startsWith('http')) {
    const origin = window.location.origin;
    if (origin.includes(':5298') || origin.includes(':5300') || origin.includes(':5216') || origin.includes(':5000')) {
      API = 'http://localhost:5298/api';
    } else {
      API = `${origin}/api`.replace(/\/$/, '');
    }
  } else {
    API = 'http://localhost:5298/api';
  if (window.location.hostname === 'localhost' || window.location.hostname === '127.0.0.1') {
    return 'https://localhost:7297/api';
  } else if (window.location.protocol.startsWith('http')) {
    return `${window.location.origin}/api`.replace(/\/$/, '');
  }

  return 'https://localhost:7297/api';
})();

async function apiPost(path, body) {
  const res = await fetch(`${API}${path}`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(body)
  });
  const text = await res.text();
  let data = {};
  try { data = JSON.parse(text); } catch (_) { data = text; }

  if (!res.ok) {
    let message = `Error ${res.status}`;
    if (typeof data === 'string' && data.trim()) {
      message = data;
    } else if (data && typeof data === 'object') {
      if (data.message) message = data.message;
      else if (data.error) message = data.error;
      else if (data.errors) {
        message = Object.values(data.errors).flat().join(' ');
      }
    }
    throw new Error(message);
  }
  return data;
}

function saveSession(user) { localStorage.setItem('ais_user', JSON.stringify(user)); }
function getSession()      { return JSON.parse(localStorage.getItem('ais_user') || 'null'); }
function clearSession()    { localStorage.removeItem('ais_user'); }
function requireAuth()     { if (!getSession()) location.href = 'login.html'; }
