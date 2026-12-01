// Esta página muestra que las rutas protegidas exigen JWT.
const salida = document.getElementById('resultado');
document.getElementById('btnPrueba').addEventListener('click', async () => {
    try {
        const datos = await api('/api/auth/yo');
        salida.textContent = 'Acceso autorizado para ' + datos.nombre + ' (' + datos.rol + ').';
    } catch (error) {
        salida.textContent = 'Acceso rechazado: ' + error.message;
    }
});
