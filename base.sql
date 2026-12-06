-- NOTA: despues de ejecutar este archivo, ejecutar tambien
-- procedimientos.sql (procedimientos almacenados que usa la aplicacion).

CREATE DATABASE IF NOT EXISTS gimnasio_db
CHARACTER SET utf8mb4
COLLATE utf8mb4_unicode_ci;

USE gimnasio_db;

CREATE TABLE gimnasio_db.clientes (
    Id              INT          NOT NULL AUTO_INCREMENT,
    Nombre          VARCHAR(50)  NOT NULL,
    Apellido        VARCHAR(50)  NOT NULL,
    Ci              VARCHAR(15)  NOT NULL,
    Telefono        VARCHAR(15)  NOT NULL,
    Email           VARCHAR(150) NOT NULL,
    Direccion       VARCHAR(200) NOT NULL,
    FechaNacimiento DATE         NULL,
    FechaRegistro   DATE         NOT NULL DEFAULT (CURRENT_DATE),
    Activo          TINYINT(1)   NOT NULL DEFAULT 1,
    PRIMARY KEY (Id),
    UNIQUE KEY uq_clientes_ci (Ci),
    UNIQUE KEY uq_clientes_email (Email),
    KEY idx_clientes_nombre (Apellido, Nombre),
    CONSTRAINT chk_clientes_telefono CHECK (CHAR_LENGTH(Telefono) BETWEEN 7 AND 15)
) ENGINE=InnoDB;

CREATE TABLE gimnasio_db.entrenadores (
    Id                INT           NOT NULL AUTO_INCREMENT,
    Nombre            VARCHAR(50)   NOT NULL,
    Apellido          VARCHAR(50)   NOT NULL,
    Ci                VARCHAR(15)   NOT NULL,
    Telefono          VARCHAR(15)   NOT NULL,
    Email             VARCHAR(150)  NOT NULL,
    Especialidad      VARCHAR(50)   NOT NULL,
    FechaContratacion DATE          NOT NULL DEFAULT (CURRENT_DATE),
    Salario           DECIMAL(10,2) NOT NULL DEFAULT 0,
    Activo            TINYINT(1)    NOT NULL DEFAULT 1,
    PRIMARY KEY (Id),
    UNIQUE KEY uq_entrenadores_ci (Ci),
    UNIQUE KEY uq_entrenadores_email (Email),
    KEY idx_entrenadores_especialidad (Especialidad),
    KEY idx_entrenadores_nombre (Apellido, Nombre),
    CONSTRAINT chk_entrenadores_salario CHECK (Salario BETWEEN 0 AND 1000000),
    CONSTRAINT chk_entrenadores_telefono CHECK (CHAR_LENGTH(Telefono) BETWEEN 7 AND 15)
) ENGINE=InnoDB;

