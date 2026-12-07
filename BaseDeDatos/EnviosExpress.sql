
CREATE DATABASE EnviosExpressDB;
GO

USE EnviosExpressDB;
GO

/* ===================== TABLAS OBLIGATORIAS ===================== */

CREATE TABLE Usuarios (
    IdUsuario      INT IDENTITY(1,1) PRIMARY KEY,
    NombreUsuario  VARCHAR(30)   NOT NULL UNIQUE,
    Contrasena     VARBINARY(32) NOT NULL,            -- hash SHA-256
    NombreCompleto VARCHAR(80)   NOT NULL,
    Rol            VARCHAR(15)   NOT NULL,
    Activo         BIT           NOT NULL DEFAULT 1,
    FechaCreacion  DATETIME      NOT NULL DEFAULT GETDATE(),
    CONSTRAINT CK_Usuarios_Rol CHECK (Rol IN ('Admin', 'Operador'))
);
GO

CREATE TABLE Bitacora (
    IdBitacora    INT IDENTITY(1,1) PRIMARY KEY,
    IdUsuario     INT          NOT NULL,
    Accion        VARCHAR(30)  NOT NULL,              -- Login, Crear, Editar, Eliminar...
    TablaAfectada VARCHAR(30)  NULL,
    Detalle       VARCHAR(200) NULL,
    FechaHora     DATETIME     NOT NULL DEFAULT GETDATE(),
    CONSTRAINT FK_Bitacora_Usuarios FOREIGN KEY (IdUsuario) REFERENCES Usuarios(IdUsuario)
);
GO

/* ===================== CATALOGOS DEL TEMA ===================== */

CREATE TABLE Zonas (
    IdZona      INT IDENTITY(1,1) PRIMARY KEY,
    Provincia   VARCHAR(40)  NOT NULL,
    Nombre      VARCHAR(50)  NOT NULL,                -- distrito / sector
    TarifaBase  DECIMAL(8,2) NOT NULL,
    Activa      BIT          NOT NULL DEFAULT 1,
    CONSTRAINT UQ_Zonas_ProvinciaNombre UNIQUE (Provincia, Nombre),
    CONSTRAINT CK_Zonas_Tarifa CHECK (TarifaBase >= 0)
);
GO

CREATE TABLE TiposServicio (
    IdServicio     INT IDENTITY(1,1) PRIMARY KEY,
    Nombre         VARCHAR(30)  NOT NULL UNIQUE,      -- Estándar, Express, Mismo día
    PrecioPorKg    DECIMAL(6,2) NOT NULL,
    DiasEstimados  INT          NOT NULL,
    Activo         BIT          NOT NULL DEFAULT 1,
    CONSTRAINT CK_Servicio_Precio CHECK (PrecioPorKg >= 0),
    CONSTRAINT CK_Servicio_Dias   CHECK (DiasEstimados >= 0)
);
GO

CREATE TABLE Sucursales (
    IdSucursal INT IDENTITY(1,1) PRIMARY KEY,
    Nombre     VARCHAR(60)  NOT NULL UNIQUE,
    IdZona     INT          NOT NULL,
    Direccion  VARCHAR(150) NOT NULL,
    Telefono   VARCHAR(15)  NOT NULL,
    Encargado  VARCHAR(80)  NOT NULL,
    Activa     BIT          NOT NULL DEFAULT 1,
    CONSTRAINT FK_Sucursales_Zonas FOREIGN KEY (IdZona) REFERENCES Zonas(IdZona)
);
GO

CREATE TABLE Repartidores (
    IdRepartidor INT IDENTITY(1,1) PRIMARY KEY,
    Nombre       VARCHAR(50) NOT NULL,
    Apellido     VARCHAR(50) NOT NULL,
    Cedula       VARCHAR(20) NOT NULL UNIQUE,
    Telefono     VARCHAR(15) NOT NULL,
    Vehiculo     VARCHAR(30) NOT NULL,               
    IdSucursal   INT         NOT NULL,                
    Activo       BIT         NOT NULL DEFAULT 1,
    CONSTRAINT FK_Repartidores_Sucursales FOREIGN KEY (IdSucursal) REFERENCES Sucursales(IdSucursal)
);
GO

/* ===================== PERSONAS ===================== */

