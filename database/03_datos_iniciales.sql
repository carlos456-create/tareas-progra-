/* =========================================================================
   Paso 3: roles del sistema.
   El administrador inicial NO se inserta por SQL: su contraseña debe pasar por
   el PasswordHasher de ASP.NET Core Identity. Lo crea la aplicación al iniciar
   (InicializadorIdentidad) con los datos de User Secrets "AdminInicial".
   ========================================================================= */
USE AutoTallerIdentidadDB;
GO

IF NOT EXISTS (SELECT 1 FROM AspNetRoles WHERE NormalizedName = N'CLIENTE')
    INSERT INTO AspNetRoles (Id, Name, NormalizedName, ConcurrencyStamp)
    VALUES (CONVERT(nvarchar(450), NEWID()), N'Cliente', N'CLIENTE', CONVERT(nvarchar(max), NEWID()));

IF NOT EXISTS (SELECT 1 FROM AspNetRoles WHERE NormalizedName = N'ADMINISTRADOR')
    INSERT INTO AspNetRoles (Id, Name, NormalizedName, ConcurrencyStamp)
    VALUES (CONVERT(nvarchar(450), NEWID()), N'Administrador', N'ADMINISTRADOR', CONVERT(nvarchar(max), NEWID()));
GO

/* Consulta útil para la evidencia del caso de prueba 1 (usuario creado con rol Cliente)
   y para verificar que la contraseña se guarda como hash (AQAAAAIAAYag...) y no en texto: */
SELECT u.NombreCompleto, u.Email, r.Name AS Rol, u.Habilitado,
       LEFT(u.PasswordHash, 20) + '...' AS PasswordHash_Inicio,
       u.AccessFailedCount, u.LockoutEnd
FROM AspNetUsers u
LEFT JOIN AspNetUserRoles ur ON ur.UserId = u.Id
LEFT JOIN AspNetRoles r ON r.Id = ur.RoleId
ORDER BY u.FechaRegistroUtc;
GO
