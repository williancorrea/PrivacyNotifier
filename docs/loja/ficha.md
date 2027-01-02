# Ficha da Microsoft Store — CamMic Indicator

Textos para colar no Partner Center, um conjunto por idioma do pacote: português, inglês e espanhol neste arquivo e os outros 24 em arquivos próprios ([Outros idiomas](#outros-idiomas)). O nome "CamMic Indicator" está reservado no Partner Center; se mudar, atualize também esta pasta, o `AppConstants`, o `<Product>` do `Directory.Build.props` e os `installer/msix/Strings/*/Resources.resw`.

O início automático é informado na descrição porque vem ligado por padrão. Os textos não citam marcas de outros apps.

## Campos comuns

| Campo | Valor sugerido |
|---|---|
| Categoria | Utilitários e ferramentas (alternativa: Segurança) |
| Preço | Gratuito (decisão sua) |
| URL da política de privacidade | `https://github.com/williancorrea/CamMic_Indicator/blob/main/docs/loja/politica-de-privacidade.md` (só funciona depois do push) |
| Contato de suporte | `https://github.com/williancorrea/CamMic_Indicator/issues` |
| Arquitetura | x64 |
| Sistema mínimo | Windows 10 versão 1903 |

## Português (Brasil)

**Descrição curta**

> Veja na hora qual app está usando a câmera ou o microfone.

**Descrição**

> O CamMic Indicator mostra quando a câmera ou o microfone está em uso e, principalmente, qual app está usando.
>
> Enquanto houver uso, um ícone flutuante fica visível sobre as outras janelas, sem atrapalhar o que você está fazendo. Passe o mouse sobre ele para ver os apps e desde quando cada um está usando o dispositivo. Se quiser, receba também uma notificação quando o uso começar ou terminar.
>
> PRIVACIDADE
> O app não usa a rede, não tem telemetria nem anúncios e nunca abre a câmera, o microfone ou a tela. Ele apenas consulta o Windows para saber quem está usando os dispositivos. O histórico é opcional, vem desligado e fica só no seu computador.
>
> INÍCIO COM O WINDOWS
> Depois de aberto pela primeira vez, o app inicia junto com o Windows, na bandeja, para poder avisar desde o começo. Você pode desligar isso no menu da bandeja, nas Configurações do app ou nas configurações de inicialização do Windows.
>
> LIMITAÇÕES CONHECIDAS
> • Um microfone silenciado dentro de um app pode continuar aparecendo como em uso.
> • O uso de câmeras virtuais pode não ser detectado.
> • Em sites, o app mostrado é o navegador, e não o site.

**Recursos do produto**

- Ícone flutuante enquanto a câmera ou o microfone estiver em uso
- Mostra quais apps estão usando e desde quando
- Notificações quando um uso começa ou termina
- Lista de apps que não geram notificações
- Tamanho, opacidade e posição do ícone ajustáveis
- Opção de ocultar o ícone de gravações e compartilhamentos de tela (Windows 10 versão 2004 ou mais novo)
- Histórico local opcional, com prazo de 7, 30 ou 90 dias
- Opção de forçar o encerramento do app que está usando o dispositivo, com confirmação
- Não precisa de administrador
- Em 27 idiomas

**Termos de pesquisa:** câmera · microfone · privacidade · webcam · indicador · câmera em uso · microfone em uso

**Novidades desta versão:** Primeira versão.

## English (United States)

**Short description**

> See at a glance which app is using your camera or microphone.

**Description**

> CamMic Indicator shows when your camera or microphone is in use and, above all, which app is using it.
>
> While a device is in use, a floating icon stays visible on top of other windows without getting in your way. Hover over it to see the apps and since when each one has been using the device. You can also get a notification when a use starts or ends.
>
> PRIVACY
> The app does not use the network, has no telemetry or ads, and never opens the camera, the microphone or the screen. It only asks Windows what is using the devices. The history is optional, off by default, and stays on your computer.
>
> START WITH WINDOWS
> After you open it for the first time, the app starts with Windows, in the notification area, so it can alert you from the beginning. You can turn this off in the tray menu, in the app's Settings or in the Windows startup settings.
>
> KNOWN LIMITATIONS
> • A microphone muted inside an app may still show as in use.
> • The use of virtual cameras may not be detected.
> • For websites, the app shown is the browser, not the site.

**Product features**

- Floating icon while the camera or the microphone is in use
- Shows which apps are using them and since when
- Notifications when a use starts or ends
- List of apps that do not raise notifications
- Adjustable icon size, opacity and position
- Option to hide the icon from screen recordings and screen sharing (Windows 10 version 2004 or later)
- Optional local history, kept for 7, 30 or 90 days
- Option to force the app using the device to close, with confirmation
- No administrator rights needed
- Available in 27 languages

**Search terms:** camera · microphone · privacy · webcam · indicator · camera in use · microphone in use

**What's new in this version:** First version.

## Español (España)

**Descripción breve**

> Mira al instante qué app está usando la cámara o el micrófono.

**Descripción**

> CamMic Indicator muestra cuándo la cámara o el micrófono está en uso y, sobre todo, qué app lo está usando.
>
> Mientras haya un uso, un icono flotante permanece visible sobre las demás ventanas, sin interrumpir lo que estás haciendo. Pasa el ratón sobre él para ver las apps y desde cuándo usa cada una el dispositivo. Si quieres, recibe también una notificación cuando un uso empiece o termine.
>
> PRIVACIDAD
> La app no usa la red, no tiene telemetría ni anuncios y nunca abre la cámara, el micrófono ni la pantalla. Solo consulta a Windows para saber quién está usando los dispositivos. El historial es opcional, está desactivado de forma predeterminada y se queda en tu equipo.
>
> INICIO CON WINDOWS
> Después de abrirla por primera vez, la app se inicia con Windows, en el área de notificación, para poder avisarte desde el principio. Puedes desactivarlo en el menú de la bandeja, en la Configuración de la app o en la configuración de inicio de Windows.
>
> LIMITACIONES CONOCIDAS
> • Un micrófono silenciado dentro de una app puede seguir apareciendo como en uso.
> • El uso de cámaras virtuales puede no detectarse.
> • En los sitios web, la app que se muestra es el navegador, no el sitio.

**Características del producto**

- Icono flotante mientras la cámara o el micrófono está en uso
- Muestra qué apps los están usando y desde cuándo
- Notificaciones cuando un uso empieza o termina
- Lista de apps que no generan notificaciones
- Tamaño, opacidad y posición del icono ajustables
- Opción de ocultar el icono de las grabaciones y del uso compartido de pantalla (Windows 10 versión 2004 o posterior)
- Historial local opcional, con un plazo de 7, 30 o 90 días
- Opción de forzar el cierre de la app que está usando el dispositivo, con confirmación
- No necesita permisos de administrador
- Disponible en 27 idiomas

**Términos de búsqueda:** cámara · micrófono · privacidad · webcam · indicador · cámara en uso · micrófono en uso

**Novedades de esta versión:** Primera versión.

## Outros idiomas

Traduções feitas por IA; convém a revisão por falantes nativos antes do envio. A política de privacidade está só em português, inglês e espanhol: nos outros idiomas, use a mesma URL.

[Alemão](fichas/de-DE.md) · [Árabe](fichas/ar-SA.md) · [Chinês simplificado](fichas/zh-Hans.md) · [Chinês tradicional](fichas/zh-Hant.md) · [Coreano](fichas/ko-KR.md) · [Dinamarquês](fichas/da-DK.md) · [Finlandês](fichas/fi-FI.md) · [Francês](fichas/fr-FR.md) · [Hebraico](fichas/he-IL.md) · [Holandês](fichas/nl-NL.md) · [Húngaro](fichas/hu-HU.md) · [Indonésio](fichas/id-ID.md) · [Italiano](fichas/it-IT.md) · [Japonês](fichas/ja-JP.md) · [Norueguês (bokmål)](fichas/nb-NO.md) · [Polonês](fichas/pl-PL.md) · [Português (Portugal)](fichas/pt-PT.md) · [Romeno](fichas/ro-RO.md) · [Russo](fichas/ru-RU.md) · [Sueco](fichas/sv-SE.md) · [Tcheco](fichas/cs-CZ.md) · [Turco](fichas/tr-TR.md) · [Ucraniano](fichas/uk-UA.md) · [Vietnamita](fichas/vi-VN.md)

## Capturas de tela

A Store exige ao menos uma captura e recomenda quatro ou mais. Faça-as com o app no idioma da ficha (nos idiomas sem capturas próprias, use as do inglês), sem mostrar dados pessoais, nomes de contas nem marcas de outros apps em destaque:

1. Ícone flutuante sobre a área de trabalho, com a câmera e o microfone em uso.
2. Painel "Em uso agora", com os apps e os horários.
3. Notificação de início de uso.
4. Configurações, aba "Ícone flutuante".
5. Histórico, com alguns registros.

Prontas em 27/12/2026: [português](capturas/pt-BR/) para a ficha em português do Brasil e [inglês](capturas/en-US/) para as demais. As imagens em inglês mostram o Microsoft Edge, porque os nomes da Câmera e do Gravador de Som acompanham o idioma do Windows.

A opção "Ocultar o ícone de gravações e compartilhamentos de tela" precisa estar desligada, senão o ícone não sai na captura.
