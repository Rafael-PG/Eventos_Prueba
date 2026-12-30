# Proyecto Eventos — Venta de entradas

Sistema de gestión de eventos y venta de entradas compuesto por una **API REST** protegida con JWT, una **base de datos SQL Server** (con store procedures para las ventas) y una **interfaz web en Razor Pages** que consume la API.

- **Backend / API:** ASP.NET Core Web API (.NET 10), JWT Bearer, Swagger/OpenAPI, Serilog, manejo centralizado de errores con `ProblemDetails`.
- **Web:** ASP.NET Core Razor Pages (.NET 10), autenticación por cookie que reenvía el JWT a la API, Bootstrap 5.3.3 y diseño responsive propio.
- **Datos:** SQL Server / LocalDB, EF Core para consultas y **Dapper** para invocar los store procedures de ventas.
- **Pruebas:** xUnit (31 pruebas unitarias y 13 de integración con API + SQL Server).

---

## Funcionalidades implementadas

### Módulos

| Módulo | Detalle | Dónde |
|---|---|---|
| Autenticación | Login con JWT y roles `Admin` y `Vendedor` | `POST /api/auth/login`, `JwtTokenService`, login web con cookie |
| Eventos | Listado de eventos con datos de ejemplo y cupo calculado | `GET /api/eventos`, seed con 3 eventos, UI `/Eventos` |
| Filtros y paginación | Filtro por nombre, rango de fechas inclusivo, filtro de vendibles y paginación resuelta en base de datos (`OFFSET/FETCH`) | `GET /api/eventos` (`FiltroEventosRequest`, `ResultadoPaginadoDto<EventoDto>`), UI `/Eventos` y `/admin/eventos` |
| Administración de eventos | CRUD para Admin: crear, editar y desactivar (baja lógica) con validaciones de fecha futura y de capacidad frente a entradas vendidas | `POST`/`PUT`/`DELETE /api/eventos`, `EventoService`, UI `/admin/eventos` |
| Registro de ventas | Venta mediante store procedure con control de cupo y cálculo de importe en servidor | `dbo.usp_RegistrarVenta` invocado con Dapper desde `VentaService`; `POST /api/ventas`; UI `/Ventas/Nueva` |
| Anulación de ventas | Anulación lógica una sola vez, devolviendo el cupo; solo `Admin` | `dbo.usp_AnularVenta`; `POST /api/ventas/{id}/anular`; botón en `/Ventas` |
| Gestión de ventas | El Vendedor ve solo sus ventas; el Admin ve todas y puede anular | `GET /api/ventas`, página `/Ventas` |
| Pruebas | 31 pruebas unitarias y 13 de integración (API + SQL Server) | `tests/Eventos.UnitTests`, `tests/Eventos.IntegrationTests` (`dotnet test`) |
| Documentación de la API | Swagger/OpenAPI en `/swagger` (entorno Development) con Authorize para Bearer | Swashbuckle |
| Errores y logs | Manejo centralizado con `ProblemDetails` y `traceId`; Serilog a consola y archivo rotativo diario | `ManejadorErroresMiddleware`, `src/Eventos.Api/logs/` |

La interfaz web incluye la pantalla de **ventas** (el Vendedor ve sus propias ventas y el Admin ve todas y puede anular) y la de **administración de eventos** para el Admin (crear, editar y desactivar) para operar las reglas de negocio de roles desde el navegador.

### Aspectos técnicos

