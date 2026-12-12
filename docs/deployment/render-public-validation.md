# Validación del despliegue académico público

Fecha: **12 de diciembre de 2026**. Origen: **https://surenos-tours-management.onrender.com**. Servicio Starter: `srv-dcejh9nf3r2c73culr5g`. Código desplegado: `8194c18def5b2f8e611984875305ab320b516d16`.

## Incidencia HTTPS y resolución

El servidor devolvía 307 desde HTTPS hacia la misma URL. Render termina TLS y entrega HTTP interno a Kestrel. Los logs mostraron dos peers sucesivos (`10.24.219.45`, `10.28.11.230`) y `Parameter count mismatch between X-Forwarded-For and X-Forwarded-Proto`. La confianza en una IP fija no sobrevivía al reemplazo del proxy; además las listas reenviadas no eran simétricas. No se dedujeron redes confiables a partir de esas direcciones.

Se habilitó `ReverseProxy__RenderHttpsOnly=true` en el Environment **del servicio**, después de desplegar la corrección. El modo exige Production, la plataforma Render, el ID y hostname exactos del servicio. Establece el esquema HTTPS público fijo de esa topología y no utiliza ninguna cabecera X-Forwarded-* para aceptar esquema, host ni IP arbitrarios. Rechaza hosts/plataformas inesperados y configuraciones de confianza global. La IP observada para rate limiting sigue siendo la del transporte; varios visitantes pueden compartir un límite conservador.

`UseTrustedForwarding` permanece antes de `UseHttpsRedirection`, HSTS y seguridad de la aplicación. No se desactivaron HTTPS, validación TLS, CSRF ni cookies Secure. Véanse la [topología y configuración](render-monster.md#primer-deploy-y-proxy-real).

El usuario confirmó que estableció `ReverseProxy__LogPeer=false`, retiró la configuración fija anterior y terminó el último despliegue. Las comprobaciones siguientes son posteriores a esa confirmación. En este modo, además, el bloque de diagnóstico de peers no se ejecuta.

| Solicitud final sin seguir redirecciones | Resultado |
| --- | --- |
| HTTP `/` | 301, Location al mismo origen HTTPS |
| HTTPS `/` | 200, sin Location |
| HTTPS `/health` | 200, sin Location |
| HTTPS `/health/ready` | 200, conexión SQL disponible |
| HSTS sobre HTTPS | `max-age=2592000` |

Las conexiones utilizaron la validación normal de certificados del sistema, sin bypass.

## SQL y datos persistentes

Se consultaron metadatos de `db87223` en MonsterASP.NET mediante TLS validado: SQL Server `17.0.5065.9`, **19 tablas**, dos migraciones existentes, **dos usuarios, dos roles, un Administrator activo y una sola reclamación de carga sintética**. No se repitieron migraciones ni bootstrap durante la resolución del proxy.

El generador existente se ejecutó una vez contra el origen e instancia autorizados, con sesión privada y CSRF suministrados fuera de Git/logs. Creó la cuenta pública Administrative y los datos ficticios por los contratos reales. Se comprobó que la contraseña pública configurada coincidiera con la cuenta prevista y fuera distinta de la del operador privado.

| Recurso | Cantidad |
| --- | ---: |
| Clientes / conductores / vehículos | 30 / 8 / 10 |
| Servicios / trayectos | 90 / 118 |
| Categorías | 8 |
| Ingresos / gastos | 61 / 73 |
| Cuentas por cobrar / por pagar | 70 / 20 |
| Servicios pendientes / confirmados / en proceso / completados / cancelados | 10 / 15 / 5 / 50 / 10 |

Se ejecutó `--verify-only` antes y después del último redeploy: mismas cantidades, estados y saldos, sin repetir escrituras. Período financiero de verificación: **2 de septiembre de 2026–1 de enero de 2027**, inclusivo; no confundir con el filtro mensual de las capturas.

| Moneda | Ingresos vigentes | Gastos vigentes | Flujo neto | Saldo por cobrar | Saldo por pagar |
| --- | ---: | ---: | ---: | ---: | ---: |
| DOP | 246,727.50 | 219,230.75 | 27,496.75 | 259,950.00 | 78,475.00 |
| USD | 2,741.33 | 1,833.50 | 907.83 | 3,297.27 | 1,288.00 |

La verificación del generador contrastó los agregados del dashboard, flujo de efectivo y los totales independientes de la página en los reportes. No mezcla monedas ni presenta estos datos ficticios como datos de la empresa.

## Acceso, seguridad y navegador

**39 comprobaciones API externas satisfactorias**, más cinco rutas SPA servidas correctamente: login/logout, sesión independiente, cookies `Secure; HttpOnly; SameSite=Strict`, CSRF sin token → 403, Administrative sin acceso a Usuarios ni anulaciones → 403, protección de la cuenta pública contra cambios de contraseña/correo/rol/estado/reset incluso desde el operador, dashboard, cuatro reportes y catálogos. Los intentos de escritura de estas comprobaciones fueron rechazados; no alteraron los registros sintéticos. No se volvió a provocar 429 en el sitio público; esa prueba permanece como evidencia local previa.

Se inició sesión en un navegador real desde el bloque público, se restauró la sesión con recarga y se recorrieron dashboard, servicios, cuentas por cobrar y reportes. Se comprobó la navegación móvil en el tamaño inicial del navegador y la composición de escritorio a 1440 × 1000 CSS px. Después del redeploy fue necesario iniciar sesión nuevamente y el login funcionó conservando los datos. El cambio de claves efímeras puede invalidar sesiones: no implica pérdida de SQL.

Las seis [capturas externas](../evidence/render-public/README.md) se revisaron individualmente: solo datos sintéticos y la contraseña expresamente pública del visitante; sin credenciales privadas, SQL, tokens ni cookies. Son JPEG comprimidos del navegador integrado, con nitidez limitada para ampliaciones; no son exportaciones para impresión de alta resolución.

Las **12 pruebas de integración relevantes** de hosting, proxy y acceso académico aprobaron tras la corrección. La regresión local previa de **351 pruebas** y las **60 comprobaciones Linux** no se volvieron a ejecutar completas en este cierre urgente; se conservan identificadas como evidencia previa en el [informe local](render-preparation-report.md).

## Operación y límites

Para entrar: abrir `/iniciar-sesion`, pulsar **Utilizar credenciales de prueba** y luego **Iniciar sesión**. No usar el operador privado para la visita pública. El entorno es compartido: las operaciones posteriores de los visitantes pueden cambiar las cantidades aquí registradas.

No volver a ejecutar el generador en modo de carga sobre esta base. El procedimiento y su opción de verificación están en [render-monster.md](render-monster.md#cuenta-pública-y-datos). Las credenciales privadas permanecen en configuración segura, nunca en esta documentación.

No se ha contratado disco persistente para Data Protection. Un redeploy puede cerrar sesiones; SQL es externo y persistente. La restricción de acceso remoto a SQL por rangos de salida no quedó comprobada en el portal del proveedor; no se afirma que exista una allowlist. TLS permanece validado.

Se mantiene `feature/render-deployment`; no se modificaron main, dev ni v1.0.0. El commit de esta evidencia usa `[skip render]` para conservar la instancia validada sin un reinicio documental, conforme a [Render](https://render.com/docs/deploys#skipping-an-auto-deploy). Los diagramas preexistentes no versionados se preservaron sin incluirlos en este commit.
