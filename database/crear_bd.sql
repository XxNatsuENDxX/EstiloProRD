-- ============================================================================
-- EstiloPro RD — Script reproducible de creación y datos semilla (SQL Server)
-- Base de datos: EstiloProRD (6 tablas en 3FN)
-- ============================================================================

IF DB_ID('EstiloProRD') IS NULL
BEGIN
    CREATE DATABASE EstiloProRD;
END
GO

USE EstiloProRD;
GO

IF OBJECT_ID('dbo.Clientes', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Clientes (
        Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        Nombre NVARCHAR(120) NOT NULL,
        Telefono NVARCHAR(30) NOT NULL,
        Activo BIT NOT NULL CONSTRAINT DF_Clientes_Activo DEFAULT (1)
    );
END
GO

IF OBJECT_ID('dbo.Barberos', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Barberos (
        Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        Nombre NVARCHAR(120) NOT NULL,
        Especialidad NVARCHAR(120) NOT NULL,
        PorcentajeComision DECIMAL(10,2) NOT NULL,
        Activo BIT NOT NULL CONSTRAINT DF_Barberos_Activo DEFAULT (1),
        CONSTRAINT CK_Barberos_Porcentaje CHECK (PorcentajeComision > 0 AND PorcentajeComision <= 100)
    );
END
GO

IF OBJECT_ID('dbo.Insumos', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Insumos (
        Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        Nombre NVARCHAR(120) NOT NULL,
        Stock INT NOT NULL,
        StockMinimo INT NOT NULL,
        CostoUnitario DECIMAL(10,2) NOT NULL,
        Activo BIT NOT NULL CONSTRAINT DF_Insumos_Activo DEFAULT (1),
        CONSTRAINT UQ_Insumos_Nombre UNIQUE (Nombre),
        CONSTRAINT CK_Insumos_Stock CHECK (Stock >= 0 AND StockMinimo >= 0),
        CONSTRAINT CK_Insumos_Costo CHECK (CostoUnitario >= 0)
    );
END
GO

IF OBJECT_ID('dbo.Servicios', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Servicios (
        Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        Nombre NVARCHAR(120) NOT NULL,
        Precio DECIMAL(10,2) NOT NULL,
        DuracionMinutos INT NOT NULL,
        Activo BIT NOT NULL CONSTRAINT DF_Servicios_Activo DEFAULT (1),
        TipoServicio NVARCHAR(20) NOT NULL,
        InsumoId INT NULL,
        CantidadInsumo INT NULL,
        CONSTRAINT UQ_Servicios_Nombre UNIQUE (Nombre),
        CONSTRAINT CK_Servicios_Precio CHECK (Precio > 0),
        CONSTRAINT CK_Servicios_Duracion CHECK (DuracionMinutos > 0 AND DuracionMinutos <= 480),
        CONSTRAINT FK_Servicios_Insumos FOREIGN KEY (InsumoId) REFERENCES dbo.Insumos(Id)
    );
END
GO

IF OBJECT_ID('dbo.Citas', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Citas (
        Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        ClienteId INT NOT NULL,
        BarberoId INT NOT NULL,
        ServicioId INT NOT NULL,
        FechaHoraInicio DATETIME2 NOT NULL,
        FechaHoraFin DATETIME2 NOT NULL,
        PrecioCobrado DECIMAL(10,2) NOT NULL,
        Estado INT NOT NULL,
        CONSTRAINT CK_Citas_Fechas CHECK (FechaHoraFin > FechaHoraInicio),
        CONSTRAINT FK_Citas_Clientes FOREIGN KEY (ClienteId) REFERENCES dbo.Clientes(Id),
        CONSTRAINT FK_Citas_Barberos FOREIGN KEY (BarberoId) REFERENCES dbo.Barberos(Id),
        CONSTRAINT FK_Citas_Servicios FOREIGN KEY (ServicioId) REFERENCES dbo.Servicios(Id)
    );
END
GO

IF OBJECT_ID('dbo.Comisiones', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Comisiones (
        Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        CitaId INT NOT NULL,
        BarberoId INT NOT NULL,
        Fecha DATETIME2 NOT NULL,
        MontoServicio DECIMAL(10,2) NOT NULL,
        CostoInsumo DECIMAL(10,2) NOT NULL,
        MontoComision DECIMAL(10,2) NOT NULL,
        Estado INT NOT NULL,
        CONSTRAINT UQ_Comisiones_CitaId UNIQUE (CitaId),
        CONSTRAINT FK_Comisiones_Citas FOREIGN KEY (CitaId) REFERENCES dbo.Citas(Id),
        CONSTRAINT FK_Comisiones_Barberos FOREIGN KEY (BarberoId) REFERENCES dbo.Barberos(Id)
    );
END
GO

-- Datos semilla ficticios (solo si Clientes y Barberos están vacíos)
IF NOT EXISTS (SELECT 1 FROM dbo.Clientes) AND NOT EXISTS (SELECT 1 FROM dbo.Barberos)
BEGIN
    INSERT INTO dbo.Clientes (Nombre, Telefono, Activo) VALUES
        (N'Carlos Mejía', N'809-555-0101', 1),
        (N'Ana Rodríguez', N'809-555-0102', 1),
        (N'Luis Ramírez', N'829-555-0103', 1),
        (N'Sofía Castillo', N'849-555-0104', 1);

    INSERT INTO dbo.Barberos (Nombre, Especialidad, PorcentajeComision, Activo) VALUES
        (N'Marcos Santana', N'Barbería Clásica', 50.00, 1),
        (N'Elena Vargas', N'Color y Keratina', 45.00, 1),
        (N'Joel Peralta', N'Cortes Modernos', 40.00, 1);

    INSERT INTO dbo.Insumos (Nombre, Stock, StockMinimo, CostoUnitario, Activo) VALUES
        (N'Tinte Profesional #4', 6, 3, 350.00, 1),
        (N'Keratina Brasileña', 2, 3, 600.00, 1),
        (N'Peróxido 20 Vol.', 10, 4, 150.00, 1),
        (N'Cera Mate Premium', 8, 2, 250.00, 1);

    DECLARE @TinteId INT = (SELECT Id FROM dbo.Insumos WHERE Nombre = N'Tinte Profesional #4');
    DECLARE @KeratinaId INT = (SELECT Id FROM dbo.Insumos WHERE Nombre = N'Keratina Brasileña');

    INSERT INTO dbo.Servicios (Nombre, Precio, DuracionMinutos, Activo, TipoServicio, InsumoId, CantidadInsumo) VALUES
        (N'Corte Clásico', 500.00, 30, 1, N'Basico', NULL, NULL),
        (N'Corte y Barba', 800.00, 45, 1, N'Basico', NULL, NULL),
        (N'Tinte Completo', 2200.00, 90, 1, N'Tecnico', @TinteId, 1),
        (N'Alisado Keratina', 3500.00, 120, 1, N'Tecnico', @KeratinaId, 2);

    DECLARE @Cliente1 INT = (SELECT TOP 1 Id FROM dbo.Clientes WHERE Nombre = N'Carlos Mejía');
    DECLARE @Cliente2 INT = (SELECT TOP 1 Id FROM dbo.Clientes WHERE Nombre = N'Ana Rodríguez');
    DECLARE @Barbero1 INT = (SELECT TOP 1 Id FROM dbo.Barberos WHERE Nombre = N'Marcos Santana');
    DECLARE @Barbero2 INT = (SELECT TOP 1 Id FROM dbo.Barberos WHERE Nombre = N'Elena Vargas');
    DECLARE @ServBasico INT = (SELECT Id FROM dbo.Servicios WHERE Nombre = N'Corte y Barba');
    DECLARE @ServTinte INT = (SELECT Id FROM dbo.Servicios WHERE Nombre = N'Tinte Completo');

    DECLARE @Hoy DATETIME2 = CAST(CAST(GETDATE() AS DATE) AS DATETIME2);

    INSERT INTO dbo.Citas (ClienteId, BarberoId, ServicioId, FechaHoraInicio, FechaHoraFin, PrecioCobrado, Estado) VALUES
        (@Cliente1, @Barbero1, @ServBasico, DATEADD(HOUR, 9, @Hoy), DATEADD(MINUTE, 585, @Hoy), 800.00, 2),
        (@Cliente2, @Barbero2, @ServTinte, DATEADD(HOUR, 11, @Hoy), DATEADD(MINUTE, 750, @Hoy), 2200.00, 0);

    DECLARE @Cita1 INT = (SELECT TOP 1 Id FROM dbo.Citas WHERE ClienteId = @Cliente1 AND Estado = 2);

    INSERT INTO dbo.Comisiones (CitaId, BarberoId, Fecha, MontoServicio, CostoInsumo, MontoComision, Estado) VALUES
        (@Cita1, @Barbero1, DATEADD(HOUR, 9, @Hoy), 800.00, 0.00, 400.00, 0);
END
GO