CREATE TABLE Remitentes (
    IdRemitente   INT IDENTITY(1,1) PRIMARY KEY,
    Cedula        VARCHAR(20)  NOT NULL UNIQUE,
    Nombre        VARCHAR(50)  NOT NULL,
    Apellido      VARCHAR(50)  NOT NULL,
    Telefono      VARCHAR(15)  NOT NULL,
    Correo        VARCHAR(80)  NULL,
    Direccion     VARCHAR(150) NOT NULL,
    FechaRegistro DATETIME     NOT NULL DEFAULT GETDATE(),
    Activo        BIT          NOT NULL DEFAULT 1
);
GO

CREATE TABLE Destinatarios (
    IdDestinatario  INT IDENTITY(1,1) PRIMARY KEY,
    Nombre          VARCHAR(50)  NOT NULL,
    Apellido        VARCHAR(50)  NOT NULL,
    Telefono        VARCHAR(15)  NOT NULL,
    IdZona          INT          NOT NULL,
    DireccionExacta VARCHAR(200) NOT NULL,
    Activo          BIT          NOT NULL DEFAULT 1,
    CONSTRAINT FK_Destinatarios_Zonas FOREIGN KEY (IdZona) REFERENCES Zonas(IdZona)
);
GO

/* ===================== TABLAS TRANSACCIONALES ===================== */

CREATE TABLE Envios (
    IdEnvio           INT IDENTITY(1,1) PRIMARY KEY,
    Guia              AS CAST('EE-' + RIGHT('000000' + CAST(IdEnvio AS VARCHAR(10)), 6) AS VARCHAR(20)) PERSISTED,
    IdRemitente       INT           NOT NULL,
    IdDestinatario    INT           NOT NULL,
    IdSucursalOrigen  INT           NOT NULL,
    IdSucursalDestino INT           NOT NULL,
    IdServicio        INT           NOT NULL,
    IdRepartidor      INT           NULL,             -- se asigna para la entrega final
    FechaRegistro     DATETIME      NOT NULL DEFAULT GETDATE(),
    FechaEntrega      DATETIME      NULL,
    EstadoActual      VARCHAR(20)   NOT NULL DEFAULT 'Registrado',
    CostoEnvio        DECIMAL(10,2) NOT NULL,         -- se guarda el costo vigente al momento del envio
    MontoContraEntrega DECIMAL(10,2) NOT NULL DEFAULT 0,
    EfectivoLiquidado BIT           NOT NULL DEFAULT 0,
    Observaciones     VARCHAR(200)  NULL,
    CONSTRAINT FK_Envios_Remitentes     FOREIGN KEY (IdRemitente)       REFERENCES Remitentes(IdRemitente),
    CONSTRAINT FK_Envios_Destinatarios  FOREIGN KEY (IdDestinatario)    REFERENCES Destinatarios(IdDestinatario),
    CONSTRAINT FK_Envios_SucOrigen      FOREIGN KEY (IdSucursalOrigen)  REFERENCES Sucursales(IdSucursal),
    CONSTRAINT FK_Envios_SucDestino     FOREIGN KEY (IdSucursalDestino) REFERENCES Sucursales(IdSucursal),
    CONSTRAINT FK_Envios_Servicios      FOREIGN KEY (IdServicio)        REFERENCES TiposServicio(IdServicio),
    CONSTRAINT FK_Envios_Repartidores   FOREIGN KEY (IdRepartidor)      REFERENCES Repartidores(IdRepartidor),
    CONSTRAINT CK_Envios_Estado CHECK (EstadoActual IN
        ('Registrado','En tránsito','En sucursal destino','En reparto','Entregado','Intento fallido','Devuelto','Cancelado')),
    CONSTRAINT CK_Envios_Costo     CHECK (CostoEnvio >= 0),
    CONSTRAINT CK_Envios_Contra    CHECK (MontoContraEntrega >= 0),
    CONSTRAINT CK_Envios_Liquidado CHECK (EfectivoLiquidado = 0 OR MontoContraEntrega > 0),
    CONSTRAINT CK_Envios_FechaEntrega CHECK (
        (EstadoActual = 'Entregado' AND FechaEntrega IS NOT NULL AND FechaEntrega >= FechaRegistro)
        OR (EstadoActual <> 'Entregado' AND FechaEntrega IS NULL))
);
GO

CREATE UNIQUE INDEX UX_Envios_Guia ON Envios(Guia);
GO

