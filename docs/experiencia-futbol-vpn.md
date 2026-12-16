# Experiencia Fútbol: Active Directory y VPN

Documento de implementación y seguimiento. Inicio: 2026-12-15.
Estado al 2026-12-16: conexión IKEv2/pool y AD/NPS preparados. Retorno Windows confirmado: 10.77.200.0/24 por Ethernet 3 vía 192.168.200.6. Hook updown cargado e ip_forward=1 confirmado; archivos de persistencia creados. Instalador Windows v1.0.7 compilado y publicado correctamente mediante GitHub Actions; equipo piloto Windows 11 en domicilio. Móviles pospuestos por el usuario. Autenticación real y tráfico por túnel todavía pendientes.

## Datos vigentes desde 2026-12-16

| Equipo / servicio | Dirección vigente |
| --- | --- |
| Linux VPN pública | 66.97.32.127 |
| Linux VPN privada / cliente RADIUS | 192.168.200.6 |
| Windows pública | 66.97.32.20 |
| Windows privada / AD / DNS / NPS | 192.168.200.5 |
| Dominio / NetBIOS | ad.experienciafutbol.com / XPFU |

Las IP Linux anteriores 201.32.136.88 y 192.168.200.33 se conservan en el historial de diagnóstico, incluidos intentos fallidos y el borrador de soporte del 2026-12-15. No reutilizar esos ejemplos como instrucciones actuales. Inventario Linux de host, distribución, interfaces, IPv6 y gateway corresponde a la instancia anterior; revalidarlo si se recreó o migró la VM. SSH fue informado en 5995; pendiente verificarlo tras el cambio.

## 1. Objetivo y arquitectura propuesta

Acceso remoto desde Windows con credenciales de Active Directory, conservando el asistente SimplitVPN y el túnel dividido.

```text
Windows / SimplitVPN
        | IKEv2, Internet, UDP 500/4500
Router / firewall (IP pública y reenvío hacia Linux)
        |
Linux VPN: strongSwan y certificado de servidor
        | RADIUS, red interna
Windows Server: NPS -> Active Directory y DNS
        |
Autorización mediante grupo VPN-Usuarios
```

Propuesta pendiente de contrastar con Oilmetal: strongSwan delega EAP en NPS mediante eap-radius. No se presupone que Oilmetal tenga ese backend. NPS puede instalarse en el Windows Server inicial; un servidor miembro separado permite separar roles si hay recursos. Linux no necesita incorporarse al dominio para esta arquitectura.

Confirmado: la empresa no tiene AD. Se necesita crear un bosque nuevo. Hay una instalación de Windows Server 2022 Standard, build 20348, prevista también para Terminal Server.

### Decisión pendiente: AD y Terminal Server

Recomendación: separar AD/DNS/NPS y las sesiones de trabajo en dos instalaciones de Windows, aunque sean dos VM sobre un mismo host físico. No confundir un único servidor físico con una única instalación de sistema operativo.

Un DC concentra credenciales y políticas del dominio; alojar además aplicaciones y sesiones de usuarios aumenta la exposición y altera el modelo habitual de permisos locales/RDP. No se asume que todos los roles del despliegue RDS puedan coexistir: revisar los roles concretos antes de instalar. No dar privilegios de administrador de dominio a usuarios para resolver acceso por RDP.

Confirmado: Windows es una VM del proveedor, no se puede crear otra VM y Terminal Server todavía no tiene usuarios trabajando. Hay consola del proveedor además de RDP. Pendiente consultar recursos y roles instalados. Evaluar el diseño combinado y sus restricciones antes de promoverlo; esta guía no marca esa combinación como validada.

La IP 192.168.200.5 corresponde al Windows actual. Si se crea una VM AD separada, reservar otra IP y mantener la .5 para Terminal Server; no duplicar direcciones.

## 2. Datos por confirmar

Datos informados por el usuario el 2026-12-15. Las direcciones públicas están identificadas, pero su forma de asignación, NAT y reglas de ingreso siguen pendientes de revisión.

| Dato | Valor / estado |
| --- | --- |
| Linux: IP pública / privada | Vigentes confirmadas el 2026-12-16: 66.97.32.127 / 192.168.200.6 |
| Windows: IP pública / privada | Confirmadas: 66.97.32.20 / 192.168.200.5 |
| LAN | 192.168.200.0/24 informada; revisar máscara efectiva, gateway y VLAN en sistemas |
| Dominio de la empresa | experienciafutbol.com confirmado; sin acceso actual para modificar DNS público |
| Dominio AD existente | No existe, confirmado |
| Dominio AD nuevo | ad.experienciafutbol.com, creado y verificado con Get-ADDomain |
| Nombre NetBIOS | XPFU, verificado con Get-ADDomain |
| Dirección inicial de conexión VPN | 66.97.32.127; no depender de cambios en DNS público |
| Nombre público VPN futuro | vpn.experienciafutbol.com, propuesta para cuando haya acceso al DNS |
| Plataforma de virtualización | VM del proveedor; usuario confirma que no puede crear otra VM |
| Windows Server: versión y licencia | Windows Server 2022 Standard, 10.0.20348 build 20348; verificar activación y licencias/CAL según despliegue |
| Hardware y pertenencia actuales | RDO / OpenStack Compute; 17.161.977.856 bytes de RAM (aprox. 16 GiB); WORKGROUP, PartOfDomain=False |
| Roles consultados | AD DS, DNS, NPAS, RDS Session Host, Connection Broker, RDS Licensing e Hyper-V: Available (no instalados) |
| DNS de interfaces tras promoción | WAN y Ethernet 3: IPv4 127.0.0.1 e IPv6 ::1, confirmado por consulta actual; antes de promover se habían configurado a 192.168.200.5 |
| Windows actual | vps-6739591-x; previsto para AD y Terminal Server por restricción de infraestructura; no renombrar todavía |
| NPS: ubicación e IP | Pendiente |
| Linux: distribución, versión y nombre | Inventario anterior: Ubuntu 26.04.1 LTS, vps-6739561-x; revalidar si cambió VM. IP privada vigente 192.168.200.6 |
| Pool de direcciones VPN | Pendiente; no superponer con LAN, otras VPN ni redes habituales de usuarios |
| Persistencia de IP del proveedor | Confirmada por usuario: direcciones públicas y privadas permanecen fijas, aunque Windows reciba las IP por DHCP |
| Redes y servicios permitidos | Pendiente |
| Usuarios simultáneos / necesidad de MFA | Pendiente |
| Router, acceso administrativo y CGNAT/doble NAT | Pendiente |
| Copias de seguridad y responsables | Pendiente |

El dominio AD, el sufijo de búsqueda del cliente y el nombre público de VPN son decisiones distintas. Si se elige ad.experienciafutbol.com, revisar también el sufijo del cliente; no copiar el actual automáticamente.

### Funcionamiento sin cambios en DNS público

- AD seguirá necesitando un nombre de dominio y DNS interno. La zona ad.experienciafutbol.com puede alojarse en el DNS de AD sin modificar el DNS público; sus clientes deben usar ese DNS interno.
- El cliente VPN apuntará inicialmente a 66.97.32.127. El certificado y la identidad IKE del gateway deben ser compatibles con esa dirección. Para Windows, revisar los requisitos de SAN: strongSwan documenta particularidades de Windows con IP en SAN de tipo dNSName; para interoperabilidad recomienda incluir también iPAddress. Probarlo en el Windows real antes de distribuir.
- Como ruta inicial, se puede usar una CA privada e instalar de forma controlada únicamente su certificado raíz público en los clientes. Guardar fuera del repositorio las claves de CA y servidor. El asistente SimplitVPN actual no instala raíces: documentar ese paso adicional o ampliar el instalador cuando se decida.
- No desactivar la validación del certificado para hacer funcionar una conexión por IP. Un cambio de IP requerirá revisar certificado, identidad y perfil.
- No configurar 66.97.32.20 como DNS del dominio ni publicar AD por esa dirección. Antes de promover el Windows, revisar interfaces y reglas del proveedor: si hay NIC pública, impedir registro DNS de la dirección pública y limitar servicios a la red interna según el diseño.
- El acceso habitual al Terminal Server será por VPN hacia 192.168.200.5. No cerrar el acceso administrativo actual hasta verificar VPN y disponer de consola o vía alternativa.

### Diagnóstico inicial de Windows (solo lectura)

Ejecutar PowerShell como administrador y compartir la salida revisada. Estos comandos no instalan roles ni cambian red, nombre o permisos.

Ejecutar una línea completa por vez, esperando que vuelva el prompt PS antes de la siguiente. No copiar los prefijos PS ni >>. Si aparece >> esperando continuación, cancelar con Ctrl+C. No dejar un carácter | al final de una línea.

```powershell
hostname
Get-CimInstance Win32_ComputerSystem | Select-Object Name,Manufacturer,Model,Domain,PartOfDomain,TotalPhysicalMemory
Get-NetIPConfiguration
Get-DnsClientServerAddress -AddressFamily IPv4
Get-WindowsFeature AD-Domain-Services,DNS,NPAS,RDS-RD-Server,RDS-Connection-Broker,RDS-Licensing,Hyper-V | Format-Table Name,InstallState
quser
```

Revisar antes de compartir los nombres de usuarios de quser; basta indicar si hay sesiones de trabajo y cuántas. Registrar gateway, máscara, DNS actual, interfaces públicas/privadas y roles instalados. Confirmar además consola de recuperación y copia antes de cambios con reinicio.

Primera salida recibida: comandos pegados en orden mezclado con una tubería incompleta, generando InputObjectNotBound. Falta repetir inventario de hardware, DNS y roles. Get-NetIPConfiguration identificó Ethernet 3 (índice 13), adaptador Red Hat VirtIO, IP privada 192.168.200.5 sin gateway mostrado; WAN (índice 7), VirtIO, IP pública 66.97.32.20 y gateway 66.97.32.1. WAN también tiene IPv6 pública y gateways IPv6; incluir IPv6 en la revisión de firewall. La salida no mostró servidores DNS: verificar con consulta específica antes de concluir que no existen. No cambiar gateways ni deshabilitar WAN durante el diagnóstico.

Segunda salida recibida: consultas ejecutadas correctamente. Windows está en WORKGROUP (PartOfDomain=False), plataforma RDO/OpenStack Compute, aproximadamente 16 GiB RAM. Los siete roles consultados aparecen Available: no instalados. Get-DnsClientServerAddress confirma listas vacías de DNS IPv4. Queda pendiente revisar DNS IPv6 y resolución efectiva; la ausencia de DNS IPv4 no demuestra por sí sola ausencia total de resolución.

## 3. Qué revisar en Oilmetal

Solicitar acceso de lectura o salidas revisadas por el administrador. No hace falta modificar Oilmetal ni compartir contraseñas o claves privadas.

El usuario confirmó que hay acceso de lectura. Se aclarará cómo abre la consola Linux de Oilmetal (por ejemplo, PuTTY, SSH o consola del proveedor). Puede ejecutar las consultas de lectura y compartir resultados sin dar acceso directo al asistente. No se inició conexión todavía.

1. Distribución Linux, versión de strongSwan y servicio utilizado: ipsec/starter o swanctl.
2. Configuración de conexiones: IKEv2, método EAP exacto, identidad del servidor, algoritmos IKE/ESP, pool y redes anunciadas.
3. Backend de autenticación real: NPS/RADIUS, FreeRADIUS/AD, usuarios locales u otro. Si usa NPS, revisar políticas, grupo autorizado y método EAP.
4. Certificado público: emisor, SAN, vencimiento, cadena y forma de renovación. No copiar su clave privada.
5. Interfaces, rutas, forwarding, reglas de firewall y NAT; cómo vuelve el tráfico desde la LAN al pool VPN.
6. DNS entregado a clientes y resolución interna; el sufijo por sí solo no configura un servidor DNS.
7. Perfil Windows efectivo, XML EAP y parámetros IPsec, además del JSON del asistente.

Según la instalación, los archivos relevantes pueden ser /etc/ipsec.conf, /etc/swanctl/swanctl.conf y /etc/strongswan.d/. Revisarlos localmente y retirar secretos antes de compartir cualquier fragmento; pueden contener claves RADIUS o credenciales. No solicitar /etc/ipsec.secrets, claves privadas ni exportaciones NPS con secretos.

Confirmado solo en este repositorio para Oilmetal: vpn.oilmetal.com.ar, LAN 172.16.0.0/24, sufijo oilmetal.com.ar, IKEv2/EAP y túnel dividido. No hay aquí configuración del servidor.

## 4. Etapa 1: preparar Windows Server

Antes de ejecutar esta etapa, resolver la ubicación de AD respecto del Terminal Server. Los comandos de promoción de abajo son una referencia para el diseño confirmado, no la siguiente acción sobre el Windows existente.

1. Completar el diagnóstico y definir ubicación del nuevo AD, dominio, IPs, gateway y plataforma de la sección 2.
2. Si se separan roles, crear la VM Windows destinada a AD. Para administración gráfica, elegir Desktop Experience. Si se evalúa reutilizar Windows, revisar antes aplicaciones, roles, cuentas locales y acceso administrativo; la promoción cambia el modelo de cuentas.
3. Para una VM dedicada de AD pequeña, punto de partida de capacidad: 2 vCPU, 8 GB RAM y 100 GB de disco. Ajustar al entorno; estos valores no dimensionan Terminal Server.
4. Actualizar Windows y elegir el nombre antes de promoverlo. EF-DC01 es una propuesta para una VM nueva; no renombrar el servidor actual sin revisar sus aplicaciones. Reiniciar si corresponde.
5. Configurar IP fija o reserva excluida del pool DHCP y gateway correcto. Si será el primer y único DC/DNS, configurar su IP fija como DNS preferido. No poner DNS públicos como alternativos del DC; configurar reenviadores en el servicio DNS.
6. Verificar fecha, zona horaria y sincronización. Tras la promoción, revisar que el PDC del bosque tenga una fuente horaria confiable.

### Instalar AD DS y DNS

Instalación inicial de AD DS completada y verificada por el usuario. Recuperación confirmada: servidor nuevo recreable y consola disponible. El diseño de RDS sigue pendiente de validación; instalar AD DS no valida la convivencia de todos los roles.

En PowerShell elevado:

```powershell
Install-WindowsFeature -Name AD-Domain-Services -IncludeManagementTools
```

Registrar Success, Restart Needed y Exit Code. Si solicita reinicio, coordinarlo antes de seguir. No interpretar la instalación del rol como creación del dominio. La configuración DNS y la promoción son pasos posteriores; mantener por ahora las interfaces y el nombre vps-6739591-x.

### Próxima acción: preparar DNS e interfaces antes de promover

Ejecutar en PowerShell elevado una línea por vez:

```powershell
Install-WindowsFeature -Name DNS -IncludeManagementTools
Set-DnsClient -InterfaceAlias 'WAN' -RegisterThisConnectionsAddress $false
Set-DnsClient -InterfaceAlias 'Ethernet 3' -RegisterThisConnectionsAddress $true
Get-DnsClient | Format-Table InterfaceAlias,RegisterThisConnectionsAddress
```

Registrar salida de instalación y opciones de registro. No deshabilitar WAN ni cambiar direcciones o gateway. Desactivar registro en WAN es una parte del tratamiento de un DC con varias interfaces, no una protección de firewall ni garantía suficiente de que nunca aparezcan IP públicas en DNS.

Resultado recibido: instalación DNS Success=True, Restart Needed=No, Exit Code=Success. Windows advierte que no encontró IP estática. Get-DnsClient confirma WAN=False, Ethernet 3=True y loopback=True. Todavía no se modificaron direcciones ni gateways.

Siguiente diagnóstico, una línea por vez, solo lectura:

```powershell
Get-NetIPInterface -AddressFamily IPv4 | Format-Table InterfaceAlias,Dhcp,ConnectionState
Get-NetIPAddress -AddressFamily IPv4 | Format-Table InterfaceAlias,IPAddress,PrefixLength,PrefixOrigin,AddressState
Get-NetRoute -InterfaceAlias 'Ethernet 3' -AddressFamily IPv4 | Format-Table DestinationPrefix,NextHop,RouteMetric
```

Determinar máscara real, origen DHCP/manual y rutas de la interfaz privada antes de fijar una IP. Confirmar en el proveedor que 192.168.200.5 está asignada de forma persistente a esta VM y si exige DHCP o permite configuración estática. Una dirección entregada por DHCP puede estar reservada; no asumir que cambiará ni que convertirla a estática sin revisar sea correcto. Conservar WAN y su gateway. Registrar la solución de estabilidad acordada antes de promover AD.

