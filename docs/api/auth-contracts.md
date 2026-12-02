# Contratos de autenticación y usuarios

Base de rutas: /api. JSON en camelCase. Rutas documentadas también en /openapi/v1.json, solo en Development. El documento incluye cookie SessionCookie, DTOs, códigos de respuesta y encabezado CSRF requerido para mutaciones. No se añade Swagger UI.

## Convenciones

- Autenticación por cookie HttpOnly; no enviar Authorization Bearer.
- POST/PUT/PATCH requieren cookie CSRF y X-CSRF-TOKEN, incluso login/logout.
- Después de login o logout, renovar token CSRF antes de otra mutación.
- JSON de usuario: id (Guid), email, displayName, isActive y roles (lista de nombres).
- Fallos: application/problem+json con status, title y code; pueden incluir errors y traceId. No contienen contraseña ni detalles de excepciones.
- 400: validación/paginación/contraseña actual incorrecta; 401: sesión ausente/revocada/expirada o login inválido; 403: rol no permitido o CSRF inválido; 404: usuario inexistente; 409: duplicidad, concurrencia o último administrador; 429: límite de login; 503: indisponibilidad SQL o timeout del bloqueo; 500: fallo no previsto, sin detalle sensible.
- Identificadores de ruta deben ser Guid. Correo máximo 254, nombre visible 200, contraseñas máximo 128 y nuevas mínimo 12, además de la política de Identity.
- No existe DELETE de usuarios ni POST de registro público.

## Endpoints

| Método y ruta | Acceso | Entrada | Éxito / efecto |
|---|---|---|---|
| GET /auth/csrf | Anónimo o autenticado | Sin body | 200: token y headerName; emite cookie CSRF, sin cache |
| POST /auth/login | Anónimo, CSRF y limitador | email, password | 200: usuario público y cookie de sesión |
| POST /auth/logout | Autenticado y CSRF | Sin body | 204: revoca todas sus sesiones y elimina cookie |
| GET /auth/me | Autenticado | Sin body | 200: usuario público |
| POST /auth/change-password | Autenticado y CSRF | currentPassword, newPassword | 204: cambia contraseña y cierra todas las sesiones |
| GET /users?page=1&pageSize=20&search=texto&isActive=true | Administrator | page 1..100000, pageSize 1..100; search opcional hasta 254 caracteres; isActive opcional | 200: items, page, pageSize, totalCount |
| GET /users/{id} | Administrator | Guid en ruta | 200: usuario público |
| POST /users | Administrator y CSRF | email, displayName, password, role | 201: usuario público y Location /api/users/{id} |
| PUT /users/{id} | Administrator y CSRF | email, displayName | 200: usuario actualizado; revoca sesiones |
| PATCH /users/{id}/status | Administrator y CSRF | isActive, boolean obligatorio | 204: activa/desactiva; no permite quitar último administrador |
| PATCH /users/{id}/role | Administrator y CSRF | role: Administrator o Administrative | 204: asigna un único rol soportado y revoca sesiones |
| POST /users/{id}/reset-password | Administrator y CSRF | newPassword | 204: reset administrativo, sin devolver token; revoca sesiones |

El prefijo /api se aplica a todas las rutas de la tabla. La paginación consulta usuarios activos e inactivos; no expone campos internos de Identity.

## Integración React

Producción: mismo origen HTTPS para React y /api. Desarrollo: Vite reenvía /api al backend local; no hay CORS con credenciales ni orígenes comodín. El frontend implementa acceso, estructura privada, cuenta personal y gestión de usuarios. Rutas, seguridad y comandos en [frontend/README.md](../../frontend/README.md).

Ejemplo conceptual de cliente (no incluye credenciales reales ni implementa una pantalla):

~~~typescript
async function csrfToken(): Promise<string> {
  const response = await fetch('/api/auth/csrf', { credentials: 'same-origin', cache: 'no-store' })
  if (!response.ok) throw new Error('No fue posible obtener CSRF')
  const payload: { token: string; headerName: string } = await response.json()
  return payload.token
}

async function login(email: string, password: string): Promise<void> {
  const token = await csrfToken()
  const response = await fetch('/api/auth/login', {
    method: 'POST',
    credentials: 'same-origin',
    headers: { 'Content-Type': 'application/json', 'X-CSRF-TOKEN': token },
    body: JSON.stringify({ email, password }),
  })
  if (!response.ok) throw new Error('No fue posible iniciar sesión')
  // Obtener un token nuevo, vinculado ahora al usuario autenticado.
  const authenticatedToken = await csrfToken()
  // Conservarlo únicamente en memoria para las próximas mutaciones.
  void authenticatedToken
}
~~~

Ante 401, limpiar el estado de usuario en memoria y solicitar login. Ante 403 csrf_invalid, obtener token de la identidad actual; no repetir automáticamente operaciones no idempotentes. Ante 409 last_administrator, conservar un Administrator activo. No guardar contraseñas, cookies ni tokens de sesión en localStorage.

Un cambio de rol, estado o contraseña puede invalidar otras pestañas; deben tratar el siguiente 401. El logout de una pestaña cierra también las demás sesiones del mismo usuario.

## Alcance

No se implementan registro público, recuperación por correo, cambio forzado de contraseña, MFA, refresh tokens, JWT ni administración de módulos de negocio. Las políticas para esos módulos están definidas, pero sus endpoints aún no existen.

La búsqueda aplica coincidencia literal de fragmentos de nombre/correo (Contains parametrizado, según la intercalación SQL Server), con recorte de espacios y máximo 254 caracteres. Búsqueda y estado se aplican antes de contar/paginar, con orden estable por correo e Id; sin filtros se conserva el comportamiento anterior. No se requieren migraciones.
