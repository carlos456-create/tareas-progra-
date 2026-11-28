# AA01 – Módulo integral de autenticación y seguridad (AutoTaller)

Módulo de identidad para el sistema web de un taller de mantenimiento automotriz:
registro, inicio/cierre de sesión, recuperación de cuenta por **correo real**, gestión de perfil
y autorización por roles (**Cliente** / **Administrador**).

**Tecnologías:** ASP.NET Core MVC (.NET 8), SQL Server, Entity Framework Core 8, ASP.NET Core Identity, MailKit (SMTP).

---

## 1. Arquitectura de tres capas

```
AutenticacionSegura.sln
├── src/AutoTaller.Web              → PRESENTACIÓN: Controllers, Views Razor, ViewModels, Program.cs
├── src/AutoTaller.Negocio          → NEGOCIO: servicios (autenticación, perfil, administración),
│                                      reglas, IEmailService (interfaz), seeding
├── src/AutoTaller.Datos            → DATOS: AppDbContext (IdentityDbContext), entidad UsuarioAplicacion,
│                                      migraciones EF Core
├── src/AutoTaller.Infraestructura  → INFRAESTRUCTURA DE CORREO: SmtpEmailService (implementa IEmailService)
└── database/                       → scripts SQL
```

Dependencias: `Web → Negocio → Datos` e `Infraestructura → Negocio`. Los controladores **no** contienen reglas
de negocio ni consultas: validan el formulario (ModelState) y llaman a un servicio. La capa de negocio solo conoce
la interfaz `IEmailService`; la implementación SMTP se inyecta desde `Program.cs`.

| Componente | Archivo principal |
|---|---|
| Registro, login, logout, recuperación | `Negocio/Servicios/ServicioAutenticacion.cs` |
| Perfil y cambio de contraseña | `Negocio/Servicios/ServicioPerfil.cs` |
| Listar usuarios, roles, habilitar/deshabilitar | `Negocio/Servicios/ServicioAdministracionUsuarios.cs` |
| Roles + administrador inicial (seeding) | `Negocio/Servicios/InicializadorIdentidad.cs` |
| Envío de correo real | `Infraestructura/Correo/SmtpEmailService.cs` |
| Configuración de Identity, cookies, seguridad | `Web/Program.cs` |

---

## 2. Requisitos

- .NET SDK 8 (`dotnet --list-sdks`)
- SQL Server (Express o Developer) en `localhost` con autenticación de Windows
- Una cuenta de correo para enviar mensajes por SMTP (por ejemplo Gmail con **contraseña de aplicación**)

## 3. Puesta en marcha

```powershell
git clone <url-del-repositorio>
cd AutenticacionSegura
dotnet tool restore                      # instala dotnet-ef (manifiesto local)
dotnet dev-certs https --trust           # confiar en el certificado HTTPS de desarrollo
```

### 3.1 Base de datos

Por defecto se usa `Server=localhost;Database=AutoTallerIdentidadDB;Trusted_Connection=True` (ver `appsettings.json`).
Si su instancia es `localhost\SQLEXPRESS`, cámbielo en User Secrets:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost\SQLEXPRESS;Database=AutoTallerIdentidadDB;Trusted_Connection=True;TrustServerCertificate=True" --project src/AutoTaller.Web
```

Hay dos formas de preparar la base:

1. **Automática (recomendada):** al ejecutar la aplicación se aplican las migraciones y se crean los roles y el administrador inicial.
2. **Manual con scripts SQL** (carpeta `database/`), en este orden:
   `01_crear_base_datos.sql` → `02_esquema_identity.sql` (generado con `dotnet ef migrations script --idempotent`) → `03_datos_iniciales.sql`.

También se puede usar `dotnet ef database update --project src/AutoTaller.Datos --startup-project src/AutoTaller.Web`.

### 3.2 Secretos (User Secrets – NUNCA en el repositorio)

```powershell
# Administrador inicial (seeding)
dotnet user-secrets set "AdminInicial:Email" "admin@autotaller.test" --project src/AutoTaller.Web
dotnet user-secrets set "AdminInicial:Contrasena" "<contraseña-segura>" --project src/AutoTaller.Web