Diagnóstico recibido: Ethernet 3 tiene 192.168.200.5/24 con PrefixOrigin=Dhcp; WAN tiene 66.97.32.20/24 con PrefixOrigin=Dhcp. Ambas interfaces muestran DHCP Enabled y estado Connected. La interfaz privada no muestra ruta por defecto; sí una ruta 169.254.169.254/32 vía 192.168.200.2, posiblemente para metadatos del proveedor. Conservar esa ruta y DHCP mientras se verifica la asignación persistente. No convertir la IP privada a manual todavía.

Acción independiente preparada: limitar escucha DNS a la IP privada actual y verificar UDP/TCP. Ejecutar una línea por vez y registrar resultados:

```powershell
dnscmd /resetlistenaddresses 192.168.200.5
Restart-Service DNS
Get-NetUDPEndpoint -LocalPort 53 | Format-Table LocalAddress,LocalPort
Get-NetTCPConnection -LocalPort 53 -State Listen | Format-Table LocalAddress,LocalPort
```

Si dnscmd devuelve error, no continuar con los siguientes comandos: compartir el error para resolverlo. Esperado: DNS escuchando en 192.168.200.5, sin escuchas de DNS en direcciones públicas ni comodines 0.0.0.0/::. Las escuchas de loopback 127.0.0.1 y ::1 son locales y aceptables.

Resultado recibido: tanto UDP 53 como TCP 53 escuchan en ::1, 192.168.200.5 y 127.0.0.1. No aparecen direcciones públicas ni comodines en esas salidas. La configuración de escucha no sustituye la revisión de firewall para AD. Sigue pendiente confirmar en el panel o con soporte si la IP privada está reservada al puerto virtual de la VM.

### Próxima acción: cliente DNS y comprobaciones previas

Configurar ambas interfaces para consultar el DNS interno recién instalado, conservando DHCP para las direcciones IP y sin modificar gateways o rutas. Ejecutar una línea por vez en PowerShell elevado:

```powershell
Set-DnsClientServerAddress -InterfaceAlias 'WAN','Ethernet 3' -ServerAddresses '192.168.200.5'
Get-DnsClientServerAddress -AddressFamily IPv4 | Format-Table InterfaceAlias,ServerAddresses
Resolve-DnsName www.microsoft.com -Server 192.168.200.5 -DnsOnly
Get-NetFirewallProfile | Format-Table Name,Enabled,DefaultInboundAction
```

Registrar salidas y revisar cualquier fallo de resolución antes de promover. El DNS puede resolver por root hints si la red lo permite; si no, definir reenviadores accesibles y comprobarlos. No configurar DNS público como alternativo de las interfaces del futuro DC. Todavía no se confirmó ejecución de estas instrucciones. La consulta de perfiles no demuestra por sí sola que los puertos de AD estén protegidos: falta revisar reglas efectivas y firewall del proveedor antes de promover.

Resultado recibido: Set-DnsClientServerAddress se ejecutó sin error visible, pero la consulta siguiente siguió mostrando ServerAddresses={} en WAN y Ethernet 3. No marcar configuración del cliente como completada. Resolve-DnsName www.microsoft.com -Server 192.168.200.5 -DnsOnly resolvió CNAME y registros A/AAAA; esto verifica la consulta explícita al servicio, no el uso de ese DNS por el resolvedor del sistema. No se recibió todavía la salida de Get-NetFirewallProfile.

Siguiente diagnóstico independiente de configuración por interfaz, solo lectura:

```powershell
netsh interface ipv4 show dnsservers name="Ethernet 3"
netsh interface ipv4 show dnsservers name="WAN"
Get-NetFirewallProfile | Format-Table Name,Enabled,DefaultInboundAction
```

Comparar salidas antes de volver a cambiar configuración; todavía no se conoce la causa de la discrepancia ni si hay un agente del proveedor reescribiendo los DNS. Mantener pendiente la promoción.

Resultado recibido: netsh muestra DNS servers configured through DHCP: None y Register with which suffix: None tanto en WAN como en Ethernet 3. Get-NetFirewallProfile devuelve Enabled=False y DefaultInboundAction=NotConfigured para Domain, Private y Public. Esto confirma falta de DNS IPv4 configurado y firewall local desactivado; no se conoce todavía el filtrado del proveedor.

### Corrección preparada: DNS y firewall local

Ejecutar desde la consola del proveedor, con PowerShell como administrador. Una línea por vez; si hay un error, detenerse y compartirlo. No continuar a la activación del firewall si no pudo crearse la regla RDP.

```powershell
netsh interface ipv4 set dnsservers name="Ethernet 3" source=static address=192.168.200.5 register=primary
netsh interface ipv4 set dnsservers name="WAN" source=static address=192.168.200.5 register=none
netsh interface ipv4 show dnsservers
$PuertoRdpEF = (Get-ItemProperty -LiteralPath 'HKLM:\SYSTEM\CurrentControlSet\Control\Terminal Server\WinStations\RDP-Tcp' -Name PortNumber -ErrorAction Stop).PortNumber
New-NetFirewallRule -Name 'EF-RDP-Administracion-TCP' -DisplayName 'EF RDP administracion TCP' -Direction Inbound -Action Allow -Protocol TCP -LocalPort $PuertoRdpEF -Profile Any -ErrorAction Stop
Set-NetFirewallProfile -Profile Domain,Private,Public -Enabled True -DefaultInboundAction Block -DefaultOutboundAction Allow
Get-NetFirewallProfile | Format-Table Name,Enabled,DefaultInboundAction
```

source=static configura solamente los servidores DNS en estos comandos; no convierte la dirección IP DHCP a manual. La regla RDP conserva temporalmente entrada TCP desde cualquier origen para no interrumpir la administración actual; se limitará a orígenes administrativos/VPN una vez probada la VPN. Comprobar una conexión RDP nueva después de activar el firewall, conservando la consola abierta. El bloqueo predeterminado no anula reglas Allow existentes: antes de promover, revisar reglas y restringir AD en WAN tanto para IPv4 como IPv6. No marcar correcciones como realizadas hasta recibir resultados.

Último intento recibido: bloque pegado con show primero y luego set de WAN y LAN. La consulta inicial seguía mostrando DNS por DHCP: None; cada set devolvió 'The service has not been started'. Configuración fallida; no hay evidencia de ejecución de pasos de firewall. Hipótesis a comprobar: DNS Client (Dnscache) detenido/deshabilitado o dependencia no iniciada. No confundir DNS Client con el servicio DNS Server, cuya resolución explícita ya funcionó.

Siguiente paso, solo diagnóstico en PowerShell elevado, una línea por vez:

```powershell
Get-Service -Name Dnscache,DNS,nsi,BFE,MpsSvc | Format-Table Name,Status,StartType
sc.exe qc Dnscache
```

Si el prompt muestra >>, cancelar con Ctrl+C antes de pegar una línea nueva. Revisar estado, modo de inicio y dependencias antes de arrancar servicios, modificar permisos o registro. Los cambios de DNS/firewall anteriores quedan pendientes hasta resolver el fallo.

Diagnóstico recibido: Dnscache Stopped/Disabled; DNS, nsi, BFE y MpsSvc Running/Automatic. sc.exe qc Dnscache confirma START_TYPE=4 DISABLED, dependencias nsi y Afd, cuenta NetworkService. La dependencia Afd aún no fue consultada; el intento de inicio permitirá detectar si impide arrancar. No hay evidencia de por qué se deshabilitó el servicio y no se modificaron sus permisos ni registro.

Corrección propuesta, PowerShell elevado, una línea por vez:

```powershell
Set-Service -Name Dnscache -StartupType Automatic -ErrorAction Stop
Start-Service -Name Dnscache -ErrorAction Stop
Get-Service -Name Dnscache | Format-Table Name,Status,StartType
```

Si falla un comando, detenerse y compartir el error. No intentar cambios de permisos o registro automáticamente. Solo si Dnscache queda Running/Automatic, repetir:

```powershell
netsh interface ipv4 set dnsservers name="Ethernet 3" source=static address=192.168.200.5 register=primary
netsh interface ipv4 set dnsservers name="WAN" source=static address=192.168.200.5 register=none
netsh interface ipv4 show dnsservers
```

Registrar salidas y comprobar uso del DNS sin especificar -Server antes de continuar. El firewall y la promoción siguen pendientes.

Resultado recibido: Set-Service y Start-Service sin errores; Get-Service confirma Dnscache Running/Automatic. Ambos netsh set ejecutados sin errores. netsh show confirma DNS estático 192.168.200.5 en WAN (Register=None) y Ethernet 3 (Register=Primary only); loopback sin DNS y registro Primary only. Configuración DNS de interfaces completada. No confundir DNS estático con IP estática: direcciones de interfaces siguen por DHCP.

Próximo paso vigente: ejecutar desde la consola del proveedor las líneas de detección de puerto RDP, creación de regla y activación de perfiles de la sección Corrección preparada. No hace falta repetir los cambios DNS. Detenerse si no se crea la regla RDP y conservar consola abierta hasta probar una conexión RDP nueva. Obtener salida de perfiles y comprobar resolución sin -Server:

```powershell
Resolve-DnsName www.microsoft.com -DnsOnly
```

El uso del DNS del sistema y el firewall todavía no se marcan como verificados. La regla RDP temporal permite cualquier origen; se restringirá al disponer de la VPN o de orígenes administrativos confirmados.

Avance recibido: New-NetFirewallRule creó EF-RDP-Administracion-TCP, Enabled=True, Profile=Any, Direction=Inbound y Action=Allow. Set-NetFirewallProfile ejecutado sin error visible. La consulta de perfiles devuelve Domain/Private/Public con Enabled=True y DefaultInboundAction=Block. No se recibió aún el valor numérico del puerto RDP, ni confirmación de una conexión nueva. MpsSvc activo no equivale a perfiles activados; ahora ambas condiciones están verificadas por las salidas respectivas.

Siguientes consultas de lectura, una por vez:

```powershell
Get-NetFirewallRule -Name 'EF-RDP-Administracion-TCP' | Get-NetFirewallPortFilter | Format-Table Protocol,LocalPort
Resolve-DnsName www.microsoft.com -DnsOnly
```

Conservar consola del proveedor y probar un inicio RDP nuevo, sin depender de una sesión previa. Sigue pendiente confirmar que 192.168.200.5 está reservada permanentemente a la VM aunque se entregue por DHCP. Si el panel no lo aclara, consultar al proveedor: ¿La IP privada 192.168.200.5 está reservada a esta VM y se conserva al reiniciar y renovar DHCP? Antes de promover se prepararán restricciones de puertos AD en WAN, contemplando IPv4, IPv6 y el puerto RDP real. El bloqueo predeterminado actual no anula futuras reglas de permiso que instale AD DS.

Resultados recibidos: Resolve-DnsName www.microsoft.com -DnsOnly devuelve CNAME y A/AAAA; resolución del sistema verificada. El filtro de puerto de EF-RDP-Administracion-TCP devuelve TCP 3389. ipconfig confirma WAN 66.97.32.20/24 y gateway IPv4 66.97.32.1, sufijo dattaweb.com e IPv6 pública 2800:6c0:3::2b9; LAN 192.168.200.5/24 sin gateway, sufijo openstacklocal. Estos sufijos son actuales del proveedor, no el dominio AD futuro. ipconfig por sí solo no confirma una reserva permanente en el proveedor.

### Próxima acción: restricciones de entrada para AD/DNS/RADIUS en WAN

Desde consola del proveedor, en PowerShell elevado, una línea por vez. Las reglas se limitan a WAN, Profile Any y ambas familias IP al no restringir direcciones. TCP 3389 no está entre los puertos bloqueados. El rango TCP alto cubre RPC dinámico; revisar estas reglas si se incorporan otros servicios que deban recibir conexiones públicas en ese rango.

```powershell
New-NetFirewallRule -Name 'EF-Bloqueo-AD-WAN-TCP' -DisplayName 'EF bloquear AD y DNS en WAN TCP' -Direction Inbound -Action Block -InterfaceAlias 'WAN' -Profile Any -Protocol TCP -LocalPort 53,88,135,139,389,445,464,636,3268,3269,9389,'49152-65535' -ErrorAction Stop
New-NetFirewallRule -Name 'EF-Bloqueo-AD-WAN-UDP' -DisplayName 'EF bloquear AD DNS y RADIUS en WAN UDP' -Direction Inbound -Action Block -InterfaceAlias 'WAN' -Profile Any -Protocol UDP -LocalPort 53,88,135,137,138,389,464,1812,1813 -ErrorAction Stop
Get-NetFirewallRule -Name 'EF-Bloqueo-AD-WAN-*' | Format-Table Name,Enabled,Direction,Action,Profile
```

Esperado: ambas reglas Enabled=True, Inbound, Block, Any. Detenerse ante errores; confirmar una conexión RDP nueva manteniendo consola. Estos bloqueos complementan la escucha DNS privada, no constituyen una auditoría completa de exposición de todos los servicios. No se recibieron todavía resultados de ejecución. Sigue pendiente confirmar reserva de 192.168.200.5 antes de promover.

Confirmación posterior del usuario: puede iniciar RDP y las IP externas e internas permanecen fijas. La estabilidad de 192.168.200.5 queda confirmada por el usuario; conservar DHCP y la ruta de metadatos del proveedor. Sigue faltando salida de las reglas EF-Bloqueo-AD-WAN-*; no marcarlas como ejecutadas por inferencia.

Verificaciones finales previas a la promoción, solo lectura:

```powershell
Get-NetFirewallRule -Name 'EF-Bloqueo-AD-WAN-*' | Format-Table Name,Enabled,Direction,Action,Profile
Get-LocalUser | Select-Object Name,Enabled,SID
```

La cuenta integrada Administrator se identifica por SID terminado en -500, aunque esté renombrada. Identificarla y asegurar acceso con contraseña conocida antes de crear el bosque; no asumir que la cuenta dattauguest tiene ese SID ni que la contraseña DSRM sustituye el acceso administrativo normal. Revisar Enabled y cuenta usada para el procedimiento. No solicitar ni guardar contraseñas en el documento o chat. Se preparó el comando de promoción genérico más abajo; el comando definitivo se entregará tras estas verificaciones, con ad.experienciafutbol.com y NetBIOS propuesto XPFU.

Antes de promover, completar restricción del servicio DNS a 192.168.200.5 (Administrador DNS -> propiedades del servidor -> Interfaces), revisión de firewall del servidor/proveedor para que AD y DNS interno no queden accesibles desde Internet, y configuración del cliente DNS hacia la IP privada del primer DC. Tras promover, revisar registros A/AAAA, NS y SRV; corregir registros públicos no deseados y comprobar que no reaparezcan. Los pasos efectivos se registrarán con sus resultados.

### Promoción del dominio (posterior a preparación DNS)

Preparación verificada: ambas reglas EF-Bloqueo-AD-WAN-TCP/UDP devuelven Enabled=True, Inbound, Block, Any. La cuenta local dattaguest está habilitada y se identificó como Administrator integrada por SID -500. No es necesario crear otra cuenta para la promoción. Tras el reinicio, el inicio administrativo previsto es XPFU\dattaguest, con su contraseña actual.

Procedimiento definido para esta instalación, pendiente de ejecutar, desde consola del proveedor con PowerShell elevado:

```powershell
Install-ADDSForest -DomainName "ad.experienciafutbol.com" -DomainNetbiosName "XPFU" -InstallDNS -CreateDnsDelegation:$false
```

El cmdlet solicita y confirma una contraseña de recuperación DSRM. Introducirla de forma interactiva y guardarla fuera del documento; no compartirla en el chat. Es distinta de la contraseña administrativa normal. Mantener las comprobaciones previas habilitadas; ante un error bloqueante detenerse y registrar la salida. Si solamente aparece la advertencia sobre IP no estática, la persistencia por DHCP fue confirmada por el usuario. No asumir que otros avisos son inocuos.

Confirmar la operación cuando el cmdlet lo solicite. Crea el bosque y el dominio, integra DNS y reinicia el servidor. Mantener el nombre actual y DHCP del proveedor. Después del reinicio usar el nombre corto XPFU seguido de la cuenta administrativa integrada y su contraseña actual, no DSRM. Verificar primero desde consola y luego RDP.

Comprobaciones posteriores iniciales:

```powershell
Get-ADDomain | Format-Table DNSRoot,NetBIOSName
Get-Service NTDS,DNS,Netlogon | Format-Table Name,Status
```

Esperado: ad.experienciafutbol.com, XPFU y los tres servicios Running. Registrar resultados antes de dar por creado y validado el AD. Después revisar DNS de interfaces y registros A/AAAA/SRV para evitar publicación de la IP WAN; la promoción puede ajustar DNS.

