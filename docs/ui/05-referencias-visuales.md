# UI-05 — Referencias visuales y wireframes
**Proyecto:** Hospedaje Vargas (HV-2026) · **Fase 08** · 10/12/2026 · **Estado:** diseño propuesto, no código ni pruebas ejecutadas.

Se cotejaron 15 imágenes disponibles de diseños previos (incluye copias/alternativas); se seleccionaron 8 originales, sin alteraciones, para evitar duplicar recursos. Son maquetas generadas, no capturas del software, datos, identidad de personas o fotos reales verificadas del hospedaje. No usar imagen entera como UI ni como foto pública. El cliente con sidebar de una versión anterior fue descartado por decisión explícita del usuario. No se han generado imágenes nuevas ni ejecutado Stitch.
| Referencia | Original | Dimensiones px | Adaptación obligatoria |
|---|---|---|---|
| [visitante.png](../ui-references/visitante.png) | `a_detailed_modern_hotel_website_homepage_spanish.png` | 1672 × 941 | Portal público, última versión; añadir Iniciar sesión visible, etiqueta demo, no servicios o precios no verificados. |
| [cliente.png](../ui-references/cliente.png) | `a_clean_modern_web_app_landing_dashboard_interface.png` | 1672 × 941 | Cliente con header del portal, Mis reservas; conservar sin sidebar. |
| [administrador.png](../ui-references/administrador.png) | `a_detailed_ui_screenshot_of_a_hotel_admin_dashboar.png` | 1672 × 941 | Última versión ADMIN con gestión web; retirar fondo fotográfico en panel y vidrio de KPI; tarjetas opacas, agregar tarifas visibles. |
| [recepcionista.png](../ui-references/recepcionista.png) | `a_modern_dashboard_ui_for_a_hotel_receptionist_wi.png` | 1672 × 941 | Recepción, última versión; retirar reportes globales, búsqueda por nombre/DNI no contratada, no inventar KPIs. |
| [limpieza.png](../ui-references/limpieza.png) | `a_detailed_ui_dashboard_screenshot_for_cleaning_st.png` | 1672 × 941 | Última limpieza; retirar registro directo de estado, reportes/global y observaciones sin contrato. |
| [alternativa-admin-opaco.png](../ui-references/alternativa-admin-opaco.png) | `a_clean_modern_admin_dashboard_ui_for_hospedaje_v.png` | 1672 × 941 | Alternativa para superficies opacas; no copiar números ni métricas. |
| [alternativa-recepcion-opaco.png](../ui-references/alternativa-recepcion-opaco.png) | `a_clean_modern_web_app_dashboard_ui_for_a_receptio.png` | 1672 × 941 | Alternativa de cuadrícula de habitaciones; mostrar dimensiones independientes y paginación. |
| [alternativa-limpieza-drawer.png](../ui-references/alternativa-limpieza-drawer.png) | `panel_de_limpieza_de_hospedaje_vargas.png` | 1586 × 992 | Inspiración drawer de detalle; quitar último huésped, pausa, checklist/porcentaje y evidencia adjunta no especificados. |

## Cinco referencias principales
### Visitante
![Maqueta conceptual visitante.png](../ui-references/visitante.png)
Portal público, última versión; añadir Iniciar sesión visible, etiqueta demo, no servicios o precios no verificados.

### Cliente
![Maqueta conceptual cliente.png](../ui-references/cliente.png)
Cliente con header del portal, Mis reservas; conservar sin sidebar.

### Administrador
![Maqueta conceptual administrador.png](../ui-references/administrador.png)
Última versión ADMIN con gestión web; retirar fondo fotográfico en panel y vidrio de KPI; tarjetas opacas, agregar tarifas visibles.

### Recepcionista
![Maqueta conceptual recepcionista.png](../ui-references/recepcionista.png)
Recepción, última versión; retirar reportes globales, búsqueda por nombre/DNI no contratada, no inventar KPIs.

### Limpieza
![Maqueta conceptual limpieza.png](../ui-references/limpieza.png)
Última limpieza; retirar registro directo de estado, reportes/global y observaciones sin contrato.

## Wireframes textuales (orden visual, no capturas nuevas)
| Vista | Escritorio: jerarquía | Móvil: jerarquía |
|---|---|---|
| Inicio visitante | topbar glass > hero con overlay > buscador horizontal > catálogo > servicios/contacto > pie | header compacto > hero corto > fechas/huéspedes apilados > cards > contacto |
| Cliente | mismo header + Mis reservas > búsqueda > catálogo > detalle > paso cotización/aceptación > pago > resultado | mismo flujo, resumen de precio antes de CTA, sin sidebar ni pasos ocultos |
| ADMIN | sidebar opaco / topbar glass / filtros periodo / KPIs opacos por datos disponibles / agenda y accesos / tabla | menú flotante / título / filtros / cards / tabla local scroll |
| Recepción | sidebar / agenda / acciones / tablero con tres etiquetas / lista por código / detalle de estancia | acciones grandes / llegadas y salidas / cards habitaciones / modal |
| Limpieza | sidebar / lista propia / drawer con acción de inicio/fin/incidencia | header compacto / cards propias / detalle a pantalla completa / CTA accesible |
| Gestión web | menú ADMIN / pestañas general, portada, servicios, contacto, política / formularios opacos / preview separado | pestañas adaptadas / formularios apilados / guardar por sección |
| Pago demo | paso de pago / resumen congelado / vencimiento / aviso visible / Simular pago | aviso, precio, tiempo, CTA, resultado; no tarjeta |
| Reservas | filtros / tabla / detalle / cancelación confirmada | cards por código, estado, fechas y total, CTA detalle |
| Tarifas | tipo / base y festivas / calendario conceptual / edición | pestañas, lista, fechas accesibles |

Los recursos de runtime se producirán después con imágenes autorizadas y optimizadas, no copiar estos PNG al bundle. Mantener derechos de uso y etiqueta de demostración.
