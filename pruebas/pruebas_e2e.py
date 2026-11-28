"""Pruebas end-to-end de los 14 casos mínimos de AA01 contra la app en ejecución."""
import glob, html, http.cookiejar, os, re, ssl, subprocess, sys, time, urllib.error, urllib.parse, urllib.request
from email import message_from_string, policy

BASE = "https://localhost:7137"
CARPETA_CORREOS = sys.argv[1]
CTX = ssl._create_unverified_context()  # certificado de desarrollo no confiable
ADMIN = (os.environ.get("ADMIN_EMAIL", "admin@autotaller.test"), os.environ["ADMIN_PASSWORD"])  # misma clave que AdminInicial:Contrasena
SUF = str(int(time.time()))
resultados = []


def ok(n, desc, cond, extra=""):
    resultados.append((n, desc, bool(cond)))
    print(f"[{'OK ' if cond else 'FALLO'}] {n:>4} {desc} {extra}")


class SinRedireccion(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, *a, **k):
        return None


class Navegador:
    """Un 'perfil de navegador': su propio tarro de cookies."""

    def __init__(self):
        self.jar = http.cookiejar.CookieJar()
        self.op = urllib.request.build_opener(
            urllib.request.HTTPSHandler(context=CTX),
            urllib.request.HTTPCookieProcessor(self.jar), SinRedireccion())
        self.ultimo_set_cookie = []

    def _abrir(self, req):
        try:
            r = self.op.open(req)
        except urllib.error.HTTPError as e:
            r = e
        self.ultimo_set_cookie += r.headers.get_all("Set-Cookie") or []
        return r.status if hasattr(r, "status") else r.code, r.headers, html.unescape(r.read().decode("utf-8", "replace"))

    def get(self, ruta, seguir=True):
        url = ruta if ruta.startswith("http") else BASE + ruta
        for _ in range(5):
            st, h, cuerpo = self._abrir(urllib.request.Request(url))
            if seguir and st in (301, 302) and h.get("Location"):
                url = urllib.parse.urljoin(url, h["Location"])
                continue
            return st, url, cuerpo
        return st, url, cuerpo

    def post(self, ruta, datos, pagina_form=None):
        token = self.csrf(pagina_form or ruta)
        datos = dict(datos, __RequestVerificationToken=token)
        req = urllib.request.Request(BASE + ruta, data=urllib.parse.urlencode(datos).encode(), method="POST")
        st, h, cuerpo = self._abrir(req)
        if st in (301, 302) and h.get("Location"):
            return self.get(urllib.parse.urljoin(BASE + ruta, h["Location"]))
        return st, BASE + ruta, cuerpo

    def csrf(self, ruta):
        _, _, cuerpo = self.get(ruta)
        m = re.search(r'name="__RequestVerificationToken" type="hidden" value="([^"]+)"', cuerpo)
        return m.group(1) if m else ""

    def cookie_auth(self):
        return next((c for c in self.jar if c.name == "AutoTaller.Auth"), None)

    def login(self, email, pwd, recordar=False):
        datos = {"Email": email, "Contrasena": pwd}
        if recordar:
            datos["Recordarme"] = "true"
        return self.post("/Cuenta/Login", datos)

    def logout(self):
        return self.post("/Cuenta/Logout", {}, pagina_form="/AreaPersonal")


def sql(consulta):
    r = subprocess.run(["sqlcmd", "-S", "localhost", "-E", "-C", "-d", "AutoTallerIdentidadDB", "-h", "-1", "-W", "-Q",
                        "SET NOCOUNT ON; " + consulta], capture_output=True, text=True)
    return r.stdout.strip()


def rol_de(email):
    return sql(f"SELECT r.Name FROM AspNetUsers u JOIN AspNetUserRoles ur ON ur.UserId=u.Id JOIN AspNetRoles r ON r.Id=ur.RoleId WHERE u.Email='{email}'")


def registrar(nav, nombre, email, pwd, extra=None):
    datos = {"NombreCompleto": nombre, "Email": email, "Contrasena": pwd, "ConfirmarContrasena": pwd}
    datos.update(extra or {})
    return nav.post("/Cuenta/Registro", datos)