| Aspecto | Implementación |
|---|---|
| DTOs sin exponer entidades | `Eventos.Application/DTOs`; los controladores solo devuelven DTOs |
| Roles en los endpoints | `[Authorize(Roles = "...")]` en `EventosController` y `VentasController` |
| Filtros y paginación | `IQueryable` con filtros SQL, `CountAsync`, `OrderBy(FechaCelebracion).ThenBy(Id)` y `Skip/Take` → `OFFSET/FETCH`; no se pagina en memoria |
| Verbos y códigos HTTP justificados | Ver [Endpoints y códigos HTTP](#endpoints-de-la-api) |
| Programación asíncrona | Todo el flujo usa `async/await` con `CancellationToken` (sin `.Result` ni `.Wait()`) |
| Scripts de base de datos | `database/01_schema.sql`, `02_stored_procedures.sql`, `03_seed.sql` |
| Datos de ejemplo | `database/03_seed.sql`: 1 Admin, 2 Vendedores y 3 eventos (activo con cupo 5, inactivo y con fecha pasada) |
| Store procedures sin SQL dinámico | `usp_RegistrarVenta` / `usp_AnularVenta` con Dapper y parámetros tipados |
| Interfaz de usuario | Diseño responsive propio con Bootstrap 5.3.3 y tipografía local: login dividido, tarjetas de evento tipo boletería con cupo y estado, filtros y paginador, administración de eventos, formulario de venta con resumen en vivo y tablas que se apilan en móvil; los avisos muestran el éxito o el detalle del error de la API |
| Secretos y archivos generados | `.gitignore` cubre `bin/`, `obj/`, `.vs/`, `logs/`, `*.user`, `appsettings.*.Local.json` y `.env`; `Jwt:Key` se guarda en **user-secrets** |

### Reglas de negocio

| Regla | Implementación |
|---|---|
| Evento: nombre, fecha, precio, capacidad total y estado (Activo/Inactivo) | Tabla `dbo.Eventos` con restricciones `CHECK`; validaciones también en los DTOs y en `EventoService` |
| Admin crea y edita eventos; el evento nuevo nace `Activo` y con fecha futura | `POST /api/eventos` valida fecha > ahora y crea en estado `Activo`; `PUT /api/eventos/{id}` actualiza nombre, fecha, precio y capacidad |
| La capacidad de un evento no puede quedar por debajo de las entradas ya vendidas | `PUT /api/eventos/{id}` bloquea la fila del evento con `UPDLOCK, HOLDLOCK`, suma las ventas `Confirmada` y responde `409 CAPACIDAD_MENOR_A_VENDIDAS` si la nueva capacidad es menor |
| Filtros y paginación de eventos | `GET /api/eventos` filtra en SQL por nombre, por rango de fechas inclusivo por día y por `soloVendibles`; ordena por fecha e id, pagina con `OFFSET/FETCH` y devuelve `totalRegistros`/`totalPaginas`; `fechaDesde > fechaHasta` responde `400 DATOS_INVALIDOS` |
| Desactivar un evento es una baja lógica | `DELETE /api/eventos/{id}` cambia `Estado` a `Inactivo` sin borrar el registro ni sus ventas; es idempotente (repetir la llamada responde `204`) |
| Venta: evento, cantidad, importe total, vendedor y fecha | Tabla `dbo.Ventas`; `ImporteTotal` y `FechaVenta` calculados/registrados por el servidor |
| Una venta se anula una sola vez y devuelve el cupo; sin borrado físico | Actualización lógica `Estado = 'Anulada'` con `FechaAnulacion` y `AnuladaPorUsuarioId`; la condición `Estado = 'Confirmada'` en el `UPDATE` garantiza una sola anulación |
| Admin administra eventos y anula ventas; Vendedor consulta eventos, vende y ve sus ventas | Endpoints con roles; Web también muestra/oculta acciones según rol; reglas reforzadas en API y UI |
| El importe lo calcula el servidor e ignora cualquier total del cliente | El body de `POST /api/ventas` solo acepta `eventoId` y `cantidad`; el SP calcula `precio * cantidad` |
| El vendedor es el usuario del token, no se acepta `VendedorId` del cliente | `vendedorId` se extrae del claim `sub` del JWT |
| Capacidad vigente = ventas confirmadas; las anuladas ya no ocupan cupo | Cupo calculado como `CapacidadTotal - SUM(Cantidad WHERE Estado = 'Confirmada')` |
| El Vendedor solo ve sus ventas; Admin es el único que ve todas | `VentasController` filtra por `vendedorId` del token si el rol es Vendedor; Admin no filtra |

---

## Stack y arquitectura

```
Navegador
   │  HTTP (cookie Eventos.Web.Auth)
   ▼
Eventos.Web (Razor Pages, :5081)
   │  HTTP + Authorization: Bearer <JWT>  (BearerTokenHandler)
   ▼
Eventos.Api (ASP.NET Core Web API, :5080)
   │
   ├── EF Core  ──► SQL Server (lecturas: eventos, ventas, usuarios)
   └── Dapper   ──► dbo.usp_RegistrarVenta / dbo.usp_AnularVenta (transaccionales)
```

Capas de la solución:

| Proyecto | Responsabilidad |
|---|---|
| `Eventos.Domain` | Entidades (`Evento`, `Usuario`, `Venta`) y enums (`EstadoEvento`, `EstadoVenta`, `RolUsuario`) |
| `Eventos.Application` | DTOs, interfaces de servicios, `Resultado<T>` y catálogo `CodigosResultado` |
| `Eventos.Infrastructure` | `ApplicationDbContext`, configuraciones EF Core, `AuthService`, `JwtTokenService`, `EventoService`, `VentaService` (Dapper) |
| `Eventos.Api` | Controladores REST, autenticación JWT, Swagger, Serilog, middleware de errores |
| `Eventos.Web` | Razor Pages, autenticación por cookie, `EventosApiClient` tipado, `BearerTokenHandler` |
| `tests/Eventos.UnitTests` | Pruebas unitarias xUnit (29 casos) |
| `tests/Eventos.IntegrationTests` | Pruebas de integración xUnit con `WebApplicationFactory` y SQL Server de prueba (12 casos) |
| `database/` | Scripts SQL idempotentes: esquema, store procedures y seed |

### Estructura de carpetas

```
EventosTickets.sln
README.md
database/
  01_schema.sql
  02_stored_procedures.sql
  03_seed.sql
src/
  Eventos.Domain/
  Eventos.Application/
  Eventos.Infrastructure/
  Eventos.Api/
  Eventos.Web/
tests/
  Eventos.UnitTests/
  Eventos.IntegrationTests/
```

---

## Requisitos previos

- **.NET SDK 10** (la solución apunta a `net10.0`). Verificar con `dotnet --version`.
- **SQL Server** accesible. En Windows lo más simple es **SQL Server Express LocalDB** (incluido con Visual Studio / SQL Server Express). También funciona SQL Server Express o un contenedor, ajustando la cadena de conexión.
- **`sqlcmd`** para ejecutar los scripts SQL (o ejecutarlos desde SSMS / Azure Data Studio).
- Opcional: **Git** para clonar.
- No se requiere Node.js ni compilación de frontend: la UI es Razor Pages con Bootstrap incluido en `wwwroot/lib`.

> La configuración por defecto (`src/Eventos.Api/appsettings.json`) usa:
> `Server=(localdb)\MSSQLLocalDB;Database=EventosDb;Trusted_Connection=True;TrustServerCertificate=True;`
> Si usas otra instancia (por ejemplo `localhost,1433` con usuario/contraseña), cambia `ConnectionStrings:EventosDb` en ese archivo o mediante variable de entorno `ConnectionStrings__EventosDb`.

---

## Puesta en marcha desde cero

Todos los comandos se ejecutan desde la raíz del repositorio (`Eventos_Prueba`).

### 1. Clonar y restaurar

```powershell
git clone https://github.com/Rafael-PG/Eventos_Prueba.git
cd Eventos_Prueba
dotnet restore EventosTickets.sln
```

### 2. Crear la base de datos, store procedures y datos de prueba

Los tres scripts son **idempotentes**: pueden ejecutarse varias veces sin duplicar datos ni perder información. El orden importa:

```powershell
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -i database\01_schema.sql
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -i database\02_stored_procedures.sql
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -i database\03_seed.sql
```

- `-E` usa autenticación de Windows. Para autenticación SQL usa `-U usuario -P contraseña` y el `-S` de tu instancia.
- `01_schema.sql` crea `EventosDb` y las tablas `Usuarios`, `Eventos`, `Ventas` con PK, FK, `UNIQUE`, `CHECK` e índices.
- `02_stored_procedures.sql` crea `dbo.usp_RegistrarVenta` y `dbo.usp_AnularVenta` (`CREATE OR ALTER`).
- `03_seed.sql` inserta usuarios y eventos solo si no existen. Las fechas de los eventos son **relativas al momento de ejecución en hora de Perú**: el activo es futuro (+30 días), el inactivo es futuro (+45 días) y el de fecha pasada es -15 días.

### 3. Configurar la clave JWT con user-secrets

La clave de firma **no está en el repositorio**. En desarrollo se configura en el almacén local de secretos del proyecto API (en Windows queda en `%APPDATA%\Microsoft\UserSecrets\...`, fuera de git):

```powershell
dotnet user-secrets set "Jwt:Key" "una-clave-larga-y-aleatoria-de-al-menos-32-caracteres-2026" --project src\Eventos.Api
```

- Usa una clave propia de **mínimo 32 caracteres** (se usa HS256). Ejemplo para generar una aleatoria:

  ```powershell
  $bytes = New-Object byte[] 48
  [System.Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
  $key = [Convert]::ToBase64String($bytes)
  dotnet user-secrets set "Jwt:Key" $key --project src\Eventos.Api
  ```

- El proyecto tiene `UserSecretsId` en `Eventos.Api.csproj`, por lo que `WebApplication.CreateBuilder` carga el secreto automáticamente en `Development`.
- Si falta `Jwt:Key`, la API falla al iniciar con un mensaje que indica este comando.
- Alternativa sin user-secrets: variable de entorno `Jwt__Key` o un `appsettings.Development.Local.json` (ya ignorado por `.gitignore`).
- En `appsettings.json` solo quedan valores no secretos: `Jwt:Issuer`, `Jwt:Audience` y `Jwt:ExpirationMinutes` (60).

### 4. Levantar la API

```powershell
dotnet run --project src\Eventos.Api --launch-profile http
```

- API: <http://localhost:5080>
- Swagger UI: <http://localhost:5080/swagger>

### 5. Levantar la Web (en otra terminal)

```powershell
dotnet run --project src\Eventos.Web --launch-profile http
```

- Web: <http://localhost:5081>
- La URL de la API se configura en `src/Eventos.Web/appsettings.json` → `Api:BaseUrl` (por defecto `http://localhost:5080`).

> La API solo aplica `UseHttpsRedirection` fuera de `Development`: en local la Web llama a la API por HTTP y la redirección a HTTPS no debe interferir con el header `Authorization`. En producción debe publicarse tras HTTPS.
> La Web sí usa `UseHttpsRedirection`; con el perfil `http` simplemente muestra un aviso y atiende en HTTP para desarrollo local.

### 6. Ejecutar las pruebas

```powershell
dotnet test tests\Eventos.UnitTests\Eventos.UnitTests.csproj
dotnet test tests\Eventos.IntegrationTests\Eventos.IntegrationTests.csproj
```

Resultado esperado: **31 pruebas unitarias + 13 de integración = 44 pruebas superadas, 0 erróneas**. También se pueden ejecutar todas juntas con `dotnet test EventosTickets.sln`.

Las pruebas de integración levantan la API en memoria con `WebApplicationFactory` y usan una base local separada, `EventosDb_IntegrationTests`, que se crea desde los mismos scripts de `database/` y se restablece al seed antes de cada prueba; no modifican `EventosDb`. Asumen LocalDB `(localdb)\MSSQLLocalDB` con autenticación de Windows, igual que la configuración por defecto de `appsettings.json`.

---

## Usuarios de prueba

| Nombre | Email | Contraseña | Rol |
|---|---|---|---|
| Administrador | `admin@gmail.com` | `Admin123.` | `Admin` |
| Vendedor Uno | `vendedor@gmail.com` | `Vendedor123.` | `Vendedor` |
| Vendedor Dos | `vendedor2@gmail.com` | `Vendedor123.` | `Vendedor` |

Las contraseñas se guardan **hasheadas con PBKDF2** (`PasswordHasher<Usuario>` de `Microsoft.AspNetCore.Identity`), nunca en texto plano. `SeedPasswordTests` verifica que los hashes del seed correspondan a estas contraseñas y rechacen contraseñas incorrectas.

### Eventos de prueba (seed)

| Id | Nombre | Fecha | Precio | Capacidad | Estado | Uso para probar |
|---|---|---|---|---|---|---|
| 1 | Concierto de Guns N' Roses | +30 días (futura) | 50.00 | 5 | Activo | Ventas exitosas y control de cupo |
| 2 | Festival de Teatro | +45 días (futura) | 35.00 | 100 | Inactivo | Rechazo `EVENTO_INACTIVO` |
| 3 | Conferencia de Tecnología | -15 días (pasada) | 20.00 | 50 | Activo | Rechazo `EVENTO_FINALIZADO` |

> Si pasa el tiempo y el evento 1 deja de ser futuro, el seed no lo actualiza (es idempotente por nombre); para reiniciar datos de prueba se puede borrar la base y volver a ejecutar los scripts, o actualizar la fecha manualmente.
> El Vendedor solo ve en el listado los eventos **activos, futuros y con cupo disponible** (`soloVendibles=true`), por lo que con el seed ve únicamente el evento 1. El Admin ve los tres.

---

## Interfaz web

| Ruta | Acceso | Descripción |
|---|---|---|
| `/` | Público | Página de inicio con accesos a login/eventos |
| `/Account/Login` | Anónimo | Login contra la API; crea la cookie `Eventos.Web.Auth` (1 hora) con los roles y el JWT |
| `/Account/Logout` | Autenticado | POST que cierra la sesión de cookie |
| `/Account/AccessDenied` | Autenticado | Página de acceso denegado cuando un rol intenta una acción no permitida |
| `/Eventos` | Admin y Vendedor | Listado paginado de eventos con filtros por nombre y rango de fechas: Admin ve todos (con acceso a "Administrar eventos"); Vendedor solo los vendibles y con botón "Vender" |
| `/admin/eventos` | Solo Admin | Administración de eventos: listado completo paginado con filtros y botones "Editar" y "Desactivar" (desactivación lógica con confirmación) |
| `/admin/eventos/editar` | Solo Admin | Formulario para crear un evento nuevo o editar uno existente (`?id=`): nombre, fecha futura, precio y capacidad; muestra las entradas vendidas al editar |
| `/Ventas/Nueva` | Solo Vendedor | Formulario de venta (evento + cantidad), con preselección por `?eventoId=` y avisos de éxito/error |
| `/Ventas` | Admin y Vendedor | "Mis ventas" para Vendedor (solo las suyas); "Ventas" para Admin (todas, con botón "Anular" solo en ventas confirmadas). Las fechas de venta y anulación se muestran en hora de Perú |

La interfaz usa un estilo visual propio de boletería: navbar oscura fija, tipografía local Archivo, azul cobalto como color principal y un acento amarillo tipo ticket. Las tarjetas de evento muestran recuadro de fecha, estado (`Disponible`, `Agotado`, `Finalizado`, `Inactivo`), barra de cupo y la acción que corresponde al rol (`Vender entrada` o `Gestionar`). El login es una vista dividida con credenciales de demostración y el formulario de venta combina el formulario con un panel oscuro de resumen.

Comportamiento responsive y accesible:

- Debajo de `992px` el menú se colapsa y las tablas con `.table-stack` se convierten en tarjetas usando el atributo `data-label` de cada celda; los botones principales tienen un área táctil de al menos 44px de alto.
- Filtros, paginador, tarjetas y formularios pasan a una columna en móvil sin desbordamiento horizontal; el paginador conserva los filtros en la URL.
- Incluye enlace "Saltar al contenido", foco visible, `aria-current` en navegación y paginador, barras de cupo con `role="progressbar"` y tablas con `caption` y `scope`.
- El resumen de venta (`wwwroot/js/site.js`) actualiza evento, precio, cantidad, total estimado y entradas disponibles al cambiar la selección o la cantidad. Es solo informativo y no bloquea el envío: la API sigue validando cupo, estado y fecha, y calculando el importe.

Flujo de autenticación web:

1. El formulario de login llama a `POST /api/auth/login` con `EventosApiClient`.
2. La Web guarda en la cookie los claims del usuario (`NameIdentifier`, `Name`, `Email`, `Role`) y el claim `access_token` con el JWT.
3. `BearerTokenHandler` (DelegatingHandler) lee `access_token` de la cookie y lo añade como `Authorization: Bearer <token>` en cada llamada a la API.
4. Al anular, el handler `OnPostAnularAsync` de `/Ventas` verifica `User.IsInRole("Admin")` (si no, `Forbid()` → `AccessDenied`), llama a `POST /api/ventas/{id}/anular` y muestra el resultado con `TempData` (patrón PRG).
5. La UI solo muestra el botón "Anular" al Admin, pero la seguridad real está en la API: un Vendedor con token que llame directo recibe `403`.
6. De forma análoga, `/admin/eventos` y `/admin/eventos/editar` tienen `[Authorize(Roles = "Admin")]` y sus handlers verifican el rol antes de llamar a la API; el enlace "Administrar eventos" solo se muestra al Admin. Un Vendedor que entre por URL es redirigido a `/Account/AccessDenied`.

Mensajes al Vendedor en el formulario de venta:

- **Éxito:** alerta verde con `Venta #N registrada: X entrada(s) para "Evento". Importe total: ...` y enlace "Ver mis ventas".
- **Fallo:** alerta roja con el `detail` del `ProblemDetails` de la API (por ejemplo `No hay entradas suficientes. Disponibles: 3.`), sin perder lo escrito en el formulario.

---

## Endpoints de la API

- Base local: `http://localhost:5080`
- Formato: JSON en `camelCase`; los enums se serializan como texto (`"Admin"`, `"Activo"`, `"Confirmada"`, ...).
- Autenticación: `Authorization: Bearer <token>`.
- Errores: `application/problem+json` (`ProblemDetails`) con campos extra `codigo` y `traceId` (excepto validación automática de modelo de `[ApiController]`, que devuelve el formato estándar de validación).

### Resumen

| Método | Ruta | Roles | Éxito | Errores posibles |
|---|---|---|---|---|
| `POST` | `/api/auth/login` | Anónimo | `200` `LoginResponse` | `400` (formato inválido), `401` `CREDENCIALES_INVALIDAS` |
| `GET` | `/api/auth/me` | Autenticado | `200` `UsuarioSesionDto` | `401` |
| `GET` | `/api/eventos?soloVendibles=false&nombre=&fechaDesde=&fechaHasta=&pagina=1&tamanoPagina=10` | Admin, Vendedor | `200` `ResultadoPaginadoDto<EventoDto>` | `400` (validación o `DATOS_INVALIDOS`), `401`, `403` |
| `GET` | `/api/eventos/{id}` | Admin, Vendedor | `200` `EventoDto` | `401`, `403`, `404` `EVENTO_NO_ENCONTRADO` |
| `POST` | `/api/eventos` | Solo Admin | `201` `EventoDto` + `Location` | `400`, `401`, `403` |
| `PUT` | `/api/eventos/{id}` | Solo Admin | `200` `EventoDto` | `400`, `401`, `403`, `404` `EVENTO_NO_ENCONTRADO`, `409` `CAPACIDAD_MENOR_A_VENDIDAS` |
| `DELETE` | `/api/eventos/{id}` | Solo Admin | `204` (sin cuerpo) | `401`, `403`, `404` `EVENTO_NO_ENCONTRADO` |
| `GET` | `/api/ventas` | Admin, Vendedor | `200` `VentaDto[]` | `401`, `403` |
| `GET` | `/api/ventas/{id}` | Admin, Vendedor | `200` `VentaDto` | `401`, `403`, `404` `VENTA_NO_ENCONTRADA` |
| `POST` | `/api/ventas` | Solo Vendedor | `201` `VentaDto` + `Location` | `400`, `401`, `403`, `404` `EVENTO_NO_ENCONTRADO`, `409` `EVENTO_INACTIVO` / `EVENTO_FINALIZADO` / `SIN_CUPO` |
| `POST` | `/api/ventas/{id}/anular` | Solo Admin | `200` `VentaDto` | `401`, `403`, `404` `VENTA_NO_ENCONTRADA`, `409` `VENTA_YA_ANULADA` |

Cualquier endpoint puede devolver `500` ante un error no controlado (`ERROR_INTERNO`).

### Parámetros de `GET /api/eventos`

- `soloVendibles` (opcional, por defecto `false`): con `true` devuelve solo eventos `Activo`, con fecha futura y cupo disponible (`CapacidadTotal > ventas Confirmada`).
- `nombre` (opcional): búsqueda parcial (`LIKE`) sobre `Nombre`, recortando espacios; la comparación de mayúsculas/minúsculas depende de la collation de SQL Server (sin distinción con la collation por defecto).
- `fechaDesde` / `fechaHasta` (opcional, formato `yyyy-MM-dd`): rango inclusivo por día: `FechaCelebracion >= fechaDesde 00:00` y `FechaCelebracion < fechaHasta + 1 día`. Si `fechaDesde > fechaHasta` responde `400 DATOS_INVALIDOS`.
- `pagina` (opcional, por defecto `1`, mínimo `1`) y `tamanoPagina` (opcional, por defecto `10`, entre `1` y `50`). Fuera de rango lo rechaza la validación automática con `400`.
- Orden: `FechaCelebracion` ascendente y, para desempatar, `Id`. La paginación se resuelve en SQL con `OFFSET/FETCH`; si la página supera `totalPaginas`, devuelve `items: []` con los totales reales.
- Respuesta: `{ items, pagina, tamanoPagina, totalRegistros, totalPaginas }` (`totalPaginas` es `0` cuando no hay coincidencias).
- La Web envía `soloVendibles=true` para Vendedor y `false` para Admin; el filtro de nombre/fechas y la página se conservan en la URL (`?nombre=...&fechaDesde=...&fechaHasta=...&pagina=...`).

### Por qué se eligió cada verbo y código HTTP

- **`200 OK`**: lecturas exitosas, login, actualización de evento (`PUT /api/eventos/{id}`) y anulación exitosa. En `POST /api/auth/login` no se crea un recurso persistente (el token es una credencial), por eso 200 y no 201. En la anulación se devuelve la venta actualizada para que el cliente tenga el nuevo estado sin otra llamada.
- **`201 Created`**: `POST /api/ventas` crea una venta y `POST /api/eventos` crea un evento; se devuelve el recurso creado y la cabecera `Location` (`/api/ventas/{id}` o `/api/eventos/{id}`).
- **`204 No Content`**: `DELETE /api/eventos/{id}` desactiva el evento y no devuelve cuerpo. Es idempotente: si el evento ya estaba `Inactivo` vuelve a responder `204`; si no existe, `404`.
- **`400 Bad Request`**: el cliente envió datos inválidos o mal formados: JSON inválido, `eventoId`/`cantidad` fuera de rango (`[Range(1, ...)]` en `CrearVentaRequest`), email con formato inválido en login, datos inválidos al crear/editar eventos (nombre vacío, precio o capacidad no positivos, fecha faltante) o fecha de celebración no futura (`DATOS_INVALIDOS`), parámetros de filtro/paginación inválidos (`pagina` menor que 1, `tamanoPagina` fuera de 1..50, fechas mal formadas) o rango de fechas invertido (`DATOS_INVALIDOS`), o el código `DATOS_INVALIDOS` del store procedure.
- **`401 Unauthorized`**: no hay token, el token es inválido o expiró (`NO_AUTENTICADO`), o las credenciales de login son incorrectas (`CREDENCIALES_INVALIDAS`). En el login se usa 401 porque la autenticación falló.
- **`403 Forbidden`**: el usuario está autenticado pero su rol no permite la acción (`SIN_PERMISO`): un Admin intenta crear una venta, o un Vendedor intenta anular o crear/editar/desactivar eventos. Es 403 y no 401 porque la identidad sí es válida; lo que falta es permiso.
- **`404 Not Found`**: el recurso no existe (`EVENTO_NO_ENCONTRADO`, `VENTA_NO_ENCONTRADA`). En `GET /api/ventas/{id}` un Vendedor que pide una venta ajena recibe `404` (y no `403`) para no revelar si el id existe; además, `ventaId` inexistente al anular o `eventoId` inexistente al editar/desactivar también es `404`.
- **`409 Conflict`**: la petición es válida pero choca con el estado actual del recurso/regla de negocio:
  - `EVENTO_INACTIVO`: el evento está en estado `Inactivo`.
  - `EVENTO_FINALIZADO`: la fecha de celebración ya pasó.
  - `SIN_CUPO`: la cantidad solicitada supera las entradas disponibles.
  - `VENTA_YA_ANULADA`: la venta ya había sido anulada (solo se permite una vez).
  - `CAPACIDAD_MENOR_A_VENDIDAS`: al editar un evento se intenta fijar una capacidad menor a las entradas ya vendidas (confirmadas).
- **`500 Internal Server Error`**: error inesperado no controlado; el middleware registra el error con Serilog y responde `ProblemDetails` con `codigo = "ERROR_INTERNO"` y `traceId` para correlacionar con los logs, sin filtrar detalles internos.
- **Verbos:** se usan `GET` para consultas idempotentes, `POST` para crear recursos (`/api/ventas`, `/api/eventos`) y para la acción de anular (`POST /api/ventas/{id}/anular`), ya que la anulación es una **transición de estado/acción** sobre un subrecurso, no un reemplazo completo (`PUT`) ni un borrado físico; `PUT /api/eventos/{id}` reemplaza los datos editables del evento; `DELETE /api/eventos/{id}` desactiva lógicamente el evento (no borra el registro ni sus ventas), por eso se usa `DELETE` aunque el estado resultante sea `Inactivo`.

### Formato de los DTOs

```jsonc
// LoginRequest
{ "email": "admin@gmail.com", "password": "Admin123." }

// LoginResponse
{
  "token": "eyJhbGciOiJIUzI1NiIs...",
  "expiraEnUtc": "2026-12-30T05:00:00Z",
  "usuario": { "id": 1, "nombre": "Administrador", "email": "admin@gmail.com", "rol": "Admin" }
}

// EventoDto
{
  "id": 1, "nombre": "Concierto de Guns N' Roses",
  "fechaCelebracion": "2027-01-29T03:14:13",
  "precioEntrada": 50.00, "capacidadTotal": 5,
  "entradasVendidas": 2, "entradasDisponibles": 3, "estado": "Activo"
}

// ResultadoPaginadoDto<EventoDto> (GET /api/eventos)
{
  "items": [
    {
      "id": 1, "nombre": "Concierto de Guns N' Roses",
      "fechaCelebracion": "2027-01-29T03:14:13",
      "precioEntrada": 50.00, "capacidadTotal": 5,
      "entradasVendidas": 2, "entradasDisponibles": 3, "estado": "Activo"
    }
  ],
  "pagina": 1,
  "tamanoPagina": 10,
  "totalRegistros": 1,
  "totalPaginas": 1
}

// CrearEventoRequest y ActualizarEventoRequest (mismo body)
{
  "nombre": "Concierto de prueba",
  "fechaCelebracion": "2027-02-15T20:00:00",
  "precioEntrada": 50.00,
  "capacidadTotal": 100
}

// CrearVentaRequest (único body aceptado; no se aceptan importe ni vendedorId)
{ "eventoId": 1, "cantidad": 2 }

// VentaDto
{
  "id": 3, "eventoId": 1, "eventoNombre": "Concierto de Guns N' Roses",
  "vendedorId": 2, "vendedorNombre": "Vendedor Uno",
  "cantidad": 2, "importeTotal": 100.00,
  "fechaVenta": "2026-12-30T03:54:10", "estado": "Confirmada", "fechaAnulacion": null
}
```

Las fechas de celebración (`fechaCelebracion`) se expresan como hora local de Perú sin offset; `fechaVenta` y `fechaAnulacion` se almacenan y devuelven en UTC. La Web convierte estas últimas a hora de Perú al mostrarlas en `/Ventas`.

Comportamiento por rol en consultas:

- `GET /api/ventas` y `GET /api/ventas/{id}`: si el rol es `Vendedor`, se filtra por el `sub` del token (solo ve sus propias ventas); si es `Admin`, no se filtra (ve todas).
- `GET /api/eventos`: devuelve un `ResultadoPaginadoDto<EventoDto>` ordenado por `FechaCelebracion` e `Id`; acepta `soloVendibles`, `nombre`, `fechaDesde`, `fechaHasta`, `pagina` y `tamanoPagina`. Con `soloVendibles=true` devuelve solo eventos `Activo`, con fecha futura y cupo disponible. La Web envía `true` para Vendedor y `false` para Admin.
- `POST /api/eventos` crea el evento siempre en estado `Activo` (no se recibe `Estado` desde el cliente); `PUT /api/eventos/{id}` actualiza nombre, fecha, precio y capacidad sin cambiar el estado; `DELETE /api/eventos/{id}` lo pasa a `Inactivo`.
- `entradasVendidas` / `entradasDisponibles`: se calculan en la consulta a partir de las ventas `Confirmada` (las `Anulada` no ocupan cupo).

---

## Cómo obtener un token

### Opción A: Swagger

1. Levantar la API en Development (ver pasos anteriores).
2. Abrir <http://localhost:5080/swagger>.
3. Ejecutar `POST /api/auth/login` con un usuario de prueba y copiar el campo `token` de la respuesta.
4. Pulsar **Authorize**, pegar el token (sin la palabra `Bearer`) y autorizar. Desde ahí se pueden probar los demás endpoints.

### Opción B: curl (Git Bash / Linux / macOS)

```bash
curl -s -X POST http://localhost:5080/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email":"vendedor@gmail.com","password":"Vendedor123."}'
```

Copiar el valor de `token` y usarlo:

```bash
TOKEN="eyJhbGciOiJIUzI1NiIs..."
ADMIN_TOKEN="eyJhbGciOiJIUzI1NiIs..."

# Listar eventos vendibles paginados (página 1, 10 por página)
curl -s "http://localhost:5080/api/eventos?soloVendibles=true&pagina=1&tamanoPagina=10" \
  -H "Authorization: Bearer $TOKEN"

# Buscar por nombre y rango de fechas inclusivo (Admin)
curl -s "http://localhost:5080/api/eventos?nombre=concierto&fechaDesde=2027-01-01&fechaHasta=2027-01-31&pagina=1&tamanoPagina=5" \
  -H "Authorization: Bearer $ADMIN_TOKEN"

# Registrar una venta (Vendedor) — ver cabecera Location y código 201
curl -i -X POST http://localhost:5080/api/ventas \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{"eventoId":1,"cantidad":2}'

# Anular la venta id 1 (Admin)
curl -i -X POST http://localhost:5080/api/ventas/1/anular \
  -H "Authorization: Bearer $ADMIN_TOKEN"
```

### Opción C: PowerShell

```powershell
$login = Invoke-RestMethod -Uri 'http://localhost:5080/api/auth/login' `
  -Method Post -ContentType 'application/json' `
  -Body (@{ email = 'vendedor@gmail.com'; password = 'Vendedor123.' } | ConvertTo-Json)
$token = $login.token

$venta = Invoke-RestMethod -Uri 'http://localhost:5080/api/ventas' `
  -Method Post -ContentType 'application/json' `
  -Headers @{ Authorization = "Bearer $token" } `
  -Body (@{ eventoId = 1; cantidad = 2 } | ConvertTo-Json)
$venta | ConvertTo-Json
```

El token tiene una vigencia de **60 minutos** (`Jwt:ExpirationMinutes`), firmado con HMAC-SHA256. Claims incluidos: `sub` (id del usuario), `email`, `name`, `role`, `jti`.

---

## Cómo se llama al store procedure desde .NET

Las lecturas usan EF Core; el **registro y la anulación de ventas** se hacen exclusivamente con store procedures de SQL Server invocados con **Dapper** (`CommandType.StoredProcedure`), sin SQL dinámico y con parámetros tipados.

En `src/Eventos.Infrastructure/Services/VentaService.cs`:

```csharp
public async Task<Resultado<VentaDto>> RegistrarAsync(
    CrearVentaRequest request, int vendedorId, CancellationToken cancellationToken = default)
{
    var connection = _context.Database.GetDbConnection();

    var comando = new CommandDefinition(
        "dbo.usp_RegistrarVenta",
        new
        {
            EventoId = request.EventoId,
            VendedorId = vendedorId,       // sale del claim sub del JWT
            Cantidad = request.Cantidad
        },
        commandType: CommandType.StoredProcedure,
        cancellationToken: cancellationToken);

    var sp = await connection.QuerySingleAsync<SpVentaResultado>(comando);

    if (sp.Codigo != CodigosResultado.Ok)
        return Resultado<VentaDto>.Error(sp.Codigo, sp.Mensaje);

    var venta = await ObtenerPorIdAsync(sp.VentaId!.Value, null, cancellationToken);
    return Resultado<VentaDto>.Ok(venta!, sp.Mensaje);
}
```

Para anular se usa el mismo patrón con `dbo.usp_AnularVenta` y los parámetros `VentaId` y `UsuarioId` (el admin del token). El store procedure devuelve un resultado uniforme (`Codigo`, `Mensaje`, `VentaId`, `ImporteTotal`, `EntradasDisponibles`) que `VentaService` convierte en `Resultado<T>` y `VentasController` mapea a códigos HTTP.

### Qué hacen los store procedures

**`dbo.usp_RegistrarVenta`**

1. Valida `Cantidad > 0` (`DATOS_INVALIDOS`).
2. Abre transacción y bloquea la fila del evento con `SELECT ... FROM dbo.Eventos WITH (UPDLOCK, HOLDLOCK)`. Si dos ventas del mismo evento llegan al mismo tiempo, la segunda espera y lee el cupo ya actualizado por la primera: no se puede sobrevender.
3. Valida que el evento exista (`EVENTO_NO_ENCONTRADO`), esté `Activo` (`EVENTO_INACTIVO`) y que su fecha sea futura comparándola con la hora actual de Perú (`EVENTO_FINALIZADO`).
4. Calcula `@Vendidas = SUM(Cantidad)` solo de ventas `Confirmada`; `@Disponibles = CapacidadTotal - @Vendidas`. Si `@Cantidad > @Disponibles` devuelve `SIN_CUPO` con el detalle de disponibles.
5. Calcula `@Importe = PrecioEntrada * @Cantidad` en el servidor, inserta la venta en estado `Confirmada` y confirma la transacción. Devuelve `OK` y las entradas restantes.

**`dbo.usp_AnularVenta`**

1. Busca la venta; si no existe devuelve `VENTA_NO_ENCONTRADA`.
2. Bloquea el evento con el mismo orden que `usp_RegistrarVenta` (`UPDLOCK, HOLDLOCK`) para evitar interbloqueos y mantener la consistencia del cupo.
3. Ejecuta `UPDATE dbo.Ventas SET Estado = 'Anulada', FechaAnulacion = SYSUTCDATETIME(), AnuladaPorUsuarioId = @UsuarioId WHERE Id = @VentaId AND Estado = 'Confirmada'`. `FechaAnulacion` queda en UTC y `/Ventas` la convierte a hora de Perú. Si `@@ROWCOUNT = 0`, la venta ya estaba anulada → `VENTA_YA_ANULADA`.
4. Recalcula las entradas disponibles del evento (la venta anulada deja de sumar) y devuelve `OK`.

Ambos usan `SET NOCOUNT ON; SET XACT_ABORT ON;`, `BEGIN TRY/BEGIN CATCH` con `ROLLBACK` y `THROW` ante errores inesperados. No hay SQL construido por concatenación ni `EXEC` con cadenas.

---

## Decisiones tomadas

- **Arquitectura en capas** (`Domain` → `Application` → `Infrastructure` → `Api`/`Web`), con interfaces en `Application` e implementaciones en `Infrastructure`. Los controladores no conocen EF Core ni Dapper.
- **EF Core para consultas y Dapper para store procedures**: las lecturas se expresan con LINQ (`AsNoTracking`) y las operaciones críticas de venta/anulación se delegan a SQL Server para que la transacción, el bloqueo y la validación de cupo vivan en la base de datos.
- **Filtros y paginación en base de datos**: `GET /api/eventos` construye un `IQueryable` con filtros SQL (`LIKE` para nombre, rangos para fechas y subconsulta de cupo para `soloVendibles`), cuenta con `CountAsync` y pagina con `OrderBy(FechaCelebracion).ThenBy(Id).Skip(...).Take(...)`, que EF Core traduce a `OFFSET/FETCH`. No se cargan todos los eventos para paginar en memoria; el sobre `ResultadoPaginadoDto` incluye `totalRegistros` y `totalPaginas`. Las fechas se reciben como `DateOnly` y se comparan por día completo; un rango invertido se rechaza con `400 DATOS_INVALIDOS`.
- **Zona horaria**: las fechas de celebración se guardan como hora local de Perú (`DATETIME2(0)` sin offset) y se comparan con la hora actual de Perú en `EventoService` (`FechaPeru.Ahora`), en las vistas y en `usp_RegistrarVenta` (`AT TIME ZONE 'SA Pacific Standard Time'`). El seed genera sus fechas con esa misma hora. El JWT sigue en UTC; `FechaVenta` y `FechaAnulacion` se almacenan en UTC y `/Ventas` las convierte a hora de Perú con `FechaPeru.DesdeUtc`.
- **Cupo calculado, no almacenado**: no existe columna "disponibles"; se calcula como `CapacidadTotal - SUM(Cantidad de ventas Confirmadas)`. Así es imposible que el cupo quede desincronizado tras una anulación. El índice `IX_Ventas_EventoId_Estado` acelera ese cálculo.
- **Concurrencia**: `UPDLOCK, HOLDLOCK` sobre la fila del evento serializa las operaciones por evento; es la garantía contra sobreventa cuando llegan ventas casi simultáneas, anulaciones concurrentes o se edita la capacidad de un evento mientras hay ventas en curso.
- **Anulación lógica**: la venta nunca se borra. `CK_Ventas_Anulacion` obliga a que una venta anulada tenga `FechaAnulacion` y `AnuladaPorUsuarioId`, y que una confirmada no los tenga. El `WHERE Estado = 'Confirmada'` garantiza una sola anulación.
- **Administración de eventos (solo Admin)**: `POST` crea el evento en estado `Activo` con fecha futura; `PUT` actualiza nombre, fecha, precio y capacidad sin tocar el estado; `DELETE` es una baja lógica (`Estado = 'Inactivo'`) idempotente que conserva ventas e historial. En la edición se bloquea la fila del evento con `UPDLOCK, HOLDLOCK` y se valida que la nueva capacidad no sea menor a las entradas confirmadas (`409 CAPACIDAD_MENOR_A_VENDIDAS`).
- **Seguridad de negocio en servidor**: el body de venta solo acepta `eventoId` y `cantidad`; el vendedor sale del JWT y el importe se calcula en el SP. Cualquier campo extra como `importeTotal` o `vendedorId` se ignora.
- **Roles en tres capas**: API (`[Authorize(Roles = ...)]` + 403), Web (`[Authorize]` en páginas + verificación en handlers) y UI (botones/enlaces solo para el rol correspondiente). Ocultar un botón no es seguridad; la API siempre valida.
- **JWT + cookie en la Web**: la API emite el JWT; la Web no lo expone al navegador como token manejado por JS, sino que lo guarda en un claim de la cookie de autenticación (HttpOnly por defecto) y lo reenvía con un `DelegatingHandler`. El JWT expira en 60 minutos; la cookie se configura con la misma expiración.
- **Respuestas de error consistentes**: `ProblemDetails` con `codigo` y `traceId`; 401/403 personalizados en `JwtBearerEvents`; middleware de errores 500; Serilog con logs diarios rotativos (7 días) en `logs/`.
- **DTOs y validación**: entidades nunca se exponen; validaciones con DataAnnotations en los DTOs de entrada (`LoginRequest`, `CrearVentaRequest`, `CrearEventoRequest`, `ActualizarEventoRequest`, `FiltroEventosRequest`) y validaciones de negocio en `EventoService` (fecha futura, capacidad frente a vendidas, rango de fechas) y en los store procedures de ventas (cupo, estado, fecha).
- **Scripts SQL idempotentes**: `01_schema.sql` crea objetos solo si no existen; `02_stored_procedures.sql` usa `CREATE OR ALTER`; `03_seed.sql` inserta solo si no existe el usuario/evento. Se pueden ejecutar varias veces.
- **Datos de prueba útiles para las reglas**: el seed incluye un evento activo con cupo 5 (para probar el límite), uno inactivo y uno con fecha pasada.
- **Secretos fuera del repositorio**: la clave JWT se configura con `dotnet user-secrets` (almacén local fuera del repo) y `appsettings.Development.json` ya no contiene secretos. `.gitignore` excluye `bin/`, `obj/`, `.vs/`, `logs/`, `*.user`, `appsettings.*.Local.json` y `.env`.
  - Nota: una clave de desarrollo anterior quedó en el historial de git; se reemplazó por una clave nueva en user-secrets, por lo que la anterior ya no puede firmar tokens válidos. No se reescribió el historial.
- **HTTPS en la API**: solo se redirige a HTTPS fuera de `Development` para que el cliente web local (HTTP) no pierda el header `Authorization` en la redirección. En producción la API debe ir tras HTTPS.
- **Swagger solo en Development** para no exponer la documentación en producción.
- **Asincronía completa**: todos los accesos a BD y HTTP reciben `CancellationToken`; no hay `.Result` ni `.Wait()`; los `HttpClient` se tipan con `AddHttpClient<EventosApiClient>`.
- **Enums como string** en JSON (`JsonStringEnumConverter` en API y en el cliente Web) para que las respuestas sean legibles (`"Confirmada"`, no `0`).
- **Pruebas de integración aisladas**: `WebApplicationFactory<Program>` levanta la API en memoria; `ApiFactory` reemplaza la conexión y la clave JWT por valores de prueba, comprueba que la configuración activa apunte a `EventosDb_IntegrationTests` y crea esa base ejecutando los scripts de `database/` con el nombre sustituido. Antes de cada prueba se limpian las tablas, se reinician los `IDENTITY` y se reejecuta el seed, por lo que la base de desarrollo `EventosDb` no se toca. `Program.cs` termina con `public partial class Program` para poder usarlo como punto de entrada en las pruebas.
- **UI ligera con JavaScript puntual**: Razor Pages con post-redirect-get (`TempData`) para mensajes, validación de formularios y confirmación nativa al anular o desactivar. Los listados `/Eventos` y `/admin/eventos` usan formularios GET para filtrar por nombre/fechas y un paginador que conserva los filtros en la URL. `site.js` solo actualiza el resumen visual de la venta a partir de atributos `data-*`; no envía el formulario ni replica las reglas de cupo. El Vendedor no ve acciones que no le corresponden, el Admin no ve "Nueva venta" y solo el Admin ve "Administrar eventos".
- **Diseño responsive y accesible**: sistema de estilos propio sobre Bootstrap 5.3.3 con tipografía local, tarjetas de evento tipo boleto, panel de resumen de venta y tablas que se apilan con `data-label` debajo de `992px`. Se revisó el diseño entre 360px y 1440px sin desbordamiento horizontal, incluyendo menú móvil, login, ventas, administración y edición de eventos.

---

## Pruebas automatizadas

```powershell
# Unitarias
dotnet test tests\Eventos.UnitTests\Eventos.UnitTests.csproj

# Integración (API en memoria + SQL Server LocalDB)
dotnet test tests\Eventos.IntegrationTests\Eventos.IntegrationTests.csproj

# Todas
dotnet test EventosTickets.sln
```

Cobertura actual (**44 casos: 31 unitarios + 13 de integración**):

### Pruebas unitarias (`tests/Eventos.UnitTests`)

- `JwtTokenServiceTests` (3): el token incluye los claims del usuario y del rol; expira en los minutos configurados; el token es válido con la configuración y conserva el rol al validarlo.
- `SeedPasswordTests` (4): los hashes PBKDF2 del seed corresponden a las contraseñas documentadas y rechazan contraseñas incorrectas.
- `ResultadoTests` (3): construcción correcta de `Resultado<T>.Ok` y `Resultado<T>.Error` (bandera, código, mensaje y valor).
- `CrearVentaRequestValidationTests` (5): datos válidos no generan errores; `cantidad` y `eventoId` no positivos son rechazados por las validaciones.
- `EventoRequestValidationTests` (9): datos válidos de creación/edición no generan errores; nombre vacío o mayor a 150 caracteres, fecha nula, precio no positivo y capacidad no positiva son rechazados.
- `FiltroEventosRequestValidationTests` (5): los valores por defecto (`pagina=1`, `tamanoPagina=10`) son válidos; página 0 o negativa es rechazada; `tamanoPagina` fuera de 1..50 es rechazado.
- `FechaPeruTests` (2): convierte una fecha UTC sin zona a hora de Perú (UTC-5) y verifica que `FechaPeru.Ahora` está cinco horas detrás de UTC.

### Pruebas de integración (`tests/Eventos.IntegrationTests`)

Usan `WebApplicationFactory<Program>` para levantar la API real en memoria con EF Core y SQL Server LocalDB. Cada caso parte de un seed limpio en `EventosDb_IntegrationTests`.

- Login (2): credenciales válidas devuelven token, expiración, usuario y rol (y `/api/auth/me` responde con ese token); contraseña incorrecta devuelve `401 CREDENCIALES_INVALIDAS`.
- Registro de venta (1): con `cantidad=2` sobre el evento de $50, el servidor ignora `importeTotal`/`vendedorId` enviados en el body, asigna el vendedor del token, calcula $100, crea la venta y descuenta cupo (5 → 3).
- Control de cupo (1): tras vender 3 de 5, pedir 3 más devuelve `409 SIN_CUPO` con `Disponibles: 2` y no modifica ventas ni cupo.
- Validaciones de venta (1): evento inexistente → `404 EVENTO_NO_ENCONTRADO`; evento inactivo → `409 EVENTO_INACTIVO`; evento con fecha pasada → `409 EVENTO_FINALIZADO`.
- Zona horaria (1): Admin crea un evento para dentro de dos horas en hora de Perú y el Vendedor puede registrar la venta; con la comparación en UTC el evento ya figuraría como finalizado.
- Anulación (1): Admin anula, la venta queda `Anulada` con `fechaAnulacion` y el cupo vuelve a 5; repetir la anulación devuelve `409 VENTA_YA_ANULADA` y el vendedor sigue viendo la venta anulada.
- Visibilidad de ventas (1): cada vendedor recibe solo sus ventas, el Admin recibe todas y un vendedor que consulta la venta de otro recibe `404 VENTA_NO_ENCONTRADA`.
- Permisos por rol (1): sin token → `401 NO_AUTENTICADO`; Vendedor no puede crear/desactivar eventos ni anular ventas y Admin no puede registrar ventas (`403 SIN_PERMISO`); la venta sigue `Confirmada`.
- Filtros y paginación (1): página 1 y 2 con tamaño 2, totales, página fuera de rango vacía, filtro por nombre, `soloVendibles=true`, rango de fechas inclusivo, rango invertido (`400 DATOS_INVALIDOS`) y `tamanoPagina=0` (`400` de validación).
- CRUD de eventos (1): Admin crea (`201` + `Location`), consulta, actualiza (`200`), desactiva (`204`, idempotente), verifica estado `Inactivo`, recibe `404` al desactivar uno inexistente y `400 DATOS_INVALIDOS` con fecha pasada.
- Capacidad al editar (1): con 2 entradas vendidas, fijar capacidad 1 devuelve `409 CAPACIDAD_MENOR_A_VENDIDAS` sin cambios; fijar capacidad 2 se permite y deja 0 disponibles.
- Concurrencia (1): 10 ventas simultáneas de 1 entrada sobre cupo 5 confirman exactamente 5, rechazan 5 con `SIN_CUPO` y dejan 5 ventas confirmadas y 0 disponibles.

`ApiFactory` crea `EventosDb_IntegrationTests` ejecutando `01_schema.sql`, `02_stored_procedures.sql` y `03_seed.sql` (solo sustituye el nombre de la base en los scripts), la elimina al terminar la ejecución y comprueba antes de empezar que la configuración activa apunte a esa cadena de conexión, de modo que `EventosDb` no se modifica. No hace falta levantar la API a mano; sí tener SQL Server LocalDB disponible.

---

## Seguridad

- Contraseñas con `PasswordHasher<Usuario>` (PBKDF2 con salt), nunca en texto plano.
- Login con mensaje genérico ante credenciales inválidas (no revela si el correo existe).
- JWT firmado con HMAC-SHA256, `ValidateIssuer`, `ValidateAudience`, `ValidateLifetime`, `ValidateIssuerSigningKey`, `ClockSkew = TimeSpan.Zero`.
- Clave de firma fuera del repositorio (user-secrets en desarrollo; en producción usar variables de entorno o un gestor de secretos).
- Roles aplicados en API y Web; las operaciones sensibles (vender, anular) se validan también en la base de datos.
- Sin SQL dinámico: solo Dapper con parámetros y store procedures.
- Serialización de errores sin stack traces ni datos internos en la respuesta (el detalle queda en Serilog con `traceId`).

---

## Pendientes

- **Reactivar un evento desactivado:** `DELETE /api/eventos/{id}` pasa el evento a `Inactivo` y no existe endpoint ni acción en la UI para volver a `Activo`.
- **Paginar el listado de ventas:** `GET /api/ventas` y `/Ventas` devuelven todas las ventas visibles para el usuario; la paginación en base de datos solo está implementada para eventos.
- **SQL Server en Docker:** la configuración y las pruebas de integración dependen de LocalDB; falta un `docker-compose` y adaptar la creación de `EventosDb_IntegrationTests` para ejecutarse contra un contenedor.

## Alcance no incluido en esta versión

- Despliegue en la nube, refresh tokens y reseteo de contraseña.
- Eliminaciones físicas (las ventas se anulan y los eventos se desactivan lógicamente).

---

## Comandos rápidos

```powershell
# Base de datos (LocalDB)
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -i database\01_schema.sql
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -i database\02_stored_procedures.sql
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -i database\03_seed.sql

# Secreto JWT (solo una vez)
dotnet user-secrets set "Jwt:Key" "<clave-de-al-menos-32-caracteres>" --project src\Eventos.Api

# API (Swagger en http://localhost:5080/swagger)
dotnet run --project src\Eventos.Api --launch-profile http

# Web (http://localhost:5081)
dotnet run --project src\Eventos.Web --launch-profile http

# Pruebas (31 unitarias + 13 de integración)
dotnet test EventosTickets.sln
```