CREATE TABLE Paquetes (
    IdPaquete      INT IDENTITY(1,1) PRIMARY KEY,
    IdEnvio        INT           NOT NULL,
    Descripcion    VARCHAR(100)  NOT NULL,
    PesoKg         DECIMAL(6,2)  NOT NULL,
    ValorDeclarado DECIMAL(10,2) NOT NULL DEFAULT 0,
    Fragil         BIT           NOT NULL DEFAULT 0,
    CONSTRAINT FK_Paquetes_Envios FOREIGN KEY (IdEnvio) REFERENCES Envios(IdEnvio),
    CONSTRAINT CK_Paquetes_Peso  CHECK (PesoKg > 0),
    CONSTRAINT CK_Paquetes_Valor CHECK (ValorDeclarado >= 0)
);
GO

-- Historial de movimientos de cada envio (tracking)
CREATE TABLE SeguimientoEnvio (
    IdSeguimiento INT IDENTITY(1,1) PRIMARY KEY,
    IdEnvio       INT          NOT NULL,
    Estado        VARCHAR(20)  NOT NULL,
    IdSucursal    INT          NULL,                  -- donde ocurrio el movimiento (NULL si va en transito)
    IdUsuario     INT          NOT NULL,              -- quien lo registro
    Nota          VARCHAR(150) NULL,
    FechaHora     DATETIME     NOT NULL DEFAULT GETDATE(),
    CONSTRAINT FK_Seg_Envios     FOREIGN KEY (IdEnvio)    REFERENCES Envios(IdEnvio),
    CONSTRAINT FK_Seg_Sucursales FOREIGN KEY (IdSucursal) REFERENCES Sucursales(IdSucursal),
    CONSTRAINT FK_Seg_Usuarios   FOREIGN KEY (IdUsuario)  REFERENCES Usuarios(IdUsuario),
    CONSTRAINT CK_Seg_Estado CHECK (Estado IN
        ('Registrado','En tránsito','En sucursal destino','En reparto','Entregado','Intento fallido','Devuelto','Cancelado')),
    CONSTRAINT CK_Seg_NotaFallo CHECK (Estado <> 'Intento fallido' OR Nota IS NOT NULL)
);
GO

CREATE TABLE Cotizaciones (
    IdCotizacion         INT IDENTITY(1,1) PRIMARY KEY,
    IdSucursalOrigen     INT           NOT NULL,
    IdZonaDestino        INT           NOT NULL,
    DireccionDestino     VARCHAR(200)  NULL,
    IdServicio           INT           NOT NULL,
    PesoTotalKg          DECIMAL(8,2)  NOT NULL,
    DistanciaKm          DECIMAL(8,2)  NULL,
    DuracionRutaMinutos  INT           NULL,
    TarifaBaseAplicada   DECIMAL(8,2)  NOT NULL,
    PrecioPorKgAplicado  DECIMAL(6,2)  NOT NULL,
    TarifaKmAplicada     DECIMAL(6,2)  NOT NULL,
    CostoCalculado       DECIMAL(10,2) NOT NULL,
    FechaCotizacion      DATETIME      NOT NULL DEFAULT GETDATE(),
    FechaRecepcion       DATETIME      NOT NULL,
    FechaEntregaEstimada DATETIME      NOT NULL,
    IdUsuario            INT           NOT NULL,
    CONSTRAINT FK_Cotizaciones_Sucursales FOREIGN KEY (IdSucursalOrigen) REFERENCES Sucursales(IdSucursal),
    CONSTRAINT FK_Cotizaciones_Zonas      FOREIGN KEY (IdZonaDestino)    REFERENCES Zonas(IdZona),
    CONSTRAINT FK_Cotizaciones_Servicios  FOREIGN KEY (IdServicio)       REFERENCES TiposServicio(IdServicio),
    CONSTRAINT FK_Cotizaciones_Usuarios   FOREIGN KEY (IdUsuario)        REFERENCES Usuarios(IdUsuario),
    CONSTRAINT CK_Cotizaciones_Peso   CHECK (PesoTotalKg > 0),
    CONSTRAINT CK_Cotizaciones_Montos CHECK (TarifaBaseAplicada >= 0 AND PrecioPorKgAplicado >= 0
                                             AND TarifaKmAplicada >= 0 AND CostoCalculado >= 0),
    CONSTRAINT CK_Cotizaciones_Ruta   CHECK ((DistanciaKm IS NULL OR DistanciaKm >= 0)
                                             AND (DuracionRutaMinutos IS NULL OR DuracionRutaMinutos >= 0))
);
GO

