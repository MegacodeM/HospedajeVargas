# P24-B1 · Revisión visual del portal

12 de diciembre de 2026. Incremento local sobre `8ccb6d4`, en el árbol de trabajo que ya contenía T24-A y T24-B. La puerta G-UI se reutilizó con la autorización del responsable para el portal T19/T20. T24 y T24-A continúan parciales.

## Comparación y capturas

[Referencia y demo a la misma escala](comparacion.jpg) · [Estado anterior](antes-1648.png) · [Portada final a 1648 × 928](portal-1648.png) · [Móvil a 390 px](portal-390.png) · [Tablet a 768 px](portal-768.png)

La comparación con la referencia del visitante llevó a reducir el alto de la portada, el buscador y la barra de beneficios para mostrar las cuatro tarjetas y la franja inferior en la primera pantalla. En la referencia aparecen prestaciones y precios ilustrativos. Esta versión muestra los tres servicios publicados, la ubicación registrada, la capacidad y la tarifa referencial de cada ficha. Website administra el título secundario, la descripción y el fondo. El texto de la demo evita afirmar seguridad y ubicación privilegiada del establecimiento. El precio vigente para las fechas elegidas aparece en la cotización.

La barra superior ofrece el menú de cuenta y las rutas del portal. CUSTOMER conserva el mismo encabezado en reservas, pagos y avisos. Las fechas del detalle abren la cotización de esa habitación. Los paneles de personal conservan su componente de marca. Las imágenes panorámicas y las habitaciones ilustran el caso académico.

[Menú CUSTOMER](cuenta-1648.png) · [Mis reservas en escritorio](mis-reservas-1648.png) · [Mis reservas en móvil](mis-reservas-390.png) · [Cotización](cotizacion-390.png) · [Detalle de reserva](detalle-390.png) · [Constancia](constancia-390.png) · [Notificaciones](notificaciones-390.png)

## Validación local

| Comprobación | Resultado |
| --- | --- |
| TypeScript, ESLint y compilación Vite | Pasaron `npm run typecheck`, `npm run lint` y `npm run build` desde `frontend`. |
| Regresión T19/T20 | `pwsh -NoProfile -File frontend/scripts/e2e-t20.ps1` con PostgreSQL 18.1 efímero, API real y HTTPS. Pasaron 13/13 en línea y 1/1 con el backend de la prueba detenido. |
| Siete anchos | Portada a 360, 390, 768, 1024, 1440, 1648 y 1920 px. El ancho del documento coincidió con el viewport en cada captura. |
| Demo persistente | Chromium consultó disponibilidad desde la portada y cotización desde la ficha. Accedió como CUSTOMER, abrió menú, reservas, detalle, constancia y avisos y cerró sesión. |
| Accesibilidad automatizada | Axe analizó 12 combinaciones sobre portada, disponibilidad, cotización, acceso, cuenta, reservas, detalle, constancia y notificaciones. Cero infracciones en la ejecución final. |
| Publicación | 25 dibujos identificados por tipo, número, dimensiones y huella de los píxeles se actualizaron mediante la API ADMIN con CSRF y control de versión. Nueva ejecución sobre las fichas actualizadas registró cero sustituciones. |

[Resultados por vista y ancho](comprobaciones.json) · [Pruebas del portal](regresion/) · [Pruebas CUSTOMER](regresion-cliente/) · [Recorrido visual reproducible](../../../../frontend/tests/p24b1-visual.cjs)

En la primera regresión, una aserción de pago coincidió también con el texto del pie y falló. Se precisó el texto del pie y se repitió la suite. La primera consulta visual excedió la espera de cinco segundos durante las pruebas concurrentes. El endpoint respondió 200 y el recorrido se repitió con espera de la respuesta real. Axe detectó una región complementaria anidada en el detalle. El historial de pagos ahora tiene su propia sección etiquetada. El responsable autorizó volver a publicar el panorama tras un cambio de portada durante la revisión.

## Recursos

Nueve WebP de demostración y un logotipo vectorial ocupan en conjunto 1,364,456 bytes en [frontend/public/images](../../../../frontend/public/images/). El API existente recibe los WebP de portada y habitaciones y publica su propia versión PNG persistente. La imagen Superior queda disponible para uso futuro. El catálogo actual incluye Triple.

Se usó el generador integrado con una solicitud por imagen. Las siguientes instrucciones se completaron con la condición común «No people except illustrated avatar if requested, no text, logos, watermark or UI. Single independent image.»

- **hero/huamanga.webp** — Wide panoramic travel photograph of colonial Huamanga Ayacucho Peru. Camera under a colonial arcade: warm cream stucco wall and deep shaded arches left, red bougainvillea on left edge, tiled roof and traditional carved balcony, sunlit plaza and cathedral twin bell towers center-right, cobalt blue sky. Horizontal banner, composition remains legible when cropped to central 4:1 strip. Warm natural afternoon sun.
- **rooms/individual.webp** — One single twin bed, wooden headboard, white linens, deep burgundy runner, warm glowing bedside lamp. Modest elegant Peruvian guesthouse interior; inviting landscape real estate photo.
- **rooms/matrimonial.webp** — One broad matrimonial double bed centered, two folded towels, white bedding and burgundy woven runner, heritage wooden headboard and two warm reading lamps. Landscape hospitality photograph.
- **rooms/doble.webp** — Two independent twin beds side by side with clear aisle, white linens, burgundy runners, wood furniture, warm Andean hotel room. Landscape editorial hotel photography.
- **rooms/familiar.webp** — Warm spacious family room with one queen bed and two single beds, light curtains, natural daylight, white linens and burgundy blankets, wood headboards. Landscape hospitality photo.
- **rooms/superior.webp** — Premium guesthouse room with wide king bed, burgundy throw, modern wood finishes, lounge chair, warm sunlight. Landscape hospitality photograph.
- **services/ayacucho.webp** — Wide panoramic landscape photograph across Ayacucho Peru, mountainous skyline, layered Andes and colonial rooftops, small church tower at right, twilight warm light. Horizontal atmospheric banner.
- **avatars/cuenta.webp** — Square neutral professional account avatar illustration, minimalist gender-neutral bust, cream background and dark burgundy accents, gentle geometric forms. No lettering.

Para `rooms/triple.webp` se usó «Landscape hotel photograph of a triple guestroom in an Ayacucho guesthouse. Exactly three independent single beds lined side by side separated by narrow aisles. White linen, deep burgundy runners, warm natural light, wood headboards and glowing bedside lamps. No people, text or watermark.». El logotipo SVG de techo y cama se dibujó como recurso vectorial del portal.

## Revisión personal

[Portal HTTPS](https://127.0.0.1:60421/) · [Disponibilidad del backend](https://127.0.0.1:60420/health/ready)

La cuenta CUSTOMER es `cliente@demo.test`. Para recuperar la contraseña local, ejecuta `pwsh -NoProfile -File .\scripts\t24b-demo.ps1 credenciales` desde la raíz. El certificado de la demo es autofirmado. Quedan pendientes la revisión humana de fidelidad y accesibilidad, la aceptación académica y los criterios de T24/T24-A ya abiertos.
