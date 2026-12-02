# Frontend

React, TypeScript estricto, Vite y Tailwind CSS 4 con su plugin oficial. Consultar el README de la raíz para ejecutar y validar.

- assets: recursos estáticos.
- components: componentes compartidos.
- features: futuros módulos por funcionalidad.
- hooks: hooks compartidos.
- layouts: composiciones de interfaz.
- pages: futuras páginas.
- services: futuras integraciones HTTP.
- types: tipos compartidos.
- utils: utilidades generales.

App.tsx es solo un marcador estático. La paleta se define con @theme en src/index.css. VITE_API_BASE_URL está documentado y todavía no se consume. No guardar secretos en variables VITE_*.

Vite reenvía /api al backend HTTP local en localhost:5080. La futura integración debe usar rutas relativas y cookies del mismo origen, con X-CSRF-TOKEN en mutaciones. No almacenar contraseñas ni tokens de sesión en localStorage. Contratos y flujo en docs/api/auth-contracts.md de la raíz. No se implementaron interfaces de autenticación.
