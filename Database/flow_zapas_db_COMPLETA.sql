-- ============================================================================
-- BASE DE DATOS: flow_zapas_db (v5 - Auditoría user_resp, Fechas de Alta,
--                Tabla DOMICILIO unificada, Bajas Lógicas, Rol ENCARGADO,
--                Login con Cuentas/Registro y Validación CUIT/Teléfono)
-- Motor: MySQL 8.0+ (Compatible con MySQL Workbench)
-- Proyecto: Flow Zapas – Sistema Gestor de Stock, Facturación y Pedidos
-- Cátedra: Metodología de Sistemas II (UTN – FRT) | Grupo N.º 6
-- ============================================================================

DROP DATABASE IF EXISTS flow_zapas_db;
CREATE DATABASE flow_zapas_db
  CHARACTER SET utf8mb4
  COLLATE utf8mb4_unicode_ci;

USE flow_zapas_db;

-- ============================================================================
-- 1. MÓDULO DE SEGURIDAD, EMPLEADOS, ROLES Y PERMISOS (RBAC)
-- ============================================================================

CREATE TABLE USUARIO (
    id_usuario INT AUTO_INCREMENT PRIMARY KEY,
    username VARCHAR(50) NOT NULL,
    password_hash VARCHAR(255) NOT NULL,
    nombre VARCHAR(100) NOT NULL,
    dni_cuit VARCHAR(20) NULL,
    telefono VARCHAR(30) NULL,
    email VARCHAR(120) NULL,
    activo TINYINT(1) NOT NULL DEFAULT 1,
    fecha_alta DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    user_resp INT NULL,
    CONSTRAINT UQ_USUARIO_USERNAME UNIQUE (username),
    CONSTRAINT UQ_USUARIO_EMAIL UNIQUE (email),
    CONSTRAINT FK_USUARIO_USER_RESP FOREIGN KEY (user_resp)
        REFERENCES USUARIO (id_usuario)
        ON UPDATE CASCADE ON DELETE RESTRICT
) ENGINE=InnoDB;

CREATE TABLE ROL (
    id_rol INT AUTO_INCREMENT PRIMARY KEY,
    nombre_rol VARCHAR(50) NOT NULL,
    descripcion VARCHAR(255) NULL,
    CONSTRAINT UQ_ROL_NOMBRE UNIQUE (nombre_rol)
) ENGINE=InnoDB;

CREATE TABLE PERMISO (
    id_permiso INT AUTO_INCREMENT PRIMARY KEY,
    nombre_permiso VARCHAR(80) NOT NULL,
    CONSTRAINT UQ_PERMISO_NOMBRE UNIQUE (nombre_permiso)
) ENGINE=InnoDB;

CREATE TABLE USUARIO_ROL (
    id_usuario INT NOT NULL,
    id_rol INT NOT NULL,
    fecha_asignacion DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (id_usuario, id_rol),
    CONSTRAINT FK_USUARIO_ROL_USUARIO FOREIGN KEY (id_usuario)
        REFERENCES USUARIO (id_usuario)
        ON UPDATE CASCADE ON DELETE RESTRICT,
    CONSTRAINT FK_USUARIO_ROL_ROL FOREIGN KEY (id_rol)
        REFERENCES ROL (id_rol)
        ON UPDATE CASCADE ON DELETE RESTRICT
) ENGINE=InnoDB;

CREATE TABLE ROL_PERMISO (
    id_rol INT NOT NULL,
    id_permiso INT NOT NULL,
    PRIMARY KEY (id_rol, id_permiso),
    CONSTRAINT FK_ROL_PERMISO_ROL FOREIGN KEY (id_rol)
        REFERENCES ROL (id_rol)
        ON UPDATE CASCADE ON DELETE RESTRICT,
    CONSTRAINT FK_ROL_PERMISO_PERMISO FOREIGN KEY (id_permiso)
        REFERENCES PERMISO (id_permiso)
        ON UPDATE CASCADE ON DELETE RESTRICT
) ENGINE=InnoDB;

-- ============================================================================
-- 2. MÓDULO DE CLIENTES, PROVEEDORES, DOMICILIOS Y CATÁLOGO DE PRODUCTOS
-- ============================================================================

CREATE TABLE CLIENTE (
    id_cliente INT AUTO_INCREMENT PRIMARY KEY,
    nombre VARCHAR(80) NOT NULL,
    apellido VARCHAR(80) NOT NULL,
    dni_cuit VARCHAR(20) NOT NULL,
    telefono VARCHAR(30) NULL,
    email VARCHAR(120) NULL,
    activo TINYINT(1) NOT NULL DEFAULT 1,
    fecha_alta DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    user_resp INT NULL,
    CONSTRAINT UQ_CLIENTE_DNI_CUIT UNIQUE (dni_cuit),
    CONSTRAINT FK_CLIENTE_USER_RESP FOREIGN KEY (user_resp)
        REFERENCES USUARIO (id_usuario)
        ON UPDATE CASCADE ON DELETE RESTRICT
) ENGINE=InnoDB;

CREATE TABLE PROVEEDOR (
    id_proveedor INT AUTO_INCREMENT PRIMARY KEY,
    razon_social VARCHAR(120) NOT NULL,
    cuit VARCHAR(20) NOT NULL,
    telefono VARCHAR(30) NULL,
    activo TINYINT(1) NOT NULL DEFAULT 1,
    fecha_alta DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    user_resp INT NULL,
    CONSTRAINT UQ_PROVEEDOR_CUIT UNIQUE (cuit),
    CONSTRAINT FK_PROVEEDOR_USER_RESP FOREIGN KEY (user_resp)
        REFERENCES USUARIO (id_usuario)
        ON UPDATE CASCADE ON DELETE RESTRICT
) ENGINE=InnoDB;

-- Tabla DOMICILIO unificada para CLIENTE, PROVEEDOR y EMPLEADO (USUARIO)
-- Combina tipo_persona ENUM + claves foráneas paralelas con integridad referencial.
CREATE TABLE DOMICILIO (
    id_domicilio INT AUTO_INCREMENT PRIMARY KEY,
    calle VARCHAR(120) NOT NULL,
    numero VARCHAR(20) NOT NULL,
    piso_depto VARCHAR(30) NULL,
    barrio VARCHAR(80) NULL,
    localidad VARCHAR(80) NOT NULL,
    provincia VARCHAR(80) NOT NULL DEFAULT 'Tucumán',
    codigo_postal VARCHAR(15) NULL,
    tipo_persona ENUM('CLIENTE', 'PROVEEDOR', 'EMPLEADO') NOT NULL,
    id_cliente INT NULL,
    id_proveedor INT NULL,
    id_usuario INT NULL,
    activo TINYINT(1) NOT NULL DEFAULT 1,
    fecha_alta DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT FK_DOMICILIO_CLIENTE FOREIGN KEY (id_cliente)
        REFERENCES CLIENTE (id_cliente)
        ON UPDATE CASCADE ON DELETE RESTRICT,
    CONSTRAINT FK_DOMICILIO_PROVEEDOR FOREIGN KEY (id_proveedor)
        REFERENCES PROVEEDOR (id_proveedor)
        ON UPDATE CASCADE ON DELETE RESTRICT,
    CONSTRAINT FK_DOMICILIO_USUARIO FOREIGN KEY (id_usuario)
        REFERENCES USUARIO (id_usuario)
        ON UPDATE CASCADE ON DELETE RESTRICT
) ENGINE=InnoDB;

