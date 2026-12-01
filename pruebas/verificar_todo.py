"""Prueba el servidor real en una base temporal. No modifica la tienda del equipo."""
import base64, concurrent.futures, hashlib, hmac, json, os, secrets, shutil, socket
import sqlite3, subprocess, tempfile, time, urllib.error, urllib.request
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
DOTNET = os.environ.get('DOTNET_EXE', 'dotnet')
RESULTADOS = []
class SinRedireccion(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, *args): return None
ABRIR = urllib.request.build_opener(SinRedireccion)

def verificar(condicion, nombre):
    assert condicion, 'FALLÓ: ' + nombre
    RESULTADOS.append(nombre)
    print('OK:', nombre, flush=True)

def pedir(metodo, ruta, datos=None, token=None, cookie=None, extra=None):
    cab = {'Content-Type': 'application/json'}
    if token: cab['Authorization'] = 'Bearer ' + token
    if cookie: cab['Cookie'] = cookie
    cab.update(extra or {})
    req = urllib.request.Request(BASE + ruta, headers=cab, method=metodo,
        data=json.dumps(datos).encode() if datos is not None else None)
    try: res = ABRIR.open(req, timeout=30)
    except urllib.error.HTTPError as e: res = e
    cuerpo = res.read().decode()
    try: cuerpo = json.loads(cuerpo)
    except ValueError: pass
    return res.status, cuerpo, res.headers

def estado(metodo, ruta, esperado, nombre, datos=None, token=None, **kw):
    res = pedir(metodo, ruta, datos, token, **kw)
    verificar(res[0] == esperado, nombre + f' (HTTP {res[0]})')
    return res

def registrar(nombre):
    correo = nombre.lower().replace(' ', '') + '@pruebas.local'
    estado('POST','/api/auth/registro',200,'Registro '+nombre,
           {'nombre':nombre, 'correo':correo,'clave':CLAVE})
    return correo

def login(correo, clave=None):
    res = estado('POST','/api/auth/login',200,'Login '+correo,
                 {'correo':correo,'clave':clave or CLAVE})
    return res[1]['token'],res[1]['usuario'],res[2].get('Set-Cookie','').split(';')[0]

def jwt_con(datos, clave):
    def b64(x): return base64.urlsafe_b64encode(x).rstrip(b'=')
    parte=b64(b'{"alg":"HS256","typ":"JWT"}')+b'.'+b64(json.dumps(datos).encode())
    return (parte+b'.'+b64(hmac.new(clave.encode(),parte,hashlib.sha256).digest())).decode()

