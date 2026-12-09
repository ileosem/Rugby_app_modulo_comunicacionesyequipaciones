# València Rugby Club — Módulo G4 (Comunicaciones y Equipaciones)

Guía rápida para arrancar la aplicación en local, desplegar en Azure y pasar las pruebas.

## URL pública en Azure (Frontend + Backend API)

- **Aplicación web (Frontend + API):** https://rugby-g4-app-e8gnb2fcb7e5hkdf.italynorth-01.azurewebsites.net
- **Comprobación de salud de la API:** https://rugby-g4-app-e8gnb2fcb7e5hkdf.italynorth-01.azurewebsites.net/api/v1/health
- **Callbacks OIDC para registrar en G1 (`g4-web`):**
  - `https://rugby-g4-app-e8gnb2fcb7e5hkdf.italynorth-01.azurewebsites.net/auth/callback`
  - `https://rugby-g4-app-e8gnb2fcb7e5hkdf.italynorth-01.azurewebsites.net/auth/logout-callback`

---

## 1. Arrancar el Frontend (modo rápido, con datos de prueba)

Abre una terminal en la raíz del proyecto (`RUGBY-APP`) y ejecuta:

```powershell
cd frontend
$env:Path = "C:\Program Files\nodejs;$env:Path"
npm install
npm run dev
```

> **Nota:** La línea `$env:Path = "C:\Program Files\nodejs;$env:Path"` asegura que se use **Node.js 20+** en lugar de versiones antiguas que pueda haber en el `PATH`. Solo hace falta ejecutar `npm install` la primera vez o cuando cambien dependencias.

Después abre en el navegador:
- **`http://localhost:5173`**

---

## 2. Arrancar Frontend + Backend real (.NET 10)

Si quieres arrancar también la API REST del módulo G4, abre **dos terminales** en `RUGBY-APP`:

- **Terminal 1 — Backend (puerto `5000`):**
  ```powershell
  dotnet run --project backend/src/modules/comunicacion-equipaciones/ComunicacionEquipaciones.Api.csproj --urls http://localhost:5000
  ```
- **Terminal 2 — Frontend (puerto `5173`, con proxy automático de `/api` a `5000`):**
  ```powershell
  cd frontend
  $env:Path = "C:\Program Files\nodejs;$env:Path"
  npm run dev
  ```

---

## 3. Ejecutar los tests automáticos

- **Tests del Backend (xUnit):**
  ```powershell
  dotnet test backend/ValenciaRugby.G4.sln
  ```
- **Tests E2E y Accesibilidad WCAG 2.1 AA (Playwright):**
  ```powershell
  cd frontend
  $env:Path = "C:\Program Files\nodejs;$env:Path"
  npm run test:e2e
  ```
  *(Si es la primera vez en ese PC, descarga Chromium antes con `npx playwright install chromium`).*

---

## 4. Probar login real contra el Mock de G1 (`https://localhost:7180`)

1. Arranca el mock de G1 (`mock/arrancar-mock.ps1`).
2. Exporta el certificado HTTPS local para Vite (una sola vez, sin subir `.cert/` a Git):
   ```powershell
   mkdir frontend\.cert
   dotnet dev-certs https --export-path frontend/.cert/localhost.pem --format Pem --no-password
   ```
3. Configura el secreto de desarrollo del cliente de servicio en local:
   ```powershell
   cd backend/src/modules/comunicacion-equipaciones
   dotnet user-secrets set "Identity:ServiceClient:ClientSecret" "mock-solo-desarrollo-g4-service"
   ```
4. Arranca Backend y Frontend: Vite servirá automáticamente en **`https://localhost:5173`**.
