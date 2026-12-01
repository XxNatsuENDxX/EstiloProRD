# Hito 2 — Modelado, UML Inicial y Arquitectura (Versión Simplificada)

**Proyecto:** EstiloPro RD — Sistema de Gestión de Salón y Barbería  
**Versión del modelo:** `v1.2 — Modelo Final "As Built" (Sincronizado con el código)`  
> **Nota:** Este diagrama fue actualizado al finalizar la implementación y las pruebas para coincidir exactamente con las clases, propiedades y métodos reales en `SalonBarberia.Core` y `SalonBarberia.UI`.

---

## 1. Diagrama UML de Casos de Uso (`CU-01` a `CU-07`)

```mermaid
flowchart LR
    Recep["Recepcionista"]
    Admin["Administrador"]

    subgraph Sistema["EstiloPro RD — Barbería Caribe"]
        CU01["CU-01: Gestionar clientes"]
        CU02["CU-02: Gestionar barberos"]
        CU03["CU-03: Gestionar insumos y reposiciones"]
        CU04["CU-04: Gestionar servicios básicos y técnicos"]
        CU05["CU-05: Agendar, filtrar y cancelar citas"]
        CU06["CU-06: Iniciar y completar cita (Operación Principal)"]
        CU07["CU-07: Pagar comisiones y ver reportes"]

        INC1["Validar solapamiento y horario"]
        INC2["Validar y descontar stock de insumo"]
        INC3["Calcular comisión polimórfica"]
    end

    Recep --> CU01
    Recep --> CU05
    Recep --> CU06

    Admin --> CU02
    Admin --> CU03
    Admin --> CU04
    Admin --> CU07
    Admin --> CU05

    CU05 -.->|"<<include>>"| INC1
    CU06 -.->|"<<include>>"| INC2
    CU06 -.->|"<<include>>"| INC3
```

### Flujos clave en pocas palabras

- **`CU-05` Agendar cita:**
  1. Se elige cliente activo, barbero activo, servicio activo y fecha/hora de inicio.
  2. La cita calcula `FechaHoraFin = FechaHoraInicio.AddMinutes(Servicio.DuracionMinutos)` y copia `PrecioCobrado = Servicio.Precio`.
  3. El sistema verifica horario (`8:00 AM`–`8:00 PM`) y que el barbero no tenga otra cita activa que se solape (`RN-01`).
  4. Si todo está bien, guarda la cita en estado `Pendiente`.

- **`CU-06` Completar cita *(Operación transaccional principal)*:**
  1. La cita debe estar en estado `EnAtencion` (`RN-02`).
  2. Si el servicio es `ServicioTecnico`, verifica que el `Insumo` tenga suficiente stock (`RN-03`). Si falta stock, muestra error y no modifica nada.
  3. Dentro de una transacción en BD: descuenta el insumo (si aplica), cambia la cita a `Completada`, llama a `servicio.CalcularComision(barbero.PorcentajeComision)` (`RN-04`) y guarda la `Comision` en estado `Pendiente`.

---

## 2. Modelo de Dominio y Diagrama de Clases UML Inicial

El dominio tiene exactamente **8 clases concretas/abstractas** (dentro del rango 6–12 de la guía) y **2 enumeraciones**, usando solo C# clásico de Programación I:

1. `Cliente`
2. `Barbero`
3. `Insumo`
4. `Servicio` *(clase abstracta)*
5. `ServicioBasico` *(hereda de `Servicio`)*
6. `ServicioTecnico` *(hereda de `Servicio`)*
7. `Cita`
8. `Comision`

Enumeraciones: `EstadoCita` y `EstadoComision`.

### 2.1 Diagrama de Clases UML

