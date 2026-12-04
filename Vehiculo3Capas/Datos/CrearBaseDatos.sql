-- Ejecuta este script en SQL Server (o LocalDB) para crear la base de datos y la tabla.
IF DB_ID('VehiculosDB') IS NULL
    CREATE DATABASE VehiculosDB;
GO

USE VehiculosDB;
GO

IF OBJECT_ID('dbo.Vehiculos') IS NULL
BEGIN
    CREATE TABLE dbo.Vehiculos (
        Id          INT IDENTITY(1,1) PRIMARY KEY,
        Placa       NVARCHAR(10)  NOT NULL UNIQUE,
        Marca       NVARCHAR(100) NOT NULL,
        Modelo      NVARCHAR(100) NOT NULL,
        Anio        INT           NOT NULL,
        Kilometraje INT           NOT NULL DEFAULT 0
    );

    INSERT INTO dbo.Vehiculos (Placa, Marca, Modelo, Anio, Kilometraje) VALUES
        ('ABC-123', 'Toyota', 'Corolla', 2020, 45000),
        ('XYZ-987', 'Chevrolet', 'Aveo', 2018, 82000);
END
GO
