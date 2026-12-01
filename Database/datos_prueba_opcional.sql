-- ============================================================================
-- DATOS DE PRUEBA OPCIONALES PARA DEMOSTRACIÓN / DEFENSA ANTE CÁTEDRA
-- Incluye zapatillas (con talle y SKU) + perfume árabe y juguete (sin talle ni SKU)
-- ============================================================================

USE flow_zapas_db;

INSERT INTO USUARIO (username, password_hash, nombre, email, activo) VALUES
(NULL, NULL, 'Lucas Gómez', NULL, 1),
(NULL, NULL, 'Sofía Martínez', NULL, 1);

INSERT INTO USUARIO_ROL (id_usuario, id_rol, fecha_asignacion)
SELECT u.id_usuario, r.id_rol, NOW()
FROM USUARIO u
JOIN ROL r ON r.nombre_rol = 'VENDEDOR'
WHERE u.nombre IN ('Lucas Gómez', 'Sofía Martínez');

INSERT INTO CLIENTE (nombre, apellido, dni_cuit, telefono, email, activo) VALUES
('Juan', 'Pérez', '35123456', '381-5551234', 'juan.perez@mail.com', 1),
('María', 'Gómez', '38987654', '381-5559876', 'maria.gomez@mail.com', 1),
('Carlos', 'Ledesma', '20-40111222-3', '381-4442211', 'carlos.ledesma@mail.com', 1);

INSERT INTO PROVEEDOR (razon_social, cuit, telefono, activo) VALUES
('Distribuidora Sport Norte SA', '30-71234567-8', '381-4221100', 1),
('Importadora Mayorista Tucumán SRL', '30-70987654-1', '381-4339988', 1);

INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual) VALUES
('NIKE-AF1-40-WHT', 'Air Force 1 Low', 'Nike', '40', 'Blanco', 0, 80000.00),
('NIKE-AF1-42-BLK', 'Air Force 1 Low', 'Nike', '42', 'Negro', 0, 85000.00),
(NULL, 'Khamrah EDP 100ml', 'Lattafa', NULL, NULL, 0, 68000.00),
(NULL, 'Auto Coleccionable Escala 1:24', 'Hot Wheels', NULL, 'Rojo', 0, 35000.00);

INSERT INTO PRODUCTO_H (id_producto, precio_historico, fecha_desde, fecha_hasta)
SELECT id_producto, precio_actual, NOW(), NULL FROM PRODUCTO;

INSERT INTO COMPRA (fecha, numero_remito, total, id_usuario, id_proveedor) VALUES
(DATE_SUB(NOW(), INTERVAL 10 DAY), 'R-0001-000010', 500000.00, 1, 1),
(DATE_SUB(NOW(), INTERVAL 3 DAY), 'R-0002-000045', 580000.00, 1, 2),
(DATE_SUB(NOW(), INTERVAL 2 DAY), 'R-0001-000018', 460000.00, 1, 2);

INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal) VALUES
(1, 1, 10, 50000.00, 500000.00),
(2, 1, 10, 58000.00, 580000.00),
(3, 2, 5, 52000.00, 260000.00),
(3, 3, 5, 40000.00, 200000.00);

UPDATE PRODUCTO SET stock = 20 WHERE id_producto = 1;
UPDATE PRODUCTO SET stock = 5 WHERE id_producto = 2;
UPDATE PRODUCTO SET stock = 5 WHERE id_producto = 3;
