# Manual de usuario · Expocentro

Guía paso a paso del sistema de gestión de eventos y solicitudes de Expocentro (Cámara de Comercio
e Industrias de Cortés). Cada sección indica para quién es. Busca la tuya en el índice o lee el
manual completo.

Este mismo manual está dentro de la aplicación, en el menú **Ayuda** (`/ayuda`). Ahí se muestran
primero las secciones que corresponden a tu rol.

| Si eres… | Lee |
|---|---|
| Visitante o cliente (sin cuenta de la CCIC) | [Visitantes](#visitantes-sin-cuenta) |
| Empleado de la CCIC | [Iniciar sesión](#iniciar-y-cerrar-sesión), [Solicitante: eventos internos](#solicitante-eventos-internos) y [Solicitante: tickets](#solicitante-tickets-a-ti-marketing-y-servicios-generales) |
| Agente de TI, Marketing o Servicios Generales | Lo anterior y [Agente de área](#agente-de-área) |
| Responsable de un área | Lo anterior y [Responsable de área](#responsable-de-área) |
| Personal de Coordinación de eventos | Lo de empleado y [Coordinación](#coordinación-de-eventos) |
| Administrador del sistema | Todo, en especial [Administración](#administración) |

Las capturas se tomaron con datos de prueba.

## Visitantes (sin cuenta)

> **Para:** todos

Cualquier persona puede consultar la información pública de Expocentro sin iniciar sesión.

![Página de bienvenida de Expocentro sin sesión](../expocentro-web/wwwroot/images/manual/publico-bienvenida.png)

1. Entra a la dirección de la aplicación. Verás la bienvenida de Expocentro.
2. Usa el menú de la izquierda (en el celular, el botón ☰ arriba a la izquierda):
   - **Espacios:** los salones y áreas disponibles para reuniones, congresos y exposiciones.
   - **Servicios:** lo que Expocentro ofrece para tu evento.
   - **Cómo llegar:** la ubicación en San Pedro Sula.
   - **Solicitar cotización:** formulario para pedir información de precios.

![Página Nuestros espacios](../expocentro-web/wwwroot/images/manual/publico-espacios.png)

> **Importante:** el formulario de **Solicitar cotización** todavía está en construcción y no
> envía la información a Expocentro. Mientras tanto, comunícate directamente con el equipo de
> Expocentro.

### Instalar la aplicación

Puedes instalar Expocentro como una aplicación en tu computadora o celular:

- **Computadora (Edge o Chrome):** haz clic en el icono **Instalar** que aparece en la barra de
  direcciones.
- **Celular Android:** menú del navegador ⋮ → **Instalar aplicación** o **Agregar a pantalla de
  inicio**.
- **iPhone (Safari):** botón Compartir → **Agregar a pantalla de inicio**.

Sin internet, la aplicación instalada muestra la última copia de las páginas públicas que
visitaste. Las solicitudes, los tickets y el calendario necesitan conexión. Si no la hay, verás
un aviso de *Sin conexión*.

## Iniciar y cerrar sesión

> **Para:** empleados

Los empleados de la CCIC entran con la misma cuenta de Microsoft que usan para el correo. La
aplicación no guarda ni ve tu contraseña: el inicio de sesión lo hace Microsoft.

![Página de inicio de sesión](../expocentro-web/wwwroot/images/manual/publico-login.png)

1. Haz clic en **Iniciar sesión** (abajo en el menú, o el icono de persona arriba a la derecha en
   el celular).
2. Haz clic en **Iniciar sesión con Microsoft**.
3. Escribe tu correo `@ccichonduras.org` y tu contraseña en la página de Microsoft. Si te lo
   pide, aprueba la verificación en tu celular.
4. Volverás a Expocentro, a tu panel de **Inicio**.

La primera vez que entras, el sistema te registra solo, con el rol **Solicitante**. Si en tu
perfil aparece el departamento *Sin asignar*, pide al administrador que te lo asigne.

**Cerrar sesión:** abajo en el menú, junto a tu nombre, haz clic en el icono de salida
(→). Hazlo siempre en computadoras compartidas.

**Si no puedes entrar:**

- *Acceso denegado:* tu usuario está desactivado. Habla con el administrador del sistema.
- *Error al iniciar sesión:* vuelve a intentarlo. Si sigue fallando, avisa a TI con la hora y el
  mensaje que viste.

## Solicitante: eventos internos

> **Para:** empleados

Todo empleado puede reservar un salón para un evento interno de su departamento. La solicitud
pasa por estos estados:

| Estado | Qué significa |
|---|---|
| **Borrador** | La estás llenando. Solo tú la ves y puedes cambiarla. |
| **Enviada** | Ya está en la bandeja de Coordinación. Ya no puedes modificarla. |
| **En revisión** | Coordinación la está revisando. |
| **Aprobada** | El salón quedó reservado para tu evento. |
| **Rechazada** | Coordinación no la aprobó; verás el motivo. |
| **Cancelada** | Se canceló y el salón quedó libre. |

### Tu panel de inicio

Al entrar verás tu **Inicio**: los botones **Nueva solicitud** y **Ver disponibilidad**, el
conteo de tus solicitudes (total, borradores, esperando respuesta y aprobadas) y la actividad
reciente.

![Panel de inicio del solicitante](../expocentro-web/wwwroot/images/manual/solicitante-inicio.png)

### Ver la ocupación de los salones

Antes de pedir un salón, revisa si está libre.

1. En el menú, haz clic en **Calendario de salones**.
2. Elige un salón en la lista de arriba o deja *Todos los salones*.
3. Cambia entre **Mes**, **Semana** y **Lista**, y usa las flechas ‹ › para moverte entre
   fechas.

![Calendario de salones](../expocentro-web/wwwroot/images/manual/solicitante-calendario.png)

Los colores indican: **azul**, evento interno aprobado; **morado**, evento externo confirmado;
**borde punteado**, solicitud todavía en trámite (el salón aún no está reservado). Puedes ver la
ocupación de todos los salones, pero solo abrir el detalle de tus propias solicitudes.

### Crear una solicitud de evento

La solicitud tiene cinco pasos. Puedes guardar y salir en cualquier momento: queda como
**Borrador** en *Mis solicitudes*.

**Paso 1. Datos generales**

1. En el menú, haz clic en **Eventos** y luego en **Nueva solicitud** (o usa el botón del
   calendario).
2. Escribe el **nombre del evento**, el **departamento a cargo** y la **cantidad de personas**.
3. Elige el **salón**, la **fecha y hora de inicio** y la **fecha y hora de fin**.
4. Si necesitas algo más (decoración, señalización, parqueo), escríbelo en **Información
   adicional**.
5. Haz clic en **Guardar y continuar**.

![Paso 1: datos generales de la solicitud](../expocentro-web/wwwroot/images/manual/solicitud-1-datos.png)

Si el salón ya está reservado en ese horario, o la cantidad de personas supera su capacidad, el
sistema te avisa y no deja continuar. Si otra solicitud en trámite pide el mismo horario, verás
una advertencia: puedes seguir, y Coordinación decidirá.

**Paso 2. Montaje**

Marca cómo quieres el salón acomodado (auditorio, escuela, mesa en U…) y, si aplica, la cantidad
y observaciones. Haz clic en **Guardar y continuar**.

![Paso 2: montaje](../expocentro-web/wwwroot/images/manual/solicitud-2-montaje.png)

**Paso 3. Servicios**

Marca los servicios que necesitas (audio, data show, micrófono, internet…) con su cantidad. Haz clic en
**Guardar y continuar**.

**Paso 4. Alimentación**

Indica si el evento **requiere alimentación**. Si eliges *Sí*, escribe la cantidad de personas,
la hora aproximada, marca agua, café o refrigerio y describe el menú. Haz clic en **Guardar y
continuar**.

![Paso 4: alimentación](../expocentro-web/wwwroot/images/manual/solicitud-3-alimentacion.png)

**Paso 5. Resumen y envío**

1. Revisa todos los datos. Con **Editar** vuelves a cualquier sección sin perder lo demás.
2. Si falta algo, verás un aviso amarillo con lo que hay que completar.
3. Haz clic en **Enviar a Coordinación**.

![Paso 5: resumen antes de enviar](../expocentro-web/wwwroot/images/manual/solicitud-4-resumen.png)

Al enviarla ya no puedes modificarla. Coordinación recibe un correo y tú verás la solicitud en
estado **Enviada**.

![Solicitud enviada](../expocentro-web/wwwroot/images/manual/solicitud-5-enviada.png)

### Dar seguimiento a tus solicitudes

1. En el menú, haz clic en **Eventos**. Verás *Mis solicitudes*.
2. Usa las pestañas **Todas**, **Borradores**, **En trámite**, **Aprobadas** y **Rechazadas /
   canceladas**.
3. Haz clic en **Ver** para abrir una solicitud, o en **Continuar** para terminar un borrador.

![Mis solicitudes](../expocentro-web/wwwroot/images/manual/solicitante-mis-solicitudes.png)

En el detalle, el **Historial** muestra cada cambio de estado, quién lo hizo y el comentario de
Coordinación. Cuando Coordinación aprueba, rechaza o cancela tu solicitud, también te llega un
correo.

![Solicitud aprobada con su historial](../expocentro-web/wwwroot/images/manual/solicitud-6-aprobada.png)

### Adjuntar archivos

En el detalle de la solicitud, en **Archivos**, haz clic en **Elegir archivo**, selecciona el
documento y haz clic en **Subir**. Se aceptan PDF, JPG y PNG de hasta 5 MB, máximo 5 archivos por
solicitud. Puedes eliminar los archivos que subiste. En una solicitud cancelada o rechazada ya no
se pueden subir ni eliminar archivos.

### Cancelar una solicitud

- **Borrador:** en el resumen, haz clic en **Descartar esta solicitud**.
- **Enviada, en revisión o aprobada:** en el detalle, haz clic en **Cancelar solicitud**, escribe
  el motivo si quieres y confirma. Se puede cancelar hasta que termine el evento. Si ya estaba
  enviada, Coordinación recibe un aviso. El salón queda libre.

## Solicitante: tickets a TI, Marketing y Servicios Generales

> **Para:** empleados

Un **ticket** es un pedido de ayuda a un área de servicio: TI (equipo, impresoras, accesos…),
Marketing (diseño, redes sociales, impresos…) o Servicios Generales y Mantenimiento (electricidad,
aire acondicionado, mobiliario…).

### Crear un ticket

1. En el menú, en *Solicitudes*, haz clic en el área: **Tecnología de la Información**,
   **Marketing** o **Servicios Generales y Mantenimiento**.
2. Elige la **categoría**, escribe un **asunto** corto y **describe** el problema con detalle.
3. Elige la **prioridad**. Cada una tiene un tiempo de respuesta: *Baja* 72 horas, *Media* 24
   horas, *Alta* 8 horas, *Urgente* 2 horas. Usa *Urgente* solo si el trabajo está detenido.
4. Si el ticket es para un evento, elígelo en **Evento**. Si tienes una foto o un documento,
   adjúntalo.
5. Haz clic en **Enviar ticket**.

![Formulario de nuevo ticket](../expocentro-web/wwwroot/images/manual/ticket-1-nuevo.png)

El ticket recibe un código (por ejemplo, `TI-2026-0002`) y el área recibe un aviso por correo.

![Ticket recién creado](../expocentro-web/wwwroot/images/manual/ticket-2-creado.png)

### Seguir tus tickets

1. En el menú, haz clic en **Mis tickets**.
2. Usa las pestañas **Abiertos**, **Resueltos**, **Cerrados / cancelados** y **Todos**.
3. Abre un ticket para ver su estado, quién lo atiende, la fecha límite y la conversación.

![Mis tickets](../expocentro-web/wwwroot/images/manual/solicitante-mis-tickets.png)

En **Conversación** puedes escribir al área (por ejemplo, para dar más información) y en
**Archivos** puedes adjuntar documentos. Te llega un correo cuando el área te escribe, pone el
ticket en espera o lo resuelve.

### Confirmar la solución o reabrir

Cuando el área marca tu ticket como **Resuelto**, verás un recuadro verde con la solución:

![Ticket resuelto, esperando confirmación](../expocentro-web/wwwroot/images/manual/ticket-3-resuelto.png)

- Si todo quedó bien, haz clic en **Sí, quedó resuelto**. El ticket se cierra.
- Si el problema sigue, escribe qué falta en el comentario (es obligatorio) y haz clic en **No,
  reabrir**. El ticket vuelve al área.

### Cancelar un ticket

Si ya no lo necesitas, abre el ticket y haz clic en **Cancelar ticket** (abajo). Escribe el motivo
si quieres y confirma. Solo puedes cancelar tus tickets mientras no estén resueltos.

## Agente de área

> **Para:** agentes, responsables de área, Administración

Los **agentes** son las personas de TI, Marketing o Servicios Generales que atienden los tickets
de su área. El administrador los agrega en *Áreas de servicio*. Si eres agente, en el menú verás
la sección **Mi área**.

### La bandeja de tickets

1. En el menú, en *Mi área*, haz clic en **Bandeja de tickets**. El número naranja indica los
   tickets sin asignar.
2. Usa las pestañas: **Sin asignar**, **Asignados a mí**, **Abiertos**, **Fuera de tiempo** (ya
   pasó la fecha límite), **Resueltos** y **Cerrados**.
3. Busca por código, asunto o solicitante y haz clic en **Filtrar**.

![Bandeja de tickets del área](../expocentro-web/wwwroot/images/manual/agente-bandeja.png)

### Atender un ticket

1. Abre el ticket. A la derecha está el panel **Gestión**.
2. Si nadie lo atiende, haz clic en **Tomar ticket**. Queda asignado a ti.
3. En **Cambiar estado**, elige la acción y haz clic en **Aplicar**:
   - **Trabajar en el ticket:** pasa a *En proceso*.
   - **Poner en espera:** cuando necesitas información del solicitante o de un proveedor.
   - **Marcar como resuelto:** cuando terminaste. El solicitante confirmará o lo reabrirá.
   - **Cancelar ticket:** si no procede.

   Para poner en espera, resolver o cancelar, el **comentario es obligatorio**: el solicitante lo
   recibe por correo.
4. Si hace falta, cambia la **prioridad** y haz clic en **Cambiar**. La fecha límite se
   recalcula.

![Ticket con el panel de gestión y una nota interna](../expocentro-web/wwwroot/images/manual/agente-ticket.png)

### Comentarios y notas internas

En **Agregar comentario** escribe y haz clic en **Enviar**. El solicitante lo ve y recibe un
correo. Si marcas **Nota interna (el solicitante no la ve)**, el comentario solo lo ven los
agentes del área y el administrador; aparece en color naranja.

## Responsable de área

> **Para:** responsables de área, Administración

El **responsable** es un agente con permisos extra en su área.

### Asignar o reasignar tickets

En el panel **Gestión** de un ticket, en **Atiende**, elige al agente en la lista y haz clic en
**Asignar**. El agente recibe un correo. Puedes reasignar un ticket aunque ya lo tenga otra
persona.

### Reportes del área

1. En el menú, en *Mi área*, haz clic en **Reportes**.
2. Elige el período (**Desde** y **Hasta**) y haz clic en **Aplicar**.
3. Revisa la métrica clave (tickets resueltos a tiempo), el tiempo promedio hasta resolver, los
   abiertos fuera de tiempo, el embudo de tickets y los totales por área.
4. Para trabajar los datos en Excel, haz clic en **Exportar resumen** o **Exportar detalle**
   (archivos CSV).

![Reportes de tickets del área](../expocentro-web/wwwroot/images/manual/responsable-reportes.png)

Solo ves los datos de tu área.

## Coordinación de eventos

> **Para:** Coordinación, Administración

El personal de Coordinación revisa las solicitudes internas, registra los eventos de clientes
externos y lleva el control de los salones. En el menú verás la sección **Coordinación**.

### La bandeja de solicitudes

1. En el menú, haz clic en **Bandeja de solicitudes**. El número naranja indica las solicitudes
   enviadas que esperan respuesta.
2. Usa las pestañas **Por atender**, **Aprobadas**, **Rechazadas**, **Canceladas** y **Todas**.
3. Filtra por texto, tipo (internos o externos), salón y fechas, y haz clic en **Filtrar**.

![Bandeja de Coordinación](../expocentro-web/wwwroot/images/manual/coordinacion-bandeja.png)

### Revisar, aprobar o rechazar

1. Haz clic en **Revisar** en la solicitud.
2. Haz clic en **Tomar para revisión**. El solicitante ve que ya la estás atendiendo.
3. Revisa los datos, el montaje, los servicios, la alimentación y los archivos. Si hay otras
   solicitudes para el mismo salón y horario, verás un aviso con los conflictos.
4. Decide:
   - **Aprobar:** escribe un comentario si quieres y haz clic en **Aprobar y reservar salón**. El
     salón queda bloqueado para ese horario.
   - **Rechazar:** haz clic en **Rechazar**, escribe el motivo y confirma.

   En los dos casos, el solicitante recibe un correo.

![Detalle de una solicitud con el panel de decisión](../expocentro-web/wwwroot/images/manual/coordinacion-detalle.png)

Si el salón ya está reservado por un evento aprobado, el botón de aprobar aparece desactivado con
el aviso *No se puede aprobar: el salón ya está reservado*.

### Registrar un evento externo

Los eventos de clientes externos (ventas de Expocentro) se registran directamente como
aprobados.

1. En el menú, haz clic en **Registrar evento externo**.
2. Llena los datos del **cliente**: nombre, referencia de SAP (opcional), contacto, teléfono y
   correo.
3. Llena el **evento**: nombre, cantidad de personas, salón, fechas y horas.
4. En **Logística**, anota montaje, servicios y otros detalles.
5. Haz clic en **Registrar reserva**.

![Formulario para registrar un evento externo](../expocentro-web/wwwroot/images/manual/coordinacion-evento-externo.png)

Para corregirlo después, ábrelo desde la bandeja y haz clic en **Editar evento externo**.

### Cancelar un evento

En el detalle, haz clic en **Cancelar evento** y escribe el **motivo** (obligatorio para Coordinación).
El salón queda libre y, si es un evento interno, el solicitante recibe un correo.

### Reportes de eventos

1. En el menú, en *Coordinación*, haz clic en **Reportes**.
2. Elige el período y haz clic en **Aplicar**.
3. Revisa la tasa de aprobación, el embudo de solicitudes internas (creadas → enviadas →
   aprobadas) y los eventos confirmados por salón.
4. Haz clic en **Exportar resumen** o **Exportar detalle** para descargar los datos en CSV.

![Reportes de eventos](../expocentro-web/wwwroot/images/manual/coordinacion-reportes.png)

## Administración

> **Para:** Administración

El administrador (TI) tiene acceso a todo lo anterior y, además, a la sección **Administración**
del menú.

### Usuarios

Los empleados se registran solos la primera vez que inician sesión. Aquí asignas su departamento
y su rol.

1. En el menú, haz clic en **Usuarios**. Busca por nombre o correo.
2. Haz clic en **Editar** en el usuario.
3. Elige el **departamento** y el **rol**: *Solicitante*, *Coordinador* o *Administrador*.
4. Para impedir que alguien entre (por ejemplo, si dejó la CCIC), desmarca **Usuario activo**.
5. Haz clic en **Guardar**.

![Lista de usuarios](../expocentro-web/wwwroot/images/manual/admin-usuarios.png)

![Editar un usuario](../expocentro-web/wwwroot/images/manual/admin-usuario-editar.png)

Los roles también se pueden dar desde Microsoft Entra ID. Si quitas un rol en Entra ID, bájalo
también aquí: el sistema nunca baja un rol solo. No puedes quitarte a ti mismo el rol de
administrador ni desactivarte.

### Salones

1. En el menú, haz clic en **Salones**.
2. Haz clic en **Editar** (o en **Nuevo salón**).
3. Escribe el nombre, la descripción y la **capacidad máxima**. Si la dejas vacía (*Por
   definir*), no se valida el aforo.
4. En **Salón combinado**, indica si el salón **forma parte de** otro. Por ejemplo,
   *Emprendedores 1* forma parte de *Centro de Convenciones Emprendedores*: reservar el combinado
   bloquea sus partes, y reservar una parte bloquea el combinado.
5. Desmarca **Activo** para que el salón deje de aparecer en los formularios de reserva.
6. Haz clic en **Guardar**.

![Lista de salones](../expocentro-web/wwwroot/images/manual/admin-salones.png)

### Áreas de servicio y agentes

1. En el menú, haz clic en **Áreas de servicio** y luego en **Editar** en el área.
2. En **Datos del área**, puedes cambiar el nombre, la descripción y el **buzón de avisos** (un
   correo compartido, por ejemplo `soporte@ccichonduras.org`). Si lo dejas vacío, los avisos de
   tickets nuevos llegan a cada agente. Haz clic en **Guardar**.
3. En **Agentes**, elige un usuario en *Agregar agente…*, marca **Responsable** si corresponde y
   haz clic en **Agregar**.
4. Con los botones de cada agente puedes hacerlo o quitarlo como responsable, o quitarlo del área.
   Quien se quita del área pierde de inmediato el acceso a sus tickets.

![Área de servicio con sus agentes](../expocentro-web/wwwroot/images/manual/admin-area-servicio.png)

Un área sin agentes muestra el aviso *El área no tiene agentes: nadie verá sus tickets*.

### Auditoría

La bitácora registra quién hizo qué y cuándo: inicios de sesión, cambios de estado, cambios de
usuarios y salones, entre otros. Los registros no se pueden modificar ni borrar.

1. En el menú, haz clic en **Auditoría**.
2. Busca por usuario, correo, código o descripción; filtra por tipo de acción y fechas.
3. Con **Abrir** vas al registro afectado; con **Historial** ves todos sus cambios.

![Bitácora de auditoría](../expocentro-web/wwwroot/images/manual/admin-auditoria.png)

### Reportes

En **Administración → Reportes** ves los reportes de eventos y los de tickets de **todas** las
áreas, con las mismas opciones de período y exportación que Coordinación y los responsables.

## Preguntas frecuentes

> **Para:** todos

**No veo el menú en el celular.** Toca el botón ☰ arriba a la izquierda.

**¿Por qué no puedo editar mi solicitud?** Solo se edita en *Borrador*. Si ya la enviaste y
necesitas un cambio, cancélala y crea una nueva, o escribe a Coordinación.

**El sistema no me deja elegir un horario.** El salón ya tiene un evento aprobado en ese horario,
o la cantidad de personas supera su capacidad. Revisa el *Calendario de salones* y elige otro
horario o salón.

**No me llegan los correos.** Revisa la carpeta de correo no deseado. Todo lo que avisa el
correo también se ve en la aplicación: el historial de la solicitud o la conversación del ticket.

**No veo la sección Coordinación, Mi área o Administración.** Esas secciones dependen de tu rol.
Si crees que deberías tenerlas, pide al administrador que revise tu usuario.

**Veo la página «Sin conexión».** No hay internet. Las páginas públicas que ya visitaste se pueden
ver sin conexión; lo demás necesita internet.

**¿Qué datos guarda la aplicación?** Consulta la **Política de privacidad**, enlazada al pie de
cada página.