Ruta gráfica: Administrador del servidor -> Agregar roles y características -> Servicios de dominio de Active Directory -> incluir herramientas de administración -> Instalar. Luego seleccionar Promover este servidor a controlador de dominio -> Agregar un nuevo bosque -> dominio AD confirmado.

En el asistente de promoción:

- Instalar DNS y mantener catálogo global para el primer DC.
- Elegir niveles funcionales compatibles con los controladores actuales y previstos.
- Establecer una contraseña DSRM distinta y guardarla en el gestor de secretos.
- Revisar nombre NetBIOS y rutas, ejecutar comprobaciones de requisitos e instalar. El servidor se reinicia.
- Revisar cualquier aviso de delegación DNS según el namespace elegido; no crear una delegación pública para las IP privadas del AD.

Alternativa PowerShell, en consola elevada, solo después de confirmar los nombres:

```powershell
Install-WindowsFeature AD-Domain-Services -IncludeManagementTools
Import-Module ADDSDeployment
$DominioAD = Read-Host 'Dominio AD confirmado (FQDN)'
$NombreNetBIOS = Read-Host 'Nombre NetBIOS confirmado'
$ClaveDSRM = Read-Host 'Contraseña de recuperación DSRM' -AsSecureString
Install-ADDSForest -DomainName $DominioAD -DomainNetbiosName $NombreNetBIOS -InstallDNS -SafeModeAdministratorPassword $ClaveDSRM
```

Usar la ruta gráfica o PowerShell, una sola vez. La promoción crea el bosque y reinicia Windows.

### Verificar antes de avanzar

Ejecutar después del reinicio como administrador del dominio:

```powershell
Get-ADDomain
Get-ADForest
Get-Service NTDS,DNS,Netlogon
dcdiag /test:dns /v
$DominioAD = (Get-ADDomain).DNSRoot
Resolve-DnsName -Type SRV "_ldap._tcp.dc._msdcs.$DominioAD"
net share
w32tm /query /status
```

Registrar resultados: servicios iniciados, registros SRV presentes, recursos SYSVOL y NETLOGON disponibles, resolución interna/externa y hora correcta. Revisar errores de dcdiag antes de continuar. Configurar reenviadores y comprobar resolución de Internet a través del DNS interno.

Crear una OU para usuarios, grupo global de seguridad VPN-Usuarios y una cuenta de prueba sin privilegios administrativos. Añadir únicamente las cuentas autorizadas al grupo. Guardar credenciales fuera de este documento.

Preparar copias compatibles con AD, incluyendo estado del sistema y procedimiento de recuperación. Registrar el punto único de falla mientras haya un solo DC y planificar un segundo DC según la disponibilidad requerida.

## 5. Etapa 2: NPS y autenticación AD

1. Instalar el rol Network Policy and Access Services / Network Policy Server en el Windows acordado. Si es otro servidor, incorporarlo al dominio y configurar DNS interno.
2. Abrir nps.msc y registrar NPS en Active Directory.
3. Agregar Linux como cliente RADIUS por su IP de origen real, con un secreto aleatorio exclusivo, almacenado fuera del repositorio.
4. Autorizar UDP 1812 desde esa IP al NPS. Agregar UDP 1813 solo si se configura accounting. Mantener estos puertos dentro de la red interna.
5. Crear política de solicitudes para autenticar localmente en este NPS y política de red que permita exclusivamente VPN-Usuarios y el cliente RADIUS previsto. Revisar orden y condiciones; evitar condiciones de tipo de puerto que Linux no envíe.
6. Alinear el método EAP con el perfil Windows y la configuración comprobada de Oilmetal. Para IKEv2 con usuario/contraseña, la opción propuesta es EAP-MSCHAPv2; confirmar el XML generado por New-EapConfiguration y su interoperabilidad. No tratar MS-CHAPv2 sin EAP como equivalente.
7. Validar aceptación de usuario autorizado y rechazo de usuario fuera del grupo, contraseña incorrecta y cuenta deshabilitada, usando el flujo VPN/EAP real.

No intentar validar EAP-MSCHAPv2 mediante un simple bind LDAP: es otro flujo. Definir MFA, si se requiere, antes de cerrar el método y el cliente.

## 6. Etapa 3: Linux VPN y red

Los comandos y archivos finales se completarán con la distribución elegida y la revisión de Oilmetal.

1. Crear Linux con IP fija, acceso administrativo, actualizaciones, DNS interno y sincronización horaria.
2. Instalar strongSwan y verificar que el paquete incluya y cargue eap-radius. Elegir una sola vía de configuración: swanctl o ipsec/starter.
3. Configurar inicialmente la identidad por IP 66.97.32.127 y certificado compatible con Windows según la sección 2, con uso de servidor y cadena confiable. Registrar renovación y distribución de raíz si corresponde. El nombre DNS público se incorporará más adelante cuando esté disponible.
4. Configurar IKEv2, identidad/certificado del servidor, EAP delegado al NPS, pool VPN exclusivo, DNS interno y selectores para las redes autorizadas. Acordar algoritmos compatibles y revisar los parámetros IPsec efectivos de Windows antes de fijarlos.
5. Habilitar forwarding IPv4 y reglas explícitas desde el pool hacia los servicios permitidos. Definir IPv6 según el entorno.
6. Preferir una ruta de retorno en el gateway LAN: pool VPN vía IP LAN de Linux. Si no es viable, documentar SNAT limitado al tráfico necesario, incluyendo que los recursos verán la IP de Linux.
7. Configurar firewall y reenvío UDP 500/4500 desde Internet a Linux, verificando doble NAT/CGNAT. Si se usa ESP sin encapsulación UDP, revisar también protocolo IP 50.
8. Permitir al pool consultar DNS interno por TCP/UDP 53 y acceder solo a los servicios requeridos. No publicar AD, DNS interno ni RADIUS en Internet.
9. Probar desde una conexión externa: túnel, autenticación, rutas, acceso por IP y nombre, desconexión y reconexión.

## 7. Etapa 4: cliente SimplitVPN

Archivo existente: clients/experiencia-futbol.json. Mantener enabled=false hasta validar infraestructura y perfil piloto.

1. Confirmar serverAddress, internalNetworks y dnsSuffix. Usar el nombre que coincide con el certificado.
2. Comprobar entrega y uso del DNS interno en Windows: el código actual configura sufijo, pero no fija la IP de DNS.
3. Probar el método EAP y las propuestas IPsec del asistente contra el servidor real; ajustar el cliente si hace falta.
4. Probar en Windows con un usuario común de AD, incluyendo un equipo fuera del dominio si ese será el caso real.
5. Validar que Internet continúe por la conexión local y solo las redes autorizadas usen VPN.
6. Confirmar rechazos de autenticación/autorización, alcance de firewall, registros y renovación del certificado.
7. Completar los datos definitivos, habilitar la empresa, ejecutar las verificaciones del catálogo y generar el paquete siguiendo README.md.

## 8. Bitácora

Actualizar con cada avance. Marcar completado únicamente con evidencia; registrar cambios sin secretos.

| Fecha | Paso | Estado | Evidencia / siguiente acción |
| --- | --- | --- | --- |
| 2026-12-15 | Inventario del repositorio | Completado | Oilmetal tiene cliente IKEv2/EAP; Experiencia Fútbol está deshabilitada |
| 2026-12-15 | Arquitectura y guía inicial | Propuesta | Confirmar datos de sección 2 y backend de Oilmetal |
| 2026-12-15 | Datos de infraestructura | Confirmados por usuario | No hay AD; Windows 2022 Standard; Linux 201.32.136.88 / 192.168.200.33; Windows 66.97.32.20 / 192.168.200.5 |
| 2026-12-15 | Restricciones de despliegue | Pendiente de resolución | Windows previsto para AD y Terminal Server; revisar separación en VM; sin acceso actual al DNS público, VPN inicial por IP |
| 2026-12-15 | Acceso a Oilmetal | Disponible según usuario | Pendientes datos de conexión de lectura |
| 2026-12-15 | Primer diagnóstico Windows | Parcial | Nombre vps-6739591-x; interfaces WAN y privada identificadas. Repetir hardware, DNS y roles con comandos independientes |
| 2026-12-15 | Restricción de VM y acceso de recuperación | Confirmado por usuario | No puede crear otra VM; Terminal Server sin usuarios trabajando; dispone de consola del proveedor |
| 2026-12-15 | Segundo diagnóstico Windows | Completado | OpenStack, aprox. 16 GiB RAM, WORKGROUP, roles consultados no instalados y DNS IPv4 vacío |
| Pendiente | Instalación inicial de AD DS | Instrucción preparada | Ejecutar Install-WindowsFeature y registrar salida; todavía sin promover ni cambiar red |
| 2026-12-15 | Recuperación inicial | Confirmada por usuario | Servidor nuevo sin datos, puede recrearse; acceso a consola del proveedor comprobado |
| 2026-12-15 | Instalación de AD DS ejecutada por usuario | Reinicio pendiente | Success=True, Restart Needed=Yes, Exit Code=NoChangeNeeded, Feature Result={}. Verificar rol tras reiniciar; no hay evidencia todavía de promoción |
| 2026-12-15 | Verificación posterior de AD DS | Completada | Get-WindowsFeature devuelve AD-Domain-Services Installed; dominio todavía no creado |
| Pendiente | DNS y registro por interfaz | Instrucción preparada | Instalar DNS, impedir registro DNS de WAN, mantener registro LAN; verificar salidas antes de configurar escucha y promover |
| 2026-12-15 | DNS instalado y registro de interfaces verificado | Completado | Success=True, Restart Needed=No; WAN=False, Ethernet 3=True. Aviso: no se detectó IP estática |
| Pendiente | Estabilidad de IP privada y diagnóstico DHCP | Instrucción preparada | Consultar interfaces, prefijos y rutas; confirmar asignación persistente y método de configuración permitido por proveedor |
| 2026-12-15 | DHCP, máscara y rutas privadas | Verificados por salida del usuario | Ambas IP por DHCP; privada /24, sin gateway por defecto y ruta de metadatos vía 192.168.200.2. Conservar configuración; falta confirmar reserva persistente |
| Pendiente | Escucha DNS limitada a LAN | Instrucción preparada | dnscmd /resetlistenaddresses 192.168.200.5, reiniciar servicio y comprobar escuchas UDP/TCP 53 |
| 2026-12-15 | Verificación de escucha DNS | Completada | UDP/TCP 53 en 192.168.200.5, 127.0.0.1 y ::1; sin IP públicas ni comodines en las salidas |
| Pendiente | Cliente DNS, resolución y perfiles de firewall | Instrucción preparada | Ambas interfaces deben consultar 192.168.200.5; comprobar resolución externa y estado de perfiles; falta confirmar reserva de IP y reglas efectivas |
| 2026-12-15 | Resolución externa por DNS interno explícito | Completada | Resolve-DnsName al servidor 192.168.200.5 devuelve CNAME y registros A/AAAA de www.microsoft.com |
| 2026-12-15 | Configuración DNS de interfaces | No confirmada | Set-DnsClientServerAddress sin error visible, pero consulta muestra listas vacías; pedir netsh por interfaz. Firewall aún sin salida |
| 2026-12-15 | DNS de interfaces por netsh | Confirmado sin servidores | Ambas interfaces indican DNS por DHCP: None. Preparada configuración explícita con netsh |
| 2026-12-15 | Firewall local | Desactivado, confirmado | Domain/Private/Public Enabled=False. Preparada regla RDP y activación desde consola del proveedor; pendiente ejecución |
| 2026-12-15 | Intento de DNS mediante netsh | Fallido | Ambos set devuelven 'The service has not been started'; bloque ejecutado con consulta antes de cambios. Pedir estado de Dnscache/DNS/nsi/BFE/MpsSvc y configuración de Dnscache |
| 2026-12-15 | Diagnóstico de servicios | Completado | Dnscache detenido/deshabilitado; DNS, nsi, BFE y MpsSvc activos/automáticos. sc.exe confirma Dnscache Disabled y dependencias nsi/Afd |
| Pendiente | Recuperación de DNS Client y DNS de interfaces | Instrucción preparada | Habilitar Dnscache con inicio automático, iniciarlo y verificar; si funciona, reintentar netsh. Detener ante errores |
| 2026-12-15 | Recuperación de Dnscache | Completada | Running/Automatic tras Set-Service y Start-Service, sin errores reportados |
| 2026-12-15 | DNS de interfaces corregido | Completado | WAN y Ethernet 3 con DNS estático 192.168.200.5; registro None/Primary only respectivamente. La IP permanece por DHCP |
| 2026-12-15 | Regla administrativa RDP | Creada | EF-RDP-Administracion-TCP Enabled=True, Profile=Any, Inbound Allow. Falta registrar puerto real y probar conexión nueva |
| 2026-12-15 | Activación del firewall local | Completada | Domain/Private/Public Enabled=True y DefaultInboundAction=Block |
| Pendiente | Validación previa a promoción | En curso | Probar RDP nuevo y resolución sin -Server; confirmar reserva DHCP privada y restringir AD en WAN antes de promover |
| 2026-12-15 | DNS del sistema y puerto RDP | Verificados | Resolve-DnsName sin -Server funciona; regla RDP usa TCP 3389 |
| 2026-12-15 | ipconfig WAN/LAN | Recibido | Máscaras /24; LAN sin gateway; WAN con IPv4/IPv6 públicas. Sufijos del proveedor no confirman dominio AD ni reserva DHCP |
| Pendiente | Bloqueos WAN TCP/UDP | Instrucción preparada | Limitar puertos AD/DNS/RADIUS y RPC dinámico a través de reglas de bloqueo en WAN; mantener TCP 3389 |
| 2026-12-15 | RDP nuevo y permanencia de IP | Confirmados por usuario | Puede conectar y confirma IP públicas/privadas fijas; se conserva DHCP del proveedor |
| Pendiente | Revisión final para promoción | Instrucción preparada | Verificar reglas WAN y cuenta integrada SID -500; no hay aún evidencia de dominio creado |
| 2026-12-15 | Revisión final WAN y cuenta administrativa | Completada | Ambas reglas habilitadas Inbound/Block/Any; cuenta integrada habilitada con SID -500, según salida del usuario |
| Pendiente | Promoción de nuevo bosque | Comando preparado | Install-ADDSForest para ad.experienciafutbol.com / XPFU; solicitar DSRM interactivamente, reiniciar y verificar dominio/servicios |
| Pendiente | Windows y creación / validación de AD | Pendiente | Registrar versión, nombres, IPs y resultados DNS/AD |
| Pendiente | NPS y grupo autorizado | Pendiente | Registrar políticas y pruebas |
| Pendiente | Linux y conectividad | Pendiente | Registrar configuración sin secretos y rutas |
| Pendiente | Prueba externa y paquete Windows | Pendiente | Registrar fecha, versión y resultado |

## 9. Referencias técnicas

