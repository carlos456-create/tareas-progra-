/* =========================================================================
   AA01 - Módulo de autenticación y seguridad (AutoTaller)
   Paso 1: crear la base de datos en SQL Server.
   Ejecutar en SSMS / sqlcmd conectado a la instancia local.
   ========================================================================= */
IF DB_ID(N'AutoTallerIdentidadDB') IS NULL
BEGIN
    CREATE DATABASE AutoTallerIdentidadDB;
END
GO

USE AutoTallerIdentidadDB;
GO
/* Siguiente paso: ejecutar 02_esquema_identity.sql (generado con
   "dotnet ef migrations script --idempotent") y luego 03_datos_iniciales.sql.
   Alternativa: simplemente ejecutar la aplicación; al iniciar aplica las
   migraciones y crea los roles y el administrador inicial automáticamente. */
