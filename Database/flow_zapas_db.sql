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
