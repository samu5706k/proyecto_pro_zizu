SHOW TRIGGERS FROM gimnasio_db;
SELECT *
FROM estadisticas_pagos
ORDER BY Fecha DESC;
SELECT
    FechaRegistro,
    COUNT(*) AS NuevosClientes
FROM estadisticas_clientes
GROUP BY FechaRegistro
ORDER BY FechaRegistro DESC;
SELECT
    'Pagos originales' AS Origen,
    COUNT(*) AS Cantidad,
    COALESCE(SUM(Monto), 0) AS Total
FROM pagos

UNION ALL

SELECT
    'Resumen estadistico',
    COALESCE(SUM(CantidadPagos), 0),
    COALESCE(SUM(TotalIngresos), 0)
FROM estadisticas_pagos;