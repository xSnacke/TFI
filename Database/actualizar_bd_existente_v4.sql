-- ============================================================================
-- SCRIPT DE ACTUALIZACIÓN SIN BORRAR DATOS (v4)
-- Ejecutar en MySQL Workbench si ya tenías la base flow_zapas_db creada
-- ============================================================================

USE flow_zapas_db;

-- 1. Hacer opcionales sku, talle y color en PRODUCTO (para perfumes árabes, juguetes, etc.)
ALTER TABLE PRODUCTO
    MODIFY COLUMN sku VARCHAR(50) NULL,
    MODIFY COLUMN talle VARCHAR(15) NULL,
    MODIFY COLUMN color VARCHAR(40) NULL;

-- 2. Quitar restricción CHK_PRODUCTO_STOCK (stock >= 0) si existe, para permitir stock negativo
DROP PROCEDURE IF EXISTS sp_drop_chk_stock_if_exists;
DELIMITER //
CREATE PROCEDURE sp_drop_chk_stock_if_exists()
BEGIN
    IF EXISTS (
        SELECT 1
        FROM information_schema.TABLE_CONSTRAINTS
        WHERE CONSTRAINT_SCHEMA = DATABASE()
          AND TABLE_NAME = 'PRODUCTO'
          AND CONSTRAINT_NAME = 'CHK_PRODUCTO_STOCK'
    ) THEN
        ALTER TABLE PRODUCTO DROP CHECK CHK_PRODUCTO_STOCK;
    END IF;
END //
DELIMITER ;
CALL sp_drop_chk_stock_if_exists();
DROP PROCEDURE IF EXISTS sp_drop_chk_stock_if_exists;

-- 3. Asegurar que USUARIO permita NULL para vendedores de mostrador
ALTER TABLE USUARIO
    MODIFY COLUMN username VARCHAR(50) NULL,
    MODIFY COLUMN password_hash VARCHAR(255) NULL,
    MODIFY COLUMN email VARCHAR(120) NULL;

-- 4. Asegurar que exista el cliente fijo 'Consumidor Final'
INSERT INTO CLIENTE (nombre, apellido, dni_cuit, telefono, email, activo)
SELECT 'Consumidor', 'Final', '00000000', NULL, NULL, 1
WHERE NOT EXISTS (SELECT 1 FROM CLIENTE WHERE dni_cuit = '00000000');

-- 5. Asegurar permiso USUARIO_GESTIONAR asignado al rol DUENO
INSERT INTO PERMISO (nombre_permiso)
SELECT 'USUARIO_GESTIONAR'
WHERE NOT EXISTS (SELECT 1 FROM PERMISO WHERE nombre_permiso = 'USUARIO_GESTIONAR');

INSERT IGNORE INTO ROL_PERMISO (id_rol, id_permiso)
SELECT r.id_rol, p.id_permiso
FROM ROL r
CROSS JOIN PERMISO p
WHERE r.nombre_rol = 'DUENO';
