-- ============================================================================
-- CARGA DE 40 PRODUCTOS DE EJEMPLO CON PROVEEDORES, COMPRAS Y COSTOS REALES
-- Incluye: 16 Zapatillas (con/sin talle), 12 Bicicletas y 12 Perfumes Árabes.
-- Registra automáticamente:
--   1. Proveedores por rubro (PROVEEDOR)
--   2. Productos en catálogo (PRODUCTO) + Vigencia inicial (PRODUCTO_H)
--   3. Compras formales (COMPRA + DETALLE_COMPRA) con costos unitarios reales
--   4. Stock consistente y listo para Reportes de Rentabilidad (CPP)
-- Es seguro ejecutarlo incluso si ya habías cargado los 40 productos antes.
-- ============================================================================

USE flow_zapas_db;

-- 1. Asegurar proveedores por rubro
INSERT INTO PROVEEDOR (razon_social, cuit, telefono, activo)
SELECT 'Distribuidora Sport Norte SA', '30-71234567-8', '381-4221100', 1
WHERE NOT EXISTS (SELECT 1 FROM PROVEEDOR WHERE cuit = '30-71234567-8');

INSERT INTO PROVEEDOR (razon_social, cuit, telefono, activo)
SELECT 'Rodados del Norte Mayorista SRL', '30-71888999-4', '381-4287766', 1
WHERE NOT EXISTS (SELECT 1 FROM PROVEEDOR WHERE cuit = '30-71888999-4');

INSERT INTO PROVEEDOR (razon_social, cuit, telefono, activo)
SELECT 'Importadora Árabe Tucumán SA', '30-70987654-1', '381-4339988', 1
WHERE NOT EXISTS (SELECT 1 FROM PROVEEDOR WHERE cuit = '30-70987654-1');

-- 2. Insertar los 40 productos solo si no existen (evita duplicados)

INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual)
SELECT 'NIKE-DNK-41-BLK', 'Dunk Low Retro', 'Nike', '41', 'Negro/Blanco', 0, 135000.00
WHERE NOT EXISTS (SELECT 1 FROM PRODUCTO WHERE nombre = 'Dunk Low Retro' AND marca = 'Nike' AND IFNULL(talle,'') = '41');
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual)
SELECT 'NIKE-AM90-42-GRY', 'Air Max 90 Essential', 'Nike', '42', 'Gris', 0, 148000.00
WHERE NOT EXISTS (SELECT 1 FROM PRODUCTO WHERE nombre = 'Air Max 90 Essential' AND marca = 'Nike' AND IFNULL(talle,'') = '42');
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual)
SELECT 'NIKE-VAP-43-BLK', 'Air VaporMax Plus', 'Nike', '43', 'Negro', 0, 165000.00
WHERE NOT EXISTS (SELECT 1 FROM PRODUCTO WHERE nombre = 'Air VaporMax Plus' AND marca = 'Nike' AND IFNULL(talle,'') = '43');
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual)
SELECT 'ADID-SAMB-39-WHT', 'Samba OG', 'Adidas', '39', 'Blanco', 0, 128000.00
WHERE NOT EXISTS (SELECT 1 FROM PRODUCTO WHERE nombre = 'Samba OG' AND marca = 'Adidas' AND IFNULL(talle,'') = '39');
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual)
SELECT 'ADID-GAZ-40-BLU', 'Gazelle Indoor', 'Adidas', '40', 'Azul', 0, 122000.00
WHERE NOT EXISTS (SELECT 1 FROM PRODUCTO WHERE nombre = 'Gazelle Indoor' AND marca = 'Adidas' AND IFNULL(talle,'') = '40');
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual)
SELECT 'ADID-FOR-42-WHT', 'Forum Low', 'Adidas', '42', 'Blanco/Verde', 0, 115000.00
WHERE NOT EXISTS (SELECT 1 FROM PRODUCTO WHERE nombre = 'Forum Low' AND marca = 'Adidas' AND IFNULL(talle,'') = '42');
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual)
SELECT 'PUMA-RSX-41-WHT', 'RS-X Efekt', 'Puma', '41', 'Blanco/Gris', 0, 110000.00
WHERE NOT EXISTS (SELECT 1 FROM PRODUCTO WHERE nombre = 'RS-X Efekt' AND marca = 'Puma' AND IFNULL(talle,'') = '41');
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual)
SELECT 'NB-550-40-WHT', '550 Vintage', 'New Balance', '40', 'Blanco/Beige', 0, 132000.00
WHERE NOT EXISTS (SELECT 1 FROM PRODUCTO WHERE nombre = '550 Vintage' AND marca = 'New Balance' AND IFNULL(talle,'') = '40');
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual)
SELECT 'NB-9060-42-GRY', '9060 Rain Cloud', 'New Balance', '42', 'Gris', 0, 158000.00
WHERE NOT EXISTS (SELECT 1 FROM PRODUCTO WHERE nombre = '9060 Rain Cloud' AND marca = 'New Balance' AND IFNULL(talle,'') = '42');
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual)
SELECT 'VANS-KNU-38-BLK', 'Knu Skool', 'Vans', '38', 'Negro', 0, 98000.00
WHERE NOT EXISTS (SELECT 1 FROM PRODUCTO WHERE nombre = 'Knu Skool' AND marca = 'Vans' AND IFNULL(talle,'') = '38');
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual)
SELECT NULL, 'Air Jordan 1 Low (Surtido)', 'Nike', NULL, 'Rojo/Negro', 0, 145000.00
WHERE NOT EXISTS (SELECT 1 FROM PRODUCTO WHERE nombre = 'Air Jordan 1 Low (Surtido)' AND marca = 'Nike' AND IFNULL(talle,'') = '');
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual)
SELECT NULL, 'Campus 00s (Surtido)', 'Adidas', NULL, 'Negro', 0, 118000.00
WHERE NOT EXISTS (SELECT 1 FROM PRODUCTO WHERE nombre = 'Campus 00s (Surtido)' AND marca = 'Adidas' AND IFNULL(talle,'') = '');
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual)
SELECT NULL, 'Old Skool Clásica', 'Vans', NULL, 'Negro/Blanco', 0, 85000.00
WHERE NOT EXISTS (SELECT 1 FROM PRODUCTO WHERE nombre = 'Old Skool Clásica' AND marca = 'Vans' AND IFNULL(talle,'') = '');
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual)
SELECT NULL, 'Chuck Taylor All Star', 'Converse', NULL, 'Blanco', 0, 78000.00
WHERE NOT EXISTS (SELECT 1 FROM PRODUCTO WHERE nombre = 'Chuck Taylor All Star' AND marca = 'Converse' AND IFNULL(talle,'') = '');
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual)
SELECT NULL, 'Club C 85', 'Reebok', NULL, 'Crema', 0, 94000.00
WHERE NOT EXISTS (SELECT 1 FROM PRODUCTO WHERE nombre = 'Club C 85' AND marca = 'Reebok' AND IFNULL(talle,'') = '');
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual)
SELECT NULL, 'Gel-1130 Running', 'Asics', NULL, 'Plata/Negro', 0, 125000.00
WHERE NOT EXISTS (SELECT 1 FROM PRODUCTO WHERE nombre = 'Gel-1130 Running' AND marca = 'Asics' AND IFNULL(talle,'') = '');
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual)
SELECT 'BICI-R29-VEN-BLK', 'MTB Primal R29 21v', 'Venzo', 'R29', 'Negro/Rojo', 0, 520000.00
WHERE NOT EXISTS (SELECT 1 FROM PRODUCTO WHERE nombre = 'MTB Primal R29 21v' AND marca = 'Venzo' AND IFNULL(talle,'') = 'R29');
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual)
SELECT 'BICI-R29-VEN-BLU', 'MTB Loki R29 Freno Disco', 'Venzo', 'R29', 'Azul', 0, 560000.00
WHERE NOT EXISTS (SELECT 1 FROM PRODUCTO WHERE nombre = 'MTB Loki R29 Freno Disco' AND marca = 'Venzo' AND IFNULL(talle,'') = 'R29');
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual)
SELECT 'BICI-R29-SLP-GRY', 'MTB 5 Pro R29', 'SLP', 'R29', 'Gris/Naranja', 0, 440000.00
WHERE NOT EXISTS (SELECT 1 FROM PRODUCTO WHERE nombre = 'MTB 5 Pro R29' AND marca = 'SLP' AND IFNULL(talle,'') = 'R29');
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual)
SELECT 'BICI-R29-RAL-BLK', 'MTB Mojave 2.0 R29', 'Raleigh', 'R29', 'Negro', 0, 595000.00
WHERE NOT EXISTS (SELECT 1 FROM PRODUCTO WHERE nombre = 'MTB Mojave 2.0 R29' AND marca = 'Raleigh' AND IFNULL(talle,'') = 'R29');
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual)
SELECT 'BICI-R275-TOP-GRN', 'MTB Thor R27.5', 'Topmega', 'R27.5', 'Verde Militar', 0, 410000.00
WHERE NOT EXISTS (SELECT 1 FROM PRODUCTO WHERE nombre = 'MTB Thor R27.5' AND marca = 'Topmega' AND IFNULL(talle,'') = 'R27.5');
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual)
SELECT 'BICI-R26-OLM-RED', 'MTB Explorer R26', 'Olmo', 'R26', 'Rojo', 0, 365000.00
WHERE NOT EXISTS (SELECT 1 FROM PRODUCTO WHERE nombre = 'MTB Explorer R26' AND marca = 'Olmo' AND IFNULL(talle,'') = 'R26');
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual)
SELECT 'BICI-R26-PAS-WHT', 'Paseo Vintage R26 con Canasto', 'Philco', 'R26', 'Blanco', 0, 320000.00
WHERE NOT EXISTS (SELECT 1 FROM PRODUCTO WHERE nombre = 'Paseo Vintage R26 con Canasto' AND marca = 'Philco' AND IFNULL(talle,'') = 'R26');
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual)
SELECT NULL, 'MTB Flash R24 18v', 'Olmo', 'R24', 'Celeste', 0, 295000.00
WHERE NOT EXISTS (SELECT 1 FROM PRODUCTO WHERE nombre = 'MTB Flash R24 18v' AND marca = 'Olmo' AND IFNULL(talle,'') = 'R24');
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual)
SELECT NULL, 'BMX Freestyle R20', 'Venzo', 'R20', 'Negro Mate', 0, 270000.00
WHERE NOT EXISTS (SELECT 1 FROM PRODUCTO WHERE nombre = 'BMX Freestyle R20' AND marca = 'Venzo' AND IFNULL(talle,'') = 'R20');
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual)
SELECT NULL, 'Infantil Cross R20', 'Topmega', 'R20', 'Amarillo', 0, 235000.00
WHERE NOT EXISTS (SELECT 1 FROM PRODUCTO WHERE nombre = 'Infantil Cross R20' AND marca = 'Topmega' AND IFNULL(talle,'') = 'R20');
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual)
SELECT NULL, 'Infantil R16 con Rueditas', 'Stark', 'R16', 'Rosa', 0, 185000.00
WHERE NOT EXISTS (SELECT 1 FROM PRODUCTO WHERE nombre = 'Infantil R16 con Rueditas' AND marca = 'Stark' AND IFNULL(talle,'') = 'R16');
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual)
SELECT NULL, 'Plegable Urbana R20 6v', 'Tern', 'R20', 'Gris Oscuro', 0, 480000.00
WHERE NOT EXISTS (SELECT 1 FROM PRODUCTO WHERE nombre = 'Plegable Urbana R20 6v' AND marca = 'Tern' AND IFNULL(talle,'') = 'R20');
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual)
SELECT 'PERF-LAT-KHM', 'Khamrah EDP 100ml', 'Lattafa', NULL, NULL, 0, 68000.00
WHERE NOT EXISTS (SELECT 1 FROM PRODUCTO WHERE nombre = 'Khamrah EDP 100ml' AND marca = 'Lattafa' AND IFNULL(talle,'') = '');
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual)
SELECT 'PERF-LAT-ASAD', 'Asad EDP 100ml', 'Lattafa', NULL, NULL, 0, 54000.00
WHERE NOT EXISTS (SELECT 1 FROM PRODUCTO WHERE nombre = 'Asad EDP 100ml' AND marca = 'Lattafa' AND IFNULL(talle,'') = '');
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual)
SELECT 'PERF-LAT-YARA', 'Yara Rosa EDP 100ml', 'Lattafa', NULL, NULL, 0, 56000.00
WHERE NOT EXISTS (SELECT 1 FROM PRODUCTO WHERE nombre = 'Yara Rosa EDP 100ml' AND marca = 'Lattafa' AND IFNULL(talle,'') = '');
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual)
SELECT 'PERF-LAT-BADE', 'Bade''e Al Oud (Oud for Glory) 100ml', 'Lattafa', NULL, NULL, 0, 62000.00
WHERE NOT EXISTS (SELECT 1 FROM PRODUCTO WHERE nombre = 'Bade''e Al Oud (Oud for Glory) 100ml' AND marca = 'Lattafa' AND IFNULL(talle,'') = '');
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual)
SELECT 'PERF-ARM-CDNI', 'Club de Nuit Intense Man EDT 105ml', 'Armaf', NULL, NULL, 0, 72000.00
WHERE NOT EXISTS (SELECT 1 FROM PRODUCTO WHERE nombre = 'Club de Nuit Intense Man EDT 105ml' AND marca = 'Armaf' AND IFNULL(talle,'') = '');
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual)
SELECT 'PERF-AFN-9PM', '9PM EDP 100ml', 'Afnan', NULL, NULL, 0, 64000.00
WHERE NOT EXISTS (SELECT 1 FROM PRODUCTO WHERE nombre = '9PM EDP 100ml' AND marca = 'Afnan' AND IFNULL(talle,'') = '');
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual)
SELECT NULL, 'Amber Oud Gold Edition 120ml', 'Al Haramain', NULL, NULL, 0, 95000.00
WHERE NOT EXISTS (SELECT 1 FROM PRODUCTO WHERE nombre = 'Amber Oud Gold Edition 120ml' AND marca = 'Al Haramain' AND IFNULL(talle,'') = '');
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual)
SELECT NULL, 'Hawas for Him EDP 100ml', 'Rasasi', NULL, NULL, 0, 82000.00
WHERE NOT EXISTS (SELECT 1 FROM PRODUCTO WHERE nombre = 'Hawas for Him EDP 100ml' AND marca = 'Rasasi' AND IFNULL(talle,'') = '');
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual)
SELECT NULL, 'Fakhar Black EDP 100ml', 'Lattafa', NULL, NULL, 0, 52000.00
WHERE NOT EXISTS (SELECT 1 FROM PRODUCTO WHERE nombre = 'Fakhar Black EDP 100ml' AND marca = 'Lattafa' AND IFNULL(talle,'') = '');
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual)
SELECT NULL, 'Khamrah Qahwa EDP 100ml', 'Lattafa', NULL, NULL, 0, 74000.00
WHERE NOT EXISTS (SELECT 1 FROM PRODUCTO WHERE nombre = 'Khamrah Qahwa EDP 100ml' AND marca = 'Lattafa' AND IFNULL(talle,'') = '');
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual)
SELECT NULL, 'Kismet Angel EDP 100ml', 'Maison Alhambra', NULL, NULL, 0, 48000.00
WHERE NOT EXISTS (SELECT 1 FROM PRODUCTO WHERE nombre = 'Kismet Angel EDP 100ml' AND marca = 'Maison Alhambra' AND IFNULL(talle,'') = '');
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual)
SELECT NULL, 'Supremacy Not Only Intense 100ml', 'Afnan', NULL, NULL, 0, 79000.00
WHERE NOT EXISTS (SELECT 1 FROM PRODUCTO WHERE nombre = 'Supremacy Not Only Intense 100ml' AND marca = 'Afnan' AND IFNULL(talle,'') = '');

