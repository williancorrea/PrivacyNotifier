# Envio e certificação na Microsoft Store

Regras conferidas em 22/12/2026: [requisitos do pacote](https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/msix/app-package-requirements), [envio](https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/msix/create-app-submission), [políticas](https://learn.microsoft.com/en-us/windows/apps/publish/store-policies) e [capacidades restritas](https://learn.microsoft.com/en-us/windows/apps/package-and-deploy/app-capability-declarations).

## Passo a passo

- [x] Fazer o push, para a política de privacidade ficar acessível, e abrir a URL dela sem estar conectado ao GitHub (27/12/2026).
- [x] Conferir se a página de *issues* do repositório está ativa (é o contato da política e do suporte) (27/12/2026).
- [x] Reservar o nome no Partner Center e copiar os três valores de *Identidade do produto* (26/12/2026). A reserva vale três meses: **enviar até 26/03/2027**. ID da Store: `9NPGXMZ73XXM`; PFN: `WillianCorra.CamMicIndicator_h1wbkb9ktfvjp`.
- [x] Gerar o pacote com esses valores (não assinar: a Store assina). Gerado em 27/12/2026, versão 1.0.0.0; gerar de novo se o código mudar depois dos testes:

  ```powershell
  ./installer/build-msix.ps1 -IdentityName 'WillianCorra.CamMicIndicator' -Publisher 'CN=35062B45-BB15-4F09-B3B5-1E67D0E6425D' -PublisherDisplayName 'Willian Corrêa'
  ```

  O *workflow* de *release* já usa esses valores; as variáveis `MSIX_IDENTITY_NAME`, `MSIX_PUBLISHER` e `MSIX_PUBLISHER_DISPLAY_NAME` do repositório, se existirem, têm prioridade.
- [x] Concluir a rodada final de testes manuais (encerrada pelo usuário em 27/12/2026).
- [ ] Rodar o Windows App Certification Kit (vem no Windows SDK) no pacote.
- [x] Fazer as capturas de tela e preencher a ficha com o [`ficha.md`](ficha.md), nos 27 idiomas (27/12/2026). "Novidades desta versão" ficou em branco, como a Store pede no primeiro envio.
- [x] Responder ao questionário de classificação etária (27/12/2026): livre no Brasil, 3+ na Europa e na Microsoft Store.
- [x] Colar a justificativa em *Opções de envio* e as notas em *Informações Adicionais de Teste* (27/12/2026).
- [x] Enviar. Enviado para certificação em 27/12/2026 (versão 1.0.0.0), com publicação automática se for aprovado.

A primeira parte da versão não pode ser 0 e a última precisa ser 0. Cada envio novo precisa de uma versão maior (`<Version>` no `Directory.Build.props`).

## Justificativa do `runFullTrust`

> CamMic Indicator is a packaged Win32 desktop app (WPF on .NET). It needs runFullTrust because it runs as a full-trust desktop process and uses desktop APIs that are not available in an AppContainer:
>
> 1. Media Foundation sensor activity reports (IMFSensorActivityMonitor) and WASAPI audio session enumeration, to know which process is using the camera or the microphone. The app never opens either device.
> 2. Basic information about those processes (executable path, name, icon and start time), to show the user which app it is.
> 3. A small always-on-top window that does not take the focus, and a notification area icon.
> 4. Closing the app that is using the device, only when the user chooses "Force close..." and confirms.
>
> The app runs as the current user, never asks for elevation, installs no driver or service, and does not use the network.

O campo do Partner Center aceita só 500 caracteres. Versão resumida, usada no envio:

> Packaged Win32 desktop app (WPF, .NET) that runs as a full-trust process and uses APIs not available in an AppContainer: (1) Media Foundation sensor activity reports and WASAPI session enumeration, to know which process uses the camera or microphone (it never opens them); (2) path, name, icon and start time of those processes; (3) always-on-top icon and tray icon; (4) closing that app, only if the user confirms. Runs as the current user: no elevation, driver, service or network use.

## Notas para a certificação

> No account, sign-in, server or special hardware configuration is required. A camera or a microphone is needed to see the main feature.
>
> How to test:
> 1. Open CamMic Indicator from the Start menu. It has no main window: it opens in the notification area (it may be in the hidden icons area).
> 2. Open the Windows Camera app. A floating icon appears near the edge of the screen and a notification shows the name of the app.
> 3. Hover over the floating icon to see the list of apps in use. Right-click it for the menu.
> 4. Close the Camera app. The floating icon disappears after about one second.
> 5. Right-click the notification area icon and choose "Settings" to see all the options, or "Exit" to close the app.
>
> Start with Windows: the package declares a startup task that is on by default, because the app can only alert the user if it is already running. This is disclosed in the Store description. It can be turned off in the notification area menu, in the app settings and in Windows Settings > Apps > Startup. If the user turns it off in Windows, the app does not turn it on again.
>
> "Force close...": in the list of apps in use, the X button of an app (or its right-click menu) offers to close it. It always asks for confirmation (the default answer is No), works without administrator rights only on processes of the current user, and refuses critical Windows processes.
>
> Privacy: the app has no network access and no telemetry. An optional usage history (off by default) is stored only on the device.

## Classificação etária

Respostas esperadas pelo que o app faz hoje; confira cada pergunta, porque a declaração é sua:

- Categoria: utilitário, e não jogo.
- Sem violência, sexo, linguagem imprópria, drogas ou apostas.
- Sem conteúdo criado por usuários nem comunicação entre eles.
- Não compartilha localização nem dados pessoais com terceiros.
- Sem compras digitais.
- Sem navegação na internet.