# Correo SMTP (ejemplo Gmail; requiere verificación en 2 pasos + contraseña de aplicación)
dotnet user-secrets set "Smtp:Host" "smtp.gmail.com" --project src/AutoTaller.Web
dotnet user-secrets set "Smtp:Puerto" "587" --project src/AutoTaller.Web
dotnet user-secrets set "Smtp:Seguridad" "StartTls" --project src/AutoTaller.Web
dotnet user-secrets set "Smtp:Usuario" "<su-cuenta>@gmail.com" --project src/AutoTaller.Web
dotnet user-secrets set "Smtp:Contrasena" "<contraseña-de-aplicacion-16-caracteres>" --project src/AutoTaller.Web
dotnet user-secrets set "Smtp:RemitenteCorreo" "<su-cuenta>@gmail.com" --project src/AutoTaller.Web
```

Los User Secrets se guardan en `%APPDATA%\Microsoft\UserSecrets\<UserSecretsId>\secrets.json`, fuera de la carpeta del proyecto.
En un servidor se usan variables de entorno con doble guion bajo: `Smtp__Contrasena`, `AdminInicial__Contrasena`, etc.

| Clave | Descripción |
|---|---|
| `Smtp:Seguridad` | `StartTls` (587), `Ssl` (465) o `Ninguna` (solo se acepta con `Host=localhost`, para servidores de prueba locales) |
| `Seguridad:PeticionesAutenticacionPorMinuto` | Límite de envíos de login/registro/recuperación por IP y minuto (por defecto 10) |

### 3.3 Ejecutar

```powershell
dotnet run --project src/AutoTaller.Web --launch-profile https
```

Abrir **https://localhost:7137**.

---

## 4. Usuarios ficticios de prueba

| Rol | Correo | Contraseña | Cómo se crea |
|---|---|---|---|
| Administrador | `admin@autotaller.test` | la definida en `AdminInicial:Contrasena` | Seeding al iniciar la app |
| Cliente | `cliente.demo@test.local` | `Cliente#2026` | Registro público en `/Cuenta/Registro` |

> Para probar la recuperación por correo, registre un Cliente con un **buzón real de pruebas** al que tenga acceso.
> Política de contraseñas: mínimo 8 caracteres, con mayúscula, minúscula, número y símbolo.

---

## 5. Funcionalidades y decisiones de seguridad

| Requisito | Implementación |
|---|---|
| Registro | Nombre, correo y contraseña con confirmación. Correo único (Identity `RequireUniqueEmail` + índice único `EmailIndex` en SQL). Siempre se asigna el rol **Cliente**; el ViewModel no tiene campo de rol. |
| Contraseñas | `PasswordHasher` de Identity: **PBKDF2-HMAC-SHA512, sal aleatoria, 100 000 iteraciones** (formato V3, hash `AQAAAAIAAYag…`). Nunca se guarda texto legible. |
| Login | Mensaje genérico "Correo o contraseña incorrectos" (no revela si el correo existe). |
| Bloqueo | 5 intentos fallidos → bloqueo de **5 minutos** (`lockoutOnFailure: true`). Además, límite de 10 envíos por minuto e IP (rate limiting). |
| Cookie | `AutoTaller.Auth`, **HttpOnly**, **Secure** (solo HTTPS), **SameSite=Lax**. |
| Recordarme | Sin marcar → **cookie de sesión** (sin fecha de caducidad). Marcado → **cookie persistente de 7 días** con expiración deslizante. |
| Logout | `SignOutAsync` + cambio de `SecurityStamp`: una copia de la cookie deja de valer de inmediato. |
| Validación del sello | `SecurityStampValidator` con intervalo 0: al cambiar rol, deshabilitar, cambiar contraseña o cerrar sesión, las cookies anteriores se rechazan en la siguiente petición. |
| Recuperación | Token de `DataProtectorTokenProvider` con **vencimiento de 30 minutos**, ligado al `SecurityStamp` (se invalida al usarse). El enlace se envía por SMTP real. Se responde lo mismo exista o no el correo. Al abrir el enlace se valida el token; si no es válido se muestra "Enlace no válido". |
| Perfil | Muestra solo los datos del usuario de la cookie. El cambio de contraseña exige la contraseña actual (`ChangePasswordAsync`). |
| Roles | `[Authorize(Roles = "Administrador")]` en `AdminController`. Política global (`FallbackPolicy`) que exige autenticación en todo lo no marcado `[AllowAnonymous]`. Ocultar el menú es solo visual. |
| Último administrador | No se puede quitar el rol ni deshabilitar al último administrador activo; un admin no puede deshabilitarse a sí mismo. |
| CSRF | `AutoValidateAntiforgeryToken` global en todos los POST. |
| Otros | Validación en servidor con DataAnnotations, `Url.IsLocalUrl` contra redirecciones abiertas, cabeceras `X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy: no-referrer` (para no filtrar el token de la URL), HTTPS + HSTS fuera de desarrollo. |

### Cookie de sesión vs. cookie persistente

- **Cookie de sesión** (sin "Recordarme"): no tiene `expires`. El navegador debería borrarla al cerrarse, **pero**
  Chrome/Edge/Firefox con "Continuar donde lo dejaste" restauran las cookies de sesión, por lo que puede seguir activa.