-- sku, talle y color son opcionales (NULL); activo permite baja lógica; fecha_alta y user_resp auditan el alta.
CREATE TABLE PRODUCTO (
    id_producto INT AUTO_INCREMENT PRIMARY KEY,
    sku VARCHAR(50) NULL,
    nombre VARCHAR(120) NOT NULL,
    marca VARCHAR(60) NOT NULL,
    talle VARCHAR(15) NULL,
    color VARCHAR(40) NULL,
    stock INT NOT NULL DEFAULT 0,
    precio_actual DECIMAL(12, 2) NOT NULL,
    activo TINYINT(1) NOT NULL DEFAULT 1,
    fecha_alta DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    user_resp INT NULL,
    CONSTRAINT UQ_PRODUCTO_SKU UNIQUE (sku),
    CONSTRAINT CHK_PRODUCTO_PRECIO CHECK (precio_actual > 0),
    CONSTRAINT FK_PRODUCTO_USER_RESP FOREIGN KEY (user_resp)
        REFERENCES USUARIO (id_usuario)
        ON UPDATE CASCADE ON DELETE RESTRICT
) ENGINE=InnoDB;

CREATE TABLE PRODUCTO_H (
    id_producto_h INT AUTO_INCREMENT PRIMARY KEY,
    id_producto INT NOT NULL,
    precio_historico DECIMAL(12, 2) NOT NULL,
    fecha_desde DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    fecha_hasta DATETIME NULL,
    es_vigente TINYINT(1) GENERATED ALWAYS AS (IF(fecha_hasta IS NULL, 1, NULL)) VIRTUAL,
    CONSTRAINT FK_PRODUCTO_H_PRODUCTO FOREIGN KEY (id_producto)
        REFERENCES PRODUCTO (id_producto)
        ON UPDATE CASCADE ON DELETE RESTRICT,
    CONSTRAINT UX_PRODUCTO_H_VIGENTE UNIQUE (id_producto, es_vigente),
    CONSTRAINT CHK_PRODUCTO_H_PRECIO CHECK (precio_historico > 0),
    CONSTRAINT CHK_PRODUCTO_H_FECHAS CHECK (fecha_hasta IS NULL OR fecha_hasta >= fecha_desde)
) ENGINE=InnoDB;

-- ============================================================================
-- 3. MÓDULO DE COMPRAS E INGRESO DE MERCADERÍA
-- ============================================================================

CREATE TABLE COMPRA (
    id_compra INT AUTO_INCREMENT PRIMARY KEY,
    fecha DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    numero_remito VARCHAR(40) NOT NULL,
    total DECIMAL(12, 2) NOT NULL DEFAULT 0.00,
    id_usuario INT NOT NULL,
    user_resp INT NULL,
    id_proveedor INT NOT NULL,
    CONSTRAINT FK_COMPRA_USUARIO FOREIGN KEY (id_usuario)
        REFERENCES USUARIO (id_usuario)
        ON UPDATE CASCADE ON DELETE RESTRICT,
    CONSTRAINT FK_COMPRA_USER_RESP FOREIGN KEY (user_resp)
        REFERENCES USUARIO (id_usuario)
        ON UPDATE CASCADE ON DELETE RESTRICT,
    CONSTRAINT FK_COMPRA_PROVEEDOR FOREIGN KEY (id_proveedor)
        REFERENCES PROVEEDOR (id_proveedor)
        ON UPDATE CASCADE ON DELETE RESTRICT,
    CONSTRAINT CHK_COMPRA_TOTAL CHECK (total >= 0)
) ENGINE=InnoDB;

CREATE TABLE DETALLE_COMPRA (
    id_detalle_compra INT AUTO_INCREMENT PRIMARY KEY,
    id_compra INT NOT NULL,
    id_producto INT NOT NULL,
    cantidad INT NOT NULL,
    costo_unitario DECIMAL(12, 2) NOT NULL,
    subtotal DECIMAL(12, 2) NOT NULL,
    CONSTRAINT FK_DETALLE_COMPRA_COMPRA FOREIGN KEY (id_compra)
        REFERENCES COMPRA (id_compra)
        ON UPDATE CASCADE ON DELETE RESTRICT,
    CONSTRAINT FK_DETALLE_COMPRA_PRODUCTO FOREIGN KEY (id_producto)
        REFERENCES PRODUCTO (id_producto)
        ON UPDATE CASCADE ON DELETE RESTRICT,
    CONSTRAINT CHK_DETALLE_COMPRA_CANTIDAD CHECK (cantidad > 0),
    CONSTRAINT CHK_DETALLE_COMPRA_COSTO CHECK (costo_unitario > 0),
    CONSTRAINT CHK_DETALLE_COMPRA_SUBTOTAL CHECK (subtotal > 0)
) ENGINE=InnoDB;

-- ============================================================================
-- 4. MÓDULO DE PEDIDOS, VENTAS RÁPIDAS, COMPROBANTES Y PAGOS
-- ============================================================================

CREATE TABLE PEDIDO (
    id_pedido INT AUTO_INCREMENT PRIMARY KEY,
    fecha DATE NOT NULL,
    hora TIME NOT NULL,
    estado ENUM('BORRADOR', 'CONFIRMADO', 'PAGADO', 'CANCELADO') NOT NULL DEFAULT 'BORRADOR',
    total_pedido DECIMAL(12, 2) NOT NULL DEFAULT 0.00,
    id_cliente INT NOT NULL,
    id_usuario INT NOT NULL,
    user_resp INT NULL,
    CONSTRAINT FK_PEDIDO_CLIENTE FOREIGN KEY (id_cliente)
        REFERENCES CLIENTE (id_cliente)
        ON UPDATE CASCADE ON DELETE RESTRICT,
    CONSTRAINT FK_PEDIDO_USUARIO FOREIGN KEY (id_usuario)
        REFERENCES USUARIO (id_usuario)
        ON UPDATE CASCADE ON DELETE RESTRICT,
    CONSTRAINT FK_PEDIDO_USER_RESP FOREIGN KEY (user_resp)
        REFERENCES USUARIO (id_usuario)
        ON UPDATE CASCADE ON DELETE RESTRICT,
    CONSTRAINT CHK_PEDIDO_TOTAL CHECK (total_pedido >= 0)
) ENGINE=InnoDB;

