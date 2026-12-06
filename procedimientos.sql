-- =====================================================================
-- PROCEDIMIENTOS ALMACENADOS DEL SISTEMA
-- Se pueden ejecutar varias veces: DROP IF EXISTS + CREATE los actualiza.
-- Compatible con MySQL 8 y MariaDB.
-- Ejecutar DESPUES de actualizacion_bd.sql (o de base.sql).
-- =====================================================================

USE gimnasio_db;

-- ---------------------------------------------------------------------
-- ESTADISTICAS
-- ---------------------------------------------------------------------

-- Total de clientes y clientes activos

DROP PROCEDURE IF EXISTS sp_resumen_clientes;

CREATE PROCEDURE sp_resumen_clientes()
SELECT
    COUNT(*) AS Total,
    COALESCE(SUM(Activo), 0) AS Activos
FROM clientes;

-- Inscripciones por mes (usa la tabla alimentada por los triggers)

DROP PROCEDURE IF EXISTS sp_inscripciones_mensuales;

CREATE PROCEDURE sp_inscripciones_mensuales(
    IN p_desde DATE,
    IN p_hasta DATE)
SELECT
    YEAR(FechaRegistro) AS Anio,
    MONTH(FechaRegistro) AS Mes,
    COUNT(*) AS Cantidad
FROM estadisticas_clientes
WHERE FechaRegistro BETWEEN p_desde AND p_hasta
GROUP BY YEAR(FechaRegistro), MONTH(FechaRegistro)
ORDER BY Anio, Mes;

-- Cantidad de pagos e ingresos por mes.
-- Los ingresos solo se devuelven si p_incluir_ingresos = 1
-- (niveles Medio y Completo).

DROP PROCEDURE IF EXISTS sp_pagos_mensuales;

CREATE PROCEDURE sp_pagos_mensuales(
    IN p_desde DATE,
    IN p_hasta DATE,
    IN p_incluir_ingresos TINYINT)
SELECT
    YEAR(Fecha) AS Anio,
    MONTH(Fecha) AS Mes,
    SUM(CantidadPagos) AS Cantidad,
    IF(p_incluir_ingresos = 1, SUM(TotalIngresos), NULL) AS Ingresos
FROM estadisticas_pagos
WHERE Fecha BETWEEN p_desde AND p_hasta
GROUP BY YEAR(Fecha), MONTH(Fecha)
ORDER BY Anio, Mes;

-- Frecuencia absoluta de los metodos de pago

DROP PROCEDURE IF EXISTS sp_metodos_pago;

CREATE PROCEDURE sp_metodos_pago(
    IN p_desde DATE,
    IN p_hasta DATE)
SELECT
    Metodo,
    COUNT(*) AS Cantidad
FROM pagos
WHERE FechaPago BETWEEN p_desde AND p_hasta
GROUP BY Metodo
ORDER BY Cantidad DESC, Metodo;

-- Datos para la distribucion de Poisson:
-- inicio de la observacion, dias observados e inscripciones.
-- No devuelve filas si todavia no hay clientes.

DROP PROCEDURE IF EXISTS sp_poisson_parametros;

CREATE PROCEDURE sp_poisson_parametros(
    IN p_desde DATE,
    IN p_hasta DATE)
SELECT
    CAST(x.Inicio AS DATE) AS InicioObservacion,
    x.Dias AS Dias,
    x.Inscripciones AS Inscripciones
FROM
(
    SELECT
        GREATEST(MIN(FechaRegistro), p_desde) AS Inicio,
        DATEDIFF(
            p_hasta,
            GREATEST(MIN(FechaRegistro), p_desde)) + 1 AS Dias,
        SUM(FechaRegistro >= p_desde) AS Inscripciones
    FROM estadisticas_clientes
    WHERE FechaRegistro <= p_hasta
) x
WHERE x.Inicio IS NOT NULL;

-- ---------------------------------------------------------------------
-- PAGOS
-- ---------------------------------------------------------------------
-- Registra un pago de forma atomica: bloquea la membresia, comprueba
-- que el monto no supere el saldo pendiente y guarda el pago.
-- Los triggers de pagos actualizan estadisticas_pagos automaticamente.
-- Devuelve el Id del pago. Si el monto es invalido, lanza un error
-- con SQLSTATE 45000 y un mensaje para el usuario.

DELIMITER $$

DROP PROCEDURE IF EXISTS sp_registrar_pago;

CREATE PROCEDURE sp_registrar_pago(
    IN p_membresia_id INT,
    IN p_fecha_pago DATE,
    IN p_monto DECIMAL(10,2),
    IN p_metodo VARCHAR(30),
    IN p_referencia VARCHAR(80))
BEGIN
    DECLARE v_precio DECIMAL(10,2) DEFAULT NULL;
    DECLARE v_pagado DECIMAL(20,2) DEFAULT 0;
    DECLARE v_saldo DECIMAL(20,2) DEFAULT 0;
    DECLARE v_id INT DEFAULT 0;
    DECLARE v_mensaje VARCHAR(128) DEFAULT '';

    DECLARE EXIT HANDLER FOR SQLEXCEPTION
    BEGIN
        ROLLBACK;
        RESIGNAL;
    END;

    START TRANSACTION;

    SELECT Precio
    INTO v_precio
    FROM membresias
    WHERE Id = p_membresia_id
    FOR UPDATE;

    IF v_precio IS NULL THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'La membresia seleccionada no existe.';
    END IF;

    SELECT COALESCE(SUM(Monto), 0)
    INTO v_pagado
    FROM pagos
    WHERE MembresiaId = p_membresia_id;

    SET v_saldo = GREATEST(0, v_precio - v_pagado);

    IF p_monto > v_saldo THEN
        -- SIGNAL solo acepta literales o variables, no funciones
        SET v_mensaje = CONCAT(
            'El monto supera el saldo disponible de Bs ',
            FORMAT(v_saldo, 2), '.');

        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = v_mensaje;
    END IF;

    INSERT INTO pagos
    (MembresiaId, FechaPago, Monto, Metodo, Referencia)
    VALUES
    (p_membresia_id, p_fecha_pago, p_monto, p_metodo, p_referencia);

    SET v_id = LAST_INSERT_ID();

    COMMIT;

    SELECT v_id AS Id;
END$$

DELIMITER ;
