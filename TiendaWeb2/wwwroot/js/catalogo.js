const contenedor = document.getElementById('productos');
const carritoCaja = document.getElementById('carrito');
let pagina = 1;
let hayMas = true;
let cargando = false;
let version = 0;
let buscar = '';
let carrito = [];
try { carrito = JSON.parse(sessionStorage.getItem('tienda_carrito') || '[]'); } catch { carrito = []; }
if (!Array.isArray(carrito)) carrito = [];
carrito = carrito.filter(x => x && Number.isInteger(x.id) && x.id > 0 &&
    Number.isInteger(x.cantidad) && x.cantidad > 0 && x.cantidad <= 30 &&
    Number.isInteger(x.precioCentavos) && x.precioCentavos > 0 && typeof x.nombre === 'string');

function guardarCarrito() {
    sessionStorage.setItem('tienda_carrito', JSON.stringify(carrito));
    mostrarCarrito();
}

function mostrarCarrito() {
    carritoCaja.replaceChildren();
    let total = 0;
    if (!carrito.length) carritoCaja.append(elemento('p', 'Todavía no hay productos.', 'nota'));
    carrito.forEach(item => {
        total += item.precioCentavos * item.cantidad;
        const fila = elemento('div', '', 'elemento');
        fila.append(elemento('strong', item.nombre), elemento('p', item.cantidad + ' × ' + dinero(item.precioCentavos), 'nota'));
        const quitar = elemento('button', 'Quitar', 'secundario');
        quitar.addEventListener('click', () => {
            carrito = carrito.filter(x => x.id !== item.id);
            guardarCarrito();
        });
        fila.append(quitar);
        carritoCaja.append(fila);
    });
    document.getElementById('totalCarrito').textContent = dinero(total);
}

function mostrarProducto(producto) {
    const carta = elemento('article', '', 'producto');
    carta.append(elemento('span', producto.codigo, 'nota'));
    carta.append(elemento('h3', producto.nombre));
    carta.append(elemento('p', producto.descripcion || 'Producto de la tienda'));
    carta.append(elemento('div', dinero(producto.precioCentavos), 'precio'));
    carta.append(elemento('p', 'Disponibles: ' + producto.existencia));
    const boton = elemento('button', 'Agregar');
    boton.disabled = producto.existencia === 0;
    boton.addEventListener('click', () => {
        const actual = carrito.find(x => x.id === producto.id);
        if (actual) {
            if (actual.cantidad >= Math.min(producto.existencia, 30)) return mensaje('avisoCompra', 'No hay más existencia.', true);
            actual.cantidad++;
        } else {
            if (carrito.length >= 30) return mensaje('avisoCompra', 'Máximo 30 productos por venta.', true);
            carrito.push({ id: producto.id, nombre: producto.nombre, precioCentavos: producto.precioCentavos, cantidad: 1 });
        }
        mensaje('avisoCompra', 'Producto agregado.');
        guardarCarrito();
    });
    carta.append(boton);
    contenedor.append(carta);
}

async function cargarProductos() {
    if (cargando || !hayMas) return;
    cargando = true;
    const miVersion = version;
    document.getElementById('btnBuscar').disabled = true;
    mensaje('avisoCatalogo', 'Cargando productos...');
    try {
        const datos = await api('/api/productos?buscar=' + encodeURIComponent(buscar) + '&pagina=' + pagina + '&tamano=12');
        if (miVersion !== version) return;
        datos.productos.forEach(mostrarProducto);
        hayMas = datos.hayMas;
        pagina++;
        mensaje('avisoCatalogo', hayMas ? 'Desliza para cargar más.' : 'Fin de los resultados (' + datos.total + ').');
    } catch (error) {
        if (miVersion === version) mensaje('avisoCatalogo', error.message + ' Usa Buscar para reintentar.', true);
    } finally {
        cargando = false;
        document.getElementById('btnBuscar').disabled = false;
        if (miVersion !== version) cargarProductos();
    }
}

function nuevaBusqueda() {
    version++;
    buscar = document.getElementById('buscar').value.trim();
    pagina = 1;
    hayMas = true;
    contenedor.replaceChildren();
    cargarProductos();
}

document.getElementById('btnBuscar').addEventListener('click', nuevaBusqueda);
document.getElementById('buscar').addEventListener('keydown', e => { if (e.key === 'Enter') nuevaBusqueda(); });
new IntersectionObserver(entradas => {
    if (entradas[0].isIntersecting) cargarProductos();
}, { rootMargin: '180px' }).observe(document.getElementById('finScroll'));

document.getElementById('btnComprar').addEventListener('click', async e => {
    if (!carrito.length) return mensaje('avisoCompra', 'Primero agrega un producto.', true);
    if (!sessionStorage.getItem(LLAVE)) return location.href = 'login.html';
    const boton = e.currentTarget;
    boton.disabled = true;
    mensaje('avisoCompra', 'Registrando venta...');
    try {
        const usuario = await usuarioActual();
        if (!usuario) return;
        if (usuario.rol !== 'Cliente') return mensaje('avisoCompra', 'Para comprar, ingresa con una cuenta cliente.', true);
        const venta = await api('/api/ventas', {
            method: 'POST', body: JSON.stringify({ items: carrito.map(x => ({ productoId: x.id, cantidad: x.cantidad })) })
        });
        carrito = [];
        guardarCarrito();
        mensaje('avisoCompra', 'Venta #' + venta.id + ' guardada. Total: ' + dinero(venta.totalCentavos));
        nuevaBusqueda();
    } catch (error) {
        mensaje('avisoCompra', error.message, true);
    } finally { boton.disabled = false; }
});
mostrarCarrito();
// Si el scroll no detecta más contenido, la carga inicial ocurre aquí.
cargarProductos();
