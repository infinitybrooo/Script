# Infinity Script para Claude

La ruta del conector personalizado es `https://infinity-script-api-staging.ramonhern11.workers.dev/mcp/claude`. Es una ruta nueva. Solo estará disponible cuando se publique el Worker con estos cambios. Conserva el servidor de ChatGPT en `/mcp`.

## Publicación del backend

Desde una copia completa de la revisión con el cambio, entra en backend y usa la versión de Node del proyecto. Ejecuta estos comandos para comprobar la compilación local.

```sh
npm ci
npm run types
npm run check
npx tsx --test tests/mcp.test.ts
npx wrangler deploy --dry-run
```

Para activar la ruta, el responsable del despliegue debe publicar esa revisión en el Worker existente infinity-script-api-staging con el procedimiento habitual del estudio. Confirma que la revisión incluya cualquier cambio posterior del servidor y todos los recursos estáticos. No hace falta modificar las tablas, registrar una nueva redirección en Google ni copiar secretos. Para revertir, restaura la versión anterior del Worker y revoca las autorizaciones de Claude que se hayan concedido. La reversión de código por sí sola conserva los registros de OAuth.

## Conexión después de publicar

1. En Claude abre Configuración → Conectores → Añadir conector personalizado. Usa el nombre Infinity Script y pega la URL completa de arriba, sin barra final.
2. Deja vacíos los campos opcionales de ID y secreto. Claude debe registrar el cliente automáticamente. No pegues tokens de ChatGPT ni credenciales de Drive.
3. Pulsa Conectar. Revisa el destino claude.ai y los permisos solicitados y usa tu identidad de Google autorizada por el estudio. Los permisos anunciados incluyen lectura, escritura y comentarios. Los roles del estudio siguen vigentes. Mantén la confirmación de acciones de escritura en Claude.
4. Para la primera comprobación usa «Ejecuta únicamente studio_projects y dime qué proyectos y roles puedo consultar. No escribas ni guardes nada». Después, comprueba el listado de episodios del proyecto elegido y la lectura de uno por ID. No pruebes ediciones sobre un guion real.
5. En las instrucciones del proyecto sustituye la frase anterior sobre el MCP pendiente solo después de verificar el acceso. Conserva la skill y el protocolo editorial. El conector no transfiere memorias ni activa respaldos automáticos por sí solo.

## Diagnóstico

- Un 404 en la ruta nueva indica que debes comprobar la publicación y el nombre de la ruta. Abrir la URL en una pestaña envía GET y puede devolver 405. El transporte es MCP Streamable HTTP mediante POST.
- Un POST inicial sin autorización debe recibir 401 y el enlace a `/.well-known/oauth-protected-resource/mcp/claude`. El campo resource debe coincidir exactamente con la URL. El emisor conserva el registro dinámico, PKCE S256 y los tokens de actualización rotatorios.
- El retorno web permitido es exactamente `https://claude.ai/api/mcp/auth_callback`. Google sigue regresando al backend de Infinity Script. Si hay un error, registra la etapa y el código sin compartir tokens, cookies ni parámetros de autorización.
- La ruta original permite descubrir el esquema sin sesión. La de Claude exige sesión antes de inicializar. Cada ruta valida su propia audiencia y usa el mismo catálogo y reglas de negocio.

[Referencia de autenticación de Anthropic](https://claude.com/docs/connectors/building/authentication)

## Importación de episodios con MCP 1.20.0

Para sustituir un capítulo existente desde un maestro Markdown aprobado, pide `script_outline` con `includeMetadata: true`. Comprueba título, autores e identidad. Envía el texto del maestro en `import_script_markdown` con projectId, documentId, un requestId UUID, expectedHash, expectedFingerprint y, si corresponde, expectedWorkflowVersion. El servidor calcula la huella del texto. No envíes una URL de Drive.

Usa `dryRun: true` si necesitas simular la conversión. Un alias compartido devuelve candidatos en `speakers.ambiguous`. Al escribir, `ambiguous_speakers` impide el registro. Confirma la ficha y actualiza la previa con otro requestId y un mapa como `{"ECO":"ensayo-luz"}` en speakerMap. Si ya se registró y falta el guardado, usa `save_script`.

Para Word, `import_script_revision` y su previa admiten JSON reducido con procedencia obligatoria. Para parches, revisa el resumen con `format: "summary"` y usa su reviewReceipt para aplicar. Puedes auditar la misma previa con `format: "entries"`.

### Simulación reutilizable de Markdown

1. Consulta `script_outline` con `includeMetadata: true`. Para simular en `import_script_markdown`, envía el maestro aprobado una sola vez junto con las bases vigentes, `dryRun: true` y `reusePreview: true`. Conserva el `previewId` y revisa conteos, advertencias y hablantes. Esta opción guarda temporalmente el maestro y la conversión en la sala privada durante 30 minutos. Admite cuatro previas activas por cuenta y capítulo.
2. Si hay ambigüedades, confirma las fichas con el autor. Envía a la misma herramienta solo projectId, documentId, previewId, un requestId nuevo, `dryRun: true` y speakerMap. La nueva previa sustituye a la anterior. Revisa su resultado.
3. Con autorización y `readyToImport: true`, confirma enviando solo projectId, documentId, el último previewId y otro requestId UUID. No repitas el Markdown. Si se pierde una respuesta reintenta esa operación con los mismos argumentos y UUID. Ante una previa vencida o cambios del catálogo, documento o workflow, relee y vuelve a simular. Si el registro se completó y falta Drive, usa `save_script`.
