# Matriz de Pruebas y Verificación (Hito 5)

**Proyecto:** EstiloPro RD — Sistema de Gestión de Salón y Barbería  
**Suite automatizada:** `SalonBarberia.Pruebas` (`xUnit 2.9.3` + `EF Core 10.0.7` con SQLite en memoria)  
**Última ejecución verificada:** `12/12` pruebas aprobadas (`0` fallidas, `0` omitidas).

---

## 1. Matriz de Pruebas Reproducible (Sección 8 de la Guía)

| ID | Función / Regla | Datos iniciales | Acción | Resultado esperado | Resultado obtenido | Estado |
| :-: | :--- | :--- | :--- | :--- | :--- | :---: |
| **T-01** | Polimorfismo `ServicioBasico` vs `ServicioTecnico` (`RN-04`) | Servicio básico RD\$1,000; servicio técnico RD\$1,000 con insumo costo RD\$300; barbero 50% | Llamar `CalcularCostoInsumo()` y `CalcularComision(50m)` | Básico: insumo `0`, comisión `500`. Técnico: insumo `300`, comisión `350` | Básico: `0` / `500`; Técnico: `300` / `350` | Aprobada |
| **T-02** | Caso límite: costo de insumo mayor al precio (`RN-04`) | Servicio técnico RD\$1,000 con insumo de costo RD\$1,200; barbero 50% | Llamar `CalcularComision(50m)` | Comisión mínima `0.00` (nunca negativa) | Retornó `0.00` | Aprobada |
| **T-03** | Caso inválido y límite de inventario (`Stock == StockMinimo`) | Insumo con `Stock = 2`, `StockMinimo = 2` | Consultar `EstaBajoStockMinimo()` y llamar `Descontar(3)` | `EstaBajoStockMinimo() == true`; lanza `ReglaNegocioException` y mantiene `Stock = 2` | Alerta `true`; excepción lanzada y `Stock` sigue en `2` | Aprobada |
| **T-04** | Caso límite horario del salón y citas consecutivas (`RN-01`) | Horario 8:00 AM–8:00 PM; citas 8:00–8:30, 8:30–9:00 y 19:30–20:00 | Crear citas y verificar `SeSolapaCon` | Las 3 citas son válidas y las consecutivas no se solapan | 3 citas creadas; `SeSolapaCon == false` | Aprobada |
| **T-05** | Caso inválido: cita fuera de horario del salón (`RN-01`) | Cita a las `7:45 AM` y cita que termina a las `8:15 PM` | Instanciar `Cita(...)` | Rechaza ambas con `ReglaNegocioException` | Excepción lanzada en ambos casos | Aprobada |
| **T-06** | Máquina de estados de `Cita` (`RN-02`) | Cita recién agendada en estado `Pendiente` | Intentar `Completar()` directo; luego `Iniciar() → Completar()` y luego `Cancelar()` | Bloquea saltar de `Pendiente` a `Completada` y bloquea cambios tras cierre | Transiciones válidas aceptadas e inválidas bloqueadas | Aprobada |
| **T-07** | Bloqueo de solapamiento en agenda (`RN-01`) | Barbero con cita `10:00–11:00` en BD | Llamar `AgendarCita` a las `10:30` y luego a las `11:00` | Rechaza `10:30` por choque y permite `11:00` consecutiva | `10:30` lanzó excepción; `11:00` guardada como `Pendiente` | Aprobada |
| **T-08** | Operación principal `CompletarCita` con `ServicioTecnico` (`RN-03`, `RN-04`) | Tinte RD\$2,350, insumo stock `5` costo RD\$350 (usa `2`), barbero `45%` | `IniciarCita` → `CompletarCita` y leer desde nuevo `SalonDbContext` | Descuenta stock a `3`, cita `Completada`, comisión `RD$742.50` persistida | Stock `3`, estado `Completada`, `CostoInsumo = 700`, `MontoComision = 742.50` | Aprobada |
| **T-09** | Caso inválido: bloqueo atómico por stock insuficiente (`RN-03`) | Keratina stock `1`, servicio técnico requiere `2` | `IniciarCita` → `CompletarCita` | Lanza `ReglaNegocioException`; cita sigue `EnAtencion`, stock en `1`, 0 comisiones | Excepción lanzada; rollback intacto (`Stock = 1`, `EnAtencion`, 0 comisiones) | Aprobada |
| **T-10** | Desactivación controlada de barbero, pago de comisión y reporte (`RF-02`, `RF-08`) | Barbero con cita `Pendiente`; luego completada por RD\$500 (`40%`) | Intentar `DesactivarBarbero`, luego completar, `PagarComision` x2 y `ObtenerResumenPorBarbero` | Bloquea desactivar con cita activa, bloquea doble pago y suma RD\$500 ingresos / RD\$200 pagados | Todas las validaciones y totales del reporte coincidieron exactamente | Aprobada |
| **T-11** | **Regresión `DEF-01`:** cambio de precio de servicio tras agendar | Cita agendada a RD\$500 (barbero 50%); servicio actualizado luego a RD\$900 | `IniciarCita` → `CompletarCita` | Comisión calculada sobre `PrecioCobrado` histórico (`RD$500` → `RD$250`), no sobre `RD$900` | `MontoServicio = 500.00`, `MontoComision = 250.00` | Aprobada |
| **T-12** | Datos semilla idempotentes y alerta de stock bajo (`InicializadorBD`) | Base de datos limpia | Llamar `InicializadorBD.Inicializar(db)` dos veces y consultar alertas | 4 clientes, 3 barberos, 4 servicios sin duplicar; *Keratina Brasileña* en alerta | Conteos exactos (`4, 3, 4`) y alerta detectada | Aprobada |

---

## 2. Defecto Detectado y Corregido (`DEF-01`)

- **Descripción del defecto:** En la primera implementación de `Servicio.CalcularComision(decimal porcentajeBarbero)`, la fórmula utilizaba siempre `this.Precio` (el precio actual del catálogo). Si un administrador actualizaba el precio de un servicio después de que una cita ya estaba agendada, al momento de completarla `Comision.MontoServicio` registraba `Cita.PrecioCobrado` (precio histórico congelado al agendar), pero `Comision.MontoComision` se calculaba con el precio nuevo del catálogo.
- **Causa raíz:** Falta de parámetro `montoCobrado` en el método polimórfico `CalcularComision(...)` de `Servicio`.
- **Corrección aplicada:**
  1. Se actualizó `Servicio`, `ServicioBasico` y `ServicioTecnico` para definir `CalcularComision(decimal montoCobrado, decimal porcentajeBarbero)` (conservando la sobrecarga `CalcularComision(decimal porcentajeBarbero)` que delega a `Precio`).
  2. Se actualizó `CitaService.CompletarCita(int citaId)` para pasar explícitamente `cita.PrecioCobrado`.
- **Verificación:** Se añadió la prueba automatizada de regresión **`T-11`** (`CompletarCita_SiPrecioServicioCambiaDespuesDeAgendar_UsaPrecioCobradoHistorico`), ejecutada y aprobada en `SalonBarberia.Pruebas`.