CREATE TABLE DETALLE_PEDIDO (
    id_detalle INT AUTO_INCREMENT PRIMARY KEY,
    id_pedido INT NOT NULL,
    id_producto INT NOT NULL,
    cantidad INT NOT NULL,
    precio_unitario_pedido DECIMAL(12, 2) NOT NULL,
    subtotal DECIMAL(12, 2) NOT NULL,
    CONSTRAINT FK_DETALLE_PEDIDO_PEDIDO FOREIGN KEY (id_pedido)
        REFERENCES PEDIDO (id_pedido)
        ON UPDATE CASCADE ON DELETE RESTRICT,
    CONSTRAINT FK_DETALLE_PEDIDO_PRODUCTO FOREIGN KEY (id_producto)
        REFERENCES PRODUCTO (id_producto)
        ON UPDATE CASCADE ON DELETE RESTRICT,
    CONSTRAINT CHK_DETALLE_PEDIDO_CANTIDAD CHECK (cantidad > 0),
    CONSTRAINT CHK_DETALLE_PEDIDO_PRECIO CHECK (precio_unitario_pedido > 0),
    CONSTRAINT CHK_DETALLE_PEDIDO_SUBTOTAL CHECK (subtotal > 0)
) ENGINE=InnoDB;

CREATE TABLE COMPROBANTE (
    id_comprobante INT AUTO_INCREMENT PRIMARY KEY,
    numero_comprobante VARCHAR(30) NOT NULL,
    tipo_comprobante ENUM('NOTA_VENTA', 'REMITO_ENTREGA', 'RECIBO_INTERNO') NOT NULL,
    fecha_emision DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_pedido INT NOT NULL,
    CONSTRAINT UQ_COMPROBANTE_NUMERO UNIQUE (numero_comprobante),
    CONSTRAINT UQ_COMPROBANTE_PEDIDO UNIQUE (id_pedido),
    CONSTRAINT FK_COMPROBANTE_PEDIDO FOREIGN KEY (id_pedido)
        REFERENCES PEDIDO (id_pedido)
        ON UPDATE CASCADE ON DELETE RESTRICT
) ENGINE=InnoDB;

CREATE TABLE TIPO_PAGO (
    id_tipo_pago INT AUTO_INCREMENT PRIMARY KEY,
    nombre_pago VARCHAR(80) NOT NULL,
    recargo_porcentaje DECIMAL(5, 2) NOT NULL DEFAULT 0.00,
    CONSTRAINT UQ_TIPO_PAGO_NOMBRE UNIQUE (nombre_pago)
) ENGINE=InnoDB;

CREATE TABLE DETALLE_PAGO (
    id_detalle_pago INT AUTO_INCREMENT PRIMARY KEY,
    id_comprobante INT NOT NULL,
    id_tipo_pago INT NOT NULL,
    tipo_movimiento ENUM('PAGO', 'DEVOLUCION') NOT NULL,
    monto DECIMAL(12, 2) NOT NULL,
    fecha_pago DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT FK_DETALLE_PAGO_COMPROBANTE FOREIGN KEY (id_comprobante)
        REFERENCES COMPROBANTE (id_comprobante)
        ON UPDATE CASCADE ON DELETE RESTRICT,
    CONSTRAINT FK_DETALLE_PAGO_TIPO_PAGO FOREIGN KEY (id_tipo_pago)
        REFERENCES TIPO_PAGO (id_tipo_pago)
        ON UPDATE CASCADE ON DELETE RESTRICT,
    CONSTRAINT CHK_DETALLE_PAGO_MONTO CHECK (monto > 0)
) ENGINE=InnoDB;

-- ============================================================================
-- 5. DATOS SEMILLA INICIALES (ROLES, PERMISOS, MEDIOS DE PAGO Y CUENTAS)
-- ============================================================================

INSERT INTO ROL (nombre_rol, descripcion) VALUES
('DUENO', 'Acceso total: catálogo, compras, rentabilidad, toma de decisiones, configuración, empleados, devoluciones y auditoría'),
('ENCARGADO', 'Supervisión operativa: ventas, pedidos, devoluciones completas, bajas lógicas, catálogo/precios, proveedores y compras'),
('VENDEDOR', 'Atención comercial: VENTA Rápida, Pedidos y Ventas, clientes, cobros, comprobantes PDF y consulta de catálogo');

INSERT INTO PERMISO (nombre_permiso) VALUES
('PRODUCTO_GESTIONAR'),
('PRODUCTO_ACTUALIZAR_PRECIO'),
('PROVEEDOR_GESTIONAR'),
('COMPRA_REGISTRAR'),
('REPORTE_RENTABILIDAD_VER'),
('USUARIO_GESTIONAR'),
('CLIENTE_GESTIONAR'),
('PEDIDO_CREAR_CONFIRMAR'),
('PEDIDO_COBRAR'),
('COMPROBANTE_EMITIR'),
('PEDIDO_CANCELAR_IMPAGO'),
('PEDIDO_CANCELAR_CON_PAGO'),
('CONFIGURACION_GESTIONAR');

-- Todos los permisos para DUENO
INSERT INTO ROL_PERMISO (id_rol, id_permiso)
SELECT r.id_rol, p.id_permiso
FROM ROL r
CROSS JOIN PERMISO p
WHERE r.nombre_rol = 'DUENO';

-- Permisos operativos + compras + catálogo + devoluciones/historial para ENCARGADO
INSERT INTO ROL_PERMISO (id_rol, id_permiso)
SELECT r.id_rol, p.id_permiso
FROM ROL r
JOIN PERMISO p ON p.nombre_permiso IN (
    'PRODUCTO_GESTIONAR',
    'PRODUCTO_ACTUALIZAR_PRECIO',
    'PROVEEDOR_GESTIONAR',
    'COMPRA_REGISTRAR',
    'CLIENTE_GESTIONAR',
    'PEDIDO_CREAR_CONFIRMAR',
    'PEDIDO_COBRAR',
    'COMPROBANTE_EMITIR',
    'PEDIDO_CANCELAR_IMPAGO',
    'PEDIDO_CANCELAR_CON_PAGO'
)
WHERE r.nombre_rol = 'ENCARGADO';

