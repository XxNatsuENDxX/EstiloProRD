# EstiloPro RD — Sistema de Gestión de Salón y Barbería

Proyecto Final de **INF512 · Lenguaje de Programación I (C#)** — *Narrativa 7: Salón/Barbería* (caso ficticio: **Barbería Caribe**).

## 1. Arquitectura y Estructura del Repositorio

Solución en `.NET 10` con separación clara en tres capas (`UI → Lógica/Dominio → Datos`), sin patrones complejos innecesarios:

```text
EstiloProRD.sln
├── SalonBarberia.Core/          # Biblioteca de clases (.NET 10)
│   ├── Dominio/                 # 8 clases de dominio + 2 enums + ReglaNegocioException
│   ├── Datos/                   # SalonDbContext (EF Core SQL Server) + InicializadorBD
│   └── Logica/                  # CatalogoService, CitaService, ReporteService
├── SalonBarberia.UI/            # Aplicación de escritorio en WinUI 3 (x64)
├── SalonBarberia.Pruebas/       # Pruebas unitarias y de integración en xUnit
├── database/
│   └── crear_bd.sql             # Script T-SQL reproducible (esquema + datos semilla)
└── docs/
    ├── Hito1_Analisis_Requisitos.md
    ├── Hito2_Modelado_UML_Inicial.md
    ├── Matriz_Pruebas.md
    └── Bitacora_IA.md
```

---

## 2. Requisitos Previos

- **Windows 10** (1809 o superior) o **Windows 11** (64 bits `x64`).
- **.NET 10 SDK** (`10.0.400` o superior).
- **SQL Server LocalDB** (`MSSQLLocalDB`) — incluido con Visual Studio 2022/2026 o SQL Server Express LocalDB.
- **Visual Studio 2022 / 2026** (carga de trabajo *Desarrollo de escritorio de .NET* y *SDK de aplicaciones de Windows / WinUI*) o CLI `dotnet`.

---

## 3. Cómo Crear/Restaurar la Base de Datos

Tienes dos formas equivalentes y reproducibles:

1. **Automática (recomendada):** Al abrir la aplicación `SalonBarberia.UI`, `InicializadorBD.Inicializar(...)` ejecuta `EnsureCreated()` sobre `(localdb)\MSSQLLocalDB`, crea la base de datos `EstiloProRD` con sus 6 tablas e inserta datos ficticios de prueba (4 clientes, 3 barberos, 4 insumos, 4 servicios y 2 citas iniciales) solo si está vacía.
2. **Manual por script SQL:** Ejecuta [database/crear_bd.sql](database/crear_bd.sql) en **SQL Server Management Studio (SSMS)**, **Azure Data Studio** o `sqlcmd` conectado a `(localdb)\MSSQLLocalDB`.

---

## 4. Cómo Compilar, Ejecutar y Probar

### Desde Visual Studio (recomendado para usar la UI WinUI 3)
1. Abre `EstiloProRD.sln`.
2. Selecciona la plataforma **`x64`** en la barra superior (requerido por WinUI 3).
3. Establece **`SalonBarberia.UI`** como proyecto de inicio y presiona **F5**.

### Desde la terminal (PowerShell)
```powershell
# 1. Restaurar y compilar toda la solución (WinUI requiere Platform=x64)
dotnet restore EstiloProRD.sln
dotnet build EstiloProRD.sln -p:Platform=x64

# 2. Ejecutar la aplicación WinUI 3
dotnet run --project SalonBarberia.UI\SalonBarberia.UI.csproj -p:Platform=x64

# 3. Ejecutar las 12 pruebas automatizadas (xUnit)
dotnet test SalonBarberia.Pruebas\SalonBarberia.Pruebas.csproj
```

---

## 5. Guía Rápida del Modelo POO y Reglas (Para la Defensa)

- **8 clases de dominio:** `Cliente`, `Barbero`, `Insumo`, `Servicio` *(abstracta)*, `ServicioBasico`, `ServicioTecnico`, `Cita`, `Comision`, junto a los enums `EstadoCita` y `EstadoComision`.
- **Polimorfismo real:** `ServicioBasico` y `ServicioTecnico` heredan de `Servicio` y sobrescriben (`override`) `CalcularCostoInsumo()` y `CalcularComision(montoCobrado, porcentajeBarbero)`. Al completar una cita, `CitaService.CompletarCita` invoca esos métodos sin `if` ni `switch` por tipo de servicio.
- **4 reglas de negocio no triviales:**
  1. **RN-01 (Restricción):** No permite solapamientos de citas activas para un mismo barbero (`InicioA < FinB && InicioB < FinA`) ni horarios fuera de `8:00 AM – 8:00 PM`.
  2. **RN-02 (Estado):** Ciclo estricto `Pendiente → EnAtencion → Completada` (o `Cancelada` antes de completar). Estados terminales inmutables.
  3. **RN-03 (Proceso multi-objeto):** `CompletarCita` verifica stock del insumo (si es `ServicioTecnico`), bloquea si falta stock y, si alcanza, descuenta el stock, cierra la cita y guarda la comisión dentro de una transacción atómica.
  4. **RN-04 (Cálculo):** `ServicioBasico` calcula comisión sobre el monto completo; `ServicioTecnico` resta primero `CantidadInsumo * CostoUnitario`.
