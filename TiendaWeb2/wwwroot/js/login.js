document.getElementById('login').addEventListener('submit', async e => {
    e.preventDefault();
    const boton = e.currentTarget.querySelector('button');
    boton.disabled = true;
    mensaje('avisoLogin', 'Validando credenciales...');
    try {
        const datos = await api('/api/auth/login', { method: 'POST', body: JSON.stringify({
            correo: document.getElementById('correo').value,
            clave: document.getElementById('clave').value
        }) });
        sessionStorage.setItem(LLAVE, datos.token);
        location.href = datos.usuario.rol === 'Cliente' ? 'index.html' : 'gestion.html';
    } catch (error) {
        mensaje('avisoLogin', error.message, true);
    } finally { boton.disabled = false; }
});

document.getElementById('registro').addEventListener('submit', async e => {
    e.preventDefault();
    const boton = e.currentTarget.querySelector('button');
    boton.disabled = true;
    mensaje('avisoRegistro', 'Creando cuenta...');
    try {
        const datos = await api('/api/auth/registro', { method: 'POST', body: JSON.stringify({
            nombre: document.getElementById('nombreR').value,
            correo: document.getElementById('correoR').value,
            clave: document.getElementById('claveR').value
        }) });
        mensaje('avisoRegistro', datos.mensaje);
        document.getElementById('registro').reset();
    } catch (error) {
        mensaje('avisoRegistro', error.message, true);
    } finally { boton.disabled = false; }
});