-- Permisos comerciales para VENDEDOR
INSERT INTO ROL_PERMISO (id_rol, id_permiso)
SELECT r.id_rol, p.id_permiso
FROM ROL r
JOIN PERMISO p ON p.nombre_permiso IN (
    'CLIENTE_GESTIONAR',
    'PEDIDO_CREAR_CONFIRMAR',
    'PEDIDO_COBRAR',
    'COMPROBANTE_EMITIR',
    'PEDIDO_CANCELAR_IMPAGO'
)
WHERE r.nombre_rol = 'VENDEDOR';

INSERT INTO TIPO_PAGO (nombre_pago, recargo_porcentaje) VALUES
('Efectivo', 0.00),
('Transferencia', 0.00),
('Tarjeta de Débito', 0.00),
('Tarjeta de Crédito (1 pago)', 10.00),
('Tarjeta de Crédito (3 cuotas)', 20.00),
('Tarjeta de Crédito (6 cuotas)', 35.00);

-- Cuenta Administrador / Dueño:  admin / Admin123!
INSERT INTO USUARIO (username, password_hash, nombre, dni_cuit, telefono, email, activo, fecha_alta, user_resp) VALUES
('admin', 'PBKDF2$100000$Rmxvd1phcGFzU2FsdDI2IQ==$pU4Y69cqroBOzPpfZwcMsQQBJ4lDMfkWXtTCScIhyBg=', 'Administrador (Dueño)', '30111222', '381-4000001', 'admin@flowzapas.com', 1, NOW(), NULL);

SET @id_admin = LAST_INSERT_ID();

INSERT INTO USUARIO_ROL (id_usuario, id_rol, fecha_asignacion)
SELECT @id_admin, r.id_rol, NOW() FROM ROL r WHERE r.nombre_rol = 'DUENO';

INSERT INTO DOMICILIO (calle, numero, piso_depto, barrio, localidad, provincia, codigo_postal, tipo_persona, id_usuario, activo, fecha_alta) VALUES
('Av. Mate de Luna', '1500', NULL, 'Centro', 'San Miguel de Tucumán', 'Tucumán', '4000', 'EMPLEADO', @id_admin, 1, NOW());

-- Cliente genérico fijo para VENTA Rápida sin datos del comprador
INSERT INTO CLIENTE (nombre, apellido, dni_cuit, telefono, email, activo, fecha_alta, user_resp) VALUES
('Consumidor', 'Final', '00000000', NULL, NULL, 1, NOW(), @id_admin);

-- ============================================================================
-- 6. EMPLEADOS (ENCARGADO Y VENDEDORES) Y CLIENTES DE EJEMPLO CON DOMICILIOS
-- ============================================================================

-- Encargado de prueba:  encargado / Encargado123!
INSERT INTO USUARIO (username, password_hash, nombre, dni_cuit, telefono, email, activo, fecha_alta, user_resp) VALUES
('encargado', 'PBKDF2$100000$Rmxvd1phcGFzRW5jMjYhIQ==$yYEra0cRUbhazPMbfeN0K3UtpveZEI4T5AmUnaCOfQ0=', 'Martín Encargado', '33444555', '381-5112233', 'encargado@flowzapas.com', 1, NOW(), @id_admin);
SET @id_enc = LAST_INSERT_ID();
INSERT INTO USUARIO_ROL (id_usuario, id_rol, fecha_asignacion)
SELECT @id_enc, r.id_rol, NOW() FROM ROL r WHERE r.nombre_rol = 'ENCARGADO';
INSERT INTO DOMICILIO (calle, numero, piso_depto, barrio, localidad, provincia, codigo_postal, tipo_persona, id_usuario, activo, fecha_alta) VALUES
('25 de Mayo', '640', '2° B', 'Barrio Norte', 'San Miguel de Tucumán', 'Tucumán', '4000', 'EMPLEADO', @id_enc, 1, NOW());

-- Vendedor 1 de prueba: vendedor / Vendedor123!
INSERT INTO USUARIO (username, password_hash, nombre, dni_cuit, telefono, email, activo, fecha_alta, user_resp) VALUES
('vendedor', 'PBKDF2$100000$Rmxvd1phcGFzVmVuMjYhIQ==$7O5saD4wOCsglZ03DHNtR3l215Cb84nLsc5Jme0wkwM=', 'Lucas Gómez', '39123456', '381-5223344', 'lucas@flowzapas.com', 1, NOW(), @id_admin);
SET @id_ven1 = LAST_INSERT_ID();
INSERT INTO USUARIO_ROL (id_usuario, id_rol, fecha_asignacion)
SELECT @id_ven1, r.id_rol, NOW() FROM ROL r WHERE r.nombre_rol = 'VENDEDOR';
INSERT INTO DOMICILIO (calle, numero, piso_depto, barrio, localidad, provincia, codigo_postal, tipo_persona, id_usuario, activo, fecha_alta) VALUES
('Crisóstomo Álvarez', '920', NULL, 'Barrio Sur', 'San Miguel de Tucumán', 'Tucumán', '4000', 'EMPLEADO', @id_ven1, 1, NOW());

-- Vendedor 2 de prueba: sofia / Sofia123!
INSERT INTO USUARIO (username, password_hash, nombre, dni_cuit, telefono, email, activo, fecha_alta, user_resp) VALUES
('sofia', 'PBKDF2$100000$Rmxvd1phcGFzU29mMjYhIQ==$UdXjLe0lhm4iNv88ZS/IAsh0boTXMHvEunhcG+b5w7E=', 'Sofía Martínez', '40987654', '381-5334455', 'sofia@flowzapas.com', 1, NOW(), @id_admin);
SET @id_ven2 = LAST_INSERT_ID();
INSERT INTO USUARIO_ROL (id_usuario, id_rol, fecha_asignacion)
SELECT @id_ven2, r.id_rol, NOW() FROM ROL r WHERE r.nombre_rol = 'VENDEDOR';
INSERT INTO DOMICILIO (calle, numero, piso_depto, barrio, localidad, provincia, codigo_postal, tipo_persona, id_usuario, activo, fecha_alta) VALUES
('Av. Aconquija', '1180', NULL, 'Yerba Buena', 'Yerba Buena', 'Tucumán', '4107', 'EMPLEADO', @id_ven2, 1, NOW());

-- Clientes de ejemplo con DNI/CUIT válidos (módulo 11) y domicilios
INSERT INTO CLIENTE (nombre, apellido, dni_cuit, telefono, email, activo, fecha_alta, user_resp) VALUES
('Juan', 'Pérez', '35123456', '381-5551234', 'juan.perez@mail.com', 1, DATE_SUB(NOW(), INTERVAL 30 DAY), @id_admin);
INSERT INTO DOMICILIO (calle, numero, piso_depto, barrio, localidad, provincia, codigo_postal, tipo_persona, id_cliente, activo, fecha_alta) VALUES
('San Martín', '450', NULL, 'Centro', 'San Miguel de Tucumán', 'Tucumán', '4000', 'CLIENTE', LAST_INSERT_ID(), 1, NOW());

