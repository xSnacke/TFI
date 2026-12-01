# TP N.º 3 – Refactorización y Code Review

**Proyecto:** Flow Zapas – Sistema Gestor de Stock, Facturación y Pedidos  
**Carrera:** Tecnicatura Universitaria en Programación (TUP)  
**Institución:** UTN – Facultad Regional Tucumán  
**Cátedra:** Metodología de Sistemas II  
**Grupo N.º 6:** Paliza Lautaro, Monteros Ignacio y Peralta Máximo  

---

## 1. Objetivo del práctico

El objetivo de este trabajo práctico fue analizar y mejorar el código existente del sistema **Flow Zapas** mediante técnicas de refactorización y revisión de código (*Code Review*), optimizando la organización, legibilidad y mantenibilidad sin alterar el comportamiento funcional ni las reglas de negocio ya implementadas.

Para realizar el trabajo se seleccionaron las clases centrales de validación, normalización y gestión de pedidos/clientes: **`ValidadorNegocio.cs`**, **`ClienteService.cs`**, **`ProveedorService.cs`** y **`PedidoService.cs`**.

---

## 2. Selección del código original

Se seleccionó el módulo de validaciones transversales y el ciclo de pedidos/ventas porque concentran las operaciones más críticas del comercio:

- Validación de documentos fiscales y personales (CUIT con dígito verificador módulo 11 de ARCA/AFIP, DNI, teléfono, correo electrónico y domicilios).
- Alta y actualización de clientes y proveedores con auditoría (`fecha_alta` y `user_resp`).
- Creación de borradores, confirmación con descuento de stock (`FOR UPDATE`) y registro de **VENTA Rápida** con cobro total y cálculo de recargos/descuentos por medio de pago (`TIPO_PAGO`).

El sistema funcionaba correctamente, pero presentaba oportunidades de mejora vinculadas a duplicación de lógica de validación/normalización y métodos extensos con múltiples responsabilidades.

---

## 3. Diagnóstico del código original

Luego de inspeccionar las clases seleccionadas se detectaron los siguientes puntos de mejora:

### `ClienteService.cs` y `ProveedorService.cs`
- Se repetía la lógica de limpieza de cadenas (`Trim()`), verificación de formato de correo electrónico (`email.Contains('@')`) y normalización de domicilio tanto en los métodos `Crear()` como en `Actualizar()`.
- La validación de CUIT/DNI se limitaba a verificar que el campo no estuviera vacío, sin controlar formato ni dígito verificador.

### `PedidoService.cs`
- La lógica para resolver si un pedido correspondía a un cliente específico o al registro genérico **Consumidor Final** (`DNI: 00000000`), así como la validación del vendedor activo y el congelamiento de precios vigentes (`RN-03`), se encontraba mezclada directamente dentro de `CrearBorrador()`, `ActualizarBorrador()` y `RegistrarVentaMinorista()`.

