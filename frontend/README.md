# Portal web local

El frontend requiere un backend Hospedaje Vargas configurado y accesible por HTTPS en el equipo local. Los datos visibles provienen de su API; una base sin catálogo o portada publicados muestra los estados vacíos correspondientes.

En PowerShell, configura rutas absolutas a un certificado y clave de desarrollo **confiables para el navegador**, y la CA que valida el certificado HTTPS del backend. La clave debe guardarse fuera del repositorio. Ejemplo de variables, sustituyendo las rutas por las de tu entorno:

```powershell
$env:HV_HTTPS_CERT = 'D:\certificados-locales\frontend.pem'
$env:HV_HTTPS_KEY = 'D:\certificados-locales\frontend.key'
$env:HV_BACKEND_CA = 'D:\certificados-locales\backend-ca.pem'
$env:HV_BACKEND_URL = 'https://127.0.0.1:7243'
npm ci
npm run dev
```

Abre `https://127.0.0.1:5173/`. El proxy solo admite un backend HTTPS local y verifica su certificado; `/api` y `/media` mantienen el mismo origen del navegador. No se almacenan credenciales ni tokens de sesión en el navegador. La disponibilidad, reservas y pagos interactivos corresponden a T20.

Para la suite E2E local de prueba, con Docker, .NET y OpenSSL disponibles, instala Chromium para Playwright y ejecuta:

```powershell
$env:PLAYWRIGHT_BROWSERS_PATH = (Join-Path (Get-Location) '.t19-temp\browsers')
npx playwright install chromium
pwsh -NoProfile -File .\scripts\e2e-local.ps1
```

El script crea PostgreSQL efímero, certificados y datos sintéticos, ejecuta el backend existente y retira exclusivamente los recursos que creó. El navegador de pruebas confía en el pin del certificado temporal; el proxy verifica TLS. Las capturas se guardan en `docs/evidencias/t19/`. No ejecuta el fixture de política académica ni activa pagos.

Comprobaciones locales: `npm run typecheck`, `npm run lint` y `npm run build`.
