# Fase 04A — Frontend, autenticación y usuarios

## Alcance y diseño

Acceso, sesión privada, panel, cuenta personal y gestión de usuarios integrados con la API. Se mantienen menú lateral blanco, fondo crema, paleta, tipografía, logotipo original sin alteración y componentes aprobados. No se agregan módulos de negocio ni migraciones.

La presentación del nombre utiliza mayúsculas iniciales en etiquetas de perfil/listado/ficha y en el saludo, sin actualizar los valores almacenados ni los campos de edición.

## Revisión técnica

Revisado el conjunto de cambios frente a dev, incluidas fuentes nuevas, dependencias, documentación y evidencia. Componentes compartidos: Brand, Icon, Fields, Dialog, Notice, estados de carga/vacío y encabezados. Etiquetas y errores asociados, navegación por teclado, foco visible, salto al contenido, roles de anuncio y diálogos nativos. Se corrigió el desbordamiento móvil posicionando el contenedor de tabla; no se realizó un rediseño.

Sesión en memoria, cookie HttpOnly y CSRF en mutaciones; no se guardan credenciales en almacenamiento web. Se manejan 401, 403, 409, errores de transporte y respuestas inesperadas con textos en español; no se muestran payloads internos ni se reintentan mutaciones automáticamente. La API continúa siendo la autoridad para permisos y protección del último administrador.

Domain no incorpora EF Core ni Identity. Application define el contrato; Infrastructure realiza consultas parametrizadas de EF Core; Api conserva la política ManageUsers. Las migraciones existentes permanecen intactas y las verificaciones de modelo forman parte de la regresión.

## Búsqueda, filtros y paginación

Extensión mínima: GET /api/users admite search opcional hasta 254 caracteres e isActive nullable. La búsqueda recorta espacios y busca un fragmento literal en nombre/correo con Contains traducido a SQL, respetando la intercalación de la base. Ambos filtros se aplican antes del conteo y de Skip/Take. Orden estable por correo e Id; contratos anteriores compatibles al omitir filtros. No se cambia la autorización.

React envía filtros al servidor y usa el total filtrado. Cambiar filtros vuelve a la primera página y navegar conserva los filtros en la URL. Las consultas obsoletas se cancelan. Se ajustaron etiquetas, total y estados vacíos para no describir una búsqueda sin resultados como ausencia de usuarios.

## Pruebas y resultados

Compilación backend Release: satisfactoria, cero errores y advertencias. Debug estaba bloqueado por una API de desarrollo ya abierta; se evitó detenerla usando una salida separada. No fue un fallo de código ni de pruebas.

- Backend: 32 pruebas unitarias y 56 de integración, todas satisfactorias, cero omisiones. Se habilitó SURENOS_TEST_SQLSERVER hacia master con autenticación integrada; las fixtures crean y eliminan bases con nombres aleatorios y sustituyen la configuración de DbContext. No se usa SurenosToursManagementDev.
- La nueva prueba verifica búsqueda por nombre y correo, coincidencia literal de %, límite de longitud, estado, conteo antes de paginar, segunda página y denegación a Administrative.
- Frontend: TypeScript estricto, lint, 13 pruebas y build satisfactorios.

| Flujo | Verificación HTTP con SQL Server temporal | Navegador real aislado |
| --- | --- | --- |
| Login y logout | Cookies, CSRF y revocación entre sesiones | Administrator y Administrative |
| Restauración | Consulta /auth/me con cookie y caducidad absoluta | Recarga de ambos roles |
| Creación | Alta, validación, correo duplicado y rol | Formulario y campos obligatorios |
| Edición | Cambios persistidos y revocación | Carga de datos y formulario |
| Activación/desactivación | Bloqueo de acceso y revocación tras reactivar | Componente/ficha visibles |
| Roles | Promoción, degradación y revocación | Controles y separación por rol |
| Restablecimiento | Cambio real, revocación y ausencia de tokens en respuesta | Formulario implementado; sin envío |
| Cambio de contraseña | Contraseña actual, reemplazo y nuevo login | Formulario vacío; sin envío |
| Administrative | Login y políticas | Panel, sesión restaurada, menú limitado |
| Denegaciones Administrator | GET y mutaciones devuelven 403 | Ruta /usuarios muestra acceso restringido |

También pasan pruebas de CSRF en todas las mutaciones, bloqueo de login, límites de intentos, protección y concurrencia del último administrador, auditoría sin secretos y rollback.

Limitación explícita: no se ejecutó una suite automatizada de navegador que pulse todas las escrituras válidas. Esos flujos se comprobaron de extremo a extremo HTTP contra la aplicación ASP.NET con SQL Server real mediante WebApplicationFactory; esto no equivale a verificar cada envío React en navegador. No se cambiaron contraseñas mediante automatización de interfaz. Se conserva esta diferencia para no atribuir a las capturas una cobertura que no tienen.

## Privacidad y entorno

Las capturas privadas originales exponían nombre/correo personales de desarrollo y se sustituyeron antes del primer commit. Las nuevas evidencias usan cuentas expresamente identificadas como pruebas, dominio example.test y datos reales del entorno temporal. El logotipo conserva el hash original. No se introdujeron credenciales literales de prueba en archivos versionados.

Para la revisión visual se creó una base nueva SurenosTours_Phase04A con sufijo aleatorio; API y frontend separados en 5084/5184. Las contraseñas se generaron en tiempo de ejecución y solo se conservaron en configuración local ignorada mientras duró la prueba. Servidores temporales detenidos, base eliminada y archivo de credenciales retirado. No se consultaron ni modificaron las credenciales del administrador permanente.

## Git y entrega

Rama de implementación: codex/frontend-authentication, originada en dev (9328260). Integración autorizada mediante commit feat: implement frontend foundation and user management y avance rápido de dev, después de comprobar origin/dev. Se publican ambas ramas con seguimiento; main permanece intacta. El hash y las referencias verificadas se proporcionan en el informe final de cierre; pueden consultarse con git log -1 y git branch -vv. No se utiliza force push ni se eliminan ramas.

Las comprobaciones se repiten sobre dev antes de publicarla. Los resultados y el estado limpio se verifican al final del procedimiento; este archivo forma parte del commit de entrega.

[Evidencias](../evidence/frontend/README.md) · [Frontend](../../frontend/README.md) · [Contratos](../api/auth-contracts.md).
