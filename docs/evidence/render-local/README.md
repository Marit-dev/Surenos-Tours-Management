# Evidencias locales — validación académica para Render

Fecha: 12 de diciembre de 2026. **Estas capturas son de localhost, no de un despliegue externo.**

Se usó Microsoft Edge 158 InPrivate, separado de la sesión normal de la demostración original. El origen `https://localhost:7444` sirve la imagen Linux real `surenos-tours:render-validation`, con Nginx como terminación HTTPS, proxy explícitamente confiado y SQL Server de pruebas independiente. La aplicación escucha internamente el puerto dinámico 18080, se ejecuta como `app` (UID 1654) y tiene un límite total de 512 MiB, sin swap adicional.

Las capturas contienen únicamente registros sintéticos y la credencial **deliberadamente pública** del visitante Administrative de la nueva base Docker. No aparecen contraseñas privadas del operador, SQL, certificados privados, cookies ni tokens. No reutilizar esa cuenta de prueba local en Azure: crear las cuentas nuevas descritas en la guía. La credencial pública visible no equivale a autorización para un sitio empresarial.

| Archivo | Comprobación visible |
| --- | --- |
| [01-login-desktop.jpg](01-login-desktop.jpg) | Formulario, credencial pública, copia confirmada y autorrelleno en escritorio |
| [02-dashboard-desktop.jpg](02-dashboard-desktop.jpg) | Autenticación real, rol administrativo, indicadores obtenidos de SQL y datos ficticios |
| [03-dashboard-mobile-320.jpg](03-dashboard-mobile-320.jpg) | Dashboard adaptable y navegación móvil a 320 CSS px |
| [04-services-mobile-320.jpg](04-services-mobile-320.jpg) | Servicios y filtros en una columna |
| [05-income-mobile-320.jpg](05-income-mobile-320.jpg) | Interfaz financiera y filtros adaptados a móvil |
| [06-login-mobile-320.jpg](06-login-mobile-320.jpg) | Marca, formulario y confirmación real de cierre de sesión |
| [07-demo-access-mobile-320.jpg](07-demo-access-mobile-320.jpg) | Credencial pública legible, salto de línea y botones utilizables |

Las imágenes son capturas nativas originales JPEG, sin reconstrucción ni modificación de la interfaz. Las móviles incluyen DevTools para identificar la emulación Responsive de 320 × 645 CSS px; no representan un dispositivo físico. Los 401 visibles en su consola corresponden a `/api/auth/me` antes de autenticar o al salir, no a errores de login posterior; se comprobó respuesta 200 tras autenticar y navegación autorizada. No se ocultaron esos eventos ni se redujeron aserciones para producir las evidencias.

Se comprobaron manualmente copiar, autorrellenar sin autologin, iniciar sesión desde escritorio y móvil, cerrar sesión, volver a entrar, abrir/desplazar el menú móvil, consultar servicios e ingresos y restaurar la sesión al recargar. La ausencia de Usuarios en el menú Administrative coincide con el 403 comprobado en la API.

[benchmark-summary.json](benchmark-summary.json) contiene métricas sanitizadas y reproducibles de esta ejecución: imagen de 128 986 846 bytes (123.01 MiB), 359 muestras, máximo observado de 162.1 MiB, 60 comprobaciones adicionales de API y reinicio controlado hasta HTTPS+SQL listo en 2998 ms. No incluye configuración privada. Las 351 pruebas de regresión se contabilizan aparte; las 60 comprobaciones del contenedor no incrementan artificialmente ese total.

Los archivos detallados de métricas y el arnés, certificados y secretos protegidos con DPAPI están bajo `.local/docker-validation/`, excluidos de Git y del build. La base nueva es `SurenosTours_Demo_cced6352373845f6991e2f0ea28c82c5`; las demostraciones Windows anteriores se preservan. No se publican los archivos locales del arnés ni se incluyen en la imagen.

La medición no limita la CPU a 0.1; Docker tenía 12 CPU lógicas disponibles. SQL y el proxy son contenedores auxiliares separados, fuera del límite de memoria de la aplicación. En Render SQL estará en Azure y TLS lo terminará el proveedor. Repetir consumo, latencia, proxy, firewall, suspensión y persistencia en los servicios gratuitos reales antes de entregar una URL al profesor.