CREATE INDEX IX_Envios_Remitente    ON Envios(IdRemitente);
CREATE INDEX IX_Envios_Destinatario ON Envios(IdDestinatario);
CREATE INDEX IX_Envios_Repartidor   ON Envios(IdRepartidor);
CREATE INDEX IX_Paquetes_Envio      ON Paquetes(IdEnvio);
CREATE INDEX IX_Seg_Envio           ON SeguimientoEnvio(IdEnvio);
CREATE INDEX IX_Bitacora_Usuario    ON Bitacora(IdUsuario);
CREATE INDEX IX_Cotizaciones_Fecha  ON Cotizaciones(FechaCotizacion);
GO

/* ===================== VISTAS (listados con JOIN) ===================== */

-- Panel principal de envios
CREATE VIEW vw_PanelEnvios AS
SELECT  e.IdEnvio,
        e.Guia,
        e.FechaRegistro,
        r.Nombre + ' ' + r.Apellido           AS Remitente,
        d.Nombre + ' ' + d.Apellido           AS Destinatario,
        z.Provincia,
        z.Nombre                              AS ZonaDestino,
        so.Nombre                             AS SucursalOrigen,
        sd.Nombre                             AS SucursalDestino,
        s.Nombre                              AS Servicio,
        ISNULL(rp.Nombre + ' ' + rp.Apellido, 'Sin asignar') AS Repartidor,
        ISNULL(p.NumPaquetes, 0)              AS NumPaquetes,
        ISNULL(p.PesoTotal, 0)                AS PesoTotalKg,
        e.CostoEnvio,
        e.MontoContraEntrega,
        e.EstadoActual
FROM    Envios e
        INNER JOIN Remitentes r      ON r.IdRemitente     = e.IdRemitente
        INNER JOIN Destinatarios d   ON d.IdDestinatario  = e.IdDestinatario
        INNER JOIN Zonas z           ON z.IdZona          = d.IdZona
        INNER JOIN Sucursales so     ON so.IdSucursal     = e.IdSucursalOrigen
        INNER JOIN Sucursales sd     ON sd.IdSucursal     = e.IdSucursalDestino
        INNER JOIN TiposServicio s   ON s.IdServicio      = e.IdServicio
        LEFT  JOIN Repartidores rp   ON rp.IdRepartidor   = e.IdRepartidor
        LEFT  JOIN (SELECT IdEnvio, COUNT(*) AS NumPaquetes, SUM(PesoKg) AS PesoTotal
                    FROM Paquetes GROUP BY IdEnvio) p ON p.IdEnvio = e.IdEnvio;
GO

-- Efectivo (contra entrega) que cada repartidor debe liquidar
CREATE VIEW vw_EfectivoPorLiquidar AS
SELECT  rp.IdRepartidor,
        rp.Nombre + ' ' + rp.Apellido AS Repartidor,
        COUNT(*)                      AS EntregasPendientes,
        SUM(e.MontoContraEntrega)     AS EfectivoPorLiquidar
FROM    Envios e
        INNER JOIN Repartidores rp ON rp.IdRepartidor = e.IdRepartidor
WHERE   e.EstadoActual = 'Entregado'
        AND e.MontoContraEntrega > 0
        AND e.EfectivoLiquidado = 0
GROUP BY rp.IdRepartidor, rp.Nombre, rp.Apellido;
GO

-- Cantidad de envios e ingresos por sucursal de origen
CREATE VIEW vw_IngresosPorSucursal AS
SELECT  s.IdSucursal,
        s.Nombre                      AS Sucursal,
        COUNT(e.IdEnvio)              AS TotalEnvios,
        ISNULL(SUM(e.CostoEnvio), 0)  AS Ingresos
FROM    Sucursales s
        LEFT JOIN Envios e ON e.IdSucursalOrigen = s.IdSucursal
                           AND e.EstadoActual <> 'Cancelado'
GROUP BY s.IdSucursal, s.Nombre;
GO

/* ===================== DATOS DE PRUEBA ===================== */

-- Contrasenas: SHA-256 del texto ASCII (literal VARCHAR, sin prefijo N)
INSERT INTO Usuarios (NombreUsuario, Contrasena, NombreCompleto, Rol) VALUES
('admin',    HASHBYTES('SHA2_256', 'admin123'), 'Administrador General', 'Admin'),
('operador', HASHBYTES('SHA2_256', 'oper123'),  'Operador de Despacho',  'Operador');
GO