```mermaid
classDiagram
    class Cliente {
        +int Id
        +string Nombre
        +string Telefono
        +bool Activo
        +Actualizar(string nombre, string telefono) void
        +Desactivar() void
        +Reactivar() void
    }

    class Barbero {
        +int Id
        +string Nombre
        +string Especialidad
        +decimal PorcentajeComision
        +bool Activo
        +Actualizar(string nombre, string especialidad, decimal porcentajeComision) void
        +Desactivar() void
        +Reactivar() void
    }

    class Insumo {
        +int Id
        +string Nombre
        +int Stock
        +int StockMinimo
        +decimal CostoUnitario
        +bool Activo
        +ActualizarDatos(string nombre, int stockMinimo, decimal costoUnitario) void
        +TieneStock(int cantidad) bool
        +Descontar(int cantidad) void
        +Reponer(int cantidad) void
        +EstaBajoStockMinimo() bool
        +Desactivar() void
        +Reactivar() void
    }

    class Servicio {
        <<abstract>>
        +int Id
        +string Nombre
        +decimal Precio
        +int DuracionMinutos
        +bool Activo
        +string TipoDescripcion*
        +ActualizarBase(string nombre, decimal precio, int duracionMinutos) void
        +CalcularCostoInsumo() decimal
        +CalcularComision(decimal montoCobrado, decimal porcentajeBarbero)* decimal
        +CalcularComision(decimal porcentajeBarbero) decimal
        +Desactivar() void
        +Reactivar() void
    }

    class ServicioBasico {
        +string TipoDescripcion
        +CalcularComision(decimal montoCobrado, decimal porcentajeBarbero) decimal
    }

    class ServicioTecnico {
        +int InsumoId
        +Insumo Insumo
        +int CantidadInsumo
        +string TipoDescripcion
        +ActualizarTecnico(string nombre, decimal precio, int duracionMinutos, Insumo insumo, int cantidadInsumo) void
        +CalcularCostoInsumo() decimal
        +CalcularComision(decimal montoCobrado, decimal porcentajeBarbero) decimal
    }

    class Cita {
        +int Id
        +int ClienteId
        +int BarberoId
        +int ServicioId
        +DateTime FechaHoraInicio
        +DateTime FechaHoraFin
        +decimal PrecioCobrado
        +EstadoCita Estado
        +Cliente Cliente
        +Barbero Barbero
        +Servicio Servicio
        +SeSolapaCon(DateTime otroInicio, DateTime otroFin) bool
        +Iniciar() void
        +Completar() void
        +Cancelar() void
    }

    class Comision {
        +int Id
        +int CitaId
        +int BarberoId
        +DateTime Fecha
        +decimal MontoServicio
        +decimal CostoInsumo
        +decimal MontoComision
        +EstadoComision Estado
        +Cita Cita
        +Barbero Barbero
        +MarcarComoPagada() void
    }

    class EstadoCita {
        <<enumeration>>
        Pendiente
        EnAtencion
        Completada
        Cancelada
    }

    class EstadoComision {
        <<enumeration>>
        Pendiente
        Pagada
    }

    Servicio <|-- ServicioBasico : hereda
    Servicio <|-- ServicioTecnico : hereda
    ServicioTecnico --> Insumo : consume

    Cliente "1" --> "0..*" Cita : agenda
    Barbero "1" --> "0..*" Cita : atiende
    Servicio "1" --> "0..*" Cita : se realiza en
    Cita --> EstadoCita

    Cita "1" --> "0..1" Comision : genera
    Barbero "1" --> "0..*" Comision : gana
    Comision --> EstadoComision
```

### 2.2 Cómo explicar la POO en la defensa (guía rápida)

1. **¿Dónde hay abstracción, herencia y polimorfismo real?**  
   `Servicio` es una clase **abstracta** con un método `virtual` (`CalcularCostoInsumo()`) y un método `abstract` (`CalcularComision(...)`).  
   - `ServicioBasico` hereda de `Servicio`, deja el costo de insumo en `0` y calcula la comisión sobre el precio completo.  
   - `ServicioTecnico` sobrescribe (`override`) ambos métodos para calcular el costo real del insumo (`CantidadInsumo * Insumo.CostoUnitario`) y restarlo antes de calcular la comisión.  
   Cuando completamos una cita, el código simplemente llama `cita.Servicio.CalcularComision(...)` **sin usar `if` ni `switch`** para preguntar qué tipo de servicio es: C# ejecuta automáticamente la versión correcta (**polimorfismo**).
2. **¿Por qué NO creamos una clase padre `Persona` para `Cliente` y `Barbero`?**  
   Aunque ambos tienen `Nombre`, en nuestro sistema cumplen roles distintos y no comparten métodos polimórficos. La guía de INF512 advierte evitar jerarquías artificiales que no aportan valor real.
3. **¿Dónde hay encapsulación?**  
   Propiedades sensibles como `Insumo.Stock` y `Cita.Estado` tendrán `private set;` para que nadie las cambie a la fuerza desde la interfaz; solo pueden cambiar mediante métodos que validan las reglas (`Descontar()`, `Reponer()`, `Iniciar()`, `Completar()`, `Cancelar()`).

---

## 3. Diagrama de Estados de `Cita` (`RN-02`)

```mermaid
stateDiagram-v2
    [*] --> Pendiente : "Agendar cita"

    Pendiente --> EnAtencion : "Iniciar()"
    Pendiente --> Cancelada : "Cancelar()"

    EnAtencion --> Completada : "Completar() [Stock suficiente]"
    EnAtencion --> Cancelada : "Cancelar()"

    Completada --> [*]
    Cancelada --> [*]
```

---

## 4. Modelo Relacional Inicial — 6 Tablas en 3FN (SQL Server)

