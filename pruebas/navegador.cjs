// Pruebas reales de formularios; se ejecutan desde verificar_todo.py.
const {chromium}=require('playwright');
const assert=require('node:assert/strict');
const fs=require('node:fs');const path=require('node:path');
const base=process.env.BASE_URL, clave=process.env.CLAVE_PRUEBA;
const resultados=[],errores=[];
function ok(condicion,nombre){assert(condicion,nombre);resultados.push(nombre);console.log('UI:',nombre);}
(async()=>{
 const opciones={headless:true,args:['--no-sandbox','--disable-dev-shm-usage']};
 if(process.env.CHROME_EXE){opciones.executablePath=process.env.CHROME_EXE;opciones.args.push('--single-process','--no-zygote');}
 const browser=await chromium.launch(opciones);
 const contexto=await browser.newContext({viewport:{width:1366,height:900}});
 const p=await contexto.newPage();p.on('pageerror',e=>errores.push(e.message));
 async function entrar(correo){
  await p.goto(base+'/login.html');await p.fill('#correo',correo);await p.fill('#clave',clave);
  await p.locator('#login button').click();await p.waitForURL(/(index|gestion)\.html/);
 }
 try{
  await p.goto(base+'/gestion.html');ok(p.url().endsWith('/login.html'),'URL privada redirige sin sesión');
  await p.fill('#nombreR','Cliente Interfaz');await p.fill('#correoR','interfaz@pruebas.local');await p.fill('#claveR',clave);
  await p.locator('#registro button').click();await p.waitForFunction(()=>document.querySelector('#avisoRegistro').textContent.includes('creada'));
  ok(true,'Registro desde el formulario');
  await entrar('interfaz@pruebas.local');await p.locator('.producto').first().waitFor();
  ok(await p.locator('#enlaceGestion').isHidden(),'Cliente no ve enlace de gestión');
  await p.locator('.producto button').first().click();await p.click('#btnComprar');
  await p.waitForFunction(()=>document.querySelector('#avisoCompra').textContent.includes('guardada'));
  ok(await p.locator('#btnComprar').isEnabled(),'Comprar funciona y libera el botón');
  ok(await p.locator('#carrito').innerText()==='Todavía no hay productos.','Carrito se limpia después de comprar');
  await p.goto(base+'/cuenta.html');await p.locator('#ventas .elemento').waitFor();ok(true,'Historial muestra compra real');
  await p.click('#btnSalir');await p.waitForURL(/index\.html/);
  await p.goto(base+'/cuenta.html');ok(p.url().endsWith('/login.html'),'Salir elimina el acceso a páginas');
  await entrar(process.env.ADMIN_EMAIL);await p.locator('#tablaProductos tr').first().waitFor();
  await p.fill('#empleadoNombre','Empleado Interfaz');await p.fill('#empleadoCorreo','uiempleado@pruebas.local');await p.fill('#empleadoClave',clave);
  await p.locator('#formEmpleado button').click();await p.waitForFunction(()=>document.querySelector('#avisoEmpleado').textContent.includes('creada'));
  ok(await p.inputValue('#empleadoNombre')==='','Alta de personal confirma y limpia el formulario');
  await p.fill('#codigo','UI-01');await p.fill('#nombre','Artículo Interfaz');await p.fill('#precio','12.34');await p.fill('#existencia','5');await p.fill('#descripcion','Artículo para prueba de la interfaz.');
  await p.click('#guardarProducto');await p.waitForFunction(()=>document.querySelector('#tablaProductos').textContent.includes('UI-01'));
  ok(true,'Alta de producto desde panel');
  const cliente=await p.locator('#ventaCliente option').evaluateAll(options=>options.find(o=>o.textContent.startsWith('Cliente Interfaz')).value);
  const producto=await p.locator('#ventaProducto option').evaluateAll(options=>options.find(o=>o.textContent.startsWith('Artículo Interfaz')).value);
  await p.selectOption('#ventaCliente',cliente);await p.selectOption('#ventaProducto',producto);await p.fill('#ventaCantidad','1');
  await p.locator('#formVenta button').click();await p.waitForFunction(()=>document.querySelector('#avisoVenta').textContent.includes('creada por'));
  ok((await p.locator('#avisoVenta').innerText()).includes('12.34'),'Venta manual con selectores y precio correcto');
  const fila=p.locator('#tablaProductos tr').filter({hasText:'UI-01'});
  await fila.getByRole('button',{name:'Editar',exact:true}).click();await p.fill('#precio','23.45');await p.selectOption('#disponible','false');await p.click('#guardarProducto');
  await p.waitForFunction(()=>Array.from(document.querySelectorAll('#tablaProductos tr')).find(r=>r.textContent.includes('UI-01')).textContent.includes('Descontinuado'));
  ok(true,'Editar y descontinuar producto vendido');
  p.once('dialog',d=>d.accept());await fila.getByRole('button',{name:'Eliminar',exact:true}).click();
  await p.waitForFunction(()=>document.querySelector('#avisoProducto').textContent.includes('vendido'));
  ok(true,'Mensaje cuando se intenta borrar un producto vendido');
  const c=p.locator('#tablaClientes tr').filter({hasText:'interfaz@pruebas.local'});
  await c.getByRole('button',{name:'Dar de baja',exact:true}).click();await c.getByRole('button',{name:'Reactivar',exact:true}).waitFor();
  ok(true,'Baja lógica desde la pantalla');
  await p.click('#btnSalir');await p.waitForURL(/index\.html/);await entrar('uiempleado@pruebas.local');
  await p.locator('#tablaProductos tr').first().waitFor();
  ok(await p.locator('#soloAdmin').isHidden(),'Empleado no ve alta de personal');
  ok(await p.locator('#tablaProductos button.peligro').count()===0,'Empleado no ve eliminar');
  await p.setViewportSize({width:390,height:844});await p.goto(base+'/index.html');await p.locator('.producto').first().waitFor();
  ok(await p.evaluate(()=>document.documentElement.scrollWidth<=window.innerWidth),'Catálogo sin desbordamiento en móvil');
  await p.fill('#buscar','TEC-01');await p.click('#btnBuscar');await p.waitForFunction(()=>document.querySelector('#avisoCatalogo').textContent.includes('Fin de los resultados'));
  ok(await p.locator('.producto').count()===1,'Filtro de catálogo');
  if(process.env.CAPTURA_DIR){fs.mkdirSync(process.env.CAPTURA_DIR,{recursive:true});await p.screenshot({path:path.join(process.env.CAPTURA_DIR,'movil.png'),fullPage:true});}
  await p.setViewportSize({width:1366,height:900});await p.fill('#buscar','');await p.click('#btnBuscar');await p.locator('.producto').first().waitFor();
  await p.locator('#finScroll').scrollIntoViewIfNeeded();await p.waitForFunction(()=>document.querySelectorAll('.producto').length>12);
  ok(true,'Scroll solicita otra página de productos');
  if(process.env.CAPTURA_DIR){await p.screenshot({path:path.join(process.env.CAPTURA_DIR,'catalogo.png'),fullPage:false});}
  ok(errores.length===0,'Sin errores JavaScript: '+errores.join(', '));
  fs.writeFileSync(path.join(__dirname,'../documentacion/RESULTADOS_INTERFAZ.json'),JSON.stringify({fecha:'2026-11-30',correctas:resultados.length,casos:resultados},null,2));
 }finally{await browser.close();}
})().catch(e=>{console.error(e);process.exitCode=1;});
