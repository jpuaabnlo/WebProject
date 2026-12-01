let productos = [];
let editando = null;
let esAdmin = false;

function celda(fila, texto) { fila.append(elemento('td', String(texto))); }

async function listaProductos() {
    productos = await api('/api/productos/gestion');
    document.getElementById('contadorProductos').textContent = productos.length;
    const selector = document.getElementById('ventaProducto');
    selector.replaceChildren(new Option('Selecciona un producto', ''));
    productos.filter(p => p.disponible && p.existencia > 0).forEach(p =>
        selector.add(new Option(p.nombre + ' (' + dinero(p.precioCentavos) + ')', p.id)));
    const cuerpo = document.getElementById('tablaProductos');
    cuerpo.replaceChildren();
    productos.forEach(p => {
        const fila = elemento('tr');
        celda(fila, p.codigo); celda(fila, p.nombre); celda(fila, dinero(p.precioCentavos));
        celda(fila, p.existencia); celda(fila, p.disponible ? 'Activo' : 'Descontinuado');
        const acciones = elemento('td');
        const editar = elemento('button', 'Editar', 'secundario');
        editar.addEventListener('click', () => {
            editando = p.id;
            document.getElementById('codigo').value = p.codigo;
            document.getElementById('nombre').value = p.nombre;
            document.getElementById('precio').value = (p.precioCentavos / 100).toFixed(2);
            document.getElementById('existencia').value = p.existencia;
            document.getElementById('descripcion').value = p.descripcion;
            document.getElementById('disponible').value = String(p.disponible);
            document.getElementById('guardarProducto').textContent = 'Actualizar producto';
            document.getElementById('formProducto').scrollIntoView({ behavior: 'smooth' });
        });
        acciones.append(editar);
        if (esAdmin) {
            const borrar = elemento('button', 'Eliminar', 'peligro');
            borrar.addEventListener('click', async () => {
                if (!confirm('¿Eliminar este producto? Si ya se vendió deberás descontinuarlo.')) return;
                try {
                    await api('/api/productos/' + p.id, { method: 'DELETE' });
                    mensaje('avisoProducto', 'Producto eliminado.');
                    await listaProductos();
                } catch (error) { mensaje('avisoProducto', error.message, true); }
            });
            acciones.append(borrar);
        }
        fila.append(acciones); cuerpo.append(fila);
    });
}

function limpiarProducto() {
    editando = null;
    document.getElementById('formProducto').reset();
    document.getElementById('guardarProducto').textContent = 'Guardar producto';
}
document.getElementById('cancelarProducto').addEventListener('click', limpiarProducto);
document.getElementById('formProducto').addEventListener('submit', async e => {
    e.preventDefault();
    const boton = document.getElementById('guardarProducto');
    boton.disabled = true;
    mensaje('avisoProducto', 'Guardando...');
    const precio = Number(document.getElementById('precio').value);
    const datos = {
        codigo: document.getElementById('codigo').value,
        nombre: document.getElementById('nombre').value,
        descripcion: document.getElementById('descripcion').value,
        precioCentavos: Math.round(precio * 100),
        existencia: Number(document.getElementById('existencia').value),
        disponible: document.getElementById('disponible').value === 'true'
    };
    try {
        if (!Number.isInteger(datos.precioCentavos)) throw new Error('El precio no es válido.');
        await api(editando ? '/api/productos/' + editando : '/api/productos', {
            method: editando ? 'PUT' : 'POST', body: JSON.stringify(datos)
        });
        limpiarProducto();
        mensaje('avisoProducto', 'Producto guardado correctamente.');
        await listaProductos();
    } catch (error) { mensaje('avisoProducto', error.message, true); }
    finally { boton.disabled = false; }
});

