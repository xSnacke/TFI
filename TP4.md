# TP N.º 4 – Suite de Pruebas y Verificación del Producto

**Proyecto:** Flow Zapas – Sistema Gestor de Stock, Facturación y Pedidos  
**Carrera:** Tecnicatura Universitaria en Programación (TUP)  
**Institución:** UTN – Facultad Regional Tucumán  
**Cátedra:** Metodología de Sistemas II  
**Grupo N.º 6:** Paliza Lautaro, Monteros Ignacio y Peralta Máximo  

---

## 1. Objetivo

El objetivo de este trabajo práctico es diseñar e implementar una suite de pruebas automatizadas para verificar y validar el correcto funcionamiento del sistema **Flow Zapas**, asegurando que las reglas de negocio críticas (cálculo de totales, recargos por medio de pago, validaciones de CUIT/DNI, control de permisos RBAC y ciclo de vida de pedidos) se cumplan ante escenarios normales y casos límite antes de la entrega.

---

## 2. Alcance de las pruebas

Se cubrieron los flujos principales de la capa de dominio y aplicación (`FlowZapas.Domain` y `FlowZapas.Application`):

- **Validaciones de dominio (`ValidadorNegocio`):** validación de CUIT argentino con algoritmo módulo 11, DNI, teléfono y rangos de fechas.
- **Gestión de pedidos y cobros (`PedidoService` y `Pedido`):**
  - Registro de **VENTA Rápida** asignando automáticamente **Consumidor Final** (`00000000`) cuando no se especifica cliente.
  - Cálculo de recargos e intereses (`TIPO_PAGO.recargo_porcentaje`) sobre el monto base cobrado (`RN-07`).
  - Rechazo de cobros parciales o excedentes respecto al total del pedido (`RN-07` / `RN-08`).
  - Rechazo de productos inactivos dados de baja lógica (`RN-01`).
  - Control de acceso RBAC (`RN-14`): bloqueo a un `VENDEDOR` al intentar anular un pedido `PAGADO` (`PEDIDO_CANCELAR_CON_PAGO`) y autorización efectiva para `ENCARGADO` y `DUENO`.
- **Rentabilidad y Costo Promedio Ponderado (`ReporteRentabilidadService`):** cálculo dinámico de CPP y margen bruto ante compras a distinto costo unitario (`RF-11`).

---

## 3. Herramientas utilizadas

- **Visual Studio 2022:** entorno de desarrollo integrado (IDE).
- **.NET 8:** plataforma de ejecución del proyecto.
- **xUnit:** framework de pruebas automatizadas (`[Fact]` y `[Theory]`).
- **Moq:** biblioteca de *mocking* y *stubs* para aislar repositorios (`IPedidoRepository`, `IClienteRepository`, `IProductoRepository`, `IUsuarioRepository`, `IReporteRepository`) sin depender de una base de datos física durante las pruebas unitarias.

---

## 4. Tipos de pruebas implementadas

### Pruebas unitarias (8 pruebas)

Se implementaron 8 pruebas unitarias sobre `ValidadorNegocio`, `PedidoService` y `ReporteRentabilidadService`:

1. `ValidarYFormatearCuit_CuitValido_RetornaFormatoEstandar`: verifica que un CUIT válido (`30712345671`) se valide y formatee como `30-71234567-1`.
2. `ValidarYFormatearCuit_DigitoVerificadorInvalido_LanzaDomainException`: rechaza un CUIT con dígito verificador erróneo.
3. `ValidarTelefono_MenosDeSieteDigitos_LanzaDomainException`: rechaza teléfonos inválidos o con letras.
4. `RegistrarVentaMinorista_SinCliente_AsignaConsumidorFinalYAplicaRecargo`: comprueba que una venta con tarjeta en 3 cuotas (+20%) calcule correctamente el total final y asigne `Consumidor Final`.
5. `RegistrarPagoTotal_MontoMenorAlTotal_RechazaPagoParcial`: verifica el cumplimiento de `RN-07` impidiendo pagos parciales.
6. `CrearBorrador_ProductoInactivo_LanzaDomainException`: comprueba que un producto con baja lógica (`Activo = false`) no pueda agregarse a un pedido.
7. `CancelarPedido_PagadoPorVendedor_LanzaAuthorizationException`: verifica que un usuario con rol `VENDEDOR` sea bloqueado por RBAC al intentar devolver una venta pagada.
8. `CalcularRentabilidadPorSku_MultiplesCompras_CalculaCppYMargenCorrectos`: verifica que dos lotes de compra ($50.000 y $58.000) produzcan un CPP de $54.000 y margen bruto exacto.

