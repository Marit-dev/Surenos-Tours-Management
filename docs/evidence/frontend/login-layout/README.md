# Ajuste visual del acceso — 12 de diciembre de 2026

Validación en navegador real de la vista previa local `http://localhost:5192/iniciar-sesion`, con el frontend modificado y consultas GET a la configuración pública existente de Render. No se enviaron formularios de autenticación ni se escribieron datos. Las credenciales visibles son exclusivamente las de la cuenta académica expresamente pública.

El panel izquierdo tiene altura independiente del formulario y tres filas de grid: logo superior, mensaje centrado y pie inferior. Se redujeron espacios del panel derecho y se distribuyeron las credenciales en dos columnas en escritorio con poca altura. En móvil se conserva el texto descriptivo, el flujo vertical natural y todos los botones. Se conserva el diseño, colores, fuentes, logo y textos.

| Viewport CSS | Resultado |
| --- | --- |
| 1366 × 768 | Documento de 768 px, sin scroll; centro del bloque izquierdo a 384 px; tarjeta académica termina a 628 px y pie a 752 px |
| 1920 × 1080 | Documento de 1080 px, sin scroll; centro del bloque a 540 px; tarjeta termina a 847 px |
| 1366 × 600 | Desplazamiento vertical natural; pie accesible al bajar, sin recortes ni desbordamiento horizontal |
| 390 × 844 | Distribución móvil, descripción visible y acceso al final mediante scroll |
| 320 × 568 | Sin desbordamiento horizontal; botones y pie accesibles mediante scroll |

Capturas reales JPEG:

- [Escritorio 1366 × 768](login-1366x768.jpg).
- [Escritorio 1920 × 1080](login-1920x1080.jpg).
- [Móvil 390, parte superior](login-mobile-390.jpg).
- [Móvil 390, parte inferior](login-mobile-390-bottom.jpg).
- [Móvil 320, parte inferior](login-mobile-320-bottom.jpg).

Comprobaciones frontend: **157 pruebas aprobadas**, TypeScript, lint y build correctos. `git diff --check` correcto. El cambio de implementación afecta únicamente a `frontend/src/index.css`; no modifica backend, autenticación, entorno Render, dependencias, esquema, migraciones ni datos.
