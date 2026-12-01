-- ============================================================================
-- SCRIPT DE ACTUALIZACIÓN SIN BORRAR DATOS (v5)
-- Agrega recargo_porcentaje a TIPO_PAGO para intereses con tarjeta y descuentos
-- ============================================================================

USE flow_zapas_db;

ALTER TABLE TIPO_PAGO
    MODIFY COLUMN nombre_pago VARCHAR(80) NOT NULL;

DROP PROCEDURE IF EXISTS sp_add_recargo_tipo_pago;
DELIMITER //
CREATE PROCEDURE sp_add_recargo_tipo_pago()
BEGIN
    IF NOT EXISTS (
        SELECT 1
        FROM information_schema.COLUMNS
        WHERE TABLE_SCHEMA = DATABASE()
          AND TABLE_NAME = 'TIPO_PAGO'
          AND COLUMN_NAME = 'recargo_porcentaje'
    ) THEN
        ALTER TABLE TIPO_PAGO
            ADD COLUMN recargo_porcentaje DECIMAL(5, 2) NOT NULL DEFAULT 0.00 AFTER nombre_pago;
    END IF;
END //
DELIMITER ;
CALL sp_add_recargo_tipo_pago();
DROP PROCEDURE IF EXISTS sp_add_recargo_tipo_pago;

-- Agregar planes de cuotas de ejemplo si no existen
INSERT INTO TIPO_PAGO (nombre_pago, recargo_porcentaje)
SELECT 'Tarjeta de Crédito (3 cuotas)', 20.00
WHERE NOT EXISTS (SELECT 1 FROM TIPO_PAGO WHERE nombre_pago = 'Tarjeta de Crédito (3 cuotas)');

INSERT INTO TIPO_PAGO (nombre_pago, recargo_porcentaje)
SELECT 'Tarjeta de Crédito (6 cuotas)', 35.00
WHERE NOT EXISTS (SELECT 1 FROM TIPO_PAGO WHERE nombre_pago = 'Tarjeta de Crédito (6 cuotas)');