```mermaid
erDiagram
    Clientes ||--o{ Citas : "tiene"
    Barberos ||--o{ Citas : "atiende"
    Servicios ||--o{ Citas : "se usa en"
    Insumos ||--o{ Servicios : "consumido por"
    Citas ||--o| Comisiones : "genera"
    Barberos ||--o{ Comisiones : "recibe"

    Clientes {
        int Id PK
        nvarchar Nombre
        nvarchar Telefono
        bit Activo
    }

    Barberos {
        int Id PK
        nvarchar Nombre
        nvarchar Especialidad
        decimal PorcentajeComision
        bit Activo
    }

    Insumos {
        int Id PK
        nvarchar Nombre
        int Stock
        int StockMinimo
        decimal CostoUnitario
        bit Activo
    }

    Servicios {
        int Id PK
        nvarchar Nombre
        decimal Precio
        int DuracionMinutos
        bit Activo
        nvarchar TipoServicio
        int InsumoId FK
        int CantidadInsumo
    }

    Citas {
        int Id PK
        int ClienteId FK
        int BarberoId FK
        int ServicioId FK
        datetime2 FechaHoraInicio
        datetime2 FechaHoraFin
        decimal PrecioCobrado
        int Estado
    }

    Comisiones {
        int Id PK
        int CitaId FK
        int BarberoId FK
        datetime2 Fecha
        decimal MontoServicio
        decimal CostoInsumo
        decimal MontoComision
        int Estado
    }
```

### Reglas de base de datos (SQL Server + EF Core)
- **Herencia en tabla (`TPH`):** EF Core guarda `ServicioBasico` y `ServicioTecnico` en la tabla `Servicios` usando la columna discriminadora `TipoServicio`. Para `ServicioBasico`, `InsumoId` y `CantidadInsumo` quedan en `NULL`.
- **Integridad referencial:** Todas las llaves foráneas usan `DeleteBehavior.Restrict` para no perder historial.
- **Unicidad:** Índice único en `Comisiones(CitaId)` (una cita solo puede generar una comisión) y en `Insumos(Nombre)` y `Servicios(Nombre)`.
- **Tipos exactos:** Montos en `decimal(10,2)`, fechas en `datetime2` y enteros en `int`.

---

## 5. Arquitectura Sencilla del Código

En lugar de usar patrones complejos (repositorios, Unit of Work, fábricas o Strategy), usaremos una estructura limpia de **3 proyectos** fácil de leer y defender por todo el equipo:

```text
EstiloProRD.sln
├── SalonBarberia.Core/          (.NET 10 — Class Library)
│   ├── Dominio/                 (Las 8 clases + 2 enums + Exception simple)
│   ├── Datos/                   (SalonDbContext de EF Core + InicializadorBD con datos de prueba)
│   └── Logica/                  (3 clases directas: CatalogoService, CitaService, ReporteService)
├── SalonBarberia.UI/            (Interfaz gráfica que solo llama a los 3 servicios con try/catch)
├── SalonBarberia.Pruebas/       (.NET 10 — xUnit con pruebas de reglas y casos límite)
├── database/
│   └── crear_bd.sql             (Script SQL para crear/restaurar la BD en cualquier PC)
└── docs/                        (Documentación de hitos, UML y bitácora IA)
```

### Nota práctica sobre la interfaz (UI)
- Aunque se seleccionó **WinUI 3**, la guía (sección 4.4) enumera **Console App, Windows Forms, WPF o Blazor**.
- Si el equipo prefiere código C# más sencillo y directo (arrastrar controles, botones con eventos simples `btnGuardar_Click` y cero complicaciones de empaquetado), **Windows Forms** (o **Console App**) encaja mucho mejor con Programación I y está aprobado explícitamente en la guía. Como toda la lógica estará en `SalonBarberia.Core`, la UI es fácil de elegir antes de programar el Hito 3.

---

## 6. Reparto Sencillo para 3 o 4 Integrantes + Git

| Integrante | Módulo que lidera (código + pruebas) | Si son 3 integrantes |
| :--- | :--- | :--- |
| **Integrante 1** | Clases `Cliente`, `Barbero` + pantallas de Clientes y Barberos | Igual |
| **Integrante 2** | Clases `Insumo`, `Servicio`, `ServicioBasico`, `ServicioTecnico` + pantallas de Servicios e Inventario | Igual |
| **Integrante 3** | Clase `Cita`, `CitaService` (solapamiento, estados y cierre transaccional) + pantalla de Agenda | Asume Comisiones junto con Reportes |
| **Integrante 4** | Clase `Comision`, `SalonDbContext`, `InicializadorBD`, `ReporteService`, `crear_bd.sql` y matriz de pruebas | Se reparte BD con 1 y Reportes/Pruebas con 2 y 3 |

**Reglas simples de Git:**
- Commits pequeños con mensajes claros en español, por ejemplo: `feat: agrega clase ServicioTecnico y calculo de comision`, `fix: valida solapamiento al agendar cita`, `test: prueba bloqueo por falta de stock`.
- Todos los integrantes deben leer y entender `CitaService.CompletarCita(...)` y la jerarquía `Servicio`, porque son las piezas principales de la defensa.
