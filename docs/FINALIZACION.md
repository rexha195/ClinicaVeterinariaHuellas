# Finalización local antes de Azure

## Configuración local

`UserSecretsId` está habilitado para el proyecto. La cadena PostgreSQL local se almacena en user-secrets; no se guarda en `appsettings*.json`. Configure Google OAuth sin compartir ni versionar el secreto:

```powershell
dotnet user-secrets set "Authentication:Google:ClientId" "<CLIENT_ID>" --project "ClinicaVeterinariaHuellas\ClinicaVeterinariaHuellas.csproj"
dotnet user-secrets set "Authentication:Google:ClientSecret" "<CLIENT_SECRET>" --project "ClinicaVeterinariaHuellas\ClinicaVeterinariaHuellas.csproj"
```

En Google Cloud Console registre estos URI de redirección autorizados:

- `https://localhost:7091/signin-google` (perfil `https` de `launchSettings.json`)
- `http://localhost:5114/signin-google` (perfil `http`)

Los perfiles `http` y `https` fijan `ASPNETCORE_ENVIRONMENT=Development`. El acceso de demostración y selector de perfil `/Account/DemoLogin` solo están disponibles en ese entorno. En Google OAuth solo se aceptan cuentas que devuelvan `verified_email=true`.

## Migración PostgreSQL

Aplicar en orden los scripts existentes `Database/01_esquema.sql` a `Database/04_pruebas_verificacion.sql` únicamente al inicializar una base vacía. Para bases ya existentes, aplicar solo `Database/05_roles_oauth_y_reportes.sql`; es aditivo y agrega `READONLY`, `google_subject`, índices GIN `pg_trgm` y `vw_reporte_resumen`.

Para comprobar la instalación:

```sql
SELECT rol FROM usuarios ORDER BY rol;
SELECT tipo, categoria, total FROM vw_reporte_resumen ORDER BY tipo, categoria;
```

Las búsquedas parciales de paciente usan índices trigram para nombre/código y propietario (nombre/identificación). La latencia ≤3 s depende del volumen, hardware y parámetros del servidor; medirla con datos representativos antes de publicar.

## Autenticación, roles y API

La aplicación usa cookie `Huellas.Auth` en desarrollo y `__Host-Huellas.Auth` en producción. Las sesiones se validan contra `usuarios` en cada solicitud protegida para detectar usuarios desactivados y cambios de rol. Google crea al primer acceso un usuario `READONLY`; el administrador puede asignar un rol clínico desde Usuarios.

Las consultas REST requieren una cookie autenticada con rol de lectura permitido. Para Postman, inicie sesión en la web (o use perfil de demostración en Development), copie el valor de `Huellas.Auth` desde las herramientas del navegador y asígnelo a `authCookie`. Los endpoints de escritura aceptan sesión con rol autorizado o `X-Api-Key`; al configurar la clave también defina `Security:ApiKeyRole` a un rol permitido por la operación. Mantenga ambos valores fuera de JSON versionado, por ejemplo en user-secrets en local o Key Vault/App Settings en Azure. `/api/health` es público.

La colección `Postman/ClinicaVeterinariaHuellas.postman_collection.json` usa `baseUrl=http://localhost:5114` por defecto. Configure `authCookie`, `authCookieName` y los IDs de registros válidos para su base. Los casos marcados `NEGATIVO` requieren códigos/identificaciones existentes; para traslapes use la fecha, paciente y veterinario de una cita `PROGRAMADA`; para expediente cerrado use un ID ya cerrado. Las solicitudes CRUD normales son mutables: ejecute en una base local de pruebas.

Matriz aplicada:

| Rol | Lectura | Escritura |
|---|---|---|
| ADMINISTRADOR | Todo, incluidos usuarios, auditoría y respaldos | Todo |
| VETERINARIO | Propietarios, pacientes, citas, expedientes y reportes | Crear/editar/cerrar expedientes; marcar citas atendidas |
| RECEPCION | Propietarios, pacientes, citas, expedientes y reportes | CRUD de propietarios/pacientes; crear/editar/cancelar citas |
| READONLY | Consultas y reportes | Ninguna |

SignalR usa `/clinicaHub` con los mismos cuatro roles. Los cambios de citas y expedientes publicados por MVC/API emiten `ReporteActualizado`.

## Respaldos

- Web: `/Respaldos`, disponible solo para `ADMINISTRADOR`; genera y descarga JSON con las seis tablas requeridas y registra cada descarga en `auditoria_eventos`.
- CLI: ejecutar `.\Database\backup_clinica.ps1`. Requiere `pg_dump` 17 en `PATH`; solicita la contraseña si PostgreSQL la requiere. Opciones: `-HostName`, `-Port`, `-Database`, `-Username`, `-OutputDirectory`. Los `.sql` se guardan bajo `Database\backups\` (ignorado por Git).

## Preparación de Azure

1. Definir `ConnectionStrings__DefaultConnection`, `Authentication__Google__ClientId`, `Authentication__Google__ClientSecret` y, si la API key está habilitada, `Security__ApiKey`/`Security__ApiKeyRole` en configuración segura de Azure.
2. Actualizar los redirect URI de Google para el hostname HTTPS de producción.
3. Configurar `ForwardedHeaders__KnownProxies` con las direcciones de proxy realmente confiables. El middleware limita la cadena a un salto y no confía en proxies arbitrarios.
4. Aplicar `05_roles_oauth_y_reportes.sql` a la base de Azure después de respaldarla; no ejecutar `01_esquema.sql` sobre una base con datos.
5. Probar todas las verificaciones pre-Azure descritas en el checklist de entrega.

## Validación local realizada

- `dotnet build ClinicaVeterinariaHuellas.slnx`: 0 errores, 0 advertencias.
- `/api/health`: 200 y conexión a PostgreSQL local confirmada.
- `/clinicaHub/negotiate`: negociación completada; conexión SignalR autenticada y evento `ReporteActualizado` recibidos.
- `/Reportes`: cuatro canvas de Chart.js cargados y estado "En tiempo real".
- Respaldo JSON administrativo: 200, JSON con las seis tablas requeridas.
- Búsqueda `GET /api/pacientes?search=Luna`: 113 ms en la base local actual; este dato no sustituye una medición con volumen de producción.
- API negativa: validación 400; registro inexistente 404; duplicado `23505` 409; traslape `P0001` 409; expediente cerrado `P0001` 409. Pruebas de roles: escritura de pacientes por veterinario y escritura de usuarios por recepción rechazadas con 403.
