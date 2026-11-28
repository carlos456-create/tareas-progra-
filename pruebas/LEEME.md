# Pruebas automáticas end-to-end

Recorren los 14 casos mínimos del enunciado contra la aplicación en ejecución y SQL Server (34 verificaciones).
Usan un servidor SMTP local (`smtp_local.py`) que guarda los correos como `.eml`, para comprobar el enlace
y el token sin depender de un buzón externo. **La evidencia de correo real se captura aparte con la cuenta SMTP configurada.**

```powershell
# Terminal 1: SMTP de prueba
python -I pruebas/smtp_local.py C:\temp\correos 2525

# Terminal 2: app apuntando al SMTP local (variables solo para esta terminal)
$env:Smtp__Host="localhost"; $env:Smtp__Puerto="2525"; $env:Smtp__Seguridad="Ninguna"
$env:Smtp__Usuario="prueba"; $env:Smtp__Contrasena="prueba"; $env:Smtp__RemitenteCorreo="no-responder@autotaller.test"
$env:Seguridad__PeticionesAutenticacionPorMinuto="1000"
dotnet run --project src/AutoTaller.Web --launch-profile https

# Terminal 3: pruebas (requiere sqlcmd en el PATH)
$env:ADMIN_PASSWORD="<la misma de AdminInicial:Contrasena>"; $env:PYTHONIOENCODING="utf-8"
python -I pruebas/pruebas_e2e.py C:\temp\correos
```
