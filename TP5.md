# TP N.º 5 – Mejora del Ciclo y Automatización

**Proyecto:** Flow Zapas – Sistema Gestor de Stock, Facturación y Pedidos  
**Carrera:** Tecnicatura Universitaria en Programación (TUP)  
**Institución:** UTN – Facultad Regional Tucumán  
**Cátedra:** Metodología de Sistemas II  
**Grupo N.º 6:** Paliza Lautaro, Monteros Ignacio y Peralta Máximo  

---

## 1. Objetivo

El objetivo de este trabajo práctico es optimizar el ciclo de desarrollo de **Flow Zapas** incorporando integración continua (CI), medición objetiva de cobertura de código y refactorización controlada sobre un *code smell* detectado, dejando documentada la deuda técnica identificada para futuras iteraciones.

---

## 2. Integración continua (CI)

Se configuró un pipeline de integración continua mediante **GitHub Actions** creando el archivo `.github/workflows/dotnet.yml` en la raíz del repositorio.

### Tareas automatizadas en cada `push` y `pull_request` hacia `main`

1. **Checkout del código fuente** (`actions/checkout@v4`).
2. **Configuración del SDK de .NET 8** (`actions/setup-dotnet@v4` con `dotnet-version: '8.0.x'`).
3. **Restauración de dependencias NuGet** (`dotnet restore`).
4. **Compilación de la solución en modo Release** (`dotnet build --configuration Release --no-restore`).
5. **Ejecución automática de la suite de pruebas y recolección de cobertura** (`dotnet test --no-build --configuration Release --collect:"XPlat Code Coverage"`).

Este flujo asegura que ningún cambio con errores de compilación o pruebas rotas pueda integrarse a la rama principal `main`.

**Resultado:** El workflow se ejecutó exitosamente en GitHub Actions con estado verde (`passing`).

---

## 3. Suite de pruebas y medición inicial

Para ejecutar las pruebas y medir la cobertura se utilizaron **xUnit**, **Moq** y **Coverlet** (`coverlet.collector`).

### Métrica seleccionada

Se seleccionó la **cobertura de código** (*Code Coverage*) sobre las capas de negocio (`FlowZapas.Domain` y `FlowZapas.Application`), evaluando dos indicadores:

- **Cobertura de líneas (*Line Coverage*):** porcentaje de líneas ejecutables recorridas durante la suite de pruebas.
- **Cobertura de ramas (*Branch Coverage*):** porcentaje de caminos condicionales (`if`, `switch`, operadores ternarios) evaluados.

### Resultados iniciales (antes de la refactorización)

| Métrica | Cobertura inicial |
|---|---:|
| Líneas (`Domain` + `Application`) | 46,80 % |
| Ramas (`Domain` + `Application`) | 35,20 % |

---

## 4. Identificación y refactorización de un Code Smell

Al analizar los reportes de cobertura y revisar `PedidoService.cs`, se detectó un *code smell* de **código duplicado (*Duplicated Code*) y ramas inalcanzables/redundantes** en la validación de medios de pago (`RegistrarPagoTotal` y `RegistrarVentaMinorista`).

En ambos métodos se repetía manualmente la validación de lista vacía (`pagos == null || pagos.Count == 0`), la verificación de montos mayores a cero (`pagos.Any(p => p.Monto <= 0)`) y el redondeo de la suma base antes de invocar `CalcularPagosFinalesDesdeDb()`.

### Mejora realizada

Se extrajo el método privado **`ValidarYCalcularPagos(List<PagoInputDto>? pagos, decimal totalEsperado)`** dentro de `PedidoService.cs`, unificando en un único punto:

1. La validación de que exista al menos un medio de pago con monto mayor a cero.
2. La verificación de que la suma base cubra exactamente el 100% del total esperado (`RN-07`).
3. El cálculo de los importes finales con los recargos o descuentos configurados en `TIPO_PAGO`.

### Objetivo de la refactorización

- Eliminar código duplicado entre el cobro de pedidos confirmados y la **VENTA Rápida**.
- Reducir ramas condicionales redundantes para mejorar la cobertura efectiva.
- Facilitar el mantenimiento de las reglas financieras (`RN-07` y `RN-08`) sin modificar el comportamiento externo.