INSERT INTO CLIENTE (nombre, apellido, dni_cuit, telefono, email, activo, fecha_alta, user_resp) VALUES
('María', 'Gómez', '38987654', '381-5559876', 'maria.gomez@mail.com', 1, DATE_SUB(NOW(), INTERVAL 15 DAY), @id_ven1);
INSERT INTO DOMICILIO (calle, numero, piso_depto, barrio, localidad, provincia, codigo_postal, tipo_persona, id_cliente, activo, fecha_alta) VALUES
('Laprida', '785', '4° A', 'Barrio Norte', 'San Miguel de Tucumán', 'Tucumán', '4000', 'CLIENTE', LAST_INSERT_ID(), 1, NOW());

INSERT INTO CLIENTE (nombre, apellido, dni_cuit, telefono, email, activo, fecha_alta, user_resp) VALUES
('Carlos', 'Ledesma', '20-40111222-8', '381-4442211', 'carlos.ledesma@mail.com', 1, DATE_SUB(NOW(), INTERVAL 7 DAY), @id_enc);
INSERT INTO DOMICILIO (calle, numero, piso_depto, barrio, localidad, provincia, codigo_postal, tipo_persona, id_cliente, activo, fecha_alta) VALUES
('Av. Sarmiento', '310', NULL, 'Barrio Norte', 'San Miguel de Tucumán', 'Tucumán', '4000', 'CLIENTE', LAST_INSERT_ID(), 1, NOW());

-- ============================================================================
-- 7. PROVEEDORES (CUIT VÁLIDO + DOMICILIO), 40 PRODUCTOS Y COMPRAS FORMALES
-- ============================================================================

INSERT INTO PROVEEDOR (razon_social, cuit, telefono, activo, fecha_alta, user_resp) VALUES
('Distribuidora Sport Norte SA', '30-71234567-1', '381-4221100', 1, DATE_SUB(NOW(), INTERVAL 20 DAY), @id_admin);
SET @prov_zap = LAST_INSERT_ID();
INSERT INTO DOMICILIO (calle, numero, piso_depto, barrio, localidad, provincia, codigo_postal, tipo_persona, id_proveedor, activo, fecha_alta) VALUES
('Av. Colón', '845', NULL, 'Ciudadela', 'San Miguel de Tucumán', 'Tucumán', '4000', 'PROVEEDOR', @prov_zap, 1, NOW());

INSERT INTO PROVEEDOR (razon_social, cuit, telefono, activo, fecha_alta, user_resp) VALUES
('Rodados del Norte Mayorista SRL', '30-71888999-1', '381-4287766', 1, DATE_SUB(NOW(), INTERVAL 18 DAY), @id_admin);
SET @prov_bic = LAST_INSERT_ID();
INSERT INTO DOMICILIO (calle, numero, piso_depto, barrio, localidad, provincia, codigo_postal, tipo_persona, id_proveedor, activo, fecha_alta) VALUES
('Av. Roca', '1620', NULL, 'Barrio Sur', 'San Miguel de Tucumán', 'Tucumán', '4000', 'PROVEEDOR', @prov_bic, 1, NOW());

INSERT INTO PROVEEDOR (razon_social, cuit, telefono, activo, fecha_alta, user_resp) VALUES
('Importadora Árabe Tucumán SA', '30-70987654-2', '381-4339988', 1, DATE_SUB(NOW(), INTERVAL 12 DAY), @id_admin);
SET @prov_per = LAST_INSERT_ID();
INSERT INTO DOMICILIO (calle, numero, piso_depto, barrio, localidad, provincia, codigo_postal, tipo_persona, id_proveedor, activo, fecha_alta) VALUES
('Mendoza', '512', 'Local 3', 'Centro', 'San Miguel de Tucumán', 'Tucumán', '4000', 'PROVEEDOR', @prov_per, 1, NOW());

INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual, activo, fecha_alta, user_resp)
VALUES ('NIKE-DNK-41-BLK', 'Dunk Low Retro', 'Nike', '41', 'Negro/Blanco', 0, 135000.00, 1, DATE_SUB(NOW(), INTERVAL 10 DAY), @id_admin);
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual, activo, fecha_alta, user_resp)
VALUES ('NIKE-AM90-42-GRY', 'Air Max 90 Essential', 'Nike', '42', 'Gris', 0, 148000.00, 1, DATE_SUB(NOW(), INTERVAL 10 DAY), @id_admin);
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual, activo, fecha_alta, user_resp)
VALUES ('NIKE-VAP-43-BLK', 'Air VaporMax Plus', 'Nike', '43', 'Negro', 0, 165000.00, 1, DATE_SUB(NOW(), INTERVAL 10 DAY), @id_admin);
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual, activo, fecha_alta, user_resp)
VALUES ('ADID-SAMB-39-WHT', 'Samba OG', 'Adidas', '39', 'Blanco', 0, 128000.00, 1, DATE_SUB(NOW(), INTERVAL 10 DAY), @id_admin);
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual, activo, fecha_alta, user_resp)
VALUES ('ADID-GAZ-40-BLU', 'Gazelle Indoor', 'Adidas', '40', 'Azul', 0, 122000.00, 1, DATE_SUB(NOW(), INTERVAL 10 DAY), @id_admin);
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual, activo, fecha_alta, user_resp)
VALUES ('ADID-FOR-42-WHT', 'Forum Low', 'Adidas', '42', 'Blanco/Verde', 0, 115000.00, 1, DATE_SUB(NOW(), INTERVAL 10 DAY), @id_admin);
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual, activo, fecha_alta, user_resp)
VALUES ('PUMA-RSX-41-WHT', 'RS-X Efekt', 'Puma', '41', 'Blanco/Gris', 0, 110000.00, 1, DATE_SUB(NOW(), INTERVAL 10 DAY), @id_admin);
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual, activo, fecha_alta, user_resp)
VALUES ('NB-550-40-WHT', '550 Vintage', 'New Balance', '40', 'Blanco/Beige', 0, 132000.00, 1, DATE_SUB(NOW(), INTERVAL 10 DAY), @id_admin);
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual, activo, fecha_alta, user_resp)
VALUES ('NB-9060-42-GRY', '9060 Rain Cloud', 'New Balance', '42', 'Gris', 0, 158000.00, 1, DATE_SUB(NOW(), INTERVAL 10 DAY), @id_admin);
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual, activo, fecha_alta, user_resp)
VALUES ('VANS-KNU-38-BLK', 'Knu Skool', 'Vans', '38', 'Negro', 0, 98000.00, 1, DATE_SUB(NOW(), INTERVAL 10 DAY), @id_admin);
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual, activo, fecha_alta, user_resp)
VALUES (NULL, 'Air Jordan 1 Low (Surtido)', 'Nike', NULL, 'Rojo/Negro', 0, 145000.00, 1, DATE_SUB(NOW(), INTERVAL 10 DAY), @id_admin);
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual, activo, fecha_alta, user_resp)
VALUES (NULL, 'Campus 00s (Surtido)', 'Adidas', NULL, 'Negro', 0, 118000.00, 1, DATE_SUB(NOW(), INTERVAL 10 DAY), @id_admin);
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual, activo, fecha_alta, user_resp)
VALUES (NULL, 'Old Skool Clásica', 'Vans', NULL, 'Negro/Blanco', 0, 85000.00, 1, DATE_SUB(NOW(), INTERVAL 10 DAY), @id_admin);
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual, activo, fecha_alta, user_resp)
VALUES (NULL, 'Chuck Taylor All Star', 'Converse', NULL, 'Blanco', 0, 78000.00, 1, DATE_SUB(NOW(), INTERVAL 10 DAY), @id_admin);
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual, activo, fecha_alta, user_resp)
VALUES (NULL, 'Club C 85', 'Reebok', NULL, 'Crema', 0, 94000.00, 1, DATE_SUB(NOW(), INTERVAL 10 DAY), @id_admin);
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual, activo, fecha_alta, user_resp)
VALUES (NULL, 'Gel-1130 Running', 'Asics', NULL, 'Plata/Negro', 0, 125000.00, 1, DATE_SUB(NOW(), INTERVAL 10 DAY), @id_admin);
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual, activo, fecha_alta, user_resp)
VALUES ('BICI-R29-VEN-BLK', 'MTB Primal R29 21v', 'Venzo', 'R29', 'Negro/Rojo', 0, 520000.00, 1, DATE_SUB(NOW(), INTERVAL 10 DAY), @id_admin);
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual, activo, fecha_alta, user_resp)
VALUES ('BICI-R29-VEN-BLU', 'MTB Loki R29 Freno Disco', 'Venzo', 'R29', 'Azul', 0, 560000.00, 1, DATE_SUB(NOW(), INTERVAL 10 DAY), @id_admin);
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual, activo, fecha_alta, user_resp)
VALUES ('BICI-R29-SLP-GRY', 'MTB 5 Pro R29', 'SLP', 'R29', 'Gris/Naranja', 0, 440000.00, 1, DATE_SUB(NOW(), INTERVAL 10 DAY), @id_admin);
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual, activo, fecha_alta, user_resp)
VALUES ('BICI-R29-RAL-BLK', 'MTB Mojave 2.0 R29', 'Raleigh', 'R29', 'Negro', 0, 595000.00, 1, DATE_SUB(NOW(), INTERVAL 10 DAY), @id_admin);
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual, activo, fecha_alta, user_resp)
VALUES ('BICI-R275-TOP-GRN', 'MTB Thor R27.5', 'Topmega', 'R27.5', 'Verde Militar', 0, 410000.00, 1, DATE_SUB(NOW(), INTERVAL 10 DAY), @id_admin);
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual, activo, fecha_alta, user_resp)
VALUES ('BICI-R26-OLM-RED', 'MTB Explorer R26', 'Olmo', 'R26', 'Rojo', 0, 365000.00, 1, DATE_SUB(NOW(), INTERVAL 10 DAY), @id_admin);
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual, activo, fecha_alta, user_resp)
VALUES ('BICI-R26-PAS-WHT', 'Paseo Vintage R26 con Canasto', 'Philco', 'R26', 'Blanco', 0, 320000.00, 1, DATE_SUB(NOW(), INTERVAL 10 DAY), @id_admin);
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual, activo, fecha_alta, user_resp)
VALUES (NULL, 'MTB Flash R24 18v', 'Olmo', 'R24', 'Celeste', 0, 295000.00, 1, DATE_SUB(NOW(), INTERVAL 10 DAY), @id_admin);
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual, activo, fecha_alta, user_resp)
VALUES (NULL, 'BMX Freestyle R20', 'Venzo', 'R20', 'Negro Mate', 0, 270000.00, 1, DATE_SUB(NOW(), INTERVAL 10 DAY), @id_admin);
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual, activo, fecha_alta, user_resp)
VALUES (NULL, 'Infantil Cross R20', 'Topmega', 'R20', 'Amarillo', 0, 235000.00, 1, DATE_SUB(NOW(), INTERVAL 10 DAY), @id_admin);
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual, activo, fecha_alta, user_resp)
VALUES (NULL, 'Infantil R16 con Rueditas', 'Stark', 'R16', 'Rosa', 0, 185000.00, 1, DATE_SUB(NOW(), INTERVAL 10 DAY), @id_admin);
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual, activo, fecha_alta, user_resp)
VALUES (NULL, 'Plegable Urbana R20 6v', 'Tern', 'R20', 'Gris Oscuro', 0, 480000.00, 1, DATE_SUB(NOW(), INTERVAL 10 DAY), @id_admin);
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual, activo, fecha_alta, user_resp)
VALUES ('PERF-LAT-KHM', 'Khamrah EDP 100ml', 'Lattafa', NULL, NULL, 0, 68000.00, 1, DATE_SUB(NOW(), INTERVAL 10 DAY), @id_admin);
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual, activo, fecha_alta, user_resp)
VALUES ('PERF-LAT-ASAD', 'Asad EDP 100ml', 'Lattafa', NULL, NULL, 0, 54000.00, 1, DATE_SUB(NOW(), INTERVAL 10 DAY), @id_admin);
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual, activo, fecha_alta, user_resp)
VALUES ('PERF-LAT-YARA', 'Yara Rosa EDP 100ml', 'Lattafa', NULL, NULL, 0, 56000.00, 1, DATE_SUB(NOW(), INTERVAL 10 DAY), @id_admin);
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual, activo, fecha_alta, user_resp)
VALUES ('PERF-LAT-BADE', 'Bade''e Al Oud (Oud for Glory) 100ml', 'Lattafa', NULL, NULL, 0, 62000.00, 1, DATE_SUB(NOW(), INTERVAL 10 DAY), @id_admin);
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual, activo, fecha_alta, user_resp)
VALUES ('PERF-ARM-CDNI', 'Club de Nuit Intense Man EDT 105ml', 'Armaf', NULL, NULL, 0, 72000.00, 1, DATE_SUB(NOW(), INTERVAL 10 DAY), @id_admin);
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual, activo, fecha_alta, user_resp)
VALUES ('PERF-AFN-9PM', '9PM EDP 100ml', 'Afnan', NULL, NULL, 0, 64000.00, 1, DATE_SUB(NOW(), INTERVAL 10 DAY), @id_admin);
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual, activo, fecha_alta, user_resp)
VALUES (NULL, 'Amber Oud Gold Edition 120ml', 'Al Haramain', NULL, NULL, 0, 95000.00, 1, DATE_SUB(NOW(), INTERVAL 10 DAY), @id_admin);
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual, activo, fecha_alta, user_resp)
VALUES (NULL, 'Hawas for Him EDP 100ml', 'Rasasi', NULL, NULL, 0, 82000.00, 1, DATE_SUB(NOW(), INTERVAL 10 DAY), @id_admin);
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual, activo, fecha_alta, user_resp)
VALUES (NULL, 'Fakhar Black EDP 100ml', 'Lattafa', NULL, NULL, 0, 52000.00, 1, DATE_SUB(NOW(), INTERVAL 10 DAY), @id_admin);
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual, activo, fecha_alta, user_resp)
VALUES (NULL, 'Khamrah Qahwa EDP 100ml', 'Lattafa', NULL, NULL, 0, 74000.00, 1, DATE_SUB(NOW(), INTERVAL 10 DAY), @id_admin);
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual, activo, fecha_alta, user_resp)
VALUES (NULL, 'Kismet Angel EDP 100ml', 'Maison Alhambra', NULL, NULL, 0, 48000.00, 1, DATE_SUB(NOW(), INTERVAL 10 DAY), @id_admin);
INSERT INTO PRODUCTO (sku, nombre, marca, talle, color, stock, precio_actual, activo, fecha_alta, user_resp)
VALUES (NULL, 'Supremacy Not Only Intense 100ml', 'Afnan', NULL, NULL, 0, 79000.00, 1, DATE_SUB(NOW(), INTERVAL 10 DAY), @id_admin);

