# Interfaz nativa y arranque · Windows 1.6.0 / Android 0.4.0 (25)

13 de noviembre de 2026.

El rediseño de biblioteca, navegación, botones, fichas y cuenta está incluido en los paquetes de la aplicación. La instalación de esta PC se actualizó de **1.4.7.0 a 1.6.0.0** y se abrió desde su ruta instalada para comprobar la interfaz.

## Entrada con el logo

Se conserva el archivo original del estudio. La entrada combina fondo con luz radial, dos contornos suaves, aparición y acercamiento del logo, título y texto en secuencia. La entrada dura aproximadamente 1,08 s y la salida 230 ms. Si la inicialización tarda más, continúa una luz de carga discreta y el mensaje refleja el paso real; no se muestra un porcentaje inventado.

La composición aparece en la ventana existente y se retira al quedar lista la biblioteca o el documento. Las animaciones y tareas se liberan al salir o cerrar durante la entrada. No se mueve el editor ni se modifica su formato.

WPF usa Storyboard y respeta SystemParameters.ClientAreaAnimation. MAUI usa Animation y su propiedad de instancia IsEnabled para consultar la política del dispositivo. Con movimiento reducido el logo y los textos se muestran completos sin esperar una secuencia decorativa. Se usan las bibliotecas nativas ya presentes en el proyecto.

Referencias de las APIs: [Storyboards de WPF](https://learn.microsoft.com/dotnet/desktop/wpf/graphics-multimedia/storyboards-overview), [Animation.IsEnabled en MAUI](https://learn.microsoft.com/en-us/dotnet/api/microsoft.maui.controls.animation.isenabled?view=net-maui-10.0).

## Comprobaciones

- Windows Release compila sin errores ni advertencias. El instalador autocontenido y el actualizador se generaron correctamente.
- El paquete Windows pasó 12 comprobaciones del arranque: fotogramas intermedios, logo final, movimiento reducido, salida, eliminación de clocks y de la capa, y cierre durante la entrada.
- Las comprobaciones existentes de biblioteca (12), presentación (16) y acceso (9) pasaron.
- La instalación terminó con código 0, sin reiniciar Windows. El ensamblado instalado coincide con el paquete. La huella del catálogo local se mantuvo durante la instalación.
- Se conservó el instalador anterior como punto de recuperación local.
- Android Debug QA y Release compilan. La APK Release conserva el paquete studio.infinitybrothers.script, versión 0.4.0, código 25 y arquitecturas arm64-v8a / x86_64.
- Firma Android original comprobada: SHA-256 del certificado 5d9424b2da05cf51f12c4ad050b74524e72d0236fc5697fa7e86b0a572c4c218.
- Se grabó el arranque del emulador QA hasta la biblioteca y se comprobó la retirada de la capa. Se repitió con animator_duration_scale=0; la biblioteca quedó disponible. La configuración del emulador se restauró.
- Se revisó visualmente la aplicación Windows instalada. Las capturas con datos de ensayo se identifican como tales.

## Entrega

El instalador Windows 1.6.0 y la APK Android 0.4.0 son paquetes completos. La instalación local Windows está aplicada. La APK se entrega para instalar sobre la anterior sin desinstalar; no se probó en un teléfono físico.

En la entrega inicial se generaron e instalaron los paquetes locales. Posteriormente, el 13 de noviembre de 2026, el usuario autorizó su publicación OTA y ambos canales estables quedaron actualizados.

Windows 1.6.0 / código 1006000 se publicó como f2574a2f-9d50-4875-80a9-bbb613efe848. Android 0.4.0 / código 25 se publicó como 0f37a6f8-92e6-4a34-af46-6f45d0aaa25a. Los objetos están en R2 privado; se descargaron completos por la API autenticada y se verificaron sus bytes, firma Windows y certificado Android. El acceso anónimo a las dos rutas devuelve 401.

Los enlaces base de GitHub no se cambiaron; esos instaladores pueden actualizarse desde la aplicación. El backend, permisos y SchemaVersion 5 permanecen sin cambios. Los recibos sin credenciales se conservan en la entrega del chat.

La evidencia y los paquetes se entregan en outputs/infinity-script-1.6.0 del chat. La vista previa GIF repite la secuencia para revisarla; la aplicación reproduce la entrada una sola vez por arranque.
