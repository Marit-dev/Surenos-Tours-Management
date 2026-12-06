# Frontend administrativo

React, TypeScript estricto, React Router, Vite y Tailwind CSS 4 mediante su integración oficial. La interfaz utiliza el logotipo original, la paleta corporativa y textos en español. Incluye usuarios y catálogos administrativos; servicios de transporte y finanzas siguen pendientes.

## Ejecución local

Iniciar la API con el perfil HTTP Development indicado en el README de la raíz. Después:

```powershell
cd frontend
npm ci
Copy-Item .env.example .env.local # solo si no existe
npm run dev
```

Abrir `http://localhost:5173`. El proxy de Vite reenvía `/api` a `http://localhost:5080`. La base `VITE_API_BASE_URL` admite exclusivamente rutas relativas del mismo origen. No configurar contraseñas, cookies ni tokens en variables `VITE_*`: su contenido es público. La previsualización de producción requiere un proxy equivalente hacia la API; `vite preview` por sí solo no configura ese proxy.

Usar el administrador ya creado mediante el bootstrap oficial. No se crean cuentas de demostración ni credenciales predeterminadas. Para pruebas manuales, introducir las credenciales directamente en el navegador y no compartirlas en el chat.

## Pantallas

| Ruta | Acceso | Propósito |
| --- | --- | --- |
| `/iniciar-sesion` | Público | Acceso con correo y contraseña |
| `/inicio` | Autenticado | Sesión actual y total real de usuarios cuando el rol lo permite |
| `/mi-cuenta` | Autenticado | Perfil y cambio de contraseña propia |
| `/usuarios` | Administrator | Listado paginado de la API |
| `/usuarios/nuevo` | Administrator | Creación de usuario |
| `/usuarios/:id` | Administrator | Consulta y acciones de rol, estado y restablecimiento |
| `/usuarios/:id/editar` | Administrator | Nombre visible y correo |

La búsqueda por nombre/correo y el filtro de estado se aplican en SQL Server antes de contar y paginar. Cada página contiene hasta 10 registros; los parámetros buscar, estado y pagina se conservan en la URL y cambiar filtros reinicia la página. La autorización efectiva, el último administrador activo, la concurrencia y la revocación pertenecen al backend. Los controles de navegación no sustituyen esas políticas.

## Integración y seguridad

- Cookie de sesión HttpOnly administrada por el backend; no se usa almacenamiento web para credenciales o sesión.
- Token antifalsificación obtenido de `/auth/csrf`, conservado solo en memoria y enviado en `X-CSRF-TOKEN` en mutaciones. Se renueva tras cambios de sesión. No se reintentan mutaciones automáticamente.
- Los `401` devuelven al acceso; los `403`, conflictos y errores se presentan en español. La sesión se consulta de nuevo al recuperar foco o visibilidad.
- Formularios con etiquetas, errores asociados, estados de espera y revelación voluntaria de contraseña. Los valores de contraseña se limpian después de los intentos enviados.
- Cambios de rol/estado y restablecimientos requieren confirmación visible. No se ofrece eliminación de usuarios. La edición propia o un cambio de seguridad pueden invalidar la sesión.
- La fecha de presentación usa `America/Santo_Domingo`. `formatMoney` admite DOP y USD con `es-DO`, sin conversión monetaria. No cambia el almacenamiento temporal del backend.

Contratos: [auth-contracts.md](../docs/api/auth-contracts.md). Evidencias: [docs/evidence/frontend](../docs/evidence/frontend/README.md).

## Organización

`assets`: recursos originales; `components`: controles compartidos; `features`: autenticación, usuarios y catálogos; `hooks`: sesión y consultas; `layouts`: estructura privada; `pages`: acceso, inicio y cuenta; `services`: cliente HTTP y contratos; `types`: tipos; `utils`: validación y formatos.

## Comprobaciones

```powershell
npm run typecheck
npm run lint
npm run test
npm run build
```

Las pruebas cubren transporte, CSRF, errores, validación y formatos. No usan usuarios reales ni modifican la base de desarrollo. La validación visual requiere además navegador real y autenticación manual; no ejecutar acciones de escritura sobre el administrador existente para probar la interfaz.


Catálogos de Fase 04C: [integración, rutas y pruebas](../docs/frontend/catalogs-integration.md), [informe](../docs/frontend/phase-04c-report.md) y [evidencias](../docs/evidence/catalogs/README.md).

Servicios de Fase 05B: `/servicios`, `/servicios/nuevo`, `/servicios/:id` y `/servicios/:id/editar` para Administrator y Administrative. [Contratos, componentes y reglas de integración](../docs/frontend/transport-integration.md), [informe de pruebas y límites](../docs/frontend/phase-05b-report.md) y [capturas](../docs/evidence/transport/README.md).

Finanzas de Fase 06B: ingresos, gastos, cuentas por cobrar, cuentas por pagar y categorías. [Integración y permisos](../docs/frontend/finance-integration.md), [informe de pruebas y límites](../docs/frontend/phase-06b-report.md) y [capturas con datos sintéticos](../docs/evidence/finance/README.md).