INSERT INTO Zonas (Provincia, Nombre, TarifaBase) VALUES
('Panamá',       'Panamá Centro',  2.00),   -- 1
('Panamá',       'San Miguelito',  3.00),   -- 2
('Panamá',       'Costa del Este', 2.50),   -- 3
('Panamá Oeste', 'Arraiján',       4.50),   -- 4
('Panamá Oeste', 'La Chorrera',    5.00),   -- 5
('Colón',        'Colón',          8.00),   -- 6
('Chiriquí',     'David',         12.00),   -- 7
('Coclé',        'Penonomé',       9.00);   -- 8
GO

INSERT INTO TiposServicio (Nombre, PrecioPorKg, DiasEstimados) VALUES
('Estándar',  1.50, 3),   -- 1
('Express',   3.00, 1),   -- 2
('Mismo día', 5.00, 0);   -- 3
GO

INSERT INTO Sucursales (Nombre, IdZona, Direccion, Telefono, Encargado) VALUES
('Casa Matriz Panamá Centro', 1, 'Calle 50, Edificio EE, Planta Baja', '300-1000', 'Laura Pinilla'),    -- 1
('Sucursal San Miguelito',    2, 'Av. Domingo Díaz, Local 14',          '300-2000', 'Marcos Herrera'),   -- 2
('Sucursal Costa del Este',   3, 'Av. Centenario, Plaza Mar, Local 3',  '300-3000', 'Diana Cedeño'),      -- 3
('Sucursal Arraiján',         4, 'Vía Panamericana, Centro Comercial',  '300-4000', 'Julio Arosemena'),  -- 4
('Sucursal David',            7, 'Av. Obaldía, Local 22',               '300-5000', 'Carolina Vega'),    -- 5
('Sucursal La Chorrera',      5, N'Av. de las Américas, Plaza Central, Local 8', '300-5500', 'Patricia Morales'), -- 6
('Sucursal Colón',            6, N'Calle 11 y Ave. Central, Local 5',   '300-6000', 'Carlos Mendoza');   -- 7
GO

INSERT INTO Repartidores (Nombre, Apellido, Cedula, Telefono, Vehiculo, IdSucursal) VALUES
('Ricardo', 'Samaniego', '8-123-456', '6200-1010', 'Moto',      1),  -- 1
('Elena',   'Batista',   '8-234-567', '6200-2020', 'Moto',      2),  -- 2
('Andrés',  'Quintero',  '8-345-678', '6200-3030', 'Auto',      4),  -- 3
('Karen',   'Solís',     '8-456-789', '6200-4040', 'Bicicleta', 3);  -- 4
GO

INSERT INTO Remitentes (Cedula, Nombre, Apellido, Telefono, Correo, Direccion) VALUES
('8-701-1234', 'Mercedes', 'Alvarado', '6300-1111', 'mercedes.a@mail.com', 'Calle 50, Edificio Alba, Apto 4B'),   -- 1
('8-702-2345', 'Fernando', 'López',    '6300-2222', 'fernando.l@mail.com', 'Vía España, Casa 12'),                 -- 2
('8-703-3456', 'Patricia', 'Ruiz',     '6300-3333', NULL,                  'Urb. Mano de Piedra, Casa 8'),         -- 3
('8-704-4567', 'Alberto',  'Cano',     '6300-4444', 'alberto.c@mail.com',  'Costa del Este, Torre Mar, Piso 10'),  -- 4
('8-705-5678', 'Verónica', 'Tapia',    '6300-5555', 'vero.t@mail.com',     'Punta Pacífica, Torre 2, Apto 15');    -- 5
GO