INSERT INTO PRODUCTO_H (id_producto, precio_historico, fecha_desde, fecha_hasta)
SELECT p.id_producto, p.precio_actual, p.fecha_alta, NULL FROM PRODUCTO p;


INSERT INTO COMPRA (fecha, numero_remito, total, id_usuario, user_resp, id_proveedor)
VALUES (DATE_SUB(NOW(), INTERVAL 7 DAY), 'R-ZAP-0001-0001', 0.00, @id_admin, @id_admin, @prov_zap);
SET @id_c = LAST_INSERT_ID();
INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
SELECT @id_c, id_producto, 6, 82000.00, 492000.00 FROM PRODUCTO WHERE nombre = 'Dunk Low Retro' AND marca = 'Nike' AND IFNULL(talle,'') = '41' LIMIT 1;
INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
SELECT @id_c, id_producto, 4, 90000.00, 360000.00 FROM PRODUCTO WHERE nombre = 'Air Max 90 Essential' AND marca = 'Nike' AND IFNULL(talle,'') = '42' LIMIT 1;
INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
SELECT @id_c, id_producto, 3, 102000.00, 306000.00 FROM PRODUCTO WHERE nombre = 'Air VaporMax Plus' AND marca = 'Nike' AND IFNULL(talle,'') = '43' LIMIT 1;
INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
SELECT @id_c, id_producto, 5, 78000.00, 390000.00 FROM PRODUCTO WHERE nombre = 'Samba OG' AND marca = 'Adidas' AND IFNULL(talle,'') = '39' LIMIT 1;
INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
SELECT @id_c, id_producto, 4, 74000.00, 296000.00 FROM PRODUCTO WHERE nombre = 'Gazelle Indoor' AND marca = 'Adidas' AND IFNULL(talle,'') = '40' LIMIT 1;
INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
SELECT @id_c, id_producto, 5, 69000.00, 345000.00 FROM PRODUCTO WHERE nombre = 'Forum Low' AND marca = 'Adidas' AND IFNULL(talle,'') = '42' LIMIT 1;
INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
SELECT @id_c, id_producto, 6, 66000.00, 396000.00 FROM PRODUCTO WHERE nombre = 'RS-X Efekt' AND marca = 'Puma' AND IFNULL(talle,'') = '41' LIMIT 1;
INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
SELECT @id_c, id_producto, 3, 80000.00, 240000.00 FROM PRODUCTO WHERE nombre = '550 Vintage' AND marca = 'New Balance' AND IFNULL(talle,'') = '40' LIMIT 1;
INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
SELECT @id_c, id_producto, 2, 96000.00, 192000.00 FROM PRODUCTO WHERE nombre = '9060 Rain Cloud' AND marca = 'New Balance' AND IFNULL(talle,'') = '42' LIMIT 1;
INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
SELECT @id_c, id_producto, 7, 58000.00, 406000.00 FROM PRODUCTO WHERE nombre = 'Knu Skool' AND marca = 'Vans' AND IFNULL(talle,'') = '38' LIMIT 1;
INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
SELECT @id_c, id_producto, 5, 88000.00, 440000.00 FROM PRODUCTO WHERE nombre = 'Air Jordan 1 Low (Surtido)' AND marca = 'Nike' AND IFNULL(talle,'') = '' LIMIT 1;
INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
SELECT @id_c, id_producto, 4, 71000.00, 284000.00 FROM PRODUCTO WHERE nombre = 'Campus 00s (Surtido)' AND marca = 'Adidas' AND IFNULL(talle,'') = '' LIMIT 1;
INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
SELECT @id_c, id_producto, 8, 50000.00, 400000.00 FROM PRODUCTO WHERE nombre = 'Old Skool Clásica' AND marca = 'Vans' AND IFNULL(talle,'') = '' LIMIT 1;
INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
SELECT @id_c, id_producto, 6, 46000.00, 276000.00 FROM PRODUCTO WHERE nombre = 'Chuck Taylor All Star' AND marca = 'Converse' AND IFNULL(talle,'') = '' LIMIT 1;
UPDATE COMPRA SET total = (SELECT IFNULL(SUM(subtotal), 0) FROM DETALLE_COMPRA WHERE id_compra = @id_c) WHERE id_compra = @id_c;