def pruebas(dbpath, env):
    estado('GET','/',200,'Página pública')
    r=estado('GET','/gestion.html',302,'URL de gestión exige sesión')
    verificar(r[2]['Location']=='/login.html','Redirección a login')
    estado('GET','/cuenta.html',302,'URL de compras exige sesión')
    r=estado('GET','/api/productos?pagina=1&tamano=12',200,'Catálogo paginado')
    cat=r[1]; primer=cat['productos'][0]
    verificar(len(cat['productos'])==12 and cat['total']==34 and cat['hayMas'],'12 productos de 34')
    verificar(r[2]['X-Frame-Options']=='DENY' and "frame-ancestors 'none'" in r[2]['Content-Security-Policy'],'Cabeceras anti-iframe')
    estado('GET','/api/productos?pagina=2147483647&tamano=30',400,'Sin desbordamiento en paginación')
    r=estado('GET','/api/productos?buscar=TEC-01',200,'Filtro por código')
    verificar(len(r[1]['productos'])==1,'Filtro devuelve coincidencia')
    estado('GET','/api/productos?buscar=NoExiste',200,'Búsqueda vacía válida')
    estado('GET','/api/auth/yo',401,'API sin JWT')
    admin,au,ac=login(env['ADMIN_EMAIL'],env['ADMIN_PASSWORD'])
    estado('GET','/gestion.html',200,'Administrador abre gestión',cookie=ac)
    estado('GET','/api/auth/yo',401,'Cookie de página NO autoriza API',cookie=ac)
    c1=registrar('Cliente Uno'); t1,u1,k1=login(c1)
    c2=registrar('Cliente Dos'); t2,u2,k2=login(c2)
    estado('GET','/gestion.html',403,'Cliente rechazado por URL',cookie=k1)
    estado('GET','/cuenta.html',200,'Cliente abre su cuenta',cookie=k1)
    estado('GET','/api/auth/usuarios',403,'Cliente no lista usuarios',token=t1)
    estado('POST','/api/auth/empleados',403,'Cliente no crea personal',
           {'nombre':'Intruso','correo':'intruso@pruebas.local','clave':CLAVE},t1)
    estado('POST','/api/auth/registro',400,'Correo duplicado normalizado',
           {'nombre':'Duplicado','correo':c1.upper(),'clave':CLAVE})
    estado('POST','/api/auth/registro',400,'Rechazo de HTML en nombres',
           {'nombre':'<img src=x onerror=alert(1)>','correo':'xss@pruebas.local','clave':CLAVE})
    estado('POST','/api/auth/registro',400,'Rechazo de espacios como nombre',
           {'nombre':'  ','correo':'vacio@pruebas.local','clave':CLAVE})
    estado('POST','/api/auth/empleados',200,'Admin registra empleado',
           {'nombre':'Empleado Prueba','correo':'empleado@pruebas.local','clave':CLAVE,'rol':'Empleado'},admin)
    te,ue,ke=login('empleado@pruebas.local')
    estado('POST','/api/auth/empleados',200,'Admin registra otro administrador',
           {'nombre':'Admin Dos','correo':'admin2@pruebas.local','clave':CLAVE,'rol':'Administrador'},admin)
    estado('GET','/gestion.html',200,'Empleado abre gestión',cookie=ke)
    estado('POST','/api/auth/empleados',403,'Empleado no crea administradores',
           {'nombre':'Extra','correo':'extra@pruebas.local','clave':CLAVE,'rol':'Administrador'},te)
    estado('PUT',f'/api/auth/usuarios/{au["id"]}/estado',400,'No suspender al propio administrador',{'activo':False},admin)
    with sqlite3.connect(dbpath) as db:
        verificar(db.execute('SELECT COUNT(*) FROM Empleados').fetchone()[0]==3,'Todo el personal figura en Empleados')
        hashes=db.execute('SELECT ClaveHash,ClaveSalt FROM Usuarios').fetchall()
        verificar(all(h.startswith('600000.') and CLAVE not in h for h,s in hashes),'Contraseñas con hash PBKDF2')
        verificar(len({s for h,s in hashes})==len(hashes),'Salt distinto en cada cuenta')
    nuevo={'codigo':'TEST-01','nombre':'Producto Prueba','descripcion':'Texto seguro','precioCentavos':12345,'existencia':10,'disponible':True}
    p=estado('POST','/api/productos',200,'Empleado crea producto',nuevo,te)[1]
    estado('POST','/api/productos',409,'Código duplicado',nuevo,te)
    estado('PUT',f'/api/productos/{p["id"]}',400,'Precio negativo',dict(nuevo,precioCentavos=-1),te)
    estado('PUT',f'/api/productos/{p["id"]}',400,'HTML en descripción',dict(nuevo,descripcion='<script>alert(1)</script>'),te)
    estado('DELETE',f'/api/productos/{p["id"]}',403,'Empleado no elimina productos',token=te)
    estado('POST','/api/ventas',400,'Items nulos',{'items':[None]},t1)
    estado('POST','/api/ventas',400,'Carrito vacío',{'items':[]},t1)
    estado('POST','/api/ventas',400,'Producto repetido',{'items':[{'productoId':p['id'],'cantidad':1}]*2},t1)
    estado('POST','/api/ventas',400,'Cantidad negativa',{'items':[{'productoId':p['id'],'cantidad':-1}]},t1)
    estado('POST','/api/ventas',403,'No comprar para otro cliente',{'clienteId':u2['id'],'items':[{'productoId':p['id'],'cantidad':1}]},t1)
    v=estado('POST','/api/ventas',200,'Venta con precio falsificado ignorado',
       {'totalCentavos':1,'items':[{'productoId':p['id'],'cantidad':2,'precioCentavos':1}]},t1)[1]
    verificar(v['totalCentavos']==24690,'La API calcula el total real')
    r=estado('GET','/api/ventas',200,'Historial privado',token=t2)
    verificar(r[1]==[],'Cliente Dos no ve compras ajenas')
    estado('DELETE',f'/api/productos/{p["id"]}',409,'Producto vendido no se elimina',token=admin)
    estado('POST','/api/ventas',409,'No sobreventa',{'items':[{'productoId':p['id'],'cantidad':9}]},t1)
    estado('PUT',f'/api/productos/{p["id"]}',200,'Descontinuar producto',dict(nuevo,existencia=8,disponible=False),te)
    estado('POST','/api/ventas',400,'No vender descontinuados',{'items':[{'productoId':p['id'],'cantidad':1}]},t1)
    estado('POST','/api/ventas',200,'Venta manual por empleado',{'clienteId':u1['id'],'items':[{'productoId':primer['id'],'cantidad':1}]},te)
    estado('PUT',f'/api/clientes/{u2["id"]}/estado',200,'Baja lógica del cliente',{'activo':False},te)
    estado('GET','/api/auth/yo',401,'JWT de cliente suspendido rechazado',token=t2)
    estado('GET','/cuenta.html',302,'URL de cliente suspendido bloqueada',cookie=k2)
    estado('POST','/api/ventas',400,'No venta a cliente suspendido',{'clienteId':u2['id'],'items':[{'productoId':primer['id'],'cantidad':1}]},te)
    estado('PUT',f'/api/clientes/{u2["id"]}/estado',200,'Reactivar cliente',{'activo':True},admin)
    estado('GET','/api/productos/integracion',401,'API Key ausente')
    estado('GET','/api/productos/integracion',401,'API Key incorrecta',extra={'x-api-key':'incorrecta'})
    estado('GET','/api/productos/integracion',200,'Integración API Key',extra={'x-api-key':env['INTEGRATION_API_KEY']})
    estado('GET','/api/auth/usuarios',403,'API Key no concede rol administrador',token=t1,extra={'x-api-key':env['INTEGRATION_API_KEY']})
    claims={'sub':str(u1['id']),'role':'Cliente','iss':'TiendaWeb2','aud':'TiendaWeb2Web','nbf':int(time.time())-120,'exp':int(time.time())+3600}
    for nombre,datos,key in [('Firma falsa',claims,'clave-incorrecta-de-pruebas-123456789'),
        ('Token vencido',dict(claims,exp=int(time.time())-60),env['JWT_SECRET']),
        ('Emisor incorrecto',dict(claims,iss='OtraApp'),env['JWT_SECRET']),
        ('Audiencia incorrecta',dict(claims,aud='OtraWeb'),env['JWT_SECRET']),
        ('Rol distinto al de BD',dict(claims,role='Administrador'),env['JWT_SECRET'])]:
        estado('GET','/api/auth/yo',401,nombre,token=jwt_con(datos,key))
    bloqueo=registrar('Bloqueo')
    for i in range(3): estado('POST','/api/auth/login',429 if i==2 else 401,f'Intento incorrecto {i+1}',{'correo':bloqueo,'clave':'Incorrecta'})
    estado('POST','/api/auth/login',429,'Contraseña correcta bloqueada por 15 minutos',{'correo':bloqueo,'clave':CLAVE})
    carrera=estado('POST','/api/productos',200,'Producto para concurrencia',dict(nuevo,codigo='CARRERA',existencia=1),admin)[1]
    def comprar(_): return pedir('POST','/api/ventas',{'items':[{'productoId':carrera['id'],'cantidad':1}]},t1)[0]
    with concurrent.futures.ThreadPoolExecutor(2) as pool: codigos=list(pool.map(comprar,range(2)))
    verificar(sorted(codigos)==[200,409],'Dos compras simultáneas: solo una recibe el último producto')
    with sqlite3.connect(dbpath) as db:
        verificar(db.execute('SELECT Existencia FROM Productos WHERE Id=?',(carrera['id'],)).fetchone()[0]==0,'Stock nunca negativo')
        verificar(db.execute('PRAGMA foreign_key_check').fetchall()==[],'Relaciones SQLite consistentes')
    estado('POST','/api/auth/salir',200,'Cerrar sesión del navegador')
    r=pedir('POST','/api/auth/salir');verificar('expires=' in r[2].get('Set-Cookie','').lower(),'Se elimina cookie de páginas')
    if os.environ.get('PROBAR_NAVEGADOR')=='1':
        subprocess.run(['node',str(ROOT/'pruebas/navegador.cjs')],env=dict(env,BASE_URL=BASE,CLAVE_PRUEBA=CLAVE),check=True)
    # El límite por IP se prueba al final para no bloquear los demás casos.
    for _ in range(31): ultimo=pedir('POST','/api/auth/login',{'correo':'noexiste@pruebas.local','clave':CLAVE})
    verificar(ultimo[0]==429 and 'minuto' in ultimo[1].get('mensaje',''),'Límite de peticiones por IP')