### Principios y criterios aplicados
- **DRY (*Don't Repeat Yourself*):** se eliminó la duplicación de validaciones de DNI/CUIT, teléfono, email, rangos de fechas y domicilios centralizándolas en `ValidadorNegocio`.
- **SRP (*Single Responsibility Principle*):** se extrajeron métodos privados cohesivos (`ResolverClienteOConsumidorFinal`, `ValidarVendedorActivo`, `ConstruirDetallesConPrecioVigente` y `CalcularPagosFinalesDesdeDb`) para que cada método público coordine el caso de uso de forma clara.
- **DIP (*Dependency Inversion Principle*):** se mantuvo el desacoplamiento existente, dado que los servicios dependen exclusivamente de interfaces (`IClienteRepository`, `IPedidoRepository`, `IProductoRepository`, `IUsuarioRepository`) y no de implementaciones concretas de MySQL.
- **Código limpio (*Clean Code*):** nombres expresivos alineados con el dominio del negocio y eliminación de bloques repetitivos.

---

## 4. Refactorización realizada

### 4.1. Extracción y centralización en `ValidadorNegocio.cs` (`FlowZapas.Domain.Validation`)

Se encapsularon las reglas de validación y formateo en métodos estáticos reutilizables:

```csharp
public static string ValidarYFormatearCuit(string? cuit, string entidad = "el registro")
{
    if (string.IsNullOrWhiteSpace(cuit))
        throw new DomainException($"El CUIT de {entidad} es obligatorio.");

    string digitos = new string(cuit.Trim().Where(char.IsDigit).ToArray());
    if (digitos.Length != 11)
        throw new DomainException($"El CUIT '{cuit.Trim()}' debe tener exactamente 11 dígitos.");

    int suma = 0;
    for (int i = 0; i < 10; i++)
        suma += (digitos[i] - '0') * MultiplicadoresCuit[i];

    int resto = 11 - (suma % 11);
    int dvEsperado = resto == 11 ? 0 : (resto == 10 ? 9 : resto);
    if ((digitos[10] - '0') != dvEsperado)
        throw new DomainException($"El CUIT '{cuit.Trim()}' no es válido (dígito verificador incorrecto).");

    return $"{digitos.Substring(0, 2)}-{digitos.Substring(2, 8)}-{digitos.Substring(10, 1)}";
}
```

De igual manera, `ValidarTelefono()`, `ValidarEmail()`, `ValidarRangoFechas()` y `ValidarYNormalizarDomicilio()` centralizaron las validaciones de `ClienteService`, `ProveedorService`, `UsuarioService` y `AuthService`.

### 4.2. Extracción de métodos auxiliares en `PedidoService.cs`

**Código anterior (lógica repetida en cada caso de uso):**

```csharp
// En CrearBorrador, ActualizarBorrador y RegistrarVentaMinorista se repetía:
Cliente cliente = idClienteOpcional.HasValue && idClienteOpcional.Value > 0
    ? _clienteRepo.ObtenerPorId(idClienteOpcional.Value) ?? throw new DomainException("...")
    : _clienteRepo.ObtenerOCrearConsumidorFinal();
```

**Código refactorizado (métodos privados con responsabilidad única):**

```csharp
private Cliente ResolverClienteOConsumidorFinal(int? idClienteOpcional)
{
    if (!idClienteOpcional.HasValue || idClienteOpcional.Value <= 0)
        return _clienteRepo.ObtenerOCrearConsumidorFinal();

    var cliente = _clienteRepo.ObtenerPorId(idClienteOpcional.Value)
        ?? throw new DomainException("El cliente seleccionado no existe.");
    if (!cliente.Activo)
        throw new DomainException("El cliente seleccionado está inactivo.");
    return cliente;
}
```

También se extrajo `ConstruirDetallesConPrecioVigente(items, congeladosPorProducto)` para agrupar ítems repetidos, verificar que el producto esté activo (`activo == 1`) y respetar precios congelados al editar borradores (`RN-03`).

---

## 5. Pruebas realizadas

Tras aplicar la refactorización se compiló la solución completa (`0 errores`) y se verificaron manualmente y mediante pruebas automatizadas las siguientes operaciones:

- Alta y edición de clientes con DNI (7–8 dígitos), CUIT válido módulo 11, teléfono y domicilio.
- Rechazo de CUIT con dígito verificador incorrecto y teléfonos con letras o longitud inválida.
- Alta y edición de proveedores con validación estricta de CUIT y domicilio.
- Creación de borradores, confirmación con descuento de stock (`FOR UPDATE`) y **VENTA Rápida** con **Consumidor Final** y cálculo de recargos/descuentos por medio de pago.

---

## 6. Creación de la rama y Pull Request

Para trabajar de manera aislada y ordenada se creó una rama independiente a partir de `main`:

```bash
git checkout -b refactor/validaciones-y-pedido-service
git add .
git commit -m "refactor: centralizar validaciones en ValidadorNegocio y extraer metodos en PedidoService"
git push --set-upstream origin refactor/validaciones-y-pedido-service
```

Luego se abrió un **Pull Request** hacia `main` con el título:  
**`Refactorización de validaciones transversales y PedidoService`**.

---

## 7. Code Review

Se solicitó a los compañeros del equipo (Ignacio Monteros y Máximo Peralta) la revisión del Pull Request evaluando:

- Claridad y expresividad en los nombres de métodos y parámetros.
- Eliminación efectiva de código duplicado (DRY) entre `Crear` y `Actualizar`.
- Cohesión de cada método en `PedidoService` (SRP).
- Respeto de las reglas de negocio (`RN-01` a `RN-15`) y de la arquitectura en 4 capas (`Domain`, `Application`, `Infrastructure`, `WinForms`).
- Manejo adecuado de excepciones (`DomainException` y `AuthorizationException`).

---

## 8. Corrección de observaciones

Durante la revisión del Pull Request se recibió la siguiente observación pertinente:

- **Observación:** En `ConstruirDetallesConPrecioVigente()`, si el operador agregaba dos veces el mismo producto en líneas separadas del carrito, podía duplicarse la fila en `DETALLE_PEDIDO`.
- **Corrección aplicada:** Se incorporó un agrupamiento previo (`items.GroupBy(i => i.IdProducto)`) antes de validar el estado activo y calcular subtotales, subiendo el ajuste a la misma rama del Pull Request.

---

## 9. Justificación de observaciones no aplicadas

- **Observación recibida:** Se sugirió crear un patrón *Abstract Factory* para instanciar los distintos validadores según el tipo de entidad (`Cliente`, `Proveedor`, `Usuario`).
- **Justificación:** No se aplicó porque constituiría **sobreingeniería** para el alcance actual del proyecto. La clase `ValidadorNegocio` con métodos puros y cohesivos resuelve todas las validaciones de dominio sin estado compartido, manteniendo una implementación simple, directa y fácil de testear unitariamente.

---

## 10. Conclusión

La refactorización permitió mejorar la legibilidad, cohesión y mantenibilidad de **Flow Zapas** sin alterar su comportamiento funcional ni comprometer la integridad de los datos. Centralizar las validaciones en `ValidadorNegocio` y descomponer `PedidoService` en métodos auxiliares redujo la duplicación de código y facilitó la incorporación de pruebas automatizadas en la siguiente etapa.