def ultimo_enlace():
    archivos = sorted(glob.glob(os.path.join(CARPETA_CORREOS, "*.eml")))
    if not archivos:
        return None, None
    with open(archivos[-1], encoding="utf-8") as f:
        msg = message_from_string(f.read(), policy=policy.default)
    cuerpo = msg.get_body(("html",)).get_content()
    m = re.search(r'href="(https://[^"]+/Cuenta/Restablecer[^"]+)"', cuerpo)
    return (html.unescape(m.group(1)) if m else None), msg


PWD = "Clave#Segura1"
c1, c2, c3 = f"cliente1.{SUF}@test.local", f"cliente2.{SUF}@test.local", f"cliente3.{SUF}@test.local"

# 1 Registrar cliente válido
n = Navegador()
st, url, body = registrar(n, "Cliente Uno", c1, PWD, extra={"Rol": "Administrador"})  # intento de inyectar rol
ok(1, "Registro válido -> SQL Server con rol Cliente", "/Cuenta/Login" in url and rol_de(c1) == "Cliente", f"(rol={rol_de(c1)})")
hash_ = sql(f"SELECT LEFT(PasswordHash,12) FROM AspNetUsers WHERE Email='{c1}'")
ok("1b", "Contraseña guardada como hash PBKDF2 (no texto)", hash_.startswith("AQAAAA") and PWD not in hash_, f"({hash_}...)")

# 2 Duplicado / contraseña inválida
st, url, body = registrar(Navegador(), "Otro", c1, PWD)
ok(2, "Correo duplicado rechazado", "Ya existe una cuenta" in body)
st, url, body = registrar(Navegador(), "Débil", f"debil.{SUF}@test.local", "abcdefgh")
ok("2b", "Contraseña débil rechazada", "número" in body and "mayúscula" in body)
st, url, body = registrar(Navegador(), "", "no-es-correo", "x")
ok("2c", "Campos obligatorios / correo inválido (servidor)", "obligatorio" in body and "correo electrónico válido" in body)

registrar(Navegador(), "Cliente Dos", c2, PWD)
registrar(Navegador(), "Cliente Tres", c3, PWD)

# 3 Login válido y logout
n = Navegador()
st, url, body = n.login(c1, PWD)
ok(3, "Login válido entra al área personal", "/AreaPersonal" in url and "Bienvenido" in body)
cookie_vieja = n.cookie_auth().value
n.logout()
st, url, _ = n.get("/AreaPersonal")
ok("3b", "Tras logout no accede (redirige a Login)", "/Cuenta/Login" in url)
atacante = Navegador()
atacante.jar.set_cookie(http.cookiejar.Cookie(0, "AutoTaller.Auth", cookie_vieja, None, False, "localhost", False, False, "/", True, True, None, False, None, None, {}))
st, url, _ = atacante.get("/AreaPersonal")
ok("3c", "Cookie copiada antes del logout queda invalidada", "/Cuenta/Login" in url)

# 4 Contraseña incorrecta repetida
n = Navegador()
mensajes = [n.login(c2, "Incorrecta#1")[2] for _ in range(5)]
genericos = all("Correo o contraseña incorrectos" in m for m in mensajes[:4])
st, url, body = n.login(c2, PWD)  # contraseña correcta pero bloqueada
ok(4, "Error genérico + bloqueo temporal tras 5 fallos", genericos and "bloqueado temporalmente" in body and "/Cuenta/Login" in url)
st, url, body = Navegador().login(f"noexiste.{SUF}@test.local", "Cualquiera#1")
ok("4b", "Correo inexistente -> mismo mensaje genérico", "Correo o contraseña incorrectos" in body)

# 5 Recuperación por correo
antes = len(glob.glob(os.path.join(CARPETA_CORREOS, "*.eml")))
n = Navegador()
st, url, body = n.post("/Cuenta/OlvideContrasena", {"Email": c1})
time.sleep(1)
enlace, msg = ultimo_enlace()
llego = len(glob.glob(os.path.join(CARPETA_CORREOS, "*.eml"))) == antes + 1
ok(5, "Correo de recuperación enviado por SMTP con enlace", llego and enlace and msg["To"] == c1 and "OlvideContrasenaConfirmacion" in url,
   f"(para={msg['To'] if msg else None})")