INSERT INTO Destinatarios (Nombre, Apellido, Telefono, IdZona, DireccionExacta) VALUES
('Laura',    'Jiménez',  '6400-1111', 1, 'Bella Vista, Calle 47, Casa 9'),            -- 1
('Pedro',    'Salazar',  '6400-2222', 2, 'Urb. Los Andes, Casa 40'),                   -- 2
('Rosa',     'Caballero','6400-3333', 4, 'Vista Alegre, Calle 3, Casa 21'),            -- 3
('Tomás',    'Barría',   '6400-4444', 7, 'Barrio Bolívar, Casa 5, David'),              -- 4
('Isabel',   'Navarro',  '6400-5555', 3, 'Costa del Este, Torre Océano, Piso 4'),      -- 5
('Héctor',   'Durán',    '6400-6666', 6, 'Colón, Calle 11, Edificio Sol'),             -- 6
('Gabriela', 'Pinzón',   '6400-7777', 5, 'La Chorrera, Barrio Balboa, Casa 18'),       -- 7
('Oscar',    'Franco',   '6400-8888', 1, 'El Cangrejo, Calle Eusebio Morales, Apto 2');-- 8
GO

-- Envios: (Remit, Dest, SucOrigen, SucDestino, Servicio, Repartidor, FechaReg, FechaEntrega, Estado, Costo, ContraEntrega, Liquidado)
INSERT INTO Envios (IdRemitente, IdDestinatario, IdSucursalOrigen, IdSucursalDestino, IdServicio, IdRepartidor,
                    FechaRegistro, FechaEntrega, EstadoActual, CostoEnvio, MontoContraEntrega, EfectivoLiquidado, Observaciones) VALUES
(1, 1, 1, 1, 1, 1,    DATEADD(DAY,-6,GETDATE()), DATEADD(DAY,-5,GETDATE()), 'Entregado',           6.50,  0.00, 0, NULL),
(2, 2, 1, 2, 2, 2,    DATEADD(DAY,-6,GETDATE()), DATEADD(DAY,-5,GETDATE()), 'Entregado',          18.00, 45.00, 1, 'Equipo frágil'),
(3, 3, 2, 4, 1, 3,    DATEADD(DAY,-5,GETDATE()), DATEADD(DAY,-2,GETDATE()), 'Entregado',           6.75, 30.00, 0, NULL),
(1, 4, 1, 5, 1, NULL, DATEADD(DAY,-2,GETDATE()), NULL,                      'En tránsito',        24.00,  0.00, 0, NULL),
(4, 5, 3, 3, 3, 4,    DATEADD(DAY,-1,GETDATE()), NULL,                      'En reparto',          6.50, 20.00, 0, 'Entrega urgente'),
(5, 6, 1, 1, 1, NULL, DATEADD(DAY,-1,GETDATE()), NULL,                      'En tránsito',        14.00,  0.00, 0, NULL),
(2, 7, 2, 4, 1, 3,    DATEADD(DAY,-4,GETDATE()), NULL,                      'Intento fallido',     8.75, 35.00, 0, NULL),
(4, 8, 3, 1, 2, NULL, GETDATE(),                 NULL,                      'Registrado',          5.00,  0.00, 0, NULL),
(3, 2, 1, 2, 1, NULL, DATEADD(DAY,-1,GETDATE()), NULL,                      'En sucursal destino',12.00,  0.00, 0, NULL),
(5, 1, 3, 1, 1, 1,    DATEADD(DAY,-4,GETDATE()), DATEADD(DAY,-1,GETDATE()), 'Entregado',           7.25, 60.00, 0, NULL);
GO

INSERT INTO Paquetes (IdEnvio, Descripcion, PesoKg, ValorDeclarado, Fragil) VALUES
(1,  'Ropa',                      2.00,  50.00, 0),
(1,  'Zapatos',                   1.00,  40.00, 0),
(2,  'Laptop',                    5.00, 600.00, 1),
(3,  'Documentos y libros',       1.50,  20.00, 0),
(4,  'Repuestos de auto',         8.00, 150.00, 0),
(5,  'Perfume',                   0.80,  80.00, 1),
(6,  'Artesanias',                3.00,  90.00, 1),
(6,  'Cojines decorativos',       1.00,  25.00, 0),
(7,  'Juguetes',                  2.50,  60.00, 0),
(8,  'Documentos legales',        1.00,   0.00, 0),
(9, 'Electrodoméstico pequeño',  6.00, 120.00, 1),
(10, 'Equipo deportivo',          3.50,  75.00, 0);
GO

