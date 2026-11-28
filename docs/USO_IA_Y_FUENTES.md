# Declaración de uso de IA, prompts y fuentes – AA01

**Estudiante:** _[Apellido Nombre]_  **Paralelo:** _[3AM / 3BM / 3AN]_  **Fecha:** _[dd/mm/aaaa]_
**Repositorio:** _[enlace de GitHub]_

> BORRADOR. Revíselo y complételo con sus propias palabras antes de exportarlo a PDF. Las secciones marcadas
> con _[ ]_ debe llenarlas usted. El enunciado exige poder sustentar todo el código.

## 1. Herramienta utilizada

| Herramienta | Versión / modelo | Uso |
|---|---|---|
| Claude Code (extensión de VS Code) | Claude Opus 5.5 (Anthropic) | Generación de la estructura del proyecto, código, scripts SQL, pruebas automáticas y README |

## 2. Prompts utilizados

| N.º | Prompt (literal) | Finalidad |
|---|---|---|
| 1 | "tienes acceso a esta carpeta de mi pc? C:\Users\...\Downloads\autonomo" | Que el asistente leyera el PDF del enunciado |
| 2 | "haz la tarea que dice ese autonomo porfa" | Generar el módulo completo según el enunciado WEB_AA01_AutenticacionSegura.pdf |
| _[3]_ | _[agregue aquí cualquier prompt adicional]_ | |

## 3. Componentes generados con apoyo de IA

- Estructura de la solución en tres capas (Web, Negocio, Datos) más el proyecto de Infraestructura de correo.
- `AppDbContext`, entidad `UsuarioAplicacion`, migración inicial y scripts SQL.
- Servicios de negocio: autenticación, perfil, administración de usuarios e inicializador (seeding).
- `SmtpEmailService` con MailKit.
- Controladores, ViewModels con validaciones y vistas Razor.
- Configuración de seguridad en `Program.cs` (Identity, cookies, bloqueo, antiforgery, rate limiting, cabeceras).
- Script de pruebas end-to-end y servidor SMTP local de prueba.
- README.

## 4. Correcciones realizadas durante el desarrollo

- MailKit 4.8.0 tenía una vulnerabilidad conocida (GHSA-9j88-vvj5-vhgr); se actualizó a 5.0.0 y se adaptó la llamada `SendAsync(new SendRequest(mensaje))` al cambio de API.
- Se eliminó el correo del usuario dentro de un `confirm()` de JavaScript en la vista de administración para evitar una posible inyección de script.
- Se agregó validación del token al abrir el enlace (`VerifyUserTokenAsync`) para rechazar enlaces usados o vencidos antes de mostrar el formulario.
- Se configuró `WebEncoderOptions` para que Razor no convierta tildes y ñ en entidades HTML.
- _[Agregue las correcciones o cambios que usted hizo]_

## 5. Verificaciones propias

- Ejecución de 34 verificaciones automáticas que cubren los 14 casos mínimos (todas correctas).
- Comprobación en SQL Server de que `PasswordHash` contiene un hash PBKDF2 (`AQAAAAIAAYag...`) y no la contraseña.
- _[Describa sus pruebas manuales: envío a su buzón real, prueba en incógnito, revisión de cookies en DevTools, etc.]_
- _[Explique con sus palabras cómo funciona el token de recuperación y por qué deja de servir tras usarse]_

## 6. Fuentes consultadas

- Microsoft Learn – Identity en ASP.NET Core: https://learn.microsoft.com/aspnet/core/security/authentication/identity
- Microsoft Learn – Configuración de Identity: https://learn.microsoft.com/aspnet/core/security/authentication/identity-configuration
- Microsoft Learn – Confirmación de cuenta y recuperación de contraseña: https://learn.microsoft.com/aspnet/core/security/authentication/accconfirm
- Microsoft Learn – User Secrets: https://learn.microsoft.com/aspnet/core/security/app-secrets
- Microsoft Learn – Autorización por roles: https://learn.microsoft.com/aspnet/core/security/authorization/roles
- Microsoft Learn – Antiforgery (CSRF): https://learn.microsoft.com/aspnet/core/security/anti-request-forgery
- MailKit: https://github.com/jstedfast/MailKit
- OWASP Cheat Sheet Series (Authentication, Forgot Password, Password Storage): https://cheatsheetseries.owasp.org