### Pruebas de integración (2 pruebas)

Se implementaron 2 pruebas integrando `PedidoService` con la entidad de dominio `Pedido`, `DetallePedido`, `TipoPago` y `SesionActual` (sin *mocks* entre dominio y servicio):

1. `FlujoCompleto_CrearConfirmarYCobrarPedidoCombinado_ActualizaEstadoYTotal`: verifica la transición completa `BORRADOR -> CONFIRMADO -> PAGADO` combinando dos medios de pago (Efectivo sin recargo + Tarjeta de Crédito 1 pago con 10% de recargo).
2. `FlujoDevolucion_EncargadoAnulaPedidoPagado_EjecutaContramovimiento`: verifica que un usuario autenticado con rol `ENCARGADO` supere la validación de permisos y dispare la restitución de stock y devolución en `DETALLE_PAGO`.

### Prueba funcional / E2E de flujo operativo (1 prueba)

1. `FlujoEndToEnd_AltaProductoCompraYVentaMinorista_ConsistenciaTotal`: recorre el ciclo comercial completo desde el alta de un producto (`ProductoService`), el ingreso de stock mediante una compra (`CompraService`), hasta la venta al público (`PedidoService`), verificando precios congelados y consistencia financiera.

---

## 5. Resultados obtenidos

Al ejecutar la suite completa mediante `dotnet test`, se obtuvieron los siguientes resultados:

| Tipo de prueba | Cantidad |
|---|---:|
| Unitarias | 8 |
| Integración | 2 |
| Funcionales (E2E) | 1 |
| **Total** | **11** |

**Resultado final: 11 pruebas aprobadas, 0 fallidas y 0 omitidas.**

---

## 6. Consideraciones para ejecutar las pruebas

Las pruebas unitarias y de integración utilizan *stubs* y *mocks* con `Moq`, por lo que pueden ejecutarse de forma rápida y aislada sin requerir que el servidor MySQL esté levantado.

Desde la carpeta raíz de la solución (`FlowZapas/`):

```powershell
dotnet test
```

Para ejecutar las pruebas con salida detallada en consola:

```powershell
dotnet test --logger "console;verbosity=detailed"
```

---

## 7. Verificación y validación

- **Verificación (*¿Construimos el producto correctamente?*):** Las pruebas unitarias y de integración confirmaron que los métodos, fórmulas matemáticas (CPP, recargos porcentuales, módulo 11 de CUIT) y bloqueos RBAC funcionan exactamente según la especificación técnica.
- **Validación (*¿Construimos el producto correcto?*):** Las pruebas funcionales sobre el flujo comercial completo validaron que el sistema responde a las necesidades reales del mostrador del local (permitiendo vender rápido a Consumidor Final, aplicar recargos de tarjetas y proteger las devoluciones bajo rol `ENCARGADO` o `DUENO`).

---

## 8. Conclusión

La implementación de la suite de pruebas con **xUnit** y **Moq** permitió verificar de manera automatizada las reglas de negocio más sensibles de **Flow Zapas**, cubriendo tanto caminos felices como casos de error y restricciones de seguridad. Contar con esta batería de 11 pruebas brinda respaldo objetivo para futuras refactorizaciones sin riesgo de introducir regresiones.