-- Historial de seguimiento (IdEnvio, Estado, IdSucursal, IdUsuario, Nota, FechaHora)
INSERT INTO SeguimientoEnvio (IdEnvio, Estado, IdSucursal, IdUsuario, Nota, FechaHora) VALUES
(1,  'Registrado',          1,    2, NULL, DATEADD(DAY,-6,GETDATE())),
(1,  'En reparto',          1,    2, NULL, DATEADD(DAY,-5,GETDATE())),
(1,  'Entregado',           1,    2, 'Recibido por el destinatario', DATEADD(DAY,-5,GETDATE())),
(2,  'Registrado',          1,    2, NULL, DATEADD(DAY,-6,GETDATE())),
(2,  'En sucursal destino', 2,    2, NULL, DATEADD(DAY,-6,GETDATE())),
(2,  'En reparto',          2,    2, NULL, DATEADD(DAY,-5,GETDATE())),
(2,  'Entregado',           2,    2, 'Cobro contra entrega realizado', DATEADD(DAY,-5,GETDATE())),
(3,  'Registrado',          2,    2, NULL, DATEADD(DAY,-5,GETDATE())),
(3,  'En tránsito',         NULL, 2, NULL, DATEADD(DAY,-4,GETDATE())),
(3,  'En sucursal destino', 4,    2, NULL, DATEADD(DAY,-3,GETDATE())),
(3,  'En reparto',          4,    2, NULL, DATEADD(DAY,-2,GETDATE())),
(3,  'Entregado',           4,    2, NULL, DATEADD(DAY,-2,GETDATE())),
(4,  'Registrado',          1,    2, NULL, DATEADD(DAY,-2,GETDATE())),
(4,  'En tránsito',         NULL, 2, 'Salió hacia David', DATEADD(DAY,-1,GETDATE())),
(5,  'Registrado',          3,    2, NULL, DATEADD(DAY,-1,GETDATE())),
(5,  'En reparto',          3,    2, NULL, DATEADD(DAY,-1,GETDATE())),
(6,  'Registrado',          1,    2, NULL, DATEADD(DAY,-1,GETDATE())),
(6,  'En tránsito',         NULL, 2, NULL, DATEADD(DAY,-1,GETDATE())),
(7,  'Registrado',          2,    2, NULL, DATEADD(DAY,-4,GETDATE())),
(7,  'En tránsito',         NULL, 2, NULL, DATEADD(DAY,-3,GETDATE())),
(7,  'En sucursal destino', 4,    2, NULL, DATEADD(DAY,-2,GETDATE())),
(7,  'En reparto',          4,    2, NULL, DATEADD(DAY,-1,GETDATE())),
(7,  'Intento fallido',     4,    2, 'Destinatario ausente', DATEADD(DAY,-1,GETDATE())),
(8,  'Registrado',          3,    2, NULL, GETDATE()),
(9,  'Registrado',          1,    2, NULL, DATEADD(DAY,-1,GETDATE())),
(9,  'En sucursal destino', 2,    2, NULL, GETDATE()),
(10, 'Registrado',          3,    2, NULL, DATEADD(DAY,-4,GETDATE())),
(10, 'En tránsito',         NULL, 2, NULL, DATEADD(DAY,-3,GETDATE())),
(10, 'En sucursal destino', 1,    2, NULL, DATEADD(DAY,-2,GETDATE())),
(10, 'En reparto',          1,    2, NULL, DATEADD(DAY,-1,GETDATE())),
(10, 'Entregado',           1,    2, 'Cobro contra entrega realizado', DATEADD(DAY,-1,GETDATE()));
GO

-- Actualización para bases creadas antes de incorporar tildes.
-- Ejecutar esta sección una sola vez después de cargar el script.
ALTER TABLE Envios DROP CONSTRAINT CK_Envios_Estado;
ALTER TABLE SeguimientoEnvio DROP CONSTRAINT CK_Seg_Estado;
GO

UPDATE Zonas SET
    Provincia = CASE IdZona
        WHEN 1 THEN N'Panamá'
        WHEN 2 THEN N'Panamá'
        WHEN 3 THEN N'Panamá'
        WHEN 4 THEN N'Panamá Oeste'
        WHEN 5 THEN N'Panamá Oeste'
        WHEN 6 THEN N'Colón'
        WHEN 7 THEN N'Chiriquí'
        WHEN 8 THEN N'Coclé'
        ELSE Provincia
    END,
    Nombre = CASE IdZona
        WHEN 1 THEN N'Panamá Centro'
        WHEN 4 THEN N'Arraiján'
        WHEN 6 THEN N'Colón'
        WHEN 8 THEN N'Penonomé'
        ELSE Nombre
    END;