st, url, body = n.post("/Cuenta/OlvideContrasena", {"Email": f"noexiste.{SUF}@test.local"})
ok("5b", "Correo no registrado: mismo mensaje y no se envía nada",
   "OlvideContrasenaConfirmacion" in url and len(glob.glob(os.path.join(CARPETA_CORREOS, "*.eml"))) == antes + 1)

# 6 Restablecer con token válido
NUEVA = "Nueva#Clave22"
ruta = enlace.replace(BASE, "")
st, url, body = n.get(ruta)
ok("6a", "El enlace abre el formulario de nueva contraseña", 'name="NuevaContrasena"' in body)
q = urllib.parse.parse_qs(urllib.parse.urlparse(enlace).query)
st, url, body = n.post("/Cuenta/Restablecer", {"UserId": q["userId"][0], "Token": q["token"][0],
                                               "NuevaContrasena": NUEVA, "ConfirmarContrasena": NUEVA}, pagina_form=ruta)
st2, url2, _ = Navegador().login(c1, NUEVA)
st3, url3, b3 = Navegador().login(c1, PWD)
ok(6, "Nueva contraseña funciona y la anterior ya no", "/Cuenta/Login" in url and "/AreaPersonal" in url2 and "incorrectos" in b3)

# 7 Token reutilizado / inválido
st, url, body = Navegador().get(ruta)
ok(7, "Token reutilizado rechazado", "Enlace no válido" in body)
alterado = ruta[:-6] + ("AAAAAA" if not ruta.endswith("AAAAAA") else "BBBBBB")
st, url, body = Navegador().get(alterado)
ok("7b", "Token alterado rechazado", "Enlace no válido" in body)
nav7 = Navegador()
st, url, body = nav7.post("/Cuenta/Restablecer", {"UserId": q["userId"][0], "Token": q["token"][0],
                                                  "NuevaContrasena": "Otra#Clave33", "ConfirmarContrasena": "Otra#Clave33"},
                          pagina_form="/Cuenta/Login")
ok("7c", "POST directo con token ya usado rechazado", "no es válido" in body)

# 8 Cliente a URL administrativa
cli = Navegador()
cli.login(c3, PWD)
st, url, body = cli.get("/Admin/Usuarios")
ok(8, "Cliente en /Admin/Usuarios -> Acceso denegado (403)", st == 403 and "Acceso denegado" in body, f"(HTTP {st})")

# 10 Cliente intenta asignarse Administrador
id_c3 = sql(f"SELECT Id FROM AspNetUsers WHERE Email='{c3}'")
st, url, body = cli.post("/Admin/CambiarRol", {"id": id_c3, "rol": "Administrador"}, pagina_form="/AreaPersonal")
ok(10, "Cliente no puede autoasignarse Administrador", st == 403 and rol_de(c3) == "Cliente", f"(HTTP {st}, rol={rol_de(c3)})")
ok("10b", "Campo 'Rol' inyectado en el registro ignorado", rol_de(c1) == "Cliente")

# Último administrador
adm = Navegador()
adm.login(*ADMIN)
id_admin = sql(f"SELECT Id FROM AspNetUsers WHERE Email='{ADMIN[0]}'")
st, url, body = adm.post("/Admin/CambiarRol", {"id": id_admin, "rol": "Cliente"}, pagina_form="/Admin/Usuarios")
ok("9a", "No se puede quitar el rol al último administrador", "último administrador" in body and rol_de(ADMIN[0]) == "Administrador")

