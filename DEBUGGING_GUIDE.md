# 🔍 GUÍA DE DEBUGGING - Búsqueda de Cliente

## Pasos para Identificar el Problema

### 1. Abre la Consola del Navegador
- **Chrome/Edge**: Presiona `F12` → Tab "Console"
- **Firefox**: Presiona `F12` → Tab "Console"

### 2. Ingresa una Cédula de Prueba
- Por ejemplo: `1234567890`

### 3. Haz Clic en "Buscar"

### 4. Observa la Consola
Deberías ver mensajes como:
```
Script iniciado
Elementos cargados: {btnBuscar: 1, cedulaBuscar: 1, importErrorAlert: 1}
Botón buscar clickeado
Cédula ingresada: 1234567890
Iniciando búsqueda para cédula: 1234567890
Token CSRF: Encontrado
Respuesta recibida: {success: true, data: {...}}
```

---

## Posibles Problemas y Soluciones

### ❌ **Problema 1: "Token CSRF: NO ENCONTRADO"**
**Causa**: El token CSRF no está en la página
**Solución**: Verifica que `@Html.AntiForgeryToken()` esté presente en la vista

### ❌ **Problema 2: Error 400 en la Consola**
**Causa**: Probablemente hay un error de validación en el controlador
**Solución**: 
- Abre la Tab "Network" en F12
- Observa la request POST a `ImportClientByCedula`
- Haz click para ver la respuesta completa
- Copia la respuesta y envía al desarrollador

### ❌ **Problema 3: Error 401 (Unauthorized)**
**Causa**: Sesión no válida o token expirado
**Solución**:
- Cierra sesión
- Vuelve a iniciar sesión
- Intenta de nuevo

### ❌ **Problema 4: "Error al conectar con el servidor"**
**Causa**: La API backend no está respondiendo
**Solución**:
- Verifica que el servidor backend está corriendo
- Verifica que `/api/clientes/import/{cedula}` está disponible
- Revisa los logs del servidor

---

## Información para Reportar

Si el problema persiste, proporciona:

1. **Mensajes de la Consola** (copy-paste completo)
2. **Error de Network**:
   - Tab "Network" → Click en POST request
   - Copia el contenido de "Response"
3. **Tu entorno**:
   - URL que estás usando
   - Tipo de cédula que intentas buscar
   - ¿Funciona en el formulario manual?

---

## Variables Útiles en Consola

Puedes ejecutar directamente en la consola para debugging:

```javascript
// Ver el token CSRF
$('input[name="__RequestVerificationToken"]').val()

// Ver la URL del endpoint
'@Url.Action("ImportClientByCedula", "Clientes")'

// Ver datos actualmente guardados
currentClientData

// Hacer una búsqueda manual
searchAndImportClient('1234567890')
```