INSERT INTO COMPRA (fecha, numero_remito, total, id_usuario, user_resp, id_proveedor)
VALUES (DATE_SUB(NOW(), INTERVAL 5 DAY), 'R-BIC-0001-0001', 0.00, @id_admin, @id_admin, @prov_bic);
SET @id_c = LAST_INSERT_ID();
INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
SELECT @id_c, id_producto, 3, 330000.00, 990000.00 FROM PRODUCTO WHERE nombre = 'MTB Primal R29 21v' AND marca = 'Venzo' AND IFNULL(talle,'') = 'R29' LIMIT 1;
INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
SELECT @id_c, id_producto, 2, 355000.00, 710000.00 FROM PRODUCTO WHERE nombre = 'MTB Loki R29 Freno Disco' AND marca = 'Venzo' AND IFNULL(talle,'') = 'R29' LIMIT 1;
INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
SELECT @id_c, id_producto, 4, 275000.00, 1100000.00 FROM PRODUCTO WHERE nombre = 'MTB 5 Pro R29' AND marca = 'SLP' AND IFNULL(talle,'') = 'R29' LIMIT 1;
INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
SELECT @id_c, id_producto, 2, 380000.00, 760000.00 FROM PRODUCTO WHERE nombre = 'MTB Mojave 2.0 R29' AND marca = 'Raleigh' AND IFNULL(talle,'') = 'R29' LIMIT 1;
INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
SELECT @id_c, id_producto, 3, 255000.00, 765000.00 FROM PRODUCTO WHERE nombre = 'MTB Thor R27.5' AND marca = 'Topmega' AND IFNULL(talle,'') = 'R27.5' LIMIT 1;
INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
SELECT @id_c, id_producto, 3, 228000.00, 684000.00 FROM PRODUCTO WHERE nombre = 'MTB Explorer R26' AND marca = 'Olmo' AND IFNULL(talle,'') = 'R26' LIMIT 1;
INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
SELECT @id_c, id_producto, 2, 198000.00, 396000.00 FROM PRODUCTO WHERE nombre = 'Paseo Vintage R26 con Canasto' AND marca = 'Philco' AND IFNULL(talle,'') = 'R26' LIMIT 1;
INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
SELECT @id_c, id_producto, 3, 182000.00, 546000.00 FROM PRODUCTO WHERE nombre = 'MTB Flash R24 18v' AND marca = 'Olmo' AND IFNULL(talle,'') = 'R24' LIMIT 1;
INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
SELECT @id_c, id_producto, 4, 165000.00, 660000.00 FROM PRODUCTO WHERE nombre = 'BMX Freestyle R20' AND marca = 'Venzo' AND IFNULL(talle,'') = 'R20' LIMIT 1;
INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
SELECT @id_c, id_producto, 5, 145000.00, 725000.00 FROM PRODUCTO WHERE nombre = 'Infantil Cross R20' AND marca = 'Topmega' AND IFNULL(talle,'') = 'R20' LIMIT 1;
INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
SELECT @id_c, id_producto, 4, 112000.00, 448000.00 FROM PRODUCTO WHERE nombre = 'Infantil R16 con Rueditas' AND marca = 'Stark' AND IFNULL(talle,'') = 'R16' LIMIT 1;
UPDATE COMPRA SET total = (SELECT IFNULL(SUM(subtotal), 0) FROM DETALLE_COMPRA WHERE id_compra = @id_c) WHERE id_compra = @id_c;

INSERT INTO COMPRA (fecha, numero_remito, total, id_usuario, user_resp, id_proveedor)
VALUES (DATE_SUB(NOW(), INTERVAL 3 DAY), 'R-PER-0001-0001', 0.00, @id_admin, @id_admin, @prov_per);
SET @id_c = LAST_INSERT_ID();
INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
SELECT @id_c, id_producto, 10, 39000.00, 390000.00 FROM PRODUCTO WHERE nombre = 'Khamrah EDP 100ml' AND marca = 'Lattafa' AND IFNULL(talle,'') = '' LIMIT 1;
INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
SELECT @id_c, id_producto, 12, 31000.00, 372000.00 FROM PRODUCTO WHERE nombre = 'Asad EDP 100ml' AND marca = 'Lattafa' AND IFNULL(talle,'') = '' LIMIT 1;
INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
SELECT @id_c, id_producto, 9, 32000.00, 288000.00 FROM PRODUCTO WHERE nombre = 'Yara Rosa EDP 100ml' AND marca = 'Lattafa' AND IFNULL(talle,'') = '' LIMIT 1;
INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
SELECT @id_c, id_producto, 7, 36000.00, 252000.00 FROM PRODUCTO WHERE nombre = 'Bade''e Al Oud (Oud for Glory) 100ml' AND marca = 'Lattafa' AND IFNULL(talle,'') = '' LIMIT 1;
INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
SELECT @id_c, id_producto, 8, 43000.00, 344000.00 FROM PRODUCTO WHERE nombre = 'Club de Nuit Intense Man EDT 105ml' AND marca = 'Armaf' AND IFNULL(talle,'') = '' LIMIT 1;
INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
SELECT @id_c, id_producto, 6, 37000.00, 222000.00 FROM PRODUCTO WHERE nombre = '9PM EDP 100ml' AND marca = 'Afnan' AND IFNULL(talle,'') = '' LIMIT 1;
INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
SELECT @id_c, id_producto, 4, 58000.00, 232000.00 FROM PRODUCTO WHERE nombre = 'Amber Oud Gold Edition 120ml' AND marca = 'Al Haramain' AND IFNULL(talle,'') = '' LIMIT 1;
INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
SELECT @id_c, id_producto, 5, 49000.00, 245000.00 FROM PRODUCTO WHERE nombre = 'Hawas for Him EDP 100ml' AND marca = 'Rasasi' AND IFNULL(talle,'') = '' LIMIT 1;
INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
SELECT @id_c, id_producto, 10, 29500.00, 295000.00 FROM PRODUCTO WHERE nombre = 'Fakhar Black EDP 100ml' AND marca = 'Lattafa' AND IFNULL(talle,'') = '' LIMIT 1;
INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
SELECT @id_c, id_producto, 6, 43500.00, 261000.00 FROM PRODUCTO WHERE nombre = 'Khamrah Qahwa EDP 100ml' AND marca = 'Lattafa' AND IFNULL(talle,'') = '' LIMIT 1;
INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
SELECT @id_c, id_producto, 8, 27000.00, 216000.00 FROM PRODUCTO WHERE nombre = 'Kismet Angel EDP 100ml' AND marca = 'Maison Alhambra' AND IFNULL(talle,'') = '' LIMIT 1;
INSERT INTO DETALLE_COMPRA (id_compra, id_producto, cantidad, costo_unitario, subtotal)
SELECT @id_c, id_producto, 5, 47000.00, 235000.00 FROM PRODUCTO WHERE nombre = 'Supremacy Not Only Intense 100ml' AND marca = 'Afnan' AND IFNULL(talle,'') = '' LIMIT 1;
UPDATE COMPRA SET total = (SELECT IFNULL(SUM(subtotal), 0) FROM DETALLE_COMPRA WHERE id_compra = @id_c) WHERE id_compra = @id_c;

UPDATE PRODUCTO p
SET p.stock = (SELECT IFNULL(SUM(dc.cantidad), 0) FROM DETALLE_COMPRA dc WHERE dc.id_producto = p.id_producto);