- **Cookie persistente** ("Recordarme"): tiene `expires` = ahora + 7 días y sobrevive al cierre del navegador.
- Las pestañas del **mismo perfil** comparten cookies (la sesión se mantiene); una ventana de **incógnito** usa un
  almacén de cookies separado y exige iniciar sesión.

---

## 6. Casos de prueba

| N.º | Prueba | Cómo verificar | Resultado esperado |
|---|---|---|---|
| 1 | Registrar Cliente válido | `/Cuenta/Registro` y consulta de `03_datos_iniciales.sql` | Usuario en SQL Server con rol Cliente |
| 2 | Correo duplicado / contraseña inválida | Registrar el mismo correo o `abcdefgh` | Mensajes de validación |
| 3 | Login válido y logout | Entrar, cerrar sesión, abrir `/AreaPersonal` | Redirige al login |
| 4 | Contraseña incorrecta repetida | 5 intentos fallidos | Mensaje genérico y luego bloqueo temporal |
| 5 | Recuperación por correo real | `/Cuenta/OlvideContrasena` | Llega al buzón un enlace que vence en 30 min |
| 6 | Restablecer con token válido | Abrir el enlace y guardar nueva contraseña | Se inicia sesión con la nueva |
| 7 | Token inválido/vencido/reutilizado | Abrir de nuevo el mismo enlace o modificarlo | "Enlace no válido" |
| 8 | Cliente en URL administrativa | Como Cliente, abrir `/Admin/Usuarios` | Acceso denegado (HTTP 403) |
| 9 | Admin cambia rol o estado | `/Admin/Usuarios` | El usuario afectado pierde la sesión y entra con los nuevos permisos / no puede entrar si está deshabilitado |
| 10 | Cliente intenta asignarse Administrador | POST manual a `/Admin/CambiarRol` | 403 y el rol no cambia |
| 11 | Cambio con contraseña actual errónea | `/Perfil/CambiarContrasena` | "La contraseña actual es incorrecta"; no cambia |
| 12 | Actualizar y abrir otra pestaña | F5 y nueva pestaña | Sesión conservada |
| 13 | Ventana de incógnito | Abrir `https://localhost:7137/AreaPersonal` | Pide iniciar sesión |
| 14 | "Recordarme" y logout | DevTools → Application → Cookies | Cookie con caducidad de 7 días; tras logout no hay acceso |

Todos los casos se ejecutaron con un script automático contra la aplicación y SQL Server (34/34 verificaciones correctas).
El caso 5 usó un servidor SMTP local; la evidencia con un buzón real debe capturarse con la cuenta SMTP configurada.
El vencimiento del token (30 min) se configura en `DataProtectionTokenProviderOptions.TokenLifespan`. Para comprobarlo
rápido se puede bajar temporalmente a 1 minuto.

---

## 7. Desarrollo local vs. despliegue público

- En local el enlace del correo apunta a `https://localhost:7137/...`: **solo funciona en el equipo donde corre la app**.
  Si se abre el correo en el celular, el enlace no cargará.
- El enlace se construye con el esquema y host de la petición (`Url.Action(..., Request.Scheme)`). En un despliegue
  público (Azure App Service, IIS, etc.) apuntará automáticamente al dominio real, que debe usar HTTPS.
- En producción: secretos en variables de entorno o Key Vault, `ASPNETCORE_ENVIRONMENT=Production`, certificado
  válido, HSTS activo, y si hay proxy inverso configurar `ForwardedHeaders` y `AllowedHosts`.
- Las claves de Data Protection (que firman cookies y tokens) deben persistirse y compartirse si hay varias instancias.

---

## 8. Mejoras opcionales no implementadas

Autenticación de dos factores (TOTP) e inicio de sesión con Google/OpenID Connect.

## 9. Fuentes

- Microsoft Learn – Introducción a Identity en ASP.NET Core: https://learn.microsoft.com/aspnet/core/security/authentication/identity
- Microsoft Learn – Configuración de Identity (contraseñas, bloqueo, cookies): https://learn.microsoft.com/aspnet/core/security/authentication/identity-configuration
- Microsoft Learn – Confirmación de cuenta y recuperación de contraseña: https://learn.microsoft.com/aspnet/core/security/authentication/accconfirm
- Microsoft Learn – Almacenamiento seguro de secretos (User Secrets): https://learn.microsoft.com/aspnet/core/security/app-secrets
- Microsoft Learn – Autorización basada en roles: https://learn.microsoft.com/aspnet/core/security/authorization/roles
- Microsoft Learn – Prevención de ataques CSRF: https://learn.microsoft.com/aspnet/core/security/anti-request-forgery
- Microsoft Learn – Rate limiting middleware: https://learn.microsoft.com/aspnet/core/performance/rate-limit
- MailKit: https://github.com/jstedfast/MailKit
- OWASP Authentication / Forgot Password / Password Storage Cheat Sheets: https://cheatsheetseries.owasp.org