async function listaClientes() {
    const clientes = await api('/api/clientes');
    document.getElementById('contadorClientes').textContent = clientes.length;
    const selector = document.getElementById('ventaCliente');
    selector.replaceChildren(new Option('Selecciona un cliente', ''));
    clientes.filter(c => c.activo).forEach(c => selector.add(new Option(c.nombre + ' - ' + c.correo, c.id)));
    const cuerpo = document.getElementById('tablaClientes');
    cuerpo.replaceChildren();
    clientes.forEach(x => {
        const fila = elemento('tr');
        celda(fila, x.id); celda(fila, x.nombre); celda(fila, x.correo);
        celda(fila, x.activo ? 'Activo' : 'Suspendido');
        const accion = elemento('td');
        const boton = elemento('button', x.activo ? 'Dar de baja' : 'Reactivar', 'secundario');
        boton.addEventListener('click', async () => {
            boton.disabled = true;
            try {
                await api('/api/clientes/' + x.id + '/estado', {
                    method: 'PUT', body: JSON.stringify({ activo: !x.activo })
                });
                await listaClientes();
            } catch (error) { mensaje('avisoVenta', error.message, true); }
            finally { boton.disabled = false; }
        });
        accion.append(boton); fila.append(accion); cuerpo.append(fila);
    });
}
async function listaVentas() {
    const ventas = await api('/api/ventas');
    document.getElementById('contadorVentas').textContent = ventas.length;
    const cuerpo = document.getElementById('tablaVentas');
    cuerpo.replaceChildren();
    ventas.forEach(x => {
        const fila = elemento('tr');
        celda(fila, '#' + x.id); celda(fila, x.clienteId);
        celda(fila, new Date(x.fechaUtc).toLocaleString('es-MX'));
        celda(fila, dinero(x.totalCentavos)); cuerpo.append(fila);
    });
}
document.getElementById('formVenta').addEventListener('submit', async e => {
    e.preventDefault();
    const boton = e.currentTarget.querySelector('button');
    boton.disabled = true;
    mensaje('avisoVenta', 'Registrando venta...');
    try {
        const venta = await api('/api/ventas', { method: 'POST', body: JSON.stringify({
            clienteId: Number(document.getElementById('ventaCliente').value),
            items: [{ productoId: Number(document.getElementById('ventaProducto').value),
                cantidad: Number(document.getElementById('ventaCantidad').value) }]
        }) });
        mensaje('avisoVenta', 'Venta #' + venta.id + ' creada por ' + dinero(venta.totalCentavos));
        await Promise.all([listaProductos(), listaVentas()]);
    } catch (error) { mensaje('avisoVenta', error.message, true); }
    finally { boton.disabled = false; }
});

async function listaUsuarios() {
    const usuarios = await api('/api/auth/usuarios');
    const cuerpo = document.getElementById('tablaUsuarios');
    cuerpo.replaceChildren();
    usuarios.forEach(u => {
        const fila = elemento('tr');
        celda(fila, u.nombre); celda(fila, u.rol); celda(fila, u.correo);
        celda(fila, u.activo ? 'Activo' : 'Suspendido');
        const accion = elemento('td');
        const boton = elemento('button', u.activo ? 'Suspender' : 'Reactivar', 'secundario');
        boton.addEventListener('click', async () => {
            boton.disabled = true;
            try {
                await api('/api/auth/usuarios/' + u.id + '/estado', {
                    method: 'PUT', body: JSON.stringify({ activo: !u.activo })
                });
                await listaUsuarios();
                await listaClientes();
            } catch (error) { mensaje('avisoEmpleado', error.message, true); }
            finally { boton.disabled = false; }
        });
        accion.append(boton); fila.append(accion); cuerpo.append(fila);
    });
}
document.getElementById('formEmpleado').addEventListener('submit', async e => {
    e.preventDefault();
    const formulario = e.currentTarget;
    const boton = formulario.querySelector('button');
    boton.disabled = true;
    try {
        await api('/api/auth/empleados', { method: 'POST', body: JSON.stringify({
            nombre: document.getElementById('empleadoNombre').value,
            correo: document.getElementById('empleadoCorreo').value,
            clave: document.getElementById('empleadoClave').value,
            rol: document.getElementById('empleadoRol').value
        }) });
        formulario.reset();
        mensaje('avisoEmpleado', 'Cuenta de personal creada.');
        await listaUsuarios();
    } catch (error) { mensaje('avisoEmpleado', error.message, true); }
    finally { boton.disabled = false; }
});

async function iniciarGestion() {
    const usuario = await usuarioActual(['Administrador', 'Empleado']);
    if (!usuario) return;
    esAdmin = usuario.rol === 'Administrador';
    document.getElementById('contenido').hidden = false;
    document.getElementById('soloAdmin').hidden = !esAdmin;
    document.getElementById('saludo').textContent = 'Sesión: ' + usuario.nombre + ' (' + usuario.rol + ')';
    try {
        await Promise.all([listaProductos(), listaClientes(), listaVentas(), esAdmin ? listaUsuarios() : Promise.resolve()]);
    } catch (error) { mensaje('avisoProducto', error.message, true); }
}
iniciarGestion();
