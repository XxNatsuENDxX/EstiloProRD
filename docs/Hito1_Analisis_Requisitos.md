# Hito 1 — Selección, Análisis y Requisitos (Versión Simplificada)

**Proyecto:** EstiloPro RD — Sistema de Gestión de Salón y Barbería  
**Organización ficticia:** Barbería Caribe (Santo Domingo, Rep. Dom. — datos 100% sintéticos)  
**Narrativa:** 7. Salón/Barbería *(Citas, servicios, inventario y comisiones)*  
**Asignatura:** INF512 · Lenguaje de Programación I (C#)  
**Docente:** Víctor Núñez

---

## 1. Ficha Técnica del Proyecto

| Elemento | Definición |
| :--- | :--- |
| **Nombre del sistema** | EstiloPro RD |
| **Problema / Sector** | Gestión operativa sencilla de un salón y barbería dominicano |
| **Equipo** | 3 o 4 integrantes |
| **Lenguaje y plataforma** | C# sobre .NET 10 (`SDK 10.0.400`), usando POO clásica de Programación I |
| **Interfaz de usuario** | WinUI 3 *(nota: evaluar cambiar a Windows Forms o Console App para mayor sencillez al programar/explicar y cumplimiento directo de la sección 4.4 de la guía)* |
| **Base de datos** | SQL Server LocalDB (`(localdb)\MSSQLLocalDB`) con Entity Framework Core + script SQL reproducible |
| **Arquitectura** | 3 capas simples: `UI → Lógica / Dominio → Datos (EF Core)` + pruebas en `xUnit` |

---

## 2. Planteamiento del Problema y Por Qué No Es un CRUD

### 2.1 Situación problemática
En una barbería y salón pequeño (como **Barbería Caribe**), llevar citas e inventario en libreta produce cuatro problemas diarios:
1. **Choques de horario:** se anotan dos clientes a la misma hora con el mismo barbero.
2. **Falta de control de insumos:** en servicios técnicos (tintes, keratinas, tratamientos) se gasta producto del inventario y luego no hay stock para atender al siguiente cliente.
3. **Errores calculando comisiones:** no es justo calcular igual un corte normal que un servicio técnico que consume insumos costosos.
4. **Citas sin control de estado:** se cierran o cancelan citas sin orden, duplicando cobros o comisiones.

### 2.2 Por qué no se reduce a un CRUD
El sistema aplica Programación Orientada a Objetos y reglas reales de negocio:
- Impide agendar citas si hay **solapamiento de horario** para el mismo barbero o fuera del horario del salón (`8:00 AM` a `8:00 PM`).
- Controla el ciclo de vida de cada cita mediante **estados válidos** (`Pendiente`, `EnAtencion`, `Completada`, `Cancelada`).
- Usa **herencia y polimorfismo real** (`Servicio` → `ServicioBasico` y `ServicioTecnico`) para calcular el costo de insumo y la comisión de forma distinta según el tipo de servicio.
- Ejecuta el cierre de la cita como una **operación transaccional multi-objeto** que valida stock, descuenta inventario, cierra la cita y genera la comisión al mismo tiempo.

---

## 3. Actores del Sistema

| Actor | Rol en el negocio | Qué hace en el sistema |
| :--- | :--- | :--- |
| **Recepcionista** | Atención en mostrador | Registra y busca clientes; agenda, filtra, inicia, cancela y completa citas. |
| **Administrador** | Dueño o encargado | Administra barberos, servicios e insumos; repone inventario; paga comisiones y consulta reportes. |

---

## 4. Alcance

### 4.1 Dentro del alcance
- Registro, consulta, edición, búsqueda y desactivación lógica (`Activo = false`) de **Clientes**, **Barberos**, **Insumos** y **Servicios** (`ServicioBasico` y `ServicioTecnico`).
- Agendamiento y filtrado de **Citas** (por fecha, barbero o estado) validando disponibilidad y horario.
- Control de estados de cita (iniciar atención, cancelar, completar).
- **Cierre transaccional de cita:** validación de stock (si es servicio técnico), descuento automático del insumo, cambio a `Completada` y generación de `Comision`.
- Reposición de stock y listado de alertas cuando un insumo tiene stock bajo (`Stock <= StockMinimo`).
- Pago de comisiones (`Pendiente → Pagada`) y reporte resumen de citas, ingresos y comisiones por barbero en un rango de fechas.
- Persistencia real en SQL Server LocalDB + script SQL y pruebas automatizadas + matriz de pruebas.

### 4.2 Fuera del alcance
- Facturación electrónica (NCF / e-CF DGII) ni cobro real con tarjeta.
- Envío real de SMS, correos o WhatsApp.
- Multi-sucursal, control de usuarios/contraseñas complejo o nómina fiscal (TSS/AFP/ARS).

---

## 5. Requisitos Funcionales (`RF-01` a `RF-08`)

| ID | Nombre | Descripción | Prioridad |
| :--- | :--- | :--- | :---: |
| **RF-01** | Gestionar Clientes | Crear, ver, editar, buscar por nombre o teléfono y desactivar lógicamente clientes. | Alta |
| **RF-02** | Gestionar Barberos | Crear, ver, editar especialidad y porcentaje de comisión, y desactivar lógicamente barberos. | Alta |
| **RF-03** | Gestionar Insumos | Crear, ver, editar insumos (`Stock`, `StockMinimo`, `CostoUnitario`), reponer stock, desactivar lógicamente y ver alertas de stock bajo. | Alta |
| **RF-04** | Gestionar Servicios | Crear, ver, editar y desactivar lógicamente servicios básicos y servicios técnicos (estos últimos vinculados a un `Insumo` y una `CantidadInsumo`). | Alta |
| **RF-05** | Agendar y Filtrar Citas | Crear citas validando horario y cero solapamientos; consultar y filtrar citas por fecha, barbero o estado. | Alta |
| **RF-06** | Controlar Estado de Cita | Pasar una cita de `Pendiente` a `EnAtencion` o cancelarla desde `Pendiente` / `EnAtencion`. | Alta |
| **RF-07** | **Completar Cita *(Operación principal)*** | Validar stock (si es `ServicioTecnico`), descontar insumo, pasar la cita a `Completada` y crear el registro de `Comision` en una misma transacción. | Crítica |
| **RF-08** | Comisiones y Reportes | Consultar comisiones por barbero/estado, marcar comisiones como `Pagada`, generar resumen de ingresos y comisiones por rango de fechas y listar insumos con stock bajo. | Media |

---

## 6. Requisitos No Funcionales (`RNF-01` a `RNF-05`)

| ID | Categoría | Descripción |
| :--- | :--- | :--- |
| **RNF-01** | Separación de capas | Toda la lógica de negocio vive en `Dominio` y `Logica`; la interfaz (`UI`) solo muestra datos y llama métodos dentro de `try/catch`. |
| **RNF-02** | Integridad relacional (3FN) | Base de datos en SQL Server LocalDB con claves primarias, foráneas (`DeleteBehavior.Restrict`) y restricciones básicas de datos. |
| **RNF-03** | Precisión monetaria | Uso obligatorio de `decimal` para precios, costos y comisiones, redondeados a 2 decimales. |
| **RNF-04** | Robustez | Validaciones claras en objetos y servicios para evitar cierres inesperados y mostrar mensajes entendibles en español. |
| **RNF-05** | Reproducibilidad y privacidad | Compilación limpia desde Git, script SQL + datos semilla 100% ficticios y sin contraseñas ni secretos en el repositorio. |

---

## 7. Reglas de Negocio No Triviales (`RN-01` a `RN-04`)

Cubre exactamente los cuatro tipos exigidos en la sección 4.2 de la guía oficial:

| ID | Tipo (Sección 4.2) | Regla de negocio |
| :--- | :--- | :--- |
| **RN-01** | **Restricción que impide operación inválida** | **Cero solapamientos y horario laboral:** Un barbero no puede tener dos citas activas (`Pendiente` o `EnAtencion`) que se crucen en horario (`InicioA < FinB && InicioB < FinA`). Además, toda cita debe caer dentro del horario del salón (`8:00 AM` a `8:00 PM`) y usar cliente, barbero y servicio activos. |
| **RN-02** | **Regla basada en estado** | **Ciclo de vida estricto de `Cita`:** Solo se permiten las transiciones `Pendiente → EnAtencion → Completada`, y `Pendiente` o `EnAtencion → Cancelada`. Una cita `Completada` o `Cancelada` no puede modificarse ni volverse a completar. |
| **RN-03** | **Proceso multi-objeto + Restricción** | **Cierre transaccional de cita con descuento de inventario:** Para completar una cita debe estar en estado `EnAtencion`. Si el servicio es `ServicioTecnico`, primero se verifica `Insumo.TieneStock(CantidadInsumo)`; si no alcanza, se bloquea la operación sin tocar la BD. Si alcanza, una sola transacción actualiza la `Cita` a `Completada`, descuenta el `Stock` del `Insumo` y guarda la `Comision` del `Barbero`. |
| **RN-04** | **Cálculo relevante + Polimorfismo** | **Cálculo polimórfico de comisión:** Cada servicio implementa `CalcularComision(decimal porcentajeBarbero)`:<br>• En `ServicioBasico`: `Precio * (porcentajeBarbero / 100m)`<br>• En `ServicioTecnico`: `Math.Max(0m, Precio - (CantidadInsumo * Insumo.CostoUnitario)) * (porcentajeBarbero / 100m)` (se descuenta el costo del insumo antes de calcular la comisión). |

**Reglas complementarias de integridad:**
- **Desactivación lógica:** Los registros con historial no se borran de SQL Server; se marcan con `Activo = false`.
- **Alerta de stock bajo:** Un insumo aparece en alerta cuando `Activo == true` y `Stock <= StockMinimo`. `Stock` nunca puede ser negativo.

---

## 8. Matriz Inicial de Trazabilidad

| Requisito | Caso de Uso | Reglas de negocio | Cómo se verifica |
| :--- | :--- | :--- | :--- |
| `RF-01` | `CU-01` Gestionar Clientes | Desactivación lógica | Crear, buscar, editar y desactivar cliente |
| `RF-02` | `CU-02` Gestionar Barberos | Desactivación lógica | Crear barbero con `%` comisión válido e inválido |
| `RF-03` | `CU-03` Gestionar Insumos | Stock `>= 0` y alerta mínimo | Reponer stock, bloquear descuento mayor al stock |
| `RF-04` | `CU-04` Gestionar Servicios | Polimorfismo (`Basico` / `Tecnico`) | Crear ambos tipos y probar cálculo distinto |
| `RF-05` | `CU-05` Agendar y Filtrar Citas | `RN-01` | Agendar cita válida, consecutiva y bloquear solapada |
| `RF-06` | `CU-05` / `CU-06` Estados de Cita | `RN-02` | Iniciar atención, cancelar, impedir cambios tras cierre |
| `RF-07` | `CU-06` Completar Cita *(principal)* | `RN-02`, `RN-03`, `RN-04` | Completar con stock suficiente vs. bloqueo por falta de stock |
| `RF-08` | `CU-07` Comisiones y Reportes | `RN-04` | Pagar comisión y validar totales en reporte por fechas |
