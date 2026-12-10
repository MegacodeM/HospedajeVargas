# UI-01 — Sistema de diseño
**Proyecto:** Hospedaje Vargas (HV-2026) · **Fase 08** · 10/12/2026 · **Estado:** diseño propuesto, no código ni pruebas ejecutadas.

## Tokens propuestos (sin CSS ejecutable)
| Token | Valor |
|---|---|
| brand | `#800020` |
| brand-hover | `#650019` |
| accent | `#A6193C` |
| background | `#F7F5F6` |
| surface | `#FFFFFF` |
| ink | `#20202A` |
| muted | `#595461` |
| border | `#78717A` |
| success-text | `#17613B` |
| success-bg | `#E2F3E9` |
| warning-text | `#744600` |
| warning-bg | `#FFF1D3` |
| danger-text | `#9D1634` |
| danger-bg | `#FCE8ED` |
| info-text | `#234F87` |
| info-bg | `#E5EFFB` |
| focus | `#245BA7` |

Tipografía Inter o sistema sans-serif local; no depender de CDN de fuentes. Base 16 px, labels/tabla 14–16 px, H1 28–36, H2 22–28, H3 18–20; line-height 1,5 texto, 1,2 títulos. Espaciado 4/8/12/16/24/32/48; radios 8 controles, 12 cards, 16 modales; sombras suaves sin texto borroso. Ancho portal máximo 1280 px; sidebar escritorio 240–264 px; header 64–72 px. Iconos outline consistentes (biblioteca a decidir F09); acompañar estados con texto. Logo conceptual cama/techo y palabra Hospedaje Vargas, no marca registrada confirmada.
## Glassmorfismo selectivo
Solo topbar, diálogo y drawer flotante: superficie clara con opacidad propuesta 0,92–0,96, desenfoque 12–16 px, borde sutil, sombra; topbar oscuro alternativo con fondo suficientemente opaco. Fallback sólido para navegadores sin backdrop-filter y preferencias de reducción de efectos. Probar contraste compuesto sobre el peor fondo; no asumir ratios de superficie opaca en vidrio. Sidebar fijo granate sólido y contenido blanco; no fondo fotográfico en dashboards; la foto de hero pública puede tener overlay oscuro legible, no desenfoque de toda la página. No usar filtros en texto o tablas. Mantener acciones visibles aun en modo sin animaciones.
## Contraste calculado de tokens sólidos (no prueba de pantalla)
| Primer plano | Fondo | Ratio |
|---|---|---:|
| surface | brand | 10.83:1 |
| surface | accent | 7.43:1 |
| ink | surface | 16.14:1 |
| muted | surface | 7.33:1 |
| border | surface | 4.73:1 |
| success-text | success-bg | 6.49:1 |
| warning-text | warning-bg | 7.17:1 |
| danger-text | danger-bg | 6.89:1 |
| info-text | info-bg | 7.12:1 |
| focus | surface | 6.71:1 |

Texto normal >=4,5:1, grande >=3:1; contornos significativos y foco >=3:1 con fondo adyacente. Verificar colores efectivos y estados hover, disabled, focus, overlays. El indicador de foco usa anillo azul y, sobre granate, separación blanca. Los pares calculados son propuesta, no auditoría WCAG.
## Responsive
| 360 px móvil | 768 px tablet | 1440 px escritorio |
|---|---|---|
| 16 px márgenes; header menú drawer; buscador apilado; 1 card/columna; acciones ancho completo; limpieza en cards, CTA 44 px | 24 px márgenes; 2 cards; sidebar colapsable; filtros arriba; detalle en modal/drawer | 32 px márgenes; portal hasta 4 cards; panel sidebar fijo, grillas 2–4 columnas; resumen lateral |
No scroll horizontal de página; tablas complejas en contenedor con nombre accesible y scroll local, o cards con etiquetas equivalentes. No esconder acciones esenciales por ancho. Probar además 320 px, zoom 200% y reflow como mejora. CTA táctil objetivo 44x44 CSS px (propuesta superior al mínimo WCAG 2.5.8 de 24 px, con excepciones normativas). Navegación por teclado, skip-link, landmarks, heading jerárquico, aria-current, label real y autocomplete adecuado; alt significativo de fotos autorizadas, decorativas alt vacío. Modal con foco inicial, Escape, retorno al disparador y fondo inerte; confirmar acciones destructivas; no atrapar foco fuera de modal. Errores asociados al campo, resumen enfocado, mensajes aria-live polite y alertas urgentes discretas; no anunciar cada segundo del contador. No depender de color, hover, arrastre ni icono sin etiqueta. Reducir animaciones con preferencia del usuario. Fechas formato es-PE, moneda PEN; mostrar fechas locales sin convertir DateOnly a UTC. Texto sin mayúsculas sostenidas salvo código/enum. Iconos de estados más texto. 
## Metas originales RNF-08/09
JavaScript inicial portal <=350 KiB gzip; al menos 3 chunks de paneles lazy; portada optimizada <=600 KiB, miniatura <=200 KiB; LCP objetivo <=2,5 s mediana 3 Lighthouse móvil simulado, perfil registrado; build producción, CDN solo estáticos versionados. Probar 360/768/1440, teclado para reserva y limpieza, 0 violaciones críticas automatizadas y revisión manual. No certificar WCAG. Hero LCP no lazy; imágenes debajo de pliegue lazy, width/height o aspecto reservado, versiones responsivas. Imágenes de referencia PNG no son recursos de runtime.
Fuente complementaria: W3C [WCAG 2.2](https://www.w3.org/TR/WCAG22/) y [Reflow](https://www.w3.org/WAI/WCAG22/Understanding/reflow), consulta 10/12/2026. Los umbrales académicos originales provienen de ../05-requerimientos-no-funcionales.md, no de una prueba ejecutada.
