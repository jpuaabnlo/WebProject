async function iniciarCuenta() {
    const usuario = await usuarioActual(['Cliente']);
    if (!usuario) return;
    document.getElementById('contenido').hidden = false;
    document.getElementById('saludo').textContent = 'Hola, ' + usuario.nombre + '.';
    try {
        const datos = await api('/api/ventas');
        const caja = document.getElementById('ventas');
        if (!datos.length) caja.append(elemento('p', 'Aún no has realizado compras.', 'nota'));
        datos.forEach(v => {
            const div = elemento('div', '', 'elemento');
            div.append(elemento('strong', 'Venta #' + v.id + ' - ' + dinero(v.totalCentavos)));
            div.append(elemento('p', new Date(v.fechaUtc).toLocaleString('es-MX'), 'nota'));
            v.detalles.forEach(d => div.append(elemento('p', d.nombreProducto + ' × ' + d.cantidad, 'nota')));
            caja.append(div);
        });
    } catch (error) { mensaje('avisoCuenta', error.message, true); }
}
iniciarCuenta();