CREATE TABLE gimnasio_db.administradores (
    Id          INT          NOT NULL AUTO_INCREMENT,
    Nombre      VARCHAR(50)  NOT NULL,
    Apellido    VARCHAR(50)  NOT NULL,
    Ci          VARCHAR(15)  NOT NULL,
    Telefono    VARCHAR(15)  NOT NULL,
    Email       VARCHAR(150) NOT NULL,
    Cargo       VARCHAR(20)  NOT NULL DEFAULT 'Administrador',
    NivelAcceso VARCHAR(20)  NOT NULL DEFAULT 'Limitado',
    Activo      TINYINT(1)   NOT NULL DEFAULT 1,
    PRIMARY KEY (Id),
    UNIQUE KEY uq_administradores_ci (Ci),
    UNIQUE KEY uq_administradores_email (Email),
    KEY idx_administradores_nombre (Apellido, Nombre),
    CONSTRAINT chk_admin_cargo CHECK (Cargo IN ('Administrador', 'Supervisor', 'Gerente')),
    CONSTRAINT chk_admin_nivel CHECK (NivelAcceso IN ('Limitado', 'Medio', 'Completo')),
    CONSTRAINT chk_admin_telefono CHECK (CHAR_LENGTH(Telefono) BETWEEN 7 AND 15)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS gimnasio_db.credenciales_admin (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    AdministradorId INT NOT NULL UNIQUE,
    PasswordHash VARCHAR(255) NOT NULL,
    FechaCreacion DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    VersionSesion INT NOT NULL DEFAULT 1,
    CONSTRAINT fk_credenciales_admin
        FOREIGN KEY (AdministradorId)
        REFERENCES administradores(Id)
        ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS gimnasio_db.productos (
    Id INT NOT NULL AUTO_INCREMENT,
    Nombre VARCHAR(100) NOT NULL,
    Descripcion VARCHAR(500) NOT NULL DEFAULT '',
    Categoria VARCHAR(60) NOT NULL,
    Precio DECIMAL(10,2) NOT NULL DEFAULT 0,
    Stock INT NOT NULL DEFAULT 0,
    Activo TINYINT(1) NOT NULL DEFAULT 1,

    PRIMARY KEY (Id),

    INDEX idx_productos_nombre (Nombre),
    INDEX idx_productos_categoria (Categoria),

    CONSTRAINT chk_productos_precio
        CHECK (Precio >= 0),

    CONSTRAINT chk_productos_stock
        CHECK (Stock >= 0)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS gimnasio_db.membresias (
    Id INT NOT NULL AUTO_INCREMENT,
    ClienteId INT NOT NULL,
    Plan VARCHAR(40) NOT NULL,
    FechaInicio DATE NOT NULL,
    FechaVencimiento DATE NOT NULL,
    Precio DECIMAL(10,2) NOT NULL,
    Activa TINYINT(1) NOT NULL DEFAULT 1,

    PRIMARY KEY (Id),

    INDEX idx_membresias_cliente (ClienteId),

    CONSTRAINT fk_membresias_clientes
        FOREIGN KEY (ClienteId)
        REFERENCES clientes(Id)
        ON DELETE RESTRICT,

    CONSTRAINT chk_membresias_precio
        CHECK (Precio > 0),

    CONSTRAINT chk_membresias_fechas
        CHECK (FechaVencimiento >= FechaInicio)
) ENGINE=InnoDB;

-- HISTORIAL DE ACTIVIDADES DEL SISTEMA

CREATE TABLE IF NOT EXISTS gimnasio_db.auditoria (
    Id BIGINT NOT NULL AUTO_INCREMENT,
    AdministradorId INT NOT NULL,
    AdministradorNombre VARCHAR(110) NOT NULL,
    NivelAcceso VARCHAR(20) NOT NULL,
    Modulo VARCHAR(50) NOT NULL,
    Accion VARCHAR(50) NOT NULL,
    RegistroId INT NULL,
    Detalle VARCHAR(255) NOT NULL,
    FechaUtc DATETIME NOT NULL,

    PRIMARY KEY (Id),

    INDEX idx_auditoria_administrador (AdministradorId),
    INDEX idx_auditoria_fecha (FechaUtc),
    INDEX idx_auditoria_modulo (Modulo)

) ENGINE=InnoDB;

-- PAGOS DE MEMBRESÍAS
CREATE TABLE IF NOT EXISTS gimnasio_db.pagos (
    Id INT NOT NULL AUTO_INCREMENT,
    MembresiaId INT NOT NULL,
    FechaPago DATE NOT NULL,
    Monto DECIMAL(10,2) NOT NULL,
    Metodo VARCHAR(30) NOT NULL,
    Referencia VARCHAR(80) NOT NULL,

    PRIMARY KEY (Id),

    INDEX idx_pagos_membresia (MembresiaId),

    CONSTRAINT fk_pagos_membresias
        FOREIGN KEY (MembresiaId)
        REFERENCES membresias(Id)
        ON DELETE RESTRICT,

    CONSTRAINT chk_pagos_monto
        CHECK (Monto > 0),

    CONSTRAINT chk_pagos_referencia
        CHECK (CHAR_LENGTH(TRIM(Referencia)) > 0)

) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS estadisticas_pagos (
    Fecha DATE NOT NULL,
    CantidadPagos BIGINT NOT NULL DEFAULT 0,
    TotalIngresos DECIMAL(20,2) NOT NULL DEFAULT 0,

    PRIMARY KEY (Fecha)
) ENGINE=InnoDB;


CREATE TABLE IF NOT EXISTS estadisticas_clientes (
    ClienteId INT NOT NULL,
    FechaRegistro DATE NOT NULL,

    PRIMARY KEY (ClienteId),

    INDEX idx_estadisticas_clientes_fecha (FechaRegistro)
) ENGINE=InnoDB;


-- CARGAR ESTADISTICAS HISTORICAS

START TRANSACTION;

DELETE FROM estadisticas_pagos;

INSERT INTO estadisticas_pagos
(
    Fecha,
    CantidadPagos,
    TotalIngresos
)
SELECT
    FechaPago,
    COUNT(*),
    SUM(Monto)
FROM pagos
GROUP BY FechaPago;


INSERT INTO estadisticas_clientes
(
    ClienteId,
    FechaRegistro
)
SELECT
    Id,
    FechaRegistro
FROM clientes
ON DUPLICATE KEY UPDATE
    ClienteId = VALUES(ClienteId);

COMMIT;

-- TRIGGER: REGISTRAR NUEVO PAGO

DROP TRIGGER IF EXISTS tr_pago_insertar;

CREATE TRIGGER tr_pago_insertar
AFTER INSERT ON pagos
FOR EACH ROW

INSERT INTO estadisticas_pagos
(
    Fecha,
    CantidadPagos,
    TotalIngresos
)
VALUES
(
    NEW.FechaPago,
    1,
    NEW.Monto
)
ON DUPLICATE KEY UPDATE
    CantidadPagos = CantidadPagos + 1,
    TotalIngresos = TotalIngresos + NEW.Monto;

-- TRIGGER: MODIFICAR PAGO

DROP TRIGGER IF EXISTS tr_pago_actualizar;

CREATE TRIGGER tr_pago_actualizar
AFTER UPDATE ON pagos
FOR EACH ROW

INSERT INTO estadisticas_pagos
(
    Fecha,
    CantidadPagos,
    TotalIngresos
)
VALUES
    (OLD.FechaPago, -1, -OLD.Monto),
    (NEW.FechaPago, 1, NEW.Monto)

ON DUPLICATE KEY UPDATE
    CantidadPagos =
        CantidadPagos + VALUES(CantidadPagos),

    TotalIngresos =
        TotalIngresos + VALUES(TotalIngresos);

-- TRIGGER: ELIMINAR PAGO

DROP TRIGGER IF EXISTS tr_pago_eliminar;

CREATE TRIGGER tr_pago_eliminar
AFTER DELETE ON pagos
FOR EACH ROW

UPDATE estadisticas_pagos
SET
    CantidadPagos = CantidadPagos - 1,
    TotalIngresos = TotalIngresos - OLD.Monto
WHERE Fecha = OLD.FechaPago;

-- TRIGGER: REGISTRAR INSCRIPCION DE CLIENTE

DROP TRIGGER IF EXISTS tr_cliente_insertar;

CREATE TRIGGER tr_cliente_insertar
AFTER INSERT ON clientes
FOR EACH ROW

INSERT INTO estadisticas_clientes
(
    ClienteId,
    FechaRegistro
)
VALUES
(
    NEW.Id,
    NEW.FechaRegistro
);

-- TRIGGER: ACTUALIZAR LA FECHA DE INSCRIPCION DE UN CLIENTE

DROP TRIGGER IF EXISTS tr_cliente_actualizar;

CREATE TRIGGER tr_cliente_actualizar
AFTER UPDATE ON clientes
FOR EACH ROW

INSERT INTO estadisticas_clientes
(
    ClienteId,
    FechaRegistro
)
VALUES
(
    NEW.Id,
    NEW.FechaRegistro
)
ON DUPLICATE KEY UPDATE
    FechaRegistro = NEW.FechaRegistro;

-- TRIGGER: QUITAR DE LAS ESTADISTICAS UN CLIENTE ELIMINADO

DROP TRIGGER IF EXISTS tr_cliente_eliminar;

CREATE TRIGGER tr_cliente_eliminar
AFTER DELETE ON clientes
FOR EACH ROW

DELETE FROM estadisticas_clientes
WHERE ClienteId = OLD.Id;

INSERT INTO gimnasio_db.administradores (Nombre, Apellido, Ci, Telefono, Email, Cargo, NivelAcceso, Activo)
VALUES ('Limber', 'Jhon', '62591006', '77777777', 'limber@gmail.com', 'Administrador', 'Completo', 1);

INSERT INTO gimnasio_db.credenciales_admin (AdministradorId, PasswordHash, FechaCreacion)
VALUES (1, 'AQAAAAIAAYagAAAAEBuHNdM23PGmtKWZemsVPI/yVlpffMZFdwMoQANaq0lfUv/eM5Mbrv6S6oG95+nznA==', current_timestamp());

-- ==========================================
-- DATOS DE DEMOSTRACION - GIMNASIO ZIZU
-- ==========================================

USE gimnasio_db;

START TRANSACTION;

-- ==========================================
-- 1. REGISTRAR 60 CLIENTES
-- ==========================================

INSERT INTO gimnasio_db.clientes
(
    Nombre,
    Apellido,
    Ci,
    Telefono,
    Email,
    Direccion,
    FechaNacimiento,
    FechaRegistro,
    Activo
)

WITH RECURSIVE numeros AS
(
    SELECT 1 AS n

    UNION ALL

    SELECT n + 1
    FROM numeros
    WHERE n < 60
)

SELECT
    ELT(1 + MOD(n - 1, 10),
        'Carlos', 'Maria', 'Juan', 'Andrea',
        'Luis', 'Daniela', 'Miguel', 'Sofia',
        'Diego', 'Valeria'),

    ELT(1 + FLOOR((n - 1) / 10),
        'Mamani', 'Quispe', 'Flores',
        'Vargas', 'Condori', 'Rojas'),

    CONCAT('980100', LPAD(n, 2, '0')),

    CONCAT('700100', LPAD(n, 2, '0')),

    CONCAT('zizu.demo.cliente', n, '@example.invalid'),

    ELT(1 + MOD(n, 6),
        'Miraflores',
        'Sopocachi',
        'San Pedro',
        'Villa Fatima',
        'Calacoto',
        'Zona Central'),

    DATE_SUB(
        CURRENT_DATE(),
        INTERVAL (6574 + MOD(n * 173, 16000)) DAY
    ),

    DATE_SUB(
        CURRENT_DATE(),
        INTERVAL (
            CASE
                WHEN n <= 9 THEN
                    MOD(n - 1, DAYOFMONTH(CURRENT_DATE()))
                ELSE
                    4 + MOD(n * 37, 350)
            END
        ) DAY
    ),

    CASE
        WHEN MOD(n, 7) = 0 THEN 0
        ELSE 1
    END

FROM numeros

LEFT JOIN gimnasio_db.clientes c
    ON c.Ci = CONCAT('980100', LPAD(n, 2, '0'))
    OR c.Email =
        CONCAT('zizu.demo.cliente', n, '@example.invalid')

WHERE c.Id IS NULL;


-- ==========================================
-- 2. REGISTRAR 8 ENTRENADORES
-- ==========================================

INSERT INTO gimnasio_db.entrenadores
(
    Nombre,
    Apellido,
    Ci,
    Telefono,
    Email,
    Especialidad,
    FechaContratacion,
    Salario,
    Activo
)

WITH RECURSIVE numeros AS
(
    SELECT 1 AS n

    UNION ALL

    SELECT n + 1
    FROM numeros
    WHERE n < 8
)

SELECT
    ELT(n,
        'Roberto', 'Gabriela', 'Fernando',
        'Camila', 'Adrian', 'Lucia',
        'Marco', 'Elena'),

    ELT(n,
        'Vargas', 'Mamani', 'Flores',
        'Rojas', 'Mendoza', 'Quispe',
        'Condori', 'Aguilar'),

    CONCAT('980200', LPAD(n, 2, '0')),

    CONCAT('710200', LPAD(n, 2, '0')),

    CONCAT(
        'zizu.demo.entrenador',
        n,
        '@example.invalid'
    ),

    ELT(n,
        'Musculacion',
        'Cardio',
        'Musculacion',
        'Funcional',
        'CrossFit',
        'Yoga',
        'Musculacion',
        'Funcional'),

    DATE_SUB(
        CURRENT_DATE(),
        INTERVAL (n * 85) DAY
    ),

    ELT(n,
        2800, 2500, 3200, 2700,
        3500, 2400, 3000, 2600),

    CASE
        WHEN n = 8 THEN 0
        ELSE 1
    END

FROM numeros

LEFT JOIN gimnasio_db.entrenadores e
    ON e.Ci = CONCAT('980200', LPAD(n, 2, '0'))
    OR e.Email =
        CONCAT('zizu.demo.entrenador', n, '@example.invalid')

WHERE e.Id IS NULL;


-- ==========================================
-- 3. REGISTRAR 12 PRODUCTOS
-- ==========================================

INSERT INTO gimnasio_db.productos
(
    Nombre,
    Descripcion,
    Categoria,
    Precio,
    Stock,
    Activo
)

WITH RECURSIVE numeros AS
(
    SELECT 1 AS n

    UNION ALL

    SELECT n + 1
    FROM numeros
    WHERE n < 12
),

datos AS
(
    SELECT
        ELT(n,
            'Proteina Whey',
            'Creatina Monohidratada',
            'Botella deportiva',
            'Guantes de gimnasio',
            'Toalla deportiva',
            'Shaker',
            'Barra proteica',
            'Banda elastica',
            'Bebida hidratante',
            'Mancuerna de 5 kg',
            'Cuerda para saltar',
            'Cinturon deportivo'
        ) AS Nombre,

        ELT(n,
            'Suplementos',
            'Suplementos',
            'Accesorios',
            'Accesorios',
            'Accesorios',
            'Accesorios',
            'Alimentos',
            'Equipamiento',
            'Bebidas',
            'Equipamiento',
            'Equipamiento',
            'Accesorios'
        ) AS Categoria,

        ELT(n,
            350, 180, 45, 85,
            35, 50, 15, 65,
            12, 160, 55, 120
        ) AS Precio,

        ELT(n,
            25, 18, 32, 12,
            20, 15, 40, 5,
            50, 8, 0, 3
        ) AS Stock

    FROM numeros
)

SELECT
    d.Nombre,
    'Producto de demostracion ZIZU',
    d.Categoria,
    d.Precio,
    d.Stock,
    1

FROM datos d

LEFT JOIN gimnasio_db.productos p
    ON p.Nombre = d.Nombre

WHERE p.Id IS NULL;


-- ==========================================
-- 4. REGISTRAR 60 MEMBRESIAS
-- ==========================================

INSERT INTO gimnasio_db.membresias
(
    ClienteId,
    Plan,
    FechaInicio,
    FechaVencimiento,
    Precio,
    Activa
)

WITH datos AS
(
    SELECT
        c.Id,
        c.FechaRegistro,
        CAST(RIGHT(c.Ci, 2) AS UNSIGNED) AS n

    FROM gimnasio_db.clientes c

    WHERE c.Ci REGEXP
        '^980100(0[1-9]|[1-5][0-9]|60)$'

    AND c.Email = CONCAT(
        'zizu.demo.cliente',
        CAST(RIGHT(c.Ci, 2) AS UNSIGNED),
        '@example.invalid'
    )
),

planes AS
(
    SELECT
        d.*,

        CASE
            WHEN MOD(n, 10) < 5 THEN 'Mensual'
            WHEN MOD(n, 10) < 8 THEN 'Trimestral'
            WHEN MOD(n, 10) = 8 THEN 'Semestral'
            ELSE 'Anual'
        END AS Plan

    FROM datos d
)

SELECT
    d.Id,

    d.Plan,

    d.FechaRegistro,

    CASE d.Plan

        WHEN 'Mensual' THEN
            DATE_ADD(
                d.FechaRegistro,
                INTERVAL 1 MONTH
            )

        WHEN 'Trimestral' THEN
            DATE_ADD(
                d.FechaRegistro,
                INTERVAL 3 MONTH
            )

        WHEN 'Semestral' THEN
            DATE_ADD(
                d.FechaRegistro,
                INTERVAL 6 MONTH
            )

        ELSE
            DATE_ADD(
                d.FechaRegistro,
                INTERVAL 12 MONTH
            )

    END,

    CASE d.Plan
        WHEN 'Mensual' THEN 150
        WHEN 'Trimestral' THEN 400
        WHEN 'Semestral' THEN 750
        ELSE 1300
    END,

    CASE
        WHEN MOD(d.n, 11) = 0 THEN 0
        ELSE 1
    END

FROM planes d

WHERE NOT EXISTS
(
    SELECT 1
    FROM gimnasio_db.membresias m
    WHERE m.ClienteId = d.Id
);


-- ==========================================
-- 5. REGISTRAR 60 PAGOS
-- ==========================================

INSERT INTO gimnasio_db.pagos
(
    MembresiaId,
    FechaPago,
    Monto,
    Metodo,
    Referencia
)

WITH datos AS
(
    SELECT
        c.Id AS ClienteId,

        CAST(
            RIGHT(c.Ci, 2) AS UNSIGNED
        ) AS n,

        MIN(m.Id) AS MembresiaId

    FROM gimnasio_db.clientes c

    INNER JOIN gimnasio_db.membresias m
        ON m.ClienteId = c.Id
        AND m.FechaInicio = c.FechaRegistro

    WHERE c.Ci REGEXP
        '^980100(0[1-9]|[1-5][0-9]|60)$'

    AND c.Email = CONCAT(
        'zizu.demo.cliente',
        CAST(RIGHT(c.Ci, 2) AS UNSIGNED),
        '@example.invalid'
    )

    GROUP BY c.Id, c.Ci
)

SELECT
    m.Id,

    LEAST(
        DATE_ADD(
            m.FechaInicio,
            INTERVAL (MOD(d.n, 5)) DAY
        ),
        CURRENT_DATE()
    ),

    CASE
        WHEN MOD(d.n, 5) = 0 THEN
            ROUND(m.Precio * 0.50, 2)

        WHEN MOD(d.n, 7) = 0 THEN
            ROUND(m.Precio * 0.75, 2)

        ELSE
            m.Precio
    END,

    CASE
        WHEN MOD(d.n, 10) < 4 THEN 'QR'
        WHEN MOD(d.n, 10) < 7 THEN 'Efectivo'
        WHEN MOD(d.n, 10) < 9 THEN 'Transferencia'
        ELSE 'Tarjeta'
    END,

    CONCAT(
        'ZIZU-DEMO-PAGO-',
        LPAD(d.n, 4, '0')
    )

FROM datos d

INNER JOIN gimnasio_db.membresias m
    ON m.Id = d.MembresiaId

WHERE NOT EXISTS
(
    SELECT 1
    FROM gimnasio_db.pagos p
    WHERE p.MembresiaId = m.Id
       OR p.Referencia = CONCAT(
            'ZIZU-DEMO-PAGO-',
            LPAD(d.n, 4, '0')
       )
);

-- ==========================================
-- GUARDAR LOS DATOS PERMANENTEMENTE
-- ==========================================

COMMIT;


-- ==========================================
-- 6. COMPROBAR LOS REGISTROS
-- ==========================================

SELECT 'Clientes' AS Tabla, COUNT(*) AS Total
FROM gimnasio_db.clientes

UNION ALL

SELECT 'Entrenadores', COUNT(*)
FROM gimnasio_db.entrenadores

UNION ALL

SELECT 'Productos', COUNT(*)
FROM gimnasio_db.productos

UNION ALL

SELECT 'Membresias', COUNT(*)
FROM gimnasio_db.membresias

UNION ALL

SELECT 'Pagos', COUNT(*)
FROM gimnasio_db.pagos

UNION ALL

SELECT 'Administradores', COUNT(*)
FROM gimnasio_db.administradores;


-- ==========================================
-- 7. COMPROBAR TRIGGERS
-- ==========================================

SHOW TRIGGERS FROM gimnasio_db;


-- COMPROBAR ESTADISTICAS DE CLIENTES

SELECT
    FechaRegistro,
    COUNT(*) AS NuevosClientes

FROM gimnasio_db.estadisticas_clientes

GROUP BY FechaRegistro

ORDER BY FechaRegistro DESC;


-- COMPROBAR ESTADISTICAS DE PAGOS

SELECT *
FROM gimnasio_db.estadisticas_pagos
ORDER BY Fecha DESC;


-- COMPROBAR QUE LOS INGRESOS COINCIDAN

SELECT
    'Pagos registrados' AS Origen,
    COUNT(*) AS Cantidad,
    COALESCE(SUM(Monto), 0) AS Total

FROM gimnasio_db.pagos

UNION ALL

SELECT
    'Estadisticas triggers',
    COALESCE(SUM(CantidadPagos), 0),
    COALESCE(SUM(TotalIngresos), 0)

FROM gimnasio_db.estadisticas_pagos;