if __name__=='__main__':
    subprocess.run([DOTNET,'build',str(ROOT/'TiendaWeb2/TiendaWeb2.csproj'),'-c','Release','--nologo'],check=True)
    with tempfile.TemporaryDirectory(prefix='web2-pruebas-') as temporal:
        with socket.socket() as s: s.bind(('127.0.0.1',0)); puerto=s.getsockname()[1]
        BASE=f'http://127.0.0.1:{puerto}'; CLAVE=secrets.token_urlsafe(18)+'Aa1!'
        env=dict(os.environ,ASPNETCORE_ENVIRONMENT='Development',ASPNETCORE_URLS=BASE,
            DB_PATH=str(Path(temporal)/'pruebas.db'),JWT_SECRET=secrets.token_hex(32),
            ADMIN_EMAIL='admin@pruebas.local',ADMIN_PASSWORD=CLAVE,INTEGRATION_API_KEY=secrets.token_hex(32))
        logpath=ROOT/'pruebas/servidor.log'
        with logpath.open('w') as log:
            proc=subprocess.Popen([DOTNET,str(ROOT/'TiendaWeb2/bin/Release/net10.0/TiendaWeb2.dll')],
                cwd=ROOT/'TiendaWeb2',env=env,stdout=log,stderr=subprocess.STDOUT)
            try:
                for _ in range(200):
                    if proc.poll() is not None: raise RuntimeError(logpath.read_text())
                    try:
                        if pedir('GET','/')[0]==200:break
                    except OSError: pass
                    time.sleep(.1)
                else: raise RuntimeError('El servidor no arrancó: '+logpath.read_text())
                pruebas(env['DB_PATH'],env)
                resultado={'fecha':'2026-11-30','motor':'ASP.NET Core 10 + SQLite real','correctas':len(RESULTADOS),'casos':RESULTADOS}
                (ROOT/'documentacion/RESULTADOS_API.json').write_text(json.dumps(resultado,ensure_ascii=False,indent=2),encoding='utf-8')
                print(f'FINAL: {len(RESULTADOS)} comprobaciones API correctas.')
            finally:
                proc.terminate()
                try:proc.wait(10)
                except subprocess.TimeoutExpired:proc.kill();proc.wait()