-- 3. Garantizar vigencia inicial en PRODUCTO_H para todos los productos (RN-02)
INSERT INTO PRODUCTO_H (id_producto, precio_historico, fecha_desde, fecha_hasta)
SELECT p.id_producto, p.precio_actual, NOW(), NULL
FROM PRODUCTO p
WHERE NOT EXISTS (SELECT 1 FROM PRODUCTO_H h WHERE h.id_producto = p.id_producto);

-- 4. Registrar compras formales con costos históricos e incrementar stock (solo si el remito aún no existe)
DROP PROCEDURE IF EXISTS sp_cargar_compras_40_productos;
DELIMITER //
CREATE PROCEDURE sp_cargar_compras_40_productos()
BEGIN
    DECLARE v_id_admin INT;
    DECLARE v_prov_zap INT;
    DECLARE v_prov_bic INT;
    DECLARE v_prov_per INT;
    DECLARE v_id_compra INT;

    SELECT u.id_usuario INTO v_id_admin
    FROM USUARIO u
    JOIN USUARIO_ROL ur ON ur.id_usuario = u.id_usuario
    JOIN ROL r ON r.id_rol = ur.id_rol
    WHERE r.nombre_rol = 'DUENO'
    ORDER BY u.id_usuario ASC
    LIMIT 1;

    SELECT id_proveedor INTO v_prov_zap FROM PROVEEDOR WHERE cuit = '30-71234567-8' LIMIT 1;
    SELECT id_proveedor INTO v_prov_bic FROM PROVEEDOR WHERE cuit = '30-71888999-4' LIMIT 1;
    SELECT id_proveedor INTO v_prov_per FROM PROVEEDOR WHERE cuit = '30-70987654-1' LIMIT 1;


    -- Compra de ZAP (R-ZAP-0001-0001)
    IF NOT EXISTS (SELECT 1 FROM COMPRA WHERE numero_remito = 'R-ZAP-0001-0001') THEN
        INSERT INTO COMPRA (fecha, numero_remito, total, id_usuario, id_proveedor)
        VALUES (DATE_SUB(NOW(), INTERVAL 7 DAY), 'R-ZAP-0001-0001', 0.00, v_id_admin, v_prov_zap);
        SET v_id_compra = LAST_INSERT_ID();

        INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
        SELECT v_id_compra, id_producto, 6, 82000.00, 492000.00
        FROM PRODUCTO WHERE nombre = 'Dunk Low Retro' AND marca = 'Nike' AND IFNULL(talle,'') = '41' LIMIT 1;
        INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
        SELECT v_id_compra, id_producto, 4, 90000.00, 360000.00
        FROM PRODUCTO WHERE nombre = 'Air Max 90 Essential' AND marca = 'Nike' AND IFNULL(talle,'') = '42' LIMIT 1;
        INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
        SELECT v_id_compra, id_producto, 3, 102000.00, 306000.00
        FROM PRODUCTO WHERE nombre = 'Air VaporMax Plus' AND marca = 'Nike' AND IFNULL(talle,'') = '43' LIMIT 1;
        INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
        SELECT v_id_compra, id_producto, 5, 78000.00, 390000.00
        FROM PRODUCTO WHERE nombre = 'Samba OG' AND marca = 'Adidas' AND IFNULL(talle,'') = '39' LIMIT 1;
        INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
        SELECT v_id_compra, id_producto, 4, 74000.00, 296000.00
        FROM PRODUCTO WHERE nombre = 'Gazelle Indoor' AND marca = 'Adidas' AND IFNULL(talle,'') = '40' LIMIT 1;
        INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
        SELECT v_id_compra, id_producto, 5, 69000.00, 345000.00
        FROM PRODUCTO WHERE nombre = 'Forum Low' AND marca = 'Adidas' AND IFNULL(talle,'') = '42' LIMIT 1;
        INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
        SELECT v_id_compra, id_producto, 6, 66000.00, 396000.00
        FROM PRODUCTO WHERE nombre = 'RS-X Efekt' AND marca = 'Puma' AND IFNULL(talle,'') = '41' LIMIT 1;
        INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
        SELECT v_id_compra, id_producto, 3, 80000.00, 240000.00
        FROM PRODUCTO WHERE nombre = '550 Vintage' AND marca = 'New Balance' AND IFNULL(talle,'') = '40' LIMIT 1;
        INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
        SELECT v_id_compra, id_producto, 2, 96000.00, 192000.00
        FROM PRODUCTO WHERE nombre = '9060 Rain Cloud' AND marca = 'New Balance' AND IFNULL(talle,'') = '42' LIMIT 1;
        INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
        SELECT v_id_compra, id_producto, 7, 58000.00, 406000.00
        FROM PRODUCTO WHERE nombre = 'Knu Skool' AND marca = 'Vans' AND IFNULL(talle,'') = '38' LIMIT 1;
        INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
        SELECT v_id_compra, id_producto, 5, 88000.00, 440000.00
        FROM PRODUCTO WHERE nombre = 'Air Jordan 1 Low (Surtido)' AND marca = 'Nike' AND IFNULL(talle,'') = '' LIMIT 1;
        INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
        SELECT v_id_compra, id_producto, 4, 71000.00, 284000.00
        FROM PRODUCTO WHERE nombre = 'Campus 00s (Surtido)' AND marca = 'Adidas' AND IFNULL(talle,'') = '' LIMIT 1;
        INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
        SELECT v_id_compra, id_producto, 8, 50000.00, 400000.00
        FROM PRODUCTO WHERE nombre = 'Old Skool Clásica' AND marca = 'Vans' AND IFNULL(talle,'') = '' LIMIT 1;
        INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
        SELECT v_id_compra, id_producto, 6, 46000.00, 276000.00
        FROM PRODUCTO WHERE nombre = 'Chuck Taylor All Star' AND marca = 'Converse' AND IFNULL(talle,'') = '' LIMIT 1;

        UPDATE COMPRA
        SET total = (SELECT IFNULL(SUM(subtotal), 0) FROM DETALLE_COMPRA WHERE id_compra = v_id_compra)
        WHERE id_compra = v_id_compra;
    END IF;


    -- Compra de BIC (R-BIC-0001-0001)
    IF NOT EXISTS (SELECT 1 FROM COMPRA WHERE numero_remito = 'R-BIC-0001-0001') THEN
        INSERT INTO COMPRA (fecha, numero_remito, total, id_usuario, id_proveedor)
        VALUES (DATE_SUB(NOW(), INTERVAL 5 DAY), 'R-BIC-0001-0001', 0.00, v_id_admin, v_prov_bic);
        SET v_id_compra = LAST_INSERT_ID();

        INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
        SELECT v_id_compra, id_producto, 3, 330000.00, 990000.00
        FROM PRODUCTO WHERE nombre = 'MTB Primal R29 21v' AND marca = 'Venzo' AND IFNULL(talle,'') = 'R29' LIMIT 1;
        INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
        SELECT v_id_compra, id_producto, 2, 355000.00, 710000.00
        FROM PRODUCTO WHERE nombre = 'MTB Loki R29 Freno Disco' AND marca = 'Venzo' AND IFNULL(talle,'') = 'R29' LIMIT 1;
        INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
        SELECT v_id_compra, id_producto, 4, 275000.00, 1100000.00
        FROM PRODUCTO WHERE nombre = 'MTB 5 Pro R29' AND marca = 'SLP' AND IFNULL(talle,'') = 'R29' LIMIT 1;
        INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
        SELECT v_id_compra, id_producto, 2, 380000.00, 760000.00
        FROM PRODUCTO WHERE nombre = 'MTB Mojave 2.0 R29' AND marca = 'Raleigh' AND IFNULL(talle,'') = 'R29' LIMIT 1;
        INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
        SELECT v_id_compra, id_producto, 3, 255000.00, 765000.00
        FROM PRODUCTO WHERE nombre = 'MTB Thor R27.5' AND marca = 'Topmega' AND IFNULL(talle,'') = 'R27.5' LIMIT 1;
        INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
        SELECT v_id_compra, id_producto, 3, 228000.00, 684000.00
        FROM PRODUCTO WHERE nombre = 'MTB Explorer R26' AND marca = 'Olmo' AND IFNULL(talle,'') = 'R26' LIMIT 1;
        INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
        SELECT v_id_compra, id_producto, 2, 198000.00, 396000.00
        FROM PRODUCTO WHERE nombre = 'Paseo Vintage R26 con Canasto' AND marca = 'Philco' AND IFNULL(talle,'') = 'R26' LIMIT 1;
        INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
        SELECT v_id_compra, id_producto, 3, 182000.00, 546000.00
        FROM PRODUCTO WHERE nombre = 'MTB Flash R24 18v' AND marca = 'Olmo' AND IFNULL(talle,'') = 'R24' LIMIT 1;
        INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
        SELECT v_id_compra, id_producto, 4, 165000.00, 660000.00
        FROM PRODUCTO WHERE nombre = 'BMX Freestyle R20' AND marca = 'Venzo' AND IFNULL(talle,'') = 'R20' LIMIT 1;
        INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
        SELECT v_id_compra, id_producto, 5, 145000.00, 725000.00
        FROM PRODUCTO WHERE nombre = 'Infantil Cross R20' AND marca = 'Topmega' AND IFNULL(talle,'') = 'R20' LIMIT 1;
        INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
        SELECT v_id_compra, id_producto, 4, 112000.00, 448000.00
        FROM PRODUCTO WHERE nombre = 'Infantil R16 con Rueditas' AND marca = 'Stark' AND IFNULL(talle,'') = 'R16' LIMIT 1;

        UPDATE COMPRA
        SET total = (SELECT IFNULL(SUM(subtotal), 0) FROM DETALLE_COMPRA WHERE id_compra = v_id_compra)
        WHERE id_compra = v_id_compra;
    END IF;


    -- Compra de PER (R-PER-0001-0001)
    IF NOT EXISTS (SELECT 1 FROM COMPRA WHERE numero_remito = 'R-PER-0001-0001') THEN
        INSERT INTO COMPRA (fecha, numero_remito, total, id_usuario, id_proveedor)
        VALUES (DATE_SUB(NOW(), INTERVAL 3 DAY), 'R-PER-0001-0001', 0.00, v_id_admin, v_prov_per);
        SET v_id_compra = LAST_INSERT_ID();

        INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
        SELECT v_id_compra, id_producto, 10, 39000.00, 390000.00
        FROM PRODUCTO WHERE nombre = 'Khamrah EDP 100ml' AND marca = 'Lattafa' AND IFNULL(talle,'') = '' LIMIT 1;
        INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
        SELECT v_id_compra, id_producto, 12, 31000.00, 372000.00
        FROM PRODUCTO WHERE nombre = 'Asad EDP 100ml' AND marca = 'Lattafa' AND IFNULL(talle,'') = '' LIMIT 1;
        INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
        SELECT v_id_compra, id_producto, 9, 32000.00, 288000.00
        FROM PRODUCTO WHERE nombre = 'Yara Rosa EDP 100ml' AND marca = 'Lattafa' AND IFNULL(talle,'') = '' LIMIT 1;
        INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
        SELECT v_id_compra, id_producto, 7, 36000.00, 252000.00
        FROM PRODUCTO WHERE nombre = 'Bade''e Al Oud (Oud for Glory) 100ml' AND marca = 'Lattafa' AND IFNULL(talle,'') = '' LIMIT 1;
        INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
        SELECT v_id_compra, id_producto, 8, 43000.00, 344000.00
        FROM PRODUCTO WHERE nombre = 'Club de Nuit Intense Man EDT 105ml' AND marca = 'Armaf' AND IFNULL(talle,'') = '' LIMIT 1;
        INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
        SELECT v_id_compra, id_producto, 6, 37000.00, 222000.00
        FROM PRODUCTO WHERE nombre = '9PM EDP 100ml' AND marca = 'Afnan' AND IFNULL(talle,'') = '' LIMIT 1;
        INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
        SELECT v_id_compra, id_producto, 4, 58000.00, 232000.00
        FROM PRODUCTO WHERE nombre = 'Amber Oud Gold Edition 120ml' AND marca = 'Al Haramain' AND IFNULL(talle,'') = '' LIMIT 1;
        INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
        SELECT v_id_compra, id_producto, 5, 49000.00, 245000.00
        FROM PRODUCTO WHERE nombre = 'Hawas for Him EDP 100ml' AND marca = 'Rasasi' AND IFNULL(talle,'') = '' LIMIT 1;
        INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
        SELECT v_id_compra, id_producto, 10, 29500.00, 295000.00
        FROM PRODUCTO WHERE nombre = 'Fakhar Black EDP 100ml' AND marca = 'Lattafa' AND IFNULL(talle,'') = '' LIMIT 1;
        INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
        SELECT v_id_compra, id_producto, 6, 43500.00, 261000.00
        FROM PRODUCTO WHERE nombre = 'Khamrah Qahwa EDP 100ml' AND marca = 'Lattafa' AND IFNULL(talle,'') = '' LIMIT 1;
        INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
        SELECT v_id_compra, id_producto, 8, 27000.00, 216000.00
        FROM PRODUCTO WHERE nombre = 'Kismet Angel EDP 100ml' AND marca = 'Maison Alhambra' AND IFNULL(talle,'') = '' LIMIT 1;
        INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
        SELECT v_id_compra, id_producto, 5, 47000.00, 235000.00
        FROM PRODUCTO WHERE nombre = 'Supremacy Not Only Intense 100ml' AND marca = 'Afnan' AND IFNULL(talle,'') = '' LIMIT 1;

        UPDATE COMPRA
        SET total = (SELECT IFNULL(SUM(subtotal), 0) FROM DETALLE_COMPRA WHERE id_compra = v_id_compra)
        WHERE id_compra = v_id_compra;
    END IF;


    -- 5. Recalcular stock exacto de los productos con compras cargadas (Compras - Ventas confirmadas/pagadas)
    UPDATE PRODUCTO p
    SET p.stock =
        (SELECT IFNULL(SUM(dc.cantidad), 0) FROM DETALLE_COMPRA dc WHERE dc.id_producto = p.id_producto)
        -
        (SELECT IFNULL(SUM(dp.cantidad), 0)
         FROM DETALLE_PEDIDO dp
         JOIN PEDIDO ped ON ped.id_pedido = dp.id_pedido
         WHERE dp.id_producto = p.id_producto AND ped.estado IN ('CONFIRMADO', 'PAGADO'))
    WHERE EXISTS (SELECT 1 FROM DETALLE_COMPRA dc2 WHERE dc2.id_producto = p.id_producto);
END //
DELIMITER ;

CALL sp_cargar_compras_40_productos();
DROP PROCEDURE IF EXISTS sp_cargar_compras_40_productos;

