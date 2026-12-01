const LLAVE = 'tienda_web2_jwt';

function dinero(centavos) {
    return (centavos / 100).toLocaleString('es-MX', { style: 'currency', currency: 'MXN' });
}

function mensaje(id, texto, error = false) {
    const caja = document.getElementById(id);
    if (!caja) return;
    caja.textContent = texto;
    caja.className = error ? 'mensaje error' : 'mensaje';
}

function elemento(tipo, texto = '', clase = '') {
    const el = document.createElement(tipo);
    el.textContent = texto;
    if (clase) el.className = clase;
    return el;
}

async function api(ruta, opciones = {}) {
    const headers = { 'Accept': 'application/json', ...(opciones.headers || {}) };
    if (opciones.body) headers['Content-Type'] = 'application/json';
    const token = sessionStorage.getItem(LLAVE);
    if (token && !['/api/auth/login', '/api/auth/registro', '/api/auth/salir'].includes(ruta))
        headers['Authorization'] = 'Bearer ' + token;
    let respuesta;
    try {
        respuesta = await fetch(ruta, { ...opciones, headers });
    } catch {
        throw new Error('No se pudo conectar con el servidor.');
    }
    const datos = await respuesta.json().catch(() => ({}));
    if (!respuesta.ok) {
        if (respuesta.status === 401 && token) sessionStorage.removeItem(LLAVE);
        throw new Error(datos.mensaje || 'Error de solicitud (' + respuesta.status + ').');
    }
    return datos;
}

async function usuarioActual(roles = []) {
    if (!sessionStorage.getItem(LLAVE)) {
        location.replace('login.html');
        return null;
    }
    try {
        const usuario = await api('/api/auth/yo');
        if (roles.length && !roles.includes(usuario.rol)) {
            location.replace('index.html');
            return null;
        }
        return usuario;
    } catch {
        sessionStorage.removeItem(LLAVE);
        location.replace('login.html');
        return null;
    }
}

async function prepararMenu() {
    const salir = document.getElementById('btnSalir');
    const entrar = document.getElementById('enlaceLogin');
    const menuGestion = document.getElementById('enlaceGestion');
    const menuCuenta = document.getElementById('enlaceCuenta');
    const autenticado = Boolean(sessionStorage.getItem(LLAVE));
    if (salir) salir.hidden = !autenticado;
    if (entrar) entrar.hidden = autenticado;
    if (menuGestion) menuGestion.hidden = true;
    if (menuCuenta) menuCuenta.hidden = true;
    if (salir) salir.addEventListener('click', async () => {
        salir.disabled = true;
        try {
            await api('/api/auth/salir', { method: 'POST' });
            sessionStorage.removeItem(LLAVE);
            sessionStorage.removeItem('tienda_carrito');
            location.href = 'index.html';
        } catch (error) { alert(error.message); salir.disabled = false; }
    });
    if (autenticado) {
        try {
            const u = await api('/api/auth/yo');
            if (menuGestion) menuGestion.hidden = u.rol === 'Cliente';
            if (menuCuenta) menuCuenta.hidden = u.rol !== 'Cliente';
        } catch {
            if (salir) salir.hidden = true;
            if (entrar) entrar.hidden = false;
        }
    }
}
prepararMenu();
