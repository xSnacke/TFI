# Flow Zapas — Sistema Gestor de Stock, Facturación y Pedidos

Aplicación de escritorio desarrollada en **C# (.NET 8 – Windows Forms)** con **MySQL 8.0+**, diseñada bajo **Clean Architecture** para la gestión interna de comercios polirrubro (zapatillas, bicicletas, perfumes y accesorios), con auditoría completa de usuarios (`user_resp`), fechas de alta, domicilios unificados y bajas lógicas.

- **Cátedra:** Metodología de Sistemas II (UTN – Facultad Regional Tucumán)
- **Grupo N.º 6:** Paliza Lautaro, Monteros Ignacio y Peralta Máximo

## Tabla de Contenidos

1. [Requisitos previos](#1-requisitos-previos)
2. [Configuración de la Base de Datos (MySQL)](#2-configuración-de-la-base-de-datos-mysql)
3. [Cómo ejecutar el programa](#3-cómo-ejecutar-el-programa)
4. [Cuentas, Registro y Roles de Acceso (RBAC)](#4-cuentas-registro-y-roles-de-acceso-rbac)
5. [Guía Rápida de Uso](#5-guía-rápida-de-uso)
6. [Estructura de la Solución (Clean Architecture)](#6-estructura-de-la-solución-clean-architecture)
7. [Solución de problemas frecuentes](#7-solución-de-problemas-frecuentes)

## 1. Requisitos previos

Para compilar y ejecutar el sistema necesitás tener instalado en tu PC:

1. **Visual Studio 2022** con la carga de trabajo *Desarrollo de escritorio de .NET* (SDK .NET 8.0).
2. **MySQL Server 8.0+** (corriendo como servicio de Windows).
3. **MySQL Workbench** (o cualquier cliente MySQL para importar el script `.sql`).

## 2. Configuración de la Base de Datos (MySQL)

Dentro de la carpeta `Database/` vas a encontrar los scripts listos para ejecutar en MySQL Workbench:

### Opción A — Instalación completa con datos de prueba *(Recomendada para empezar)*

1. Abrí **MySQL Workbench** y conectate a tu servidor local.
2. Abrí el archivo `Database/flow_zapas_db_COMPLETA.sql` (o `flow_zapas_db_COMPLETA_v5.sql`).
3. Ejecutalo completo (`Ctrl + Shift + Enter` o ícono del rayo).

**¿Qué carga este script automáticamente?**

- Crea la base `flow_zapas_db` con las **17 tablas del DER v3** (incluyendo la tabla unificada `DOMICILIO`, auditoría `user_resp`, `fecha_alta` y bajas lógicas `activo`).
- Carga los **3 roles** (`DUENO`, `ENCARGADO` y `VENDEDOR`), los **13 permisos RBAC** y los medios de pago con tasas/cuotas configurables.
- Crea el cliente genérico **Consumidor Final** (`DNI: 00000000`) + 3 clientes de ejemplo con domicilios y DNI/CUIT válidos.
- Crea cuentas de prueba con contraseña para los 3 roles: **Dueño** (`admin`), **Encargado** (`encargado`) y **Vendedores** (`vendedor` y `sofia`), todos con sus domicilios cargados.
- Carga 3 proveedores (con CUIT válido módulo 11 y domicilio), **40 productos de ejemplo** (zapatillas con y sin talle, bicicletas y perfumes árabes), su historial inicial de precios y 3 compras formales con costos reales para probar al instante el cálculo de rentabilidad (CPP).

### Opción B — Instalación limpia *(solo estructura, sin productos de prueba)*

- Ejecutá `Database/flow_zapas_db.sql` en MySQL Workbench.

### Opción C — Actualizar una base de datos existente *(sin perder tus datos)*

- Si ya tenías cargada una versión anterior (v8–v10), ejecutá `Database/actualizar_bd_existente_v6.sql` para incorporar la tabla `DOMICILIO`, las columnas `fecha_alta`, `activo` y `user_resp`, y el rol `ENCARGADO` sin perder tus registros.

## 3. Cómo ejecutar el programa

1. Cloná el repositorio (o descomprimí el proyecto) y abrí `FlowZapas.sln` en **Visual Studio 2022**.
2. Verificá los datos de conexión a MySQL en `src/FlowZapas.WinForms/appsettings.json` (viene preconfigurado para servidor local con usuario `root` y contraseña `1234`). Si tu MySQL usa otra contraseña o puerto, editalo directamente ahí:

```json
{
  "Database": {
    "Server": "localhost",
    "Port": 3306,
    "Database": "flow_zapas_db",
    "User": "root",
    "Password": "1234"
  }
}
```

3. En el **Explorador de soluciones**, verificá que `FlowZapas.WinForms` figure como proyecto de inicio (en negrita). Si no lo está, hacé clic derecho sobre él → **Establecer como proyecto de inicio**.
4. Presioná **F5** (Visual Studio descargará automáticamente el paquete NuGet `MySqlConnector` la primera vez).

## 4. Cuentas, Registro y Roles de Acceso (RBAC)

Todos los empleados ingresan mediante **usuario y contraseña** (almacenada cifrada mediante `PBKDF2-HMAC-SHA256` con sal). Cada operación realizada queda auditada automáticamente bajo el `id_usuario` y `user_resp` de la sesión activa.

### A. Dueño / Administrador *(Rol `DUENO`)*

- **Usuario:** `admin`
- **Contraseña:** `Admin123!`
- **Módulos habilitados:** Acceso total al sistema — *Dashboard*, *VENTA Rápida*, *Pedidos y Ventas*, *Catálogo de Productos* (alta, edición, precios y bajas lógicas), *Clientes*, *Proveedores*, *Compras a Proveedores*, *Reportes Rentabilidad (CPP)*, *Toma de Decisiones*, *Configuración* y *Empleados y Usuarios* (altas, cambios de rol, restablecimiento de claves y bajas lógicas).

### B. Encargado *(Rol `ENCARGADO`)*

- **Usuario:** `encargado`
- **Contraseña:** `Encargado123!`
- **Módulos habilitados:** Supervisión operativa y abastecimiento — *Dashboard*, *VENTA Rápida*, *Pedidos y Ventas*, *Catálogo de Productos* (altas, edición, precios y bajas lógicas), *Clientes*, *Proveedores* y *Compras a Proveedores*. Además, está autorizado a realizar **anulaciones completas de pedidos pagados con devolución** y depurar pedidos cancelados impagos del historial.

### C. Empleado / Vendedor *(Rol `VENDEDOR`)*

- **Usuarios de prueba:** `vendedor` (`Vendedor123!`) o `sofia` (`Sofia123!`).
- **Módulos habilitados:** *Dashboard*, *VENTA Rápida*, *Pedidos y Ventas*, *Catálogo de Productos* (solo consulta de activos) y *Clientes* (alta, edición y baja lógica con domicilio).
- **Registro de nuevos empleados:** En la pantalla de Login, cualquier empleado nuevo puede hacer clic en **"Registrarse"** para crear su propia cuenta con rol `VENDEDOR` (completando nombre, DNI/CUIT, teléfono, email, domicilio, usuario y contraseña). Los empleados dados de baja lógica (`activo = 0`) quedan bloqueados para iniciar sesión conservando todo su historial.

## 5. Guía Rápida de Uso

### 1. Catálogo de Productos y Bajas Lógicas

- Permite cargar zapatillas (con talle y color) o cualquier otro rubro como perfumes o bicicletas dejando `SKU`, `Talle` y `Color` vacíos (son opcionales).
- **Actualización de precios:** Al editar el precio de un producto y presionar *Guardar Producto*, el sistema cierra automáticamente la vigencia anterior y guarda el nuevo precio en `PRODUCTO_H` (podés auditarlo desde *Ver Historial de Precios*).
- **Baja lógica:** En lugar de eliminar registros físicos, los productos dados de baja pasan a `activo = 0` (ocultándose en ventas y compras, pero conservando todo su historial). Se pueden consultar y reactivar tildando **Mostrar inactivos**.

### 2. Ingreso de Stock (Compras a Proveedores)

- Para mantener la trazabilidad de costos y calcular el **CPP (Costo Promedio Ponderado)**, el stock ingresa desde **Compras a Proveedores → + Nueva Compra** (habilitado para *Dueño* y *Encargado*).
- Usá el botón **Buscar en Catálogo...** para elegir productos activos por nombre, marca o SKU, cargá la cantidad y el costo unitario, y registrá la compra. Incluye filtro por rango de fechas (*Desde / Hasta*).
- **Stock negativo:** Si vendés un producto antes de cargar su compra, el sistema permite stock negativo para no frenar la caja y regulariza el saldo automáticamente cuando ingreses la compra.

### 3. VENTA Rápida (Mostrador)

1. Tu usuario logueado queda asignado automáticamente como responsable de la venta.
2. Dejá tildado **Consumidor Final** (o destildalo para buscar/asignar un cliente registrado).
3. Buscá los productos activos con el buscador de catálogo y agregalos a la venta.
4. Elegí el **Medio de Pago** (simple en un clic o combinando varios medios). Si el medio tiene recargo (interés de tarjeta/cuotas) o descuento (ej. efectivo), el sistema calcula automáticamente el **Total Final**.
5. Confirmá la venta: se descuenta el stock de forma atómica (`FOR UPDATE`), se registra el cobro y podés generar/abrir el **Comprobante PDF** al instante.

### 4. Pedidos y Ventas y Anulación Completa (Devoluciones)

- Permite gestionar pedidos por etapas: `BORRADOR` (no descuenta stock) → `CONFIRMADO` (descuenta stock) → `PAGADO` (cobro total simple o combinado) → emisión de **Comprobante PDF** único.
- Incluye filtro por rango de fechas (*Desde / Hasta*), estado, cliente y vendedor.
- **Devolución de productos:** Ante la devolución de una venta ya pagada (`PAGADO`), *Dueño* o *Encargado* pueden ejecutar la **anulación completa**, restituyendo el stock de todos los ítems y registrando el movimiento `DEVOLUCION` en `DETALLE_PAGO`. Los pedidos `CANCELADO` sin devolución pueden depurarse con **Borrar Cancelado**.

### 5. Configuración *(Solo Dueño)*

- **Medios de Pago, Intereses y Cuotas:** Agregá o editá medios de pago definiendo su `Recargo %` (positivo para intereses de crédito/débito, negativo para descuentos, `0%` sin recargo).
- **Datos del Local (PDF):** Personalizá el nombre del comercio, dirección, teléfono/Instagram y pie de página que aparecen en los comprobantes PDF.
- **Umbral de Stock Bajo:** Definí a partir de cuántas unidades el sistema dispara alertas en el *Dashboard* y en *Toma de Decisiones*.

### 6. Reportes Rentabilidad (CPP) y Toma de Decisiones *(Solo Dueño)*

- **Reportes Rentabilidad:** Buscador en vivo por nombre/marca/SKU/proveedor, cálculo de CPP y ganancia bruta, ordenamiento ascendente/descendente haciendo clic en cualquier encabezado de columna y exportación a **CSV**.
- **Toma de Decisiones:** Panel gerencial con filtro por fechas y exportación a **CSV** que incluye:
  1. **Ranking de Vendedores:** Ventas, unidades, facturación, ticket promedio y participación.
  2. **Cierre de Caja por Medio de Pago:** Cobros, devoluciones y neto real en caja/banco.
  3. **Alertas de Reposición y Capital Inmovilizado:** Semáforo de stock negativo/bajo y productos sin rotación.
  4. **Comparativa de Proveedores por Producto:** Mejor costo histórico e inflación de costos.

## 6. Estructura de la Solución (Clean Architecture)

```text
FlowZapas/
├── Database/                       # Scripts SQL (instalación completa, limpia y migraciones)
├── src/
│   ├── FlowZapas.Domain/           # Entidades, enums, validaciones (CUIT/teléfono), permisos y excepciones
│   ├── FlowZapas.Application/      # Servicios, casos de uso, interfaces y DTOs
│   ├── FlowZapas.Infrastructure/   # Repositorios MySQL, DomicilioHelper, hash PBKDF2, PDF y settings
│   └── FlowZapas.WinForms/         # Interfaz gráfica (Login, Registro, Formularios, temas y CompositionRoot)
└── FlowZapas.sln
```

## 7. Solución de problemas frecuentes

- **"No se puede conectar al servidor MySQL":** Verificá en Servicios de Windows (`services.msc`) que el servicio `MySQL80` (o equivalente) esté en ejecución, y revisá el servidor, usuario y contraseña en `src/FlowZapas.WinForms/appsettings.json` (si ya habías compilado antes, aplicá **Compilar → Recompilar solución** en Visual Studio para copiar el cambio a `bin/`).
- **Error de validación de CUIT o teléfono:** El sistema valida CUIT/CUIL argentino con dígito verificador oficial módulo 11 (prefijos `20`, `23`, `24`, `27`, `30`, `33`, `34`), DNI de 7 u 8 dígitos y teléfonos de 7 a 15 dígitos numéricos.
- **Error de columna o tabla desconocida tras actualizar:** Asegurate de haber ejecutado `Database/actualizar_bd_existente_v6.sql` (o haber reinstalado desde `flow_zapas_db_COMPLETA.sql`) en MySQL Workbench.
- **Cierres inesperados:** Todas las operaciones están protegidas con bloques `try-catch` y transacciones **ACID** en MySQL InnoDB (se revierten automáticamente si algo falla). Cualquier error técnico no controlado queda registrado en el archivo `error_log.txt` en la misma carpeta del ejecutable.