# 9 Admin cambia rol y estado
st, url, body = adm.post("/Admin/CambiarRol", {"id": id_c3, "rol": "Administrador"}, pagina_form="/Admin/Usuarios")
st_v, url_v, _ = cli.get("/AreaPersonal")  # su cookie antigua ya no vale
cli2 = Navegador()
cli2.login(c3, PWD)
st_a, _, _ = cli2.get("/Admin/Usuarios")
ok(9, "Admin asigna rol Administrador y se aplica", rol_de(c3) == "Administrador" and "/Cuenta/Login" in url_v and st_a == 200)
adm.post("/Admin/CambiarRol", {"id": id_c3, "rol": "Cliente"}, pagina_form="/Admin/Usuarios")
adm.post("/Admin/CambiarEstado", {"id": id_c3, "habilitar": "false"}, pagina_form="/Admin/Usuarios")
st, url, body = Navegador().login(c3, PWD)
st_s, url_s, _ = cli2.get("/AreaPersonal")
ok("9b", "Cuenta deshabilitada: no puede entrar y su sesión activa se corta", "deshabilitada" in body and "/Cuenta/Login" in url_s)
adm.post("/Admin/CambiarEstado", {"id": id_c3, "habilitar": "true"}, pagina_form="/Admin/Usuarios")
st, url, body = Navegador().login(c3, PWD)
ok("9c", "Cuenta rehabilitada vuelve a entrar", "/AreaPersonal" in url)
st, url, body = adm.post("/Admin/CambiarEstado", {"id": id_admin, "habilitar": "false"}, pagina_form="/Admin/Usuarios")
ok("9d", "Admin no puede deshabilitarse a sí mismo", "propia cuenta" in body)

# 11 Cambio con contraseña actual errónea
p = Navegador()
p.login(c3, PWD)
st, url, body = p.post("/Perfil/CambiarContrasena", {"ContrasenaActual": "Erronea#123", "NuevaContrasena": "Cambio#Nuevo9",
                                                      "ConfirmarContrasena": "Cambio#Nuevo9"})
st2, url2, _ = Navegador().login(c3, PWD)
ok(11, "Contraseña actual errónea -> no se modifica", "incorrecta" in body and "/AreaPersonal" in url2)
st, url, body = p.get("/Perfil")
ok("11b", "Perfil muestra los datos propios", c3 in body and "Cliente Tres" in body)

# 12 Misma sesión en otra pestaña (mismo tarro de cookies)
st1, u1, _ = p.get("/AreaPersonal")
st2, u2, _ = p.get("/Perfil")
ok(12, "Recargar / otra pestaña conserva la sesión", "/AreaPersonal" in u1 and "/Perfil" in u2)

# 13 Incógnito (tarro de cookies independiente)
st, url, _ = Navegador().get("/AreaPersonal")
ok(13, "Incógnito no hereda la sesión -> pide login", "/Cuenta/Login" in url)

# 14 Recordarme: cookie persistente vs cookie de sesión
s = Navegador(); s.login(c3, PWD)
r = Navegador(); r.login(c3, PWD, recordar=True)
cs, cr = s.cookie_auth(), r.cookie_auth()
dias = (cr.expires - time.time()) / 86400 if cr and cr.expires else 0
set_auth = [h for h in r.ultimo_set_cookie if h.startswith("AutoTaller.Auth=")]
flags = set_auth[-1].lower() if set_auth else ""
ok(14, "Sin Recordarme = cookie de sesión; con Recordarme = persistente ~7 días",
   cs and cs.expires is None and 6.9 < dias <= 7.01, f"(caduca en {dias:.2f} días)")
ok("14b", "Cookie HttpOnly + Secure + SameSite=Lax", "httponly" in flags and "secure" in flags and "samesite=lax" in flags)
r.logout()
st, url, _ = r.get("/AreaPersonal")
ok("14c", "Logout con Recordarme impide seguir accediendo", "/Cuenta/Login" in url)

# Extras
st, _, body = Navegador().get("/Perfil")
ok("X1", "Ruta protegida sin sesión redirige a login", "/Cuenta/Login" in _)
req = urllib.request.Request(BASE + "/Cuenta/Login", data=b"Email=a%40b.c&Contrasena=x", method="POST")
try:
    code = urllib.request.urlopen(req, context=CTX).status
except urllib.error.HTTPError as e:
    code = e.code
ok("X2", "POST sin token antiforgery rechazado (400)", code == 400, f"(HTTP {code})")

total = len(resultados); bien = sum(r[2] for r in resultados)
print(f"\nRESULTADO: {bien}/{total} verificaciones correctas")
sys.exit(0 if bien == total else 1)