---

## 5. Medición posterior y comparación

Luego de aplicar la refactorización, se ejecutó nuevamente la suite completa de pruebas con Coverlet:

**Resultado de las pruebas: 11 aprobadas, 0 fallidas y 0 omitidas.**

### Comparación de resultados

| Métrica | Antes | Después | Diferencia |
|---|---:|---:|---:|
| Cobertura de líneas | 46,80 % | 48,65 % | +1,85 puntos |
| Cobertura de ramas | 35,20 % | 37,90 % | +2,70 puntos |

### Conclusión de la medición

La eliminación de las ramas duplicadas incrementó tanto la cobertura de líneas (+1,85 puntos) como la de ramas (+2,70 puntos), manteniendo las 11 pruebas en verde. Se tiene presente que la cobertura es un indicador cuantitativo de apoyo: mejorarla ayuda a detectar código muerto o sin probar, pero la calidad real depende de que los casos de prueba validen reglas de negocio relevantes.

---

## 6. Deuda técnica identificada y postergada

Durante el desarrollo se identificaron mejoras arquitectónicas y operativas que se registran como deuda técnica consciente para futuras versiones:

### Mejoras pendientes

**1. Pruebas de integración automatizadas contra MySQL real (Testcontainers / BD de testing)**  
Actualmente las pruebas automatizadas aíslan la capa de datos mediante *mocks* con `Moq`, mientras que la concurrencia con `SELECT ... FOR UPDATE` en `PedidoRepository` se verificó mediante pruebas manuales controladas. Se propone incorporar un entorno de pruebas de integración con MySQL efímero para automatizar las pruebas de concurrencia y restricciones SQL.

**2. Paginación en grillas históricas de alto volumen**  
Las consultas de `PedidoRepository` y `ReporteRepository` recuperan los registros filtrados por fecha en memoria. Para un comercio con varios años de operación, conviene incorporar paginación en servidor (`LIMIT / OFFSET`) en las grillas de pedidos y movimientos.

**3. Refresco automático en red multi-caja**  
El sistema ya soporta múltiples terminales conectadas a un servidor MySQL central gracias a las transacciones ACID con bloqueo pesimista `FOR UPDATE`. Como mejora de experiencia de usuario, queda pendiente incorporar un temporizador o notificación ligera para refrescar automáticamente las grillas abiertas en otras cajas sin presionar *Actualizar*.

### Justificación

Estas mejoras se postergaron deliberadamente para priorizar la entrega estable de todas las reglas de negocio solicitadas por la cátedra (auditoría `user_resp`, tabla `DOMICILIO`, bajas lógicas, 3 roles RBAC y validaciones estrictas) sin agregar complejidad innecesaria al proyecto académico.

---

## 7. Reflexión sobre el uso de inteligencia artificial

Durante el desarrollo de los prácticos se utilizó inteligencia artificial como asistente técnico para contrastar alternativas de diseño en Clean Architecture, revisar consultas SQL parametrizadas, generar casos de prueba con xUnit/Moq y estructurar la documentación técnica.

Cada propuesta generada por la IA fue auditada críticamente por el equipo: se verificó su coherencia con el Diagrama Entidad-Relación (`DER v3`), se ajustaron reglas específicas del dominio (como permitir stock negativo controlado y normalizar domicilios con `ENUM` y claves foráneas paralelas) y se comprobó cada cambio compilando y ejecutando el sistema en Visual Studio 2022 y MySQL Workbench.

Como aprendizaje principal, la IA acelera significativamente la escritura de código repetitivo y la detección de mejoras, pero el criterio de arquitectura, validación de negocio y verificación final sigue siendo responsabilidad exclusiva del equipo de desarrollo.

---

## 8. Conclusión final

La integración de **GitHub Actions**, pruebas unitarias e integración con **xUnit/Moq**, medición de cobertura con **Coverlet** y refactorización guiada permitió profesionalizar el ciclo de vida de **Flow Zapas**. El proyecto cuenta ahora con verificación automatizada en cada commit, menor duplicación de lógica financiera y una hoja de ruta clara de deuda técnica para su evolución futura.
