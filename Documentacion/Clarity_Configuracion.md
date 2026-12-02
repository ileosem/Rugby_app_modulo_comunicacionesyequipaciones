# Configuración de Microsoft Clarity – Grupo 4 (G4)

- **Proyecto:** `Rugby app`
- **Project ID:** `zmuz775mj4`
- **Responsable de integrarlo en el frontend:** Nicolás (cuando cree `frontend/index.html`)
- **Uso en el proyecto:** Mapas de calor y grabaciones de prueba para la **Sección 11 (Evaluación del módulo)** y **Anexo B** de `Trabajo academico 2.docx` (DCU).

## Código de seguimiento para `frontend/index.html`

Pegar dentro de `<head>...</head>` en `frontend/index.html`:

```html
<script type="text/javascript">
    (function(c,l,a,r,i,t,y){
        c[a]=c[a]||function(){(c[a].q=c[a].q||[]).push(arguments)};
        t=l.createElement(r);t.async=1;t.src="https://www.clarity.ms/tag/"+i;
        y=l.getElementsByTagName(r)[0];y.parentNode.insertBefore(t,y);
    })(window, document, "clarity", "script", "zmuz775mj4");
</script>
```

## Regla obligatoria de privacidad (Constitución Principio IV)

- En el panel de Microsoft Clarity: **Settings → Masking → Strict** (para ocultar automáticamente textos introducidos en formularios como «Quiero unirme» o incidencias).
- Las pruebas con usuarios se realizan siempre con **datos ficticios**, sin datos personales reales ni de menores.
