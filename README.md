# Flow Zapas – Sistema Gestor de Stock, Facturación y Pedidos (v11)

**Tecnologías:** C# · .NET 8 · Windows Forms (High-DPI PerMonitorV2) · Clean Architecture · MySQL 8.0+ (MySQL Workbench)  
**Cátedra:** Metodología de Sistemas II (UTN – Facultad Regional Tucumán) · Grupo N.º 6

---

## 1. Base de Datos en MySQL Workbench

- **Instalación completa desde cero (recomendada):** ejecutá `Database/flow_zapas_db_COMPLETA.sql`. Crea las 17 tablas (incluyendo `DOMICILIO`, `fecha_alta`, `activo` y `user_resp`), los 3 roles (`DUENO`, `ENCARGADO`, `VENDEDOR`), cuentas de prueba, 40 productos, 3 proveedores con CUIT válido módulo 11 y 3 compras formales.
- **Si ya tenías la base de v8/v10 y no querés borrar tus datos:** ejecutá `Database/actualizar_bd_existente_v6.sql`.

---

## 2. Conexión a MySQL

- Configurada en `src/FlowZapas.WinForms/appsettings.json` (`localhost:3306`, `flow_zapas_db`, usuario `root`, clave `1234`).

---

## 3. Cuentas de Prueba y Registro

- **Dueño / Administrador:** `admin` / `Admin123!` (acceso total).
- **Encargado:** `encargado` / `Encargado123!` (ventas, pedidos, devoluciones completas, bajas lógicas, catálogo/precios, proveedores y compras).
- **Vendedores:** `vendedor` / `Vendedor123!` o `sofia` / `Sofia123!` (VENTA Rápida, Pedidos y Ventas, Clientes y consulta de catálogo).
- **Registro de nuevos empleados:** desde el botón **"Registrarse"** en el Login se crean cuentas nuevas con rol `VENDEDOR` (con validación de DNI/CUIT, teléfono y domicilio).