- [Microsoft: instalar AD DS](https://learn.microsoft.com/en-us/windows-server/identity/ad-ds/deploy/install-active-directory-domain-services--level-100-).
- [Microsoft: nombres de dominio AD](https://learn.microsoft.com/en-us/troubleshoot/windows-server/active-directory/naming-conventions-for-computer-domain-site-ou).
- [Microsoft: DNS en controladores de dominio](https://learn.microsoft.com/en-us/troubleshoot/windows-server/networking/best-practices-for-dns-client-settings).
- [Microsoft: registrar NPS en AD](https://learn.microsoft.com/en-us/windows-server/networking/technologies/nps/nps-manage-register).
- [Microsoft: clientes RADIUS en NPS](https://learn.microsoft.com/en-us/windows-server/networking/technologies/nps/nps-radius-clients-configure).
- [strongSwan: Windows e IKEv2](https://docs.strongswan.org/docs/latest/interop/windowsClients.html).
- [strongSwan: plugin eap-radius](https://docs.strongswan.org/docs/5.9/plugins/eap-radius.html) (referencia de versión 5.9; contrastar con la instalada).
- [strongSwan: requisitos de certificados para Windows, incluida conexión por IP](https://docs.strongswan.org/docs/5.9/interop/windowsCertRequirements.html).
- [Microsoft: protección de controladores de dominio](https://learn.microsoft.com/en-us/windows-server/identity/ad-ds/plan/security-best-practices/securing-domain-controllers-against-attack).
- [Microsoft: dnscmd y configuración de direcciones de escucha](https://learn.microsoft.com/en-us/windows-server/administration/windows-commands/dnscmd).

### Último avance: promoción con XPFU

El usuario confirmó que no ejecutó la variante anterior con EXFUTBOL y que sí ejecutó la promoción usando XPFU. Los ejemplos vigentes de esta guía se actualizaron al nombre elegido; no se renombró un dominio existente.

Durante la promoción aparecieron avisos sobre criptografía heredada NT 4.0, IP por DHCP y falta de delegación DNS de la zona padre, repetidos durante el procedimiento. No se informó un error bloqueante. La advertencia de criptografía describe la protección predeterminada: no habilitar criptografía heredada. La asignación persistente de IP mediante DHCP ya fue confirmada por el usuario. No crear delegación pública del AD privado para resolver el aviso DNS; verificar zona interna y registros después del reinicio.

El usuario informa «operation completed». No repetir Install-ADDSForest. Si Windows está reiniciando, esperar a que vuelva; si terminó, volvió el prompt y no reinició, ejecutar Restart-Computer desde la consola del proveedor. No forzar reinicio mientras haya instalación en curso. Tras el reinicio, ingresar como XPFU\dattaguest con la contraseña administrativa actual y ejecutar:

```powershell
Get-ADDomain | Format-Table DNSRoot,NetBIOSName
Get-Service NTDS,DNS,Netlogon | Format-Table Name,Status
```

Resultado recibido: Get-ADDomain devuelve DNSRoot ad.experienciafutbol.com y NetBIOSName XPFU. Get-Service devuelve DNS, Netlogon y NTDS Running. Creación del dominio verificada; aún pendiente validación de salud y DNS del DC con varias interfaces.

Siguiente paso, PowerShell elevado, una línea por vez:

```powershell
dcdiag /test:Advertising /test:SysVolCheck /test:NetLogons /test:DNS
Get-SmbShare -Name SYSVOL,NETLOGON | Format-Table Name,Path
Resolve-DnsName -Name "$env:COMPUTERNAME.ad.experienciafutbol.com" -Server 192.168.200.5 -DnsOnly
```

Esperado: pruebas sin fallos, recursos SYSVOL y NETLOGON presentes y resolución del FQDN del DC por su IP privada 192.168.200.5. Revisar cualquier dirección pública, incluidos registros AAAA, antes de avanzar. No marcar NPS como instalado ni AD como totalmente validado hasta recibir estas salidas. Después crear grupo de autorización y cuenta piloto, e instalar/configurar NPS.

| Fecha | Verificación | Resultado |
| --- | --- | --- |
| 2026-12-15 | Dominio y nombre corto | Verificados: ad.experienciafutbol.com / XPFU |
| 2026-12-15 | Servicios de AD | Verificados: NTDS, DNS y Netlogon Running |
| 2026-12-15 | Salud AD, recursos y resolución del DC | Connectivity/Advertising/SysVolCheck/NetLogons pasan; SYSVOL y NETLOGON presentes; FQDN del DC responde A=192.168.200.5 |
| 2026-12-15 | Diagnóstico DNS posterior a promoción | Test global pasa con advertencias; revisar consulta fallida a 66.97.32.20 y configuración/registro de adaptadores |

### Revisión de advertencias DNS posterior a promoción

dcdiag informa IP dinámicas (persistencia del proveedor ya confirmada), WAN con DNS 127.0.0.1 considerado inválido por la prueba, registros AAAA ausentes y registros A/AAAA faltantes al consultar 66.97.32.20 y ::1. El resumen incluye fallo al resolver _ldap._tcp.ad.experienciafutbol.com en 66.97.32.20. No afirmar que esa IP está configurada como DNS de cliente hasta consultar las interfaces actuales: el diagnóstico también puede probar direcciones de un servidor con varias interfaces. No abrir DNS en WAN ni crear registros públicos/AAAA públicos solo para silenciar advertencias.

Salida de resolución recibida: VPS-6739591-X.ad.experienciafutbol.com A=192.168.200.5, sin IP pública en esa respuesta. Faltan revisar los registros A del resto de la zona, configuración DNS actual y estado de registro de interfaces. Próximas consultas, una línea por vez, sin cambios:

```powershell
Get-DnsClientServerAddress -InterfaceAlias 'WAN','Ethernet 3' | Format-List InterfaceAlias,AddressFamily,ServerAddresses
Get-DnsClient | Format-Table InterfaceAlias,RegisterThisConnectionsAddress
Get-DnsServerResourceRecord -ZoneName 'ad.experienciafutbol.com' -RRType A | Select-Object HostName,@{Name='IPv4';Expression={$_.RecordData.IPv4Address}} | Format-Table -AutoSize
```

Registrar salidas antes de corregir. Si existen referencias públicas no deseadas, revisar también NS/glue de ad.experienciafutbol.com y _msdcs.ad.experienciafutbol.com y configuración de publicación del servidor DNS. Evitar repetir pruebas completas mientras el diagnóstico de esta advertencia siga abierto.

Resultados recibidos: WAN y Ethernet 3 muestran DNS IPv4 127.0.0.1 e IPv6 ::1. WAN RegisterThisConnectionsAddress=False, LAN=True. Registros A de @, DomainDnsZones, ForestDnsZones y vps-6739591-x apuntan todos a 192.168.200.5. No hay DNS público configurado en las interfaces ni IP pública en los A de la zona examinada. La promoción puede configurar automáticamente loopback para el primer DC; no cambiarlo únicamente para eliminar el aviso de dcdiag. El servidor ya había demostrado escucha en loopback y respuesta de DNS privado. No atribuir la referencia 66.97.32.20 a un registro incorrecto sin evidencia adicional; la causa exacta del diagnóstico no está establecida. Mantener las advertencias documentadas y validar descubrimiento LDAP por la IP privada antes de seguir.

### Siguiente paso: descubrimiento LDAP e instalación NPS

En PowerShell elevado, una línea por vez:

```powershell
Resolve-DnsName -Name '_ldap._tcp.dc._msdcs.ad.experienciafutbol.com' -Type SRV -Server 192.168.200.5 -DnsOnly
```

Esperado: SRV con destino vps-6739591-x.ad.experienciafutbol.com y puerto 389. Si hay error o no devuelve el DC, detenerse y compartir salida. Si responde correctamente, instalar NPS:

```powershell
Install-WindowsFeature -Name NPAS -IncludeManagementTools
```

Registrar Success, Restart Needed y Exit Code. Si pide reinicio, realizarlo antes de continuar con configuración. Si no requiere reinicio y la instalación fue exitosa, consultar:

```powershell
Get-Service IAS | Format-Table Name,Status,StartType
```

NPS debe estar activo antes de configurarlo. Todavía falta registrarlo en AD, definir grupo VPN-Usuarios, cliente RADIUS Linux 192.168.200.33, secreto fuera del repositorio y políticas/método EAP. No marcar estas tareas como completadas por instalar NPAS. Las reglas WAN existentes bloquean UDP 1812/1813; falta delimitar las reglas RADIUS de entrada LAN para la IP de Linux cuando se configure NPS.

| Fecha | Verificación | Resultado |
| --- | --- | --- |
| 2026-12-15 | DNS de interfaces tras promoción | Loopback IPv4/IPv6 en WAN/LAN; registro DNS WAN desactivado |
| 2026-12-15 | Registros A de zona AD | @, DomainDnsZones, ForestDnsZones y DC apuntan a 192.168.200.5 |
| Pendiente | SRV LDAP por DNS privado e instalación NPAS | Instrucciones preparadas; falta salida del usuario |

Referencias: [Microsoft: DNS loopback al crear el primer DC](https://learn.microsoft.com/en-us/powershell/module/addsdeployment/install-addsforest?view=windowsserver2022-ps), [Microsoft: instalar NPS](https://learn.microsoft.com/en-us/windows-server/networking/technologies/nps/nps-manage-install).

### Avance: NPS instalado; registro en AD y grupo de autorización

Resultado recibido: Install-WindowsFeature NPAS finalizó Success=True, Restart Needed=No, Exit Code=Success. Get-Service confirma IAS Running/Automatic. No se recibió la salida de la consulta SRV LDAP: mantenerla pendiente, sin suponer que se ejecutó.

Próximas instrucciones en PowerShell elevado, una línea por vez. Consultar primero el SRV pendiente; si falla, compartir salida antes de continuar:

```powershell
Resolve-DnsName -Name '_ldap._tcp.dc._msdcs.ad.experienciafutbol.com' -Type SRV -Server 192.168.200.5 -DnsOnly
netsh nps add registeredserver domain=ad.experienciafutbol.com server=vps-6739591-x.ad.experienciafutbol.com
New-ADGroup -Name 'VPN-Usuarios' -SamAccountName 'VPN-Usuarios' -GroupScope Global -GroupCategory Security -Path 'CN=Users,DC=ad,DC=experienciafutbol,DC=com' -Description 'Usuarios autorizados para VPN de Experiencia Futbol' -PassThru | Format-Table Name,GroupScope,GroupCategory
```

NPS se registra para poder consultar propiedades de autorización de cuentas AD. Esperar éxito de netsh; no marcarlo registrado hasta recibir resultado. El grupo se crea en el contenedor Users y queda vacío; no se crean ni habilitan cuentas ni se otorga aún acceso VPN. La futura política NPS exigirá pertenencia a este grupo. Si un comando devuelve error, detenerse y compartirlo; si el grupo ya existe, verificarlo en lugar de recrearlo. Pendientes verificación de registro del equipo en RAS and IAS Servers, cuenta piloto y configuración de cliente RADIUS/políticas. No guardar secretos RADIUS en esta guía.

| Fecha | Paso | Resultado |
| --- | --- | --- |
| 2026-12-15 | Instalación NPAS | Success=True, sin reinicio, Exit Code=Success |
| 2026-12-15 | Servicio NPS | IAS Running/Automatic |
| Pendiente | SRV LDAP, registro NPS y VPN-Usuarios | Comandos preparados; resultados pendientes |
| 2026-12-15 | Descubrimiento LDAP por DNS privado | Verificado: SRV _ldap._tcp.dc._msdcs.ad.experienciafutbol.com -> vps-6739591-x.ad.experienciafutbol.com, puerto 389; adicional A=192.168.200.5 |

La salida SRV llegó posteriormente y es correcta. No repetirla como requisito pendiente. Próximas acciones vigentes: netsh nps add registeredserver y creación de VPN-Usuarios, según comandos anteriores. Registro NPS y grupo siguen pendientes de resultados.

### Incidencia: registro NPS por netsh

El usuario ejecutó netsh nps add registeredserver con dominio y FQDN del servidor; devolvió 'Element not found' y ayuda del comando. No marcar NPS como registrado ni atribuir la causa a DNS o permisos sin más evidencia. Todavía no se recibió resultado de creación de VPN-Usuarios.

Siguiente vía de registro, indicada por Microsoft para el dominio local:

1. Desde sesión administrativa abrir nps.msc.
2. Clic derecho sobre NPS (Local) -> Register server in Active Directory.
3. Aceptar los dos cuadros de confirmación con OK.
4. Si aparece error, compartir texto exacto. Si la opción está deshabilitada, comprobar membresía antes de asumir éxito.

Verificación posterior en PowerShell elevado:

```powershell
Get-ADGroupMember -Identity 'RAS and IAS Servers' | Select-Object Name,ObjectClass
```

Esperado: VPS-6739591-X con ObjectClass=computer. La membresía confirma la autorización AD del equipo; aún no valida autenticación RADIUS ni políticas. No realizar cambios manuales de permisos ni reinstalar roles para este error sin diagnóstico. Mantener grupo VPN-Usuarios pendiente hasta recibir evidencia de creación.

| Fecha | Paso | Resultado |
| --- | --- | --- |
| 2026-12-15 | Registro NPS mediante netsh | Fallido: Element not found; causa no determinada |
| Pendiente | Registro NPS mediante consola | Instrucciones preparadas; verificar equipo en RAS and IAS Servers |

Resultado recibido: Get-ADGroupMember 'RAS and IAS Servers' devuelve VPS-6739591-X con ObjectClass=computer. Autorización AD del NPS verificada. No repetir registro ni reinstalar NPAS por el intento fallido previo. Aún no valida una autenticación RADIUS.

### Próximo paso: grupo VPN y cliente RADIUS Linux

Crear grupo si todavía no se creó; si devuelve objeto existente, verificar en vez de recrear:

```powershell
New-ADGroup -Name 'VPN-Usuarios' -SamAccountName 'VPN-Usuarios' -GroupScope Global -GroupCategory Security -Path 'CN=Users,DC=ad,DC=experienciafutbol,DC=com' -Description 'Usuarios autorizados para VPN de Experiencia Futbol' -PassThru | Format-Table Name,GroupScope,GroupCategory
```

Después abrir nps.msc. En RADIUS Clients and Servers -> RADIUS Clients -> New, configurar:

| Campo | Valor preparado |
| --- | --- |
| Enable this RADIUS client | Activado |
| Friendly name | EF-VPN-Linux |
| Address (IP or DNS) | 192.168.200.6 (actualizar cliente existente tras cambio del 2026-12-16) |
| Vendor name | RADIUS Standard |
| Shared secret | Generate -> Generate; guardar en gestor de secretos fuera del documento/chat |

Guardar con OK y confirmar que aparece habilitado. El mismo secreto se configurará luego en Linux; no pegarlo en el chat, exportaciones versionadas ni capturas compartidas. Es exclusivo de este cliente RADIUS y no es una contraseña de AD. Si las solicitudes de Linux llegan con otra IP de origen por NAT o selección de interfaz, revisar antes de asumir conectividad. La lista de clientes RADIUS identifica al Linux, no a los equipos Windows remotos.

Estas instrucciones todavía no están confirmadas como ejecutadas. El grupo quedará vacío y el cliente por sí solo no concede acceso: faltan políticas, usuario piloto, revisión EAP del cliente y acceso UDP 1812 por LAN. Mantener accounting UDP 1813 pendiente hasta decidir su uso.

| Fecha | Paso | Resultado |
| --- | --- | --- |
| 2026-12-15 | Autorización AD de NPS | Verificada por membresía del equipo en RAS and IAS Servers |
| Pendiente | Grupo VPN-Usuarios y cliente EF-VPN-Linux | Instrucciones preparadas; falta confirmación del usuario sin secretos |

Confirmación posterior del usuario: «listo ya lo hice», en respuesta a la creación de VPN-Usuarios y del cliente EF-VPN-Linux. Se registran ambos como realizados según confirmación del usuario, sin salida independiente ni secretos recibidos. Esto no implica que las políticas NPS estén configuradas ni que la autenticación RADIUS se haya probado.

### Siguiente paso: inventario Linux y referencia Oilmetal

Antes de fijar el método de autenticación de la política NPS, contrastar configuración EAP efectiva del cliente Windows con backend y VPN de Oilmetal. El repositorio solo confirma IKEv2/EAP en el asistente. No presuponer que Oilmetal usa NPS, ni que PEAP, EAP-MSCHAPv2 directo y MS-CHAPv2 sin EAP sean intercambiables. No modificar producción de Oilmetal.

Desde la consola Linux de Experiencia Fútbol (IP privada vigente 192.168.200.6), ejecutar una línea por vez, solo lectura:

```bash
cat /etc/os-release
ip -br address
ip route
command -v ipsec swanctl freeradius winbindd sssd
```

La última consulta muestra rutas de los ejecutables encontrados; una salida vacía no implica fallo de la VPN ni orden de instalar todos esos programas. Permite identificar componentes disponibles, sin demostrar servicios activos.

Si se dispone de consola Linux de Oilmetal, obtener las mismas consultas e identificar claramente qué resultados pertenecen a cada empresa. No se necesitan contraseñas ni claves privadas para compartir estas salidas. Después, según los componentes encontrados, pedir solo fragmentos pertinentes y revisados de configuración, sin secretos. Quedan pendientes distribución/versión e interfaces Linux de Experiencia Fútbol y todo el inventario de servidor Oilmetal.

| Fecha | Paso | Resultado |
| --- | --- | --- |
| 2026-12-15 | VPN-Usuarios y EF-VPN-Linux | Completados según confirmación del usuario; políticas y prueba RADIUS pendientes |
| Pendiente | Inventario Linux de ambas empresas | Consultas preparadas, solo lectura; sin conexión directa iniciada por el asistente |

### Inventario recibido: Linux Experiencia Fútbol

- Host: vps-6739561-x; usuario de consola simplit.
- Sistema informado por os-release: Ubuntu 26.04.1 LTS, Resolute Raccoon.
- eth0: 201.32.136.88/24 e IPv6 pública 2800:6c0:6::1156/64; ruta por defecto vía 201.32.136.1.
- eth1: 192.168.200.33/24; ruta directa 192.168.200.0/24. Ruta de metadatos 169.254.169.254 vía 192.168.200.2: conservar.
- Direcciones y rutas entregadas por DHCP del proveedor; permanencia confirmada previamente por usuario.
- command -v ipsec swanctl freeradius winbindd sssd no devolvió rutas. Esto no prueba inventario completo de paquetes ni servicios, solo que esos ejecutables no se encontraron en el PATH consultado.
- Inventario de Oilmetal todavía pendiente.

### Prueba solicitada: Linux hacia Windows por red privada

Ejecutar en Linux Experiencia Fútbol, una línea por vez:

```bash
ip route get 192.168.200.5
nc -vz -w 5 192.168.200.5 53 389 3389
```

Esperado en ruta: dev eth1 y src 192.168.200.33. Las pruebas nc son TCP: 53 DNS, 389 LDAP y 3389 RDP. succeeded indica que se pudo establecer conexión TCP; no prueba credenciales ni funcionalidad completa del protocolo. Connection refused indica un rechazo de conexión, mientras timeout puede deberse a filtrado, rutas, retorno o ausencia de respuesta. Ping puede estar bloqueado sin que fallen estos servicios.

Si nc no está instalado, instalar netcat-openbsd y repetir la consulta de puertos:

```bash
sudo apt-get update
sudo apt-get install -y netcat-openbsd
```

Estas pruebas todavía no se ejecutaron según evidencia recibida. No prueban RADIUS, que en este diseño usa UDP 1812; su validación requiere solicitudes y respuestas RADIUS reales y políticas configuradas. No interpretar una prueba UDP sin respuesta como autenticación exitosa.

Resultados recibidos posteriormente:

- ip route get 192.168.200.5 devuelve dev eth1, src 192.168.200.33 y uid 1000: selección de ruta privada correcta.
- nc hacia TCP 53, 389 y 3389 devuelve en los tres casos 'No route to host'. No hay conexión TCP establecida. No inferir ausencia de ruta local, porque la consulta anterior la confirma; puede existir fallo de resolución de vecino o rechazo explícito por red/firewall. Causa aún no determinada.

### Diagnóstico siguiente: vecino Windows en la red privada

Desde Linux, una línea por vez:

```bash
ping -I eth1 -c 3 -W 2 192.168.200.5
ip neigh show to 192.168.200.5 dev eth1
```

La prueba ping puede fallar por bloqueo de ICMP; su objetivo adicional es provocar resolución ARP para revisar la tabla de vecinos. Si aparece FAILED o INCOMPLETE, Linux no logra resolver el vecino en eth1: revisar interfaces, red virtual/VLAN y filtrado ARP del proveedor antes de reglas de servicios. Compartir resultados antes de cambiar configuración. Tener el mismo prefijo 192.168.200.0/24 en ambas VM no demuestra que compartan la misma red virtual del proveedor. Si hay lladdr y estado REACHABLE/STALE, continuar con capturas y reglas locales/proveedor para localizar el rechazo TCP. No cambiar gateways, DHCP o rutas de metadatos a partir de este error sin diagnóstico.

Resultado recibido: ping emitido desde 192.168.200.33 devuelve Destination Host Unreachable para los tres intentos; ip neigh show to 192.168.200.5 dev eth1 devuelve FAILED. No se resolvió la dirección MAC del vecino Windows. Esto localiza el bloqueo antes de establecer TCP, sin determinar todavía si la causa es interfaz privada, aislamiento de red virtual o filtrado ARP del proveedor. No atribuirlo a credenciales AD o políticas NPS ni intentar resolverlo abriendo puertos de aplicación.

### Siguiente comprobación: Windows privado y sentido inverso

Desde PowerShell de Windows, una línea por vez, consultas sin cambios:

```powershell
Get-NetIPConfiguration -InterfaceAlias 'Ethernet 3'
Test-NetConnection 192.168.200.33 -Port 22 -InformationLevel Detailed
Get-NetNeighbor -InterfaceAlias 'Ethernet 3' -IPAddress 192.168.200.33
```

Confirmar que Ethernet 3 esté activa con 192.168.200.5/24. El puerto 22 comprueba SSH de Linux, pero un fallo TCP no prueba por sí solo fallo de red si el servicio está cerrado; correlacionar con estado del vecino Windows. Si no existe entrada, registrar la salida sin crearla manualmente. No se han recibido estos resultados.

Borrador de consulta al proveedor, para que el usuario lo envíe si corresponde (el asistente no lo envió):

> Necesitamos comunicación privada entre Linux vps-6739561-x (192.168.200.33/24, pública 201.32.136.88) y Windows vps-6739591-x (192.168.200.5/24, pública 66.97.32.20). Linux tiene ruta directa por eth1 con origen 192.168.200.33, pero el vecino 192.168.200.5 queda FAILED en ARP y no se establece TCP a 53/389/3389. ¿Pueden confirmar que ambos puertos privados pertenecen a la misma red virtual/VLAN y permiten comunicación entre VM, y revisar aislamiento, port security y filtrado ARP/security groups? Necesitamos conservar las IP actuales y el acceso público.

### Resultados Windows y corrección del puerto SSH Linux

Usuario informa SSH Linux en TCP 5995. La consulta anterior a 22 no era una prueba del servicio SSH real; usar 5995 para pruebas futuras. No se cambió puerto alguno.

Salidas recibidas:

- Windows mantiene Ethernet 3, índice actual 4, con 192.168.200.5/24, sin gateway y DNS ::1/127.0.0.1. WAN mantiene IPv4/IPv6 y gateway del proveedor.
- Ping desde Windows devuelve Destination host unreachable originado por 192.168.200.5 y timeout. No interpretar el conteo Received=1 como respuesta exitosa de Linux: corresponde al mensaje de error.
- Get-NetNeighbor privado para 192.168.200.33 devuelve LinkLayerAddress=00-00-00-00-00-00 y State=Incomplete. Se suma al ARP FAILED de Linux: no hay resolución de vecinos efectiva entre ambas VM.
- Test-NetConnection a 192.168.200.33:5995 falla. Reporta InterfaceAlias=WAN, SourceAddress=66.97.32.20 y NextHop=66.97.32.1. Esa selección no corresponde al camino privado previsto; todavía no se conoce por qué Windows la eligió.

Próxima consulta Windows, solo lectura, antes de cambiar rutas:

```powershell
Get-NetRoute -AddressFamily IPv4 -DestinationPrefix '192.168.200.0/24' | Format-Table InterfaceAlias,DestinationPrefix,NextHop,RouteMetric
```

Esperado: Ethernet 3 y NextHop=0.0.0.0. Si falta o apunta a otra interfaz, diagnosticar ruta y estado de interfaz. Si existe, correlacionar con ARP incompleto y pedir revisión de red virtual/aislamiento del proveedor. No asumir que agregar un gateway privado o rutas públicas resuelve un fallo ARP; conservar DHCP, ruta de metadatos y acceso administrativo.

Ampliación del borrador para soporte: la resolución ARP también falla desde Windows (vecino Linux Incomplete), aunque Windows conserva su IP privada; el servicio SSH real de Linux usa 5995. Solicitar comprobar que ambos puertos privados estén en el mismo segmento de red con comunicación entre instancias habilitada. No se envió mensaje al proveedor desde el asistente.

### Ruta privada Windows confirmada; consulta al proveedor preparada

Resultado recibido: Get-NetRoute para 192.168.200.0/24 devuelve InterfaceAlias=Ethernet 3, NextHop=0.0.0.0, RouteMetric=256. La ruta local al segmento privado está presente en ambos sistemas. Mantenerla. La selección WAN de la prueba anterior queda registrada, pero no demuestra ausencia de la ruta privada. No se conoce todavía la causa exacta de esa selección ni del fallo de resolución de vecinos.

El próximo paso es que el proveedor revise la conectividad de capa 2/ARP: pertenencia real de ambos puertos al mismo segmento privado, estado de puertos virtuales, aislamiento entre instancias y filtros de seguridad. La evidencia no basta para afirmar una VLAN equivocada ni un fallo específico de configuración del proveedor, solo que la comunicación de vecinos no se resuelve a pesar de las rutas locales presentes.

Texto preparado para enviar por el usuario:

> Necesitamos comunicación privada entre estas dos VM:
> - Linux vps-6739561-x: pública 201.32.136.88, privada 192.168.200.33/24 en eth1.
> - Windows vps-6739591-x: pública 66.97.32.20, privada 192.168.200.5/24 en Ethernet 3.
>
> Ambos sistemas tienen ruta directa a 192.168.200.0/24 por la interfaz privada. Linux no resuelve ARP de Windows (ip neigh: FAILED); Windows no resuelve al Linux (Get-NetNeighbor: Incomplete, MAC 00-00-00-00-00-00). Fallan conexiones TCP Linux -> Windows a 53, 389 y 3389. SSH de Linux usa 5995; también falla la prueba inversa. Por favor, confirmen que los puertos privados pertenecen a la misma red virtual/subred/VLAN y revisen estado, aislamiento, port security y filtrado ARP entre instancias. Necesitamos conservar las IP actuales y el acceso público.

No se envió el mensaje desde el asistente. Pendiente respuesta del proveedor o evidencia adicional de captura ARP. Una vez restablecida la red, repetir nc TCP 53/389/3389 desde Linux y Test-NetConnection a TCP 5995 desde Windows; recién después continuar con prueba RADIUS real y políticas VPN. No dar la VPN por implementada mientras este requisito siga bloqueado.

| Fecha | Paso | Resultado |
| --- | --- | --- |
| 2026-12-15 | Rutas privadas de ambas VM | Confirmadas: Linux eth1/src 192.168.200.33 y Windows Ethernet 3/192.168.200.0/24 on-link |
| 2026-12-15 | Resolución de vecinos entre VM | Fallida: Linux FAILED, Windows Incomplete |
| Pendiente | Revisión del proveedor | Consulta concreta preparada; sin envío ni respuesta registrados |

### 2026-12-16: nuevas IP Linux y comunicación restablecida según usuario

El usuario informa que los servidores ya se ven y que cambió las IP del Linux: pública 66.97.32.127 y privada 192.168.200.6. Se registra resuelta la falta de visibilidad según confirmación del usuario; aún no hay salidas nuevas que prueben puertos ni autenticación. No se informó la causa exacta del aislamiento anterior ni si se recreó o migró la instancia Linux.

Cambios locales realizados por el asistente:

- clients/experiencia-futbol.json: serverAddress actualizado a 66.97.32.127. enabled continúa false; no se generó ni publicó un instalador nuevo.
- Datos vigentes, IP de conexión y procedimientos actuales de esta guía actualizados. Los resultados históricos conservan las IP anteriores.
- El certificado futuro del gateway y su identidad IKE deben corresponder a 66.97.32.127; no se ha emitido certificado ni instalado strongSwan según evidencia disponible.

Siguiente acción en Windows: nps.msc -> RADIUS Clients and Servers -> RADIUS Clients -> EF-VPN-Linux -> Properties. Cambiar Address (IP or DNS) a 192.168.200.6, mantener habilitado y conservar el secreto existente, guardado fuera del chat/repositorio. No crear un segundo cliente para la misma VPN. Todavía no se recibió confirmación de esta actualización. Revisar también cualquier regla LAN limitada a la IP anterior que se haya creado fuera de las instrucciones registradas; las reglas WAN existentes no dependen de la IP privada Linux.

Verificación desde Linux, una línea por vez:

```bash
ip route get 192.168.200.5
nc -vz -w 5 192.168.200.5 53 389 3389
```

Esperado: ruta con origen 192.168.200.6 por interfaz privada y conexiones TCP succeeded. Si alguno falla, registrar puerto y mensaje exacto antes de ampliar reglas. Estas consultas no validan RADIUS UDP 1812 ni credenciales; políticas y prueba RADIUS siguen pendientes. Si Linux se recreó, puede requerir reinstalar netcat-openbsd para la consulta, y se deberá revalidar inventario antes de instalar VPN.

| Fecha | Paso | Resultado |
| --- | --- | --- |
| 2026-12-16 | Nuevas IP Linux | Confirmadas por usuario: 66.97.32.127 / 192.168.200.6 |
| 2026-12-16 | Visibilidad entre servidores | Restablecida según usuario; pruebas TCP/RADIUS pendientes |
| 2026-12-16 | Dirección cliente Windows en repositorio | Actualizada a 66.97.32.127; empresa aún deshabilitada |
| Pendiente | Actualización EF-VPN-Linux y pruebas de puertos | Instrucciones preparadas para IP privada 192.168.200.6 |

### 2026-12-16: conectividad privada TCP verificada y políticas NPS preparadas

Salidas recibidas: ip route get 192.168.200.5 devuelve dev eth1 y src 192.168.200.6. nc confirma succeeded en TCP 53 (DNS), 389 (LDAP) y 3389 (RDP). El bloqueo de comunicación privada previo queda superado para esos puertos. Esto no prueba RADIUS UDP 1812, credenciales ni autorización de grupo.

Antes de políticas, comprobar en RADIUS Clients que EF-VPN-Linux tenga Address=192.168.200.6 y Enabled activo. La actualización sigue pendiente de confirmación del usuario; conservar el secreto existente y no compartirlo. No es necesario registrar de nuevo NPS en AD.

Método preparado para esta implementación: IKEv2 con EAP-MSCHAPv2 delegado por strongSwan a NPS. El repositorio usa New-EapConfiguration sin switches (SimplitVPN/Program.cs), cuyo método predeterminado es EAP-MSCHAPv2 según Microsoft. Netgate documenta el mismo método con strongSwan/NPS. Esta decisión se basa en el cliente y documentación de interoperabilidad; no se afirma que sea el backend de Oilmetal, que no se revisó todavía. Mantener validación del certificado del gateway IKEv2 en la implementación posterior.

En Windows, abrir nps.msc como administrador y configurar las políticas siguientes. No están confirmadas como ejecutadas.

**Política de solicitudes:** Policies -> Connection Request Policies -> New.

| Campo | Valor preparado |
| --- | --- |
| Policy name | EF-VPN-Solicitudes |
| Type of network access server | Unspecified |
| Condition: Client Friendly Name | EF-VPN-Linux |
| Authentication | Authenticate requests on this server |
| Override network policy authentication settings | Sin activar |
| Orden | Primero en Connection Request Policies |

Finalizar conservando el resto de valores del asistente. La condición usa el nombre del cliente RADIUS configurado en NPS, no un nombre de usuario ni la IP pública. La autenticación y autorización se harán en este NPS.

**Política de acceso:** Policies -> Network Policies -> New.

| Campo | Valor preparado |
| --- | --- |
| Policy name | EF-VPN-Usuarios |
| Type of network access server | Unspecified |
| Condition: Windows Groups | XPFU\\VPN-Usuarios |
| Condition: Client Friendly Name | EF-VPN-Linux |
| Access Permission | Access granted |
| EAP Types -> Add | Microsoft: Secured password (EAP-MSCHAP v2) |
| Métodos adicionales | Ninguno para esta política; desmarcar PAP/SPAP, CHAP y MS-CHAP sin EAP |
| Orden | Primero en Network Policies |

No agregar condiciones de NAS Port Type ni otros atributos que aún no se comprobó que Linux envíe. Si la opción EAP-MSCHAP v2 no aparece en Add EAP, detenerse y compartir los nombres disponibles antes de elegir otro método. No usar PEAP como sustitución automática: cambia el método y requisitos. Finalizar dejando restricciones/atributos adicionales en sus valores por defecto; mantener autenticación exigida. El grupo continúa sin cuentas piloto registradas. La política por sí sola no equivale a VPN funcionando.

Registrar nombres de ambas políticas, estado habilitado, condiciones y método, sin secretos. Después verificar reglas UDP 1812 para Linux privado, crear cuenta piloto sin privilegios, configurar strongSwan y realizar pruebas EAP de aceptación y rechazo; no dar por probado el flujo usando un simple test TCP o una prueba PAP.

| Fecha | Paso | Resultado |
| --- | --- | --- |
| 2026-12-16 | Ruta Linux hacia AD | Confirmada: eth1, src 192.168.200.6 |
| 2026-12-16 | Puertos privados Windows | TCP 53/389/3389 succeeded desde Linux |
| 2026-12-16 | Método EAP del asistente | Confirmado en código y documentación: EAP-MSCHAPv2 por defecto |
| Pendiente | Cliente RADIUS actualizado y dos políticas NPS | Instrucciones preparadas; sin confirmación de ejecución |

Referencias: [Microsoft: New-EapConfiguration](https://learn.microsoft.com/en-us/powershell/module/vpnclient/new-eapconfiguration?view=windowsserver2022-ps), [Microsoft: políticas de solicitudes NPS](https://learn.microsoft.com/en-us/windows-server/networking/technologies/nps/nps-crp-crpolicies), [Microsoft: políticas de red](https://learn.microsoft.com/en-us/windows-server/networking/technologies/nps/nps-np-overview), [Netgate: strongSwan/NPS con EAP-MSCHAPv2](https://docs.netgate.com/pfsense/en/latest/recipes/ipsec-mobile-ikev2-eap-radius.html).

### 2026-12-16: políticas confirmadas; cuenta piloto preparada

El usuario responde «listo» a las instrucciones de comprobar EF-VPN-Linux con IP 192.168.200.6 y crear las dos políticas NPS. Se registran EF-VPN-Solicitudes y EF-VPN-Usuarios como creadas según confirmación del usuario. No se recibió exportación ni salida de verificación del contenido de políticas, ni prueba real de autenticación. Mantener estas diferencias en la evidencia.

Próximo paso en Windows, PowerShell como administrador, una línea por vez. Crear cuenta de AD dedicada a las pruebas, sin agregarla a grupos administrativos ni permitir sesiones RDP por este procedimiento:

```powershell
$ClaveVpnEF = Read-Host 'Contraseña para vpn.prueba' -AsSecureString
New-ADUser -Name 'VPN Prueba' -SamAccountName 'vpn.prueba' -UserPrincipalName 'vpn.prueba@ad.experienciafutbol.com' -Path 'CN=Users,DC=ad,DC=experienciafutbol,DC=com' -AccountPassword $ClaveVpnEF -Enabled $true -ChangePasswordAtLogon $false -Description 'Cuenta piloto de VPN Experiencia Futbol' -ErrorAction Stop -PassThru | Format-Table Name,SamAccountName,Enabled
Add-ADGroupMember -Identity 'VPN-Usuarios' -Members 'vpn.prueba' -ErrorAction Stop
Get-ADGroupMember -Identity 'VPN-Usuarios' | Select-Object Name,SamAccountName,ObjectClass
```

Ingresar contraseña fuerte en el prompt protegido y guardarla fuera del chat/repositorio. No incluirla en comandos ni salidas compartidas. No exigir cambio en el primer inicio durante la prueba IKEv2; se conserva la política de expiración del dominio (no se establece PasswordNeverExpires). Si un comando falla, detenerse y compartir error; un fallo de complejidad podría dejar una cuenta creada pero deshabilitada, por lo que hay que inspeccionarla antes de repetir la creación. Si la cuenta ya existe, verificarla antes de modificarla. No se ejecutaron aún estos pasos según evidencia recibida.

Credencial piloto prevista: XPFU\\vpn.prueba o vpn.prueba@ad.experienciafutbol.com; la contraseña no es el secreto RADIUS ni DSRM. La membresía autoriza a través de la política NPS configurada y no demuestra por sí sola acceso VPN. Tras la puesta en marcha, definir si se elimina o deshabilita la cuenta de prueba. Próximos trabajos: validar reglas/escucha RADIUS UDP 1812 desde 192.168.200.6, instalar/configurar strongSwan y certificados, y probar aceptación/rechazo con EAP real.

| Fecha | Paso | Resultado |
| --- | --- | --- |
| 2026-12-16 | Políticas NPS y revisión del cliente RADIUS | Pasos confirmados por usuario; sin salida independiente del contenido |
| Pendiente | Cuenta piloto VPN Prueba | Comandos preparados para vpn.prueba y membresía VPN-Usuarios; contraseña fuera del documento |

Referencias: [Microsoft: New-ADUser](https://learn.microsoft.com/powershell/module/activedirectory/new-aduser), [Microsoft: Add-ADGroupMember](https://learn.microsoft.com/en-us/powershell/module/activedirectory/add-adgroupmember).

### 2026-12-16: cuenta piloto verificada; preparación RADIUS y strongSwan

Salidas recibidas: New-ADUser creó VPN Prueba / vpn.prueba con Enabled=True. Add-ADGroupMember se ejecutó sin error y Get-ADGroupMember VPN-Usuarios devuelve Name=VPN Prueba, SamAccountName=vpn.prueba, ObjectClass=user. No se recibió ni guardó contraseña. Cuenta y membresía verificadas; autenticación real todavía pendiente.

**Windows:** PowerShell como administrador, una línea por vez. Agregar permiso explícito de entrada RADIUS desde la nueva IP privada Linux:

```powershell
New-NetFirewallRule -Name 'EF-RADIUS-Linux-UDP1812' -DisplayName 'EF RADIUS desde Linux privado' -Direction Inbound -Action Allow -InterfaceAlias 'Ethernet 3' -LocalAddress 192.168.200.5 -RemoteAddress 192.168.200.6 -Protocol UDP -LocalPort 1812 -Profile Any -ErrorAction Stop
Get-NetUDPEndpoint -LocalPort 1812 | Format-Table LocalAddress,LocalPort,OwningProcess
```

Si la regla ya existe, consultar su configuración en lugar de recrearla. Esta regla tiene alcance a Linux privado; no implica que todas las otras reglas existentes de NPS estén restringidas a esa IP. Mantener bloqueos WAN UDP 1812/1813 y revisar reglas efectivas si se requiere delimitar otros orígenes LAN. La escucha 1812 debe pertenecer a IAS/NPS; una entrada por sí sola no demuestra respuesta ni autorización RADIUS. Todavía no hay resultados de estas instrucciones.

**Linux:** para la instalación nueva se elige charon-systemd con configuración swanctl/vici. Es una elección de esta implementación conforme a documentación strongSwan, no una afirmación sobre Oilmetal. El inventario previo no encontró ipsec/swanctl; si desde entonces se instaló otro daemon VPN, inspeccionar los paquetes antes de ejecutar para evitar dos servicios competidores. No instalar el metapaquete strongswan/starter para esta vía.

En consola Linux, una línea por vez:

```bash
sudo apt-get update
sudo apt-get install -y charon-systemd strongswan-swanctl libcharon-extra-plugins libstrongswan-standard-plugins openssl
sudo systemctl enable --now strongswan
sudo swanctl --stats
```

Los paquetes charon-systemd, strongswan-swanctl y libcharon-extra-plugins están publicados para Ubuntu resolute. El listado de archivos Ubuntu de libcharon-extra-plugins incluye /usr/lib/ipsec/plugins/libstrongswan-eap-radius.so. Los plugins estándar se incluyen explícitamente para funciones criptográficas; OpenSSL se usará en preparación de certificados. APT resolverá versiones consistentes desde repositorios configurados, sin fijar aquí un número de versión. Si falla actualización/instalación, detenerse y compartir error antes de continuar. No habilitar nuevos repositorios ni reemplazar archivos automáticamente ante errores de dependencias.

Esperado en swanctl --stats: daemon activo, versión identificada, plugins disponibles (en particular eap-radius) y ninguna conexión de producción cargada todavía. Si falla el servicio o la conexión a VICI, compartir salida de systemctl status strongswan --no-pager -l para diagnosticar. Estas instrucciones aún no están confirmadas como ejecutadas.

Próximos trabajos tras instalación: definir pool VPN sin superposición, revisar firewall Linux/proveedor e IPsec de Windows, generar certificado compatible con IP pública 66.97.32.127, configurar eap-radius hacia 192.168.200.5 con secreto fuera del chat/repositorio y probar EAP con la cuenta piloto. El pool, certificados y configuración del túnel aún no se fijaron ni desplegaron.

| Fecha | Paso | Resultado |
| --- | --- | --- |
| 2026-12-16 | Cuenta vpn.prueba | Enabled=True y membresía VPN-Usuarios verificadas |
| Pendiente | Regla LAN UDP 1812 y escucha IAS | Instrucciones preparadas; resultados pendientes |
| Pendiente | Instalación charon-systemd/swanctl | Instrucciones preparadas; instalación y plugins pendientes de verificación |

Referencias: [strongSwan: paquetes Debian/Ubuntu y swanctl](https://docs.strongswan.org/docs/latest/install/install.html), [Ubuntu: charon-systemd en resolute](https://packages.ubuntu.com/resolute/charon-systemd), [Ubuntu: archivos de libcharon-extra-plugins](https://packages.ubuntu.com/resolute/amd64/libcharon-extra-plugins/filelist).

### 2026-12-16: regla RADIUS y escucha Windows verificadas

El usuario ejecutó New-NetFirewallRule para EF-RADIUS-Linux-UDP1812 y obtuvo Enabled=True, Profile=Any, Direction=Inbound y Action=Allow. Los parámetros ejecutados delimitan interfaz Ethernet 3, dirección local 192.168.200.5 y origen 192.168.200.6, UDP 1812. No se deduce exclusividad de acceso frente a otras reglas preexistentes de NPS.

Get-NetUDPEndpoint muestra UDP 1812 en proceso 3176, incluyendo ::ffff:192.168.200.5 y ::ffff:66.97.32.20, IPv6 pública 2800:6c0:3::2b9 y direcciones link-local de ambas interfaces. ::ffff:192.168.200.5 representa la dirección IPv4 privada. No se ha correlacionado aún el PID con IAS mediante consulta independiente. El servicio IAS ya había sido confirmado Running/Automatic.

NPS tiene escuchas en direcciones públicas además de la privada; las reglas de bloqueo EF-Bloqueo-AD-WAN-UDP existentes cubren UDP 1812/1813 en WAN y ambas familias IP. Mantener esas reglas; una escucha no demuestra accesibilidad desde Internet ni tampoco éxito de una solicitud desde Linux. Prueba de autenticación EAP/RADIUS aún pendiente.

No se recibieron todavía salidas de instalación Linux ni swanctl --stats. Próxima acción vigente: ejecutar los cuatro comandos Linux preparados en la sección anterior (actualización de índices, instalación de paquetes, enable --now strongswan y swanctl --stats). Ante error de instalación/servicio detenerse y compartirlo antes de configurar certificados o túneles.

| Fecha | Paso | Resultado |
| --- | --- | --- |
| 2026-12-16 | Regla RADIUS desde Linux privado | Creada, habilitada, Inbound Allow UDP 1812 |
| 2026-12-16 | Escucha UDP 1812 Windows | Verificada en privada y otras direcciones; PID 3176 |
| Pendiente | Instalación y estado strongSwan Linux | Esperando salida de instalación/servicio y swanctl --stats |

### 2026-12-16: strongSwan activo, avisos de plugins y comprobaciones previas al túnel

Salida recibida: sudo swanctl --stats respondió por VICI con uptime de 20 segundos, workers activos y 0 IKE_SAs. Entre los plugins del daemon aparecen charon-systemd, openssl, aesni, gcm, x509, pem, pkcs1, pkcs8, kernel-netlink, socket-default, vici, eap-identity y eap-radius. La versión exacta no aparece en esa salida.

Antes de las estadísticas, la CLI reporta fallos de carga de numerosos plugins (por ejemplo aes, sha2, sha1, hmac, gmp, curl, pkcs11, test-vectors), además de aviso de capacidades CAP_SETUID/CAP_SETGID del plugin agent. No confundir estos mensajes de la herramienta con la lista de plugins realmente cargados por el daemon que devuelve stats. La consulta exitosa demuestra comunicación con un daemon activo, no que todos los algoritmos o un túnel funcionen.

No instalar todos los plugins ni modificar capacidades/permisos por esos avisos sin identificar una necesidad concreta. Las implementaciones criptográficas pueden provenir de openssl/aesni aunque falten plugins individuales con nombres de algoritmo. Comprobar disponibilidad efectiva con swanctl --list-algs antes de fijar propuestas IPsec. La causa precisa de los avisos de la CLI y la selección de carga no se ha inspeccionado; quedan documentados.

Próximas consultas en Linux, una línea por vez, sin cambios de configuración:

```bash
sudo swanctl --list-algs
sudo ufw status verbose
sudo nft list ruleset
ip route
```

Si ufw o nft no están instalados, registrar command not found y continuar con las otras consultas; no instalarlos ni activarlos todavía. Las dos herramientas pueden reflejar partes del mismo firewall. Una salida nft vacía no basta para descartar un backend iptables legacy o filtrado del proveedor. Revisar rutas actuales para definir pool sin superposición; aún no se eligió pool definitivo. Evaluar AES_CBC, HMAC_SHA2_256_128, PRF_HMAC_SHA2_256, MODP_2048/ECP_256 y firmas RSA compatibles antes de preparar la configuración Windows/servidor.

Antes de abrir IKEv2 se conservará el acceso SSH TCP 5995, se configurarán puertos UDP 500/4500 según reglas existentes y se mantendrá RADIUS en la red privada. Todavía no se abrieron puertos ni se cambiaron reglas Linux. Certificados/CA, identidad IKE por IP 66.97.32.127 y secreto RADIUS siguen pendientes de configuración. La prueba de aceptación/rechazo se realizará mediante EAP real con cuenta piloto.

| Fecha | Paso | Resultado |
| --- | --- | --- |
| 2026-12-16 | Daemon strongSwan/VICI | Activo según stats, 0 IKE_SAs |
| 2026-12-16 | Plugins requeridos para RADIUS | eap-radius y eap-identity cargados; openssl y componentes de IPsec/VICI presentes |
| 2026-12-16 | Avisos de plugins CLI | Documentados; disponibilidad criptográfica efectiva pendiente de list-algs |
| Pendiente | Algoritmos, firewall y rutas Linux | Consultas preparadas; resultados pendientes |

Referencias: [strongSwan: listado de algoritmos e implementaciones](https://docs.strongswan.org/docs/latest/swanctl/swanctlListAlgs.html), [strongSwan: carga de plugins por componente](https://docs.strongswan.org/docs/latest/plugins/pluginLoad.html).

### 2026-12-16: algoritmos disponibles y preparación de UFW

Resultados recibidos: swanctl --list-algs repite avisos de la CLI, pero devuelve AES_CBC/AES_CTR por aesni; HMAC_SHA2_256_128, HASH_SHA2_256 y PRF_HMAC_SHA2_256 por openssl; MODP_2048 y ECP_256 por openssl. También muestra KDF_PRF/KDF_PRF_PLUS, curvas y generación aleatoria. Las funciones criptográficas necesarias para la propuesta prevista están disponibles pese a la ausencia de algunos módulos individuales. No se cambiaron capacidades ni se instalaron plugins adicionales para silenciar avisos.

UFW informa Status: inactive. nft list ruleset no devuelve reglas. Esto refleja esos controles consultados, sin auditar un posible backend legacy ni el filtrado del proveedor. Rutas Linux actuales:

- Default por eth0 vía 66.97.32.1, src 66.97.32.127.
- 66.97.32.0/24 por eth0; 192.168.200.0/24 por eth1, src 192.168.200.6.
- Metadatos 169.254.169.254 vía 192.168.200.3 en eth1 (cambió el siguiente salto respecto del inventario anterior; conservar la ruta actual).
- Rutas a 200.58.117.74 y 200.58.122.8 vía gateway público del proveedor.

Propuesta de pool VPN: 10.77.200.0/24, que no se superpone con las rutas específicas recibidas; pendiente contrastar con red local del equipo piloto y cualquier otra VPN antes del ensayo final. No es una ruta del proveedor ni un cambio de LAN. Servidor público/identidad IKE previstos: 66.97.32.127. Se configurará encapsulación UDP del tráfico IPsec para esta implementación cuando se prepare el túnel; por ahora se permiten UDP 500/4500.

Siguiente acción en Linux: aplicar reglas UFW antes de habilitarlo. Mantener sesión SSH actual y consola del proveedor accesibles. Ejecutar una línea por vez; si hay error al permitir SSH, detenerse antes de enable.

```bash
sudo ufw allow 5995/tcp
sudo ufw allow 500/udp
sudo ufw allow 4500/udp
sudo ufw default deny incoming
sudo ufw default allow outgoing
sudo ufw enable
sudo ufw status verbose
```

Aceptar con y cuando ufw enable pregunte si continuar; los permisos anteriores deben estar aplicados. Esperado: Status active, entrada denegada por defecto, salida permitida y reglas Allow para 5995/tcp, 500/udp y 4500/udp. Revisar que las reglas IPv6 también aparezcan si UFW gestiona IPv6. Las reglas actuales permiten esos puertos en ambas interfaces; SSH queda permitido temporalmente desde cualquier origen y se podrá restringir después. No se abre RADIUS entrante en Linux para esta arquitectura de cliente RADIUS.

Desde el equipo administrativo probar una conexión SSH nueva a simplit@66.97.32.127 puerto 5995 antes de cerrar la sesión actual. Mantener los filtros externos del proveedor alineados con esos puertos si existen; las reglas UFW no los modifican. Aún no hay resultados de activación ni ensayo SSH posterior. No se habilitó forwarding ni se abrieron reglas de tránsito: se configurarán con el pool y los selectores del túnel.

| Fecha | Paso | Resultado |
| --- | --- | --- |
| 2026-12-16 | Algoritmos strongSwan | AES/SHA-256/PRF SHA-256/MODP 2048 disponibles y verificados |
| 2026-12-16 | Estado previo firewall Linux | UFW inactivo; consulta nft vacía |
| 2026-12-16 | Rutas Linux vigentes | Origen privado .6, gateway público 66.97.32.1 y metadatos vía 192.168.200.3 |
| Pendiente | Activación UFW y SSH nuevo | Comandos preparados con permiso 5995/tcp previo a enable |

Referencias: [Ubuntu: firewall UFW](https://ubuntu.com/server/docs/security-firewall/), [strongSwan: puertos IKEv2](https://docs.strongswan.org/docs/6.1/howtos/ipsecProtocol.html).

### 2026-12-16: UFW activo y creación de CA preparada

Resultado recibido: UFW Status active, Logging low, Default deny incoming / allow outgoing / disabled routed. Reglas Allow entrantes para 5995/tcp, 500/udp y 4500/udp desde Anywhere, también en IPv6. La sesión actual continúa; no se recibió confirmación explícita de una conexión SSH nueva. Mantener sesión/consola disponibles y verificar acceso nuevo antes de cerrar. Forwarding y reglas routed siguen pendientes y son necesarios para el tráfico VPN hacia LAN.

Se usará una CA privada para firmar el certificado del gateway por IP. El certificado raíz público se distribuirá después a los equipos Windows para validar el servidor. La clave CA se cifra con AES-256-CBC y contraseña propia, distinta de las credenciales AD, DSRM y secreto RADIUS; no se comparte en el chat ni se configura en clientes VPN. Se conservará para renovación y deberá respaldarse cifrada fuera del servidor en un lugar controlado. La clave de CA no se instala en los directorios de credenciales del daemon.

Siguiente paso en Linux, una línea por vez. Si un comando falla, detenerse y compartir el error; no repetir generación encima de archivos existentes. mkdir sin -p falla si ya existe el directorio y permite detectar reejecuciones antes de sobrescribir claves.

```bash
sudo mkdir -m 700 /root/ef-vpn-pki
sudo openssl genpkey -algorithm RSA -aes-256-cbc -pkeyopt rsa_keygen_bits:3072 -out /root/ef-vpn-pki/ca.key
sudo openssl req -x509 -new -key /root/ef-vpn-pki/ca.key -sha256 -days 3650 -out /root/ef-vpn-pki/ca.pem -subj '/CN=Experiencia Futbol VPN CA' -addext 'basicConstraints=critical,CA:TRUE,pathlen:0' -addext 'keyUsage=critical,keyCertSign,cRLSign' -addext 'subjectKeyIdentifier=hash'
sudo openssl x509 -in /root/ef-vpn-pki/ca.pem -noout -subject -dates -fingerprint -sha256
```

genpkey pedirá la nueva frase de cifrado y su confirmación; req pedirá esa misma frase para abrir ca.key. Introducirlas en el prompt protegido, sin argumentos de contraseña en comandos. La última consulta muestra solo metadatos públicos del certificado; esa salida sí puede compartirse. Esperado: subject Experiencia Futbol VPN CA, fechas válidas y huella SHA-256. Todavía no se recibieron resultados ni se creó el certificado de servidor. En pasos posteriores, registrar SAN IP/dNSName compatible con Windows para 66.97.32.127 y serverAuth; no confundir la CA con el certificado final del gateway.

| Fecha | Paso | Resultado |
| --- | --- | --- |
| 2026-12-16 | Firewall UFW Linux | Activo, reglas IPv4/IPv6 esperadas; routed disabled |
| Pendiente | SSH nuevo posterior a UFW | No confirmado explícitamente |
| Pendiente | CA privada de VPN | Comandos preparados; clave cifrada RSA 3072 y raíz SHA-256/3650 días |

Referencias: [OpenSSL: generación de claves cifradas](https://docs.openssl.org/master/man1/openssl-genpkey/), [OpenSSL: generación de certificados y extensiones](https://docs.openssl.org/3.4/man1/openssl-req/).

### 2026-12-16: CA creada; certificado del gateway preparado

Salida pública recibida de ca.pem:

| Campo | Valor verificado por salida |
| --- | --- |
| Subject | CN=Experiencia Futbol VPN CA |
| notBefore | 2026-12-16 13:22:44 UTC |
| notAfter | 2036-12-13 13:22:44 UTC |
| Huella SHA-256 | 1A:16:ED:49:9E:CF:EB:2A:E2:0F:46:91:D0:B0:75:AE:99:DD:9F:31:AD:6D:89:A8:D1:2E:E3:23:91:EB:A8:14 |

Se aclaró al usuario que trabajar como simplit con sudo es compatible con guardar la CA en /root/ef-vpn-pki, modo 700. No es necesario habilitar SSH root. La huella anterior servirá para verificar la raíz pública que se transfiera a Windows; todavía no se distribuyó ni importó confianza.

Siguiente paso en Linux, una línea por vez. Crear directorio nuevo gateway; si ya existe o algún comando falla, detenerse antes de sobrescribir claves:

```bash
sudo mkdir -m 700 /root/ef-vpn-pki/gateway
sudo openssl req -new -newkey rsa:3072 -noenc -sha256 -keyout /root/ef-vpn-pki/gateway/server.key -out /root/ef-vpn-pki/gateway/server.csr -subj '/CN=66.97.32.127' -addext 'basicConstraints=critical,CA:FALSE' -addext 'keyUsage=critical,digitalSignature,keyEncipherment' -addext 'extendedKeyUsage=serverAuth' -addext 'subjectAltName=IP:66.97.32.127,DNS:66.97.32.127'
sudo chmod 600 /root/ef-vpn-pki/gateway/server.key
sudo openssl x509 -req -in /root/ef-vpn-pki/gateway/server.csr -CA /root/ef-vpn-pki/ca.pem -CAkey /root/ef-vpn-pki/ca.key -CAcreateserial -out /root/ef-vpn-pki/gateway/server.pem -days 365 -sha256 -copy_extensions copy
sudo openssl verify -CAfile /root/ef-vpn-pki/ca.pem -purpose sslserver -verify_ip 66.97.32.127 /root/ef-vpn-pki/gateway/server.pem
sudo openssl x509 -in /root/ef-vpn-pki/gateway/server.pem -noout -subject -issuer -dates -ext subjectAltName,extendedKeyUsage,basicConstraints
```

El comando de firma solicita la contraseña de ca.key en el prompt protegido. El servidor usará una clave sin cifrado de archivo para inicio desatendido, protegida por directorio privado y permisos 600. La CA conserva su clave cifrada. La copia de extensiones proviene únicamente de la CSR generada aquí, no de una CSR externa sin revisar.

Extensiones del gateway: CA:FALSE, digitalSignature/keyEncipherment, serverAuth y SAN de ambos tipos IP/dNSName para 66.97.32.127 según interoperabilidad Windows documentada por strongSwan. Validez prevista 365 días desde emisión; registrar fecha real para renovación cuando llegue la salida. La comprobación sslserver verifica el uso serverAuth de la cadena y verify_ip la SAN IP, sin probar IKEv2 ni confianza instalada en Windows.

Esperado: openssl verify devuelve server.pem: OK; subject CN=66.97.32.127, issuer CA Experiencia Futbol VPN CA, SAN con IP Address y DNS, EKU TLS Web Server Authentication y CA:FALSE. Compartir únicamente salidas de las dos verificaciones, sin archivos privados ni contraseñas. Todavía no se recibió resultado de emisión. La instalación en directorios swanctl y distribución de raíz se harán después de validar el certificado.

| Fecha | Paso | Resultado |
| --- | --- | --- |
| 2026-12-16 | CA privada | Certificado público y huella recibidos; validez 2026-12-16 a 2036-12-13 |
| Pendiente | Certificado gateway 66.97.32.127 | Emisión y comprobaciones preparadas; resultados pendientes |

Referencias: [strongSwan: requisitos de certificados Windows](https://docs.strongswan.org/docs/5.9/interop/windowsCertRequirements.html), [OpenSSL: firma y copia de extensiones](https://docs.openssl.org/3.5/man1/openssl-x509/).

### 2026-12-16: certificado gateway verificado; instalación de credenciales preparada

Resultado recibido: openssl verify -purpose sslserver -verify_ip 66.97.32.127 devuelve /root/ef-vpn-pki/gateway/server.pem: OK. Metadatos recibidos: subject CN=66.97.32.127, issuer CN=Experiencia Futbol VPN CA, notBefore 2026-12-16 13:24:51 UTC, notAfter 2027-12-16 13:24:51 UTC, Basic Constraints crítico CA:FALSE y EKU TLS Web Server Authentication. La salida se corta tras el encabezado Subject Alternative Name; aunque verify_ip demuestra SAN IP válida, falta recibir el valor dNSName explícito para Windows. Registrar renovación antes del vencimiento; todavía no existe automatización de renovación.

Siguientes instrucciones Linux, una línea por vez:

```bash
sudo openssl x509 -in /root/ef-vpn-pki/gateway/server.pem -noout -ext subjectAltName
sudo install -D -m 644 /root/ef-vpn-pki/ca.pem /etc/swanctl/x509ca/ef-vpn-ca.pem
sudo install -D -m 644 /root/ef-vpn-pki/gateway/server.pem /etc/swanctl/x509/ef-vpn-server.pem
sudo install -D -m 600 /root/ef-vpn-pki/gateway/server.key /etc/swanctl/private/ef-vpn-server.key
sudo swanctl --load-creds
```

Esperado en SAN: IP Address:66.97.32.127 y DNS:66.97.32.127. Si falta alguno, compartir salida antes de ensayar cliente. install -D crea directorios padres si faltan; certificados públicos modo 644 y clave privada del servidor modo 600, propiedad root al ejecutarse con sudo. La clave cifrada ca.key permanece en /root/ef-vpn-pki y no se copia al daemon ni a los clientes. La instalación copia archivos locales y no genera otra clave/CA.

--load-creds carga certificados y claves desde los subdirectorios estándar; para private acepta cualquier formato reconocido. Esperado: CA, certificado final y clave RSA cargados sin fallos de lectura/parseo. Los avisos previos de plugins de la CLI pueden repetirse; no confundirlos con errores nuevos de carga de certificado o clave. Todavía no se recibieron resultados de estas instrucciones y no hay conexión IKEv2 ni configuración RADIUS del daemon.

| Fecha | Paso | Resultado |
| --- | --- | --- |
| 2026-12-16 | Certificado gateway | Emitido; verify cadena/serverAuth/IP OK; vencimiento 2027-12-16 13:24:51 UTC |
| Pendiente | SAN completo y carga de credenciales | Consulta SAN e instalación en swanctl preparadas |

Referencias: [strongSwan: directorios de credenciales](https://docs.strongswan.org/docs/latest/swanctl/swanctlDir.html), [strongSwan: cargar credenciales](https://docs.strongswan.org/docs/latest/swanctl/swanctlLoadCreds.html).

Confirmación posterior: la consulta específica SAN devuelve IP Address:66.97.32.127, DNS:66.97.32.127. Ambos tipos confirmados. Aún no se recibió salida de install ni de swanctl --load-creds; mantener carga de credenciales como pendiente. Próxima acción vigente: copiar CA pública, certificado final y clave de servidor a los tres destinos preparados y ejecutar --load-creds, sin volver a generar certificados.

### 2026-12-16: credenciales cargadas; enlace eap-radius preparado

Salida recibida de swanctl --load-creds: loaded certificate desde x509/ef-vpn-server.pem y x509ca/ef-vpn-ca.pem, y loaded RSA key desde private/ef-vpn-server.key. Los tres archivos fueron leídos y cargados correctamente. Los avisos de plugins CLI se repiten; el mensaje no files found matching /etc/swanctl/conf.d/*.conf es esperado mientras no se cree una conexión. No es un fallo de credenciales ni demuestra aún túnel configurado.

Parámetros previstos de eap-radius:

| Parámetro | Valor |
| --- | --- |
| Archivo | /etc/strongswan.d/ef-radius.conf, root y modo 600 |
| Sección | charon.plugins.eap-radius.servers.ef-nps |
| address / port | 192.168.200.5 / UDP 1812 |
| source | 192.168.200.6 (opción disponible desde strongSwan 6.0.1) |
| nas_identifier | EF-VPN-Linux |
| sockets | 5 |
| secret | El mismo de EF-VPN-Linux en NPS; ingresado en terminal, nunca en chat/repositorio |

El archivo se incluye mediante la configuración modular predeterminada de strongSwan. No guarda contraseña AD ni la contraseña CA. El nombre NAS-Identifier es una identificación de logs; la condición Client Friendly Name en NPS usa el cliente configurado en NPS, identificado por IP de origen y secreto.

Helper revisable en el repositorio: [scripts/configure_ef_radius.py](../scripts/configure_ef_radius.py). Requiere sudo y terminal interactiva; solicita el secreto dos veces con getpass, rechaza vacío/saltos de línea/NUL, escapa comillas y barras con serialización JSON para el valor de configuración, crea archivo sin sobrescribir y con umask 077. No imprime el secreto. Se comprobó sintaxis y renderizado con valores de prueba; no se ejecutó contra el Linux remoto ni se recibió secreto real.

Si se transfiere el helper a Linux, ejecutarlo con sudo python3 configure_ef_radius.py. Alternativamente ejecutar el bloque Python equivalente entregado al usuario por terminal. Si el archivo ya existe o hay un error, detenerse y compartir el mensaje sin mostrar contenido del archivo. No usar cat sobre ef-radius.conf en salidas compartidas.

Después de crear el archivo, recargar ajustes y revisar logs:

```bash
sudo swanctl --reload-settings
sudo journalctl -u strongswan -n 30 --no-pager
```

La recarga de ajustes es soportada por eap-radius. Esperar éxito de reload-settings y revisar mensajes de parseo/carga del backend. La configuración escrita y la recarga aún no están confirmadas por salida del usuario. No equivale a prueba de conectividad UDP ni de autenticación; falta conexión IKEv2/EAP real. El próximo archivo de túnel se creará en /etc/swanctl/conf.d/experiencia-futbol.conf.

| Fecha | Paso | Resultado |
| --- | --- | --- |
| 2026-12-16 | Credenciales swanctl | CA, certificado gateway y clave RSA cargados correctamente |
| Pendiente | Enlace eap-radius con NPS | Helper y parámetros preparados; ejecución/recarga y prueba real pendientes |

Referencias: [strongSwan: plugin eap-radius](https://docs.strongswan.org/docs/latest/plugins/eap-radius.html), [strongSwan: configuración modular](https://docs.strongswan.org/docs/latest/config/strongswanDir.html), [strongSwan: recarga de ajustes](https://docs.strongswan.org/docs/latest/config/strongswanConf.html).

Confirmación posterior del usuario: el bloque Python pidió y confirmó el secreto localmente y terminó con «Configuración RADIUS guardada con permisos 600». Archivo creado según ejecución informada; no se recibió ni debe solicitarse su contenido. No repetir el bloque ni generar otro secreto. Todavía no hay salida de --reload-settings ni journalctl; próxima acción vigente es ejecutar esas dos consultas preparadas y revisar aceptación de ajustes/errores de parseo. El archivo creado no demuestra aún que el daemon lo haya aplicado ni que NPS autentique.

### 2026-12-16: backend RADIUS cargado y conexión IKEv2 preparada

Salidas recibidas: --reload-settings vuelve al prompt sin mensaje de error nuevo de configuración (persisten avisos CLI ya documentados). journalctl muestra a las 10:37:53 «loaded 1 RADIUS server configuration» y «loaded 0 entries for attr plugin configuration». La configuración RADIUS fue aplicada al daemon. Esto no es una solicitud UDP ni autenticación contra NPS.

Plantilla sin secretos en el repositorio: [server/experiencia-futbol/swanctl.conf](../server/experiencia-futbol/swanctl.conf). Instalar su contenido en /etc/swanctl/conf.d/experiencia-futbol.conf; el archivo principal predeterminado incluye conf.d/*.conf, como confirma la consulta anterior que aún no encontraba archivos.

| Parámetro | Valor previsto |
| --- | --- |
| Conexión | experiencia-futbol, IKEv2 |
| IP e identidad del gateway | 66.97.32.127 |
| Autenticación servidor | pubkey, ef-vpn-server.pem y clave RSA ya cargada |
| Autenticación usuarios | eap-radius, identidad EAP solicitada al cliente |
| IKE | aes256-sha256-prfsha256-modp2048 |
| ESP | aes256-sha256, sin PFS adicional configurado |
| Encapsulación | encap=yes, tráfico ESP por UDP 4500 |
| Selector LAN | 192.168.200.0/24 |
| Pool VPN / DNS | 10.77.200.0/24 / 192.168.200.5 |
| Fragmentación / MOBIKE | Habilitados |

El pool no se superpone con las rutas específicas recibidas del servidor. Falta comprobar que no se superponga con la red local/otras VPN del equipo piloto. El perfil Windows requerirá explícitamente AES256/SHA256/DH14 y ESP AES256/SHA256, con PFS None; el asistente del repositorio aún no aplica ese ajuste y deberá contemplarlo antes de habilitar/distribuir el cliente de esta empresa. No cambiar la configuración de Oilmetal al resolverlo.

En Linux, crear el directorio de snippets si falta:

```bash
sudo install -d -m 755 /etc/swanctl/conf.d
```

Copiar el contenido de la plantilla mediante el bloque tee entregado al usuario. No introducir contraseñas de AD ni secreto RADIUS en ese archivo. Si ya existe una configuración distinta, revisarla antes de sobrescribirla. Luego:

```bash
sudo swanctl --load-all
sudo swanctl --list-conns
```

Esperado: pool ef-vpn-pool y conexión experiencia-futbol cargados; list-conns muestra local pubkey y remote EAP_RADIUS, hijo lan con selector 192.168.200.0/24 y remoto dinámico. Si falla parseo/propuestas/certificado, registrar salida antes de continuar. Estas instrucciones aún no están confirmadas como ejecutadas. start_action=none deja al servidor esperando al cliente; 0 IKE_SAs antes de una conexión es normal.

Pendiente para que el túnel transporte datos: forwarding IPv4, reglas UFW que permitan únicamente tráfico IPsec autenticado hacia LAN, retorno desde Windows al pool (o alternativa de SNAT documentada), instalación de confianza de CA en el equipo piloto y ajuste del perfil Windows. No probar como si ya existiera acceso VPN completo solo por cargar la conexión.

| Fecha | Paso | Resultado |
| --- | --- | --- |
| 2026-12-16 | Backend eap-radius | Daemon confirma 1 configuración RADIUS cargada |
| Pendiente | Conexión experiencia-futbol / pool ef-vpn-pool | Plantilla y comandos preparados; carga pendiente de salida |

Referencias: [strongSwan: swanctl.conf 6.0](https://docs.strongswan.org/docs/6.0/swanctl/swanctlConf.html), [strongSwan: autenticación eap-radius de la conexión](https://docs.strongswan.org/docs/latest/plugins/eap-radius.html).

### 2026-12-16: conexión y pool cargados; retorno Windows preparado

Salidas recibidas: --load-all carga los dos certificados, clave RSA, pool ef-vpn-pool y conexión experiencia-futbol; informa successfully loaded 1 pools y 1 connections. list-conns confirma IKEv2, local 66.97.32.127:500, servidor pubkey con certificado CN=66.97.32.127, remoto EAP_RADIUS/eap_id=%any e hijo lan TUNNEL con local 192.168.200.0/24 y remoto dynamic. DPD se muestra como none en la salida del hijo, equivalente a limpiar el estado sin reiniciar/trap. Todavía no hubo conexión real de usuario.

El mensaje no authorities found se refiere a secciones authorities no configuradas; la CA sí se cargó explícitamente desde x509ca, según la propia salida. Mantener avisos CLI ya documentados separados de un fallo de carga efectivo.

Se elige enrutamiento con retorno explícito para el Windows objetivo, conservando la IP asignada al usuario VPN. En Windows, PowerShell elevado, una línea por vez:

```powershell
New-NetRoute -DestinationPrefix '10.77.200.0/24' -InterfaceAlias 'Ethernet 3' -NextHop '192.168.200.6' -ErrorAction Stop
Get-NetRoute -DestinationPrefix '10.77.200.0/24' | Format-Table InterfaceAlias,DestinationPrefix,NextHop,RouteMetric
```

Se utiliza el almacenamiento predeterminado de New-NetRoute para persistencia y activación; registrar salida y verificar PersistentStore si hace falta. Si ya existe la ruta, inspeccionarla antes de crear otra. Esperado: Ethernet 3, prefijo 10.77.200.0/24 y siguiente salto 192.168.200.6. Esta ruta no cambia el gateway público ni los segmentos existentes. Solo resuelve el retorno de este Windows; otros equipos LAN necesitarán ruta equivalente o una ruta en su gateway antes de ofrecer acceso a ellos.

En Linux, consulta inicial de forwarding:

```bash
sysctl net.ipv4.ip_forward
```

La configuración persistente y reglas UFW de forwarding se prepararán junto con filtros de política IPsec antes de habilitar tránsito. No agregar SNAT genérico ni permitir reenvío sin restricción. La ruta Windows y forwarding aún no están confirmados como ejecutados. Falta identificar versión Windows del equipo piloto y su ubicación de red antes de crear perfil e importar CA.

| Fecha | Paso | Resultado |
| --- | --- | --- |
| 2026-12-16 | Conexión IKEv2 y pool | Cargados; auth pubkey/EAP_RADIUS y selector LAN verificados por list-conns |
| Pendiente | Ruta retorno Windows | Instrucciones preparadas para pool 10.77.200.0/24 vía 192.168.200.6 |
| Pendiente | Forwarding Linux y equipo piloto | Consulta de ip_forward y datos de cliente pendientes |

### 2026-12-16: retorno confirmado y reenvío mediante updown preparado

Salidas recibidas: Windows Get-NetRoute muestra Ethernet 3, 10.77.200.0/24, NextHop=192.168.200.6, métrica 256. Linux sysctl confirma net.ipv4.ip_forward=0. Retorno del Windows objetivo listo; tránsito Linux aún deshabilitado.

Se elige el hook estándar updown, ya presente en la lista de plugins del daemon, para gestionar permisos de tránsito por cada CHILD_SA autenticada. En Debian/Ubuntu el script estándar está en /usr/lib/ipsec/_updown. Se revisó el código upstream 6.0.4: sus reglas FORWARD incluyen selectores, dirección IPsec in/out, protocolo ESP y reqid de la política negociada. No se necesitan permisos de tránsito genéricos ni cambios globales a ACCEPT en UFW. Se conserva la ruta de retorno real del usuario sin SNAT.

Plantilla del repositorio actualizada con children.lan.updown = /usr/lib/ipsec/_updown iptables. Para actualizar Linux, ejecutar una línea por vez; si un paso falla, detenerse y compartir error:

```bash
sudo ls -l /usr/lib/ipsec/_updown
sudo cp -an /etc/swanctl/conf.d/experiencia-futbol.conf /etc/swanctl/conf.d/experiencia-futbol.conf.pre-forwarding
sudo sed -i '/start_action = none/i\                updown = /usr/lib/ipsec/_updown iptables' /etc/swanctl/conf.d/experiencia-futbol.conf
sudo swanctl --load-conns
echo 'net.ipv4.ip_forward=1' | sudo tee /etc/sysctl.d/99-ef-vpn-forwarding.conf
sudo cp -an /etc/ufw/sysctl.conf /etc/ufw/sysctl.conf.pre-ef-vpn
sudo sed -i -E 's@^[[:space:]]*#?[[:space:]]*net[/.]ipv4[/.]ip_forward[[:space:]]*=.*@net/ipv4/ip_forward=1@' /etc/ufw/sysctl.conf
sudo sysctl -p /etc/sysctl.d/99-ef-vpn-forwarding.conf
```

El script debe existir y ser ejecutable. Ejecutar la inserción sed de updown solo una vez; antes de repetir, revisar si la línea ya existe. Los backups usan nombres que no coinciden con *.conf en conf.d y cp -an conserva el primer backup si existe. No se cambian reglas INPUT ni puertos SSH. sysctl.d persiste el forwarding y la normalización de la clave en /etc/ufw/sysctl.conf evita que un valor existente de UFW lo vuelva a poner en cero; si no hay una clave de ip_forward allí, el archivo sysctl.d sigue siendo la configuración persistente.

Esperado: --load-conns carga 1 conexión y sysctl -p informa net.ipv4.ip_forward=1. Antes de un túnel real no hay reglas dinámicas creadas por updown; UFW puede seguir mostrando política de tránsito bloqueada por defecto. Al probar, revisar las reglas con sudo iptables -S FORWARD y las coincidencias de política IPsec, además de contadores de tráfico. Revalidar reconexión y reinicio antes de dar por persistente toda la solución; si se recarga el firewall mientras hay clientes activos, comprobar reglas dinámicas y reconectar los túneles si fuera necesario.

Las instrucciones de hook/forwarding aún no están confirmadas como ejecutadas. Datos del equipo piloto (Windows 10/11, conexión externa y red local para descartar superposición) siguen sin respuesta. Pendiente importar CA pública y aplicar propuestas IPsec al perfil Windows. Si más adelante hay fallos de datos con SA establecida y reglas correctas, revisar también filtros de origen/destino del proveedor para el pool, según las consideraciones cloud de strongSwan.

| Fecha | Paso | Resultado |
| --- | --- | --- |
| 2026-12-16 | Retorno Windows al pool | Verificado: 10.77.200.0/24 vía Linux .6 por Ethernet 3 |
| 2026-12-16 | Forwarding inicial Linux | Confirmado desactivado (0) |
| Pendiente | Hook updown y forwarding persistente | Plantilla actualizada; comandos preparados y resultados pendientes |

Referencias: [strongSwan: updown](https://docs.strongswan.org/docs/latest/plugins/updown.html), [strongSwan: reenvío y retorno LAN](https://docs.strongswan.org/docs/latest/howtos/forwarding.html), [script upstream 6.0.4](https://github.com/strongswan/strongswan/blob/6.0.4/src/_updown/_updown.in), [Ubuntu: sysctl del firewall](https://ubuntu.com/server/docs/how-to/security/firewalls/).

### 2026-12-16: forwarding aplicado y clientes móviles

El usuario confirmó ejecución del hook `/usr/lib/ipsec/_updown iptables`, recarga de una conexión e `ip_forward=1`. También creó `/etc/sysctl.d/99-ef-vpn-forwarding.conf` y ajustó `/etc/ufw/sysctl.conf`. Los avisos de `cp -an` sobre portabilidad no indican fallo del reenvío. Pendiente comprobar persistencia tras reinicio y permisos dinámicos durante una conexión real.

Cliente piloto: Windows 11 desde el domicilio. El usuario requiere el instalador SimplitVPN usado en Oilmetal. Móviles: iPhone confirmado; se incorpora además Android. No se ha demostrado todavía una conexión exitosa desde ninguno de los tres.

Se recibió la CA pública y se verificó con OpenSSL su huella SHA-256: `1A:16:ED:49:9E:CF:EB:2A:E2:0F:46:91:D0:B0:75:AE:99:DD:9F:31:AD:6D:89:A8:D1:2E:E3:23:91:EB:A8:14`. El repositorio contiene únicamente el certificado público en `clients/certificates/experiencia-futbol-ca.pem`.

#### Android: importación de perfil strongSwan

Se preparó `clients/android/experiencia-futbol.sswan` para la aplicación [strongSwan VPN Client de Google Play](https://play.google.com/store/apps/details?id=org.strongswan.android). Su formato sigue la [documentación oficial de importación](https://docs.strongswan.org/docs/latest/os/androidVpnClientProfiles.html).

1. Instalar strongSwan VPN Client en Android.
2. Transferir el archivo `experiencia-futbol.sswan` al móvil.
3. Abrir strongSwan y usar la opción para importar un perfil VPN; seleccionar ese archivo desde el explorador de archivos.
4. Ingresar el usuario de AD, por ejemplo `vpn.prueba@ad.experienciafutbol.com`, y su contraseña. El archivo no incluye credenciales. El usuario debe pertenecer a `VPN-Usuarios`.
5. Guardar, conectar y aceptar el permiso de VPN que solicita Android. Para la prueba inicial, usar datos móviles o una red externa sin superposición con `192.168.200.0/24`.
6. Comprobar primero el establecimiento del túnel con `sudo swanctl --list-sas` en Linux; después verificar un servicio autorizado en `192.168.200.5`.

El perfil configura IKEv2 EAP, servidor e identidad `66.97.32.127`, CA integrada en el almacén de la aplicación, propuestas IKE `aes256-sha256-prfsha256-modp2048` y ESP `aes256-sha256`, y túnel dividido para `192.168.200.0/24`. La CA se importa en strongSwan, sin necesidad de instalarla como raíz del sistema Android. La aplicación pide el usuario al importar y permite ingresar la contraseña; no debe agregarse una contraseña al archivo distribuido.

Verificaciones locales: JSON válido, certificado integrado idéntico al DER de la CA recibida y huella SHA-256 coincidente. Pendiente prueba real en Android con NPS y revisión de tráfico. No cambiar el servidor ni habilitar otro protocolo VPN únicamente para incorporar Android.

### 2026-12-16: instalador Windows 1.0.7 mediante GitHub Actions

A pedido del usuario se retoma la misma distribución que Oilmetal: el workflow `.github/workflows/release.yml`, **Build Windows VPN assistant**, compila en `windows-latest`. Los móviles quedan para después. La versión del asistente pasa a 1.0.7 y Experiencia Fútbol queda habilitada para generar su paquete piloto.

El EXE de Experiencia Fútbol integra configuración y CA pública; no se requiere copiar el PEM ni instalar .NET en el equipo del usuario. Al abrirlo comprueba la huella SHA-256, los atributos de CA y la vigencia del certificado. **Configurar VPN** instala la CA en las raíces de confianza del equipo si falta y crea o actualiza el perfil `Experiencia Fútbol VPN`, con servidor `66.97.32.127`, EAP, túnel dividido, ruta `192.168.200.0/24`, sufijo `ad.experienciafutbol.com` y AES-256/SHA-256/DH14 sin PFS. La autenticación se realiza después con **Conectar** y las credenciales de AD. El paquete no contiene contraseñas ni claves privadas.

Oilmetal conserva su configuración anterior y no incluye la CA ni la política IPsec de Experiencia Fútbol. La tarea valida el catálogo, certificados y sintaxis de PowerShell antes de generar EXE/ZIP y sus huellas SHA-256. Los tags `vX.Y.Z` publican los archivos mediante el flujo existente de GitHub Releases. Compilar o publicar el asistente no modifica los servidores VPN, AD ni NPS.

Prueba pendiente en el Windows 11 del domicilio:

1. Descargar `SimplitVPN-experiencia-futbol-v1.0.7.exe` de la versión correspondiente de GitHub.
2. Ejecutarlo en el equipo cliente y aceptar la elevación de Windows. El perfil se crea para la cuenta que ejecuta el asistente; si se usa otra cuenta administradora para elevar, revisar esta situación antes de la prueba.
3. Pulsar **Configurar VPN** y confirmar que aparece **VPN configurada**.
4. Pulsar **Conectar** e ingresar `vpn.prueba@ad.experienciafutbol.com` y su contraseña de AD. No compartir la contraseña en la conversación.
5. Compartir el resultado o texto completo del error. Una configuración exitosa todavía no confirma autenticación o tránsito por la VPN.
6. Conectado el cliente, verificar las SA en Linux y probar un servicio permitido en `192.168.200.5`; luego confirmar reconexión y persistencia.

La compilación local preliminar para Windows x64 y los controles de configuración/certificados pasaron. Se prioriza la compilación de GitHub Actions en Windows como origen del paquete de descarga. El certificado del servidor vence el 2027-12-16; su renovación sigue pendiente de planificación. El ejecutable conserva el esquema de firma de las versiones anteriores (sin firma de editor).

Resultado confirmado: [GitHub Actions, ejecución de v1.0.7](https://github.com/simplit-erp/simplit-vpn/actions/runs/49821791850), estado **success**. La compilación se realizó en Windows mediante la tarea existente. [Versión publicada](https://github.com/simplit-erp/simplit-vpn/releases/tag/v1.0.7), con EXE, ZIP y SHA-256 por empresa. [Descarga directa del instalador de Experiencia Fútbol](https://github.com/simplit-erp/simplit-vpn/releases/download/v1.0.7/SimplitVPN-experiencia-futbol-v1.0.7.exe). Tamaño del EXE publicado: 116.140.180 bytes. Código compilado: `5879cb5105074327dc02611dc9099546a87b69a0`. La validación del catálogo/certificados y la sintaxis PowerShell pasaron en GitHub. Falta ejecutar el asistente y autenticar desde el equipo del usuario.