UPDATE Sucursales SET Nombre = CASE IdSucursal
    WHEN 1 THEN N'Casa Matriz Panamá Centro'
    WHEN 2 THEN N'Sucursal San Miguelito'
    WHEN 3 THEN N'Sucursal Costa del Este'
    WHEN 4 THEN N'Sucursal Arraiján'
    WHEN 5 THEN N'Sucursal David'
    WHEN 6 THEN N'Sucursal La Chorrera'
    WHEN 7 THEN N'Sucursal Colón'
    ELSE Nombre
END;

UPDATE TiposServicio SET Nombre = CASE IdServicio
    WHEN 1 THEN N'Estándar'
    WHEN 3 THEN N'Mismo día'
    ELSE Nombre
END;

UPDATE Sucursales SET
    Direccion = CASE IdSucursal
        WHEN 2 THEN N'Av. Domingo Díaz, Local 14'
        WHEN 4 THEN N'Vía Panamericana, Centro Comercial'
        WHEN 5 THEN N'Av. Obaldía, Local 22'
        WHEN 6 THEN N'Av. de las Américas, Plaza Central, Local 8'
        WHEN 7 THEN N'Calle 11 y Ave. Central, Local 5'
        ELSE Direccion
    END,
    Encargado = CASE IdSucursal
        WHEN 3 THEN N'Diana Cedeño'
        ELSE Encargado
    END;

UPDATE Repartidores SET Nombre = N'Andrés', Apellido = N'Quintero' WHERE IdRepartidor = 3;
UPDATE Repartidores SET Apellido = N'Solís' WHERE IdRepartidor = 4;

UPDATE Remitentes SET Apellido = N'López', Direccion = N'Vía España, Casa 12' WHERE IdRemitente = 2;
UPDATE Remitentes SET Nombre = N'Verónica', Direccion = N'Punta Pacífica, Torre 2, Apto 15' WHERE IdRemitente = 5;
UPDATE Destinatarios SET Apellido = N'Jiménez' WHERE IdDestinatario = 1;
UPDATE Destinatarios SET Nombre = N'Tomás', Apellido = N'Barría', DireccionExacta = N'Barrio Bolívar, Casa 5, David' WHERE IdDestinatario = 4;
UPDATE Destinatarios SET DireccionExacta = N'Costa del Este, Torre Océano, Piso 4' WHERE IdDestinatario = 5;
UPDATE Destinatarios SET Nombre = N'Héctor', Apellido = N'Durán', DireccionExacta = N'Colón, Calle 11, Edificio Sol' WHERE IdDestinatario = 6;
UPDATE Destinatarios SET Apellido = N'Pinzón' WHERE IdDestinatario = 7;

UPDATE Envios
SET EstadoActual = N'En tránsito',
    Observaciones = CASE WHEN Observaciones = N'Equipo fragil' THEN N'Equipo frágil' ELSE Observaciones END
WHERE EstadoActual = N'En transito';

UPDATE SeguimientoEnvio SET Estado = N'En tránsito', Nota = CASE WHEN Nota = N'Salio hacia David' THEN N'Salió hacia David' ELSE Nota END
WHERE Estado = N'En transito';

UPDATE Paquetes SET Descripcion = N'Electrodoméstico pequeño' WHERE Descripcion = N'Electrodomestico pequeno';

ALTER TABLE Envios WITH CHECK ADD CONSTRAINT CK_Envios_Estado CHECK (EstadoActual IN
    (N'Registrado',N'En tránsito',N'En sucursal destino',N'En reparto',N'Entregado',N'Intento fallido',N'Devuelto',N'Cancelado'));
ALTER TABLE SeguimientoEnvio WITH CHECK ADD CONSTRAINT CK_Seg_Estado CHECK (Estado IN
    (N'Registrado',N'En tránsito',N'En sucursal destino',N'En reparto',N'Entregado',N'Intento fallido',N'Devuelto',N'Cancelado'));
GO

INSERT INTO Bitacora (IdUsuario, Accion, TablaAfectada, Detalle) VALUES
(1, 'Login',  NULL,       'Inicio de sesion'),
(1, 'Crear',  'Zonas',    'Alta de zonas y tarifas iniciales'),
(2, 'Login',  NULL,       'Inicio de sesion'),
(2, 'Crear',  'Envios',   'Envio EE-000008 registrado'),
(2, 'Editar', 'Envios',   'Envio EE-000005 cambio a En reparto');
GO
