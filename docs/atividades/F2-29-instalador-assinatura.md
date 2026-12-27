# ATV-29 — Instalador (MSIX) e assinatura de código

| Campo | Valor |
|---|---|
| Fase | 2 — Polimento |
| Prioridade | Alta (para distribuição) |
| Estimativa | 1,5–2 dias |
| Requisitos | RF10, RNF02, RNF03 |
| Seções da análise | 6.1 (publicação, instalador), 8.2.2, 8.2.5, 8.2.6, 9, 10 (antivírus/SmartScreen), 11.1 (T20) |
| Depende de | ATV-16, ATV-18 |

## Objetivo
Distribuir o app num pacote MSIX por usuário, sem administrador, com "Iniciar junto com o Windows" ligado por padrão, desinstalação limpa e pacote assinado. A Microsoft Store assina o pacote dela; para testes locais, usa-se um certificado de desenvolvimento.

> **Mudança de escopo (16/12/2026):** o caminho da Store escolhido foi o **MSIX**, e o MSIX substituiu o Inno Setup (decisão do usuário). Antes, o MSIX estava em "Fora" e o escopo previa um script Inno Setup. Os itens próprios do Inno saíram: a caixa no instalador, os argumentos `--enable-startup`/`--disable-startup`/`--uninstall-cleanup` e a pergunta sobre manter as configurações.

## Escopo
**Dentro**
- Manifesto do pacote (`installer/msix/AppxManifest.xml`):
  - `runFullTrust`. Nenhuma capacidade de câmera, microfone ou rede: o app nunca abre os dispositivos e não usa a rede (RNF03).
  - `desktop:StartupTask` (`TaskId` = `AppConstants.StartupTaskId`) com `Enabled="true"`: "Iniciar junto com o Windows" fica ligado por padrão.
  - Logos com variantes de escala e de `targetsize`, indexadas no `resources.pri` (`installer/msix/make_msix_assets.py`).
- App:
  - `PackagedStartupService` (`StartupTask`), atrás do `IStartupService`, quando o app tem identidade de pacote. Fora do pacote continua o `StartupService` da chave `Run`.
  - Início pelo logon detectado pela ativação (`ActivationKind.StartupTask`), porque a tarefa não passa argumentos.
  - Ícones dos toasts na pasta local do pacote, com URI `ms-appdata:///local/`. A pasta `%LOCALAPPDATA%` é redirecionada no pacote, e a plataforma de notificações não vê a cópia.
  - `RegisterApplicationRestart("--autostart")`: depois de uma atualização com o app aberto, o Windows o abre de novo, em silêncio.
- Empacotamento: `installer/build-msix.ps1`, que faz o *publish* self-contained em pasta (perfil `win-x64-msix`), o `makepri`, o `makeappx` e, se houver certificado, o `signtool` com *timestamp*. As ferramentas vêm do pacote NuGet `Microsoft.Windows.SDK.BuildTools` (`installer/msix/tools/MsixTools.csproj`).
- Certificado de desenvolvimento autoassinado: `installer/New-DevCertificate.ps1`.
- Pipeline de *release*: `.github/workflows/release.yml` (execução manual na `main` → testes → MSIX, zip portátil (`installer/build-portable.ps1`, desde 27/12/2026) e `SHA256SUMS.txt` → tag e *release* publicado; assina o MSIX se houver o *secret* `MSIX_PFX_BASE64`).

**Fora**
- Instalador Inno Setup / EXE (descartado em 16/12/2026).
- Envio à Microsoft Store (reservar o nome no Partner Center e submeter o pacote): é feito pelo usuário.
- Pacote `arm64` e `.msixbundle`.

## Tarefas
- [x] Decidir *framework-dependent* × *self-contained*: **self-contained** (ATV-18, 15/12/2026), por causa da Microsoft Store.
- [x] Decidir o caminho da Microsoft Store: **MSIX** (16/12/2026), e só MSIX: o Inno Setup não será mantido. No pacote, as escritas em HKCU e `%APPDATA%`/`%LOCALAPPDATA%` vão para a cópia privada do pacote, que o Windows apaga na desinstalação.
- [x] Escrever o manifesto e o script de empacotamento.
- [x] Trocar o `StartupService` pelo `StartupTask` no pacote, mantendo a interface.
- [x] Certificado: a Store assina o pacote dela; os testes locais usam o certificado autoassinado do `New-DevCertificate.ps1`. Não há certificado pago.
- [x] Workflow de *release*.
- [ ] Enviar o binário para análise de falso positivo nos principais antivírus, se houver alerta (na rodada final, Q9).

## Fase de teste

### Cenários
| # | Ação | Esperado |
|---|---|---|
| Q1 | Instalar o `.msix` assinado como usuário comum | Sem UAC; o app aparece no Menu Iniciar com o logo |
| Q2 | Instalar, abrir uma vez e reiniciar | O app abre em silêncio, só na bandeja (T15), e a tarefa "CamMic Indicator" aparece em *Configurações → Apps → Inicialização* |
| Q3 | Desligar "Iniciar com o Windows" no app e reiniciar; depois desativar em *Configurações → Apps → Inicialização* | No primeiro caso o app não abre; no segundo, o app mostra o aviso de 8.2.4 e não reativa sozinho |
| Q4 | Atualizar com o app rodando (versão maior, `Add-AppxPackage -ForceApplicationShutdown`) | Instância fechada, atualização concluída, app reaberto em silêncio |
| Q5 | Desinstalar | Nenhuma entrada de inicialização (T20); toasts e registro de notificações removidos; nenhum processo restante |
| Q6 | Desinstalar e reinstalar | ➖ Não se aplica: o MSIX apaga as configurações do pacote ao desinstalar, sem perguntar |
| Q7 | Verificar a assinatura (`signtool verify /pa`, propriedades do `.msix`) | Assinatura válida com *timestamp* |
| Q8 | Instalar pela Microsoft Store num Windows limpo | Instala sem SmartScreen (pacote assinado pela Store) |
| Q9 | Windows Defender e VirusTotal | Sem detecção |
| Q10 | Toast de um app (ex.: Câmera) com o app empacotado | O toast mostra o ícone do app (ícone salvo na pasta do pacote) |

### DEVE
- Instalar e desinstalar sem administrador (exceto a confiança no certificado de desenvolvimento, feita uma vez na máquina de teste).
- Ligar "Iniciar junto com o Windows" por padrão.
- Remover todas as entradas de inicialização na desinstalação.
- Entregar o pacote assinado (pela Store ou pelo certificado de teste).

### NÃO DEVE
- Escrever em HKLM ou em `Program Files`.
- Deixar processo, tarefa de inicialização ou registro de notificações após desinstalar.
- Declarar capacidades de câmera, microfone ou rede.
- Instalar componentes extras, *toolbars* ou serviços.
- Embutir qualquer telemetria no pacote.

### Resultado esperado
Pacote MSIX por usuário, assinado, que deixa o app pronto para iniciar com o Windows e é removido sem deixar rastros.

## Definição de pronto
- [ ] Q1–Q10 aprovados (Q6 ➖).
- [x] *Release* `v1.0.0` publicada com o pacote (27/12/2026).

## Testes manuais

> Feitos pelo usuário, porque dependem de hardware, de apps reais, de reinício do Windows ou de conferência visual; o agente não consegue executá-los. Siga a sequência na ordem e, ao concluir cada teste, troque o status: ⏳ pendente · ✅ aprovado · ❌ reprovado · ➖ não se aplica.

### Preparação
1. Feche o app que estiver rodando de `bin/` ou `publish/`. Fora do pacote, ele usa a chave `Run`: apague o valor `CamMicIndicator` em `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` pelo próprio app (desmarque "Iniciar com o Windows" antes de fechar), para não abrir duas cópias no logon.
2. Gere o certificado: `./installer/New-DevCertificate.ps1`. Em um PowerShell **como administrador**, rode uma vez o `Import-Certificate` que o script mostra (confiança em `LocalMachine\TrustedPeople`).
3. Gere o pacote assinado: `./installer/build-msix.ps1 -CertificateThumbprint <impressão digital>`. Para o Q4, gere também um segundo pacote com `-Version 1.0.1.0`.
4. Use uma conta de usuário **comum** para instalar. Para o Q8, use um Windows limpo (VM) e a Store.

### Sequência
1. **Q1 — Instalar** ✅: `Add-AppxPackage -Path publish\msix\CamMicIndicator_<versão>_x64.msix` (ou clique duas vezes no arquivo). Esperado: nenhum UAC; "CamMic Indicator" no Menu Iniciar, com o logo vermelho.
2. **Q10 — Toast com ícone** ✅: abra o app pelo Menu Iniciar e abra a Câmera. Esperado: o toast mostra o ícone da Câmera.
3. **Q2 — Reiniciar** ✅: reinicie o Windows. Esperado: o app abre em silêncio, só na bandeja, e aparece em *Configurações → Apps → Inicialização*, ligado.
4. **Q3 — Desligar** ✅: desmarque "Iniciar com o Windows" na bandeja e reinicie (o app não abre). Abra-o, marque de novo, desative-o em *Configurações → Apps → Inicialização* e abra as Configurações do app. Esperado: o aviso "desativado nas configurações de inicialização do Windows"; o app não reativa sozinho.
5. **Q4 — Atualizar com o app rodando** ✅: com o app aberto, `Add-AppxPackage -Path <pacote 1.0.1.0> -ForceApplicationShutdown`. Esperado: o app fecha, a atualização conclui e o app reabre sozinho, em silêncio; o "Sobre" mostra a versão nova.
6. **Q5 — Desinstalar** ✅: desinstale em *Configurações → Apps*. Esperado: nada em *Inicialização*; nenhum toast do app na central; nenhum processo `CamMicIndicator.exe`; a pasta `%LOCALAPPDATA%\Packages\<pacote>` removida.
7. **Q6 — Manter configurações** ➖: não se aplica ao MSIX.
8. **Q7 — Assinatura** ✅: `signtool verify /pa <pacote>` (o `signtool.exe` está na pasta do pacote NuGet `microsoft.windows.sdk.buildtools`) e **Propriedades → Assinaturas Digitais** do `.msix`. Esperado: assinatura válida, com *timestamp*.
9. **Q8 — Store** ⏳: depois da publicação, instale pela Store numa VM limpa. Esperado: sem SmartScreen nem aviso de editor desconhecido.
10. **Q9 — Antivírus** ⏳: analise o `.msix` e o `CamMicIndicator.exe` com o Windows Defender e envie ao VirusTotal. Esperado: nenhuma detecção.

### Resultados de 26/12/2026
Executados pelo agente, a pedido do usuário, no Windows 11 Pro 10.0.26300 (PowerShell sem elevação), com os pacotes 1.0.0.0 e 1.0.1.0 assinados com o certificado de teste.

- **Q1** ✅: a 1.0.0.0 instalou sem UAC, foi registrada no Menu Iniciar e aparece com o logo vermelho na barra de tarefas e em *Inicialização*.
- **Q10** ✅: com a Câmera aberta, o ícone flutuante e o painel apareceram ("Câmera do Windows", com ícone e horário). O toast estava na central do Windows com o PNG do ícone da Câmera (`ms-appdata`) e saiu dela ao encerrar a Câmera. O banner na tela foi conferido por captura do usuário: ícone da Câmera, "Câmera em uso: Câmera do Windows" e o botão "Configurações de privacidade".
- **Q2** ✅: depois de um reinício real, o app abriu sozinho (confirmado pelo usuário). Conferido pelo agente: uma única instância, da 1.0.1.0, iniciada pelo `sihost` ~1 min depois do Explorer; sem janela aberta nem toast na central no momento da conferência; tarefa ligada em *Inicialização*.
- **Q3** ✅: desativado em *Inicialização*, o app mostrou o aviso e não reativou sozinho, nem depois de reaberto. Desligado pelo app e reiniciado o Windows, ele não abriu (confirmado pelo usuário; tarefa desligada).
- **Q4** ✅: atualizado para a 1.0.1.0 com o app aberto havia mais de 75 s; o app fechou, reabriu sozinho em ~14 s com `--autostart`, sem janela, e o "Sobre" mostra 1.0.1.
- **Q7** ✅: `signtool verify /pa` aprovou os dois pacotes, com *timestamp* RFC 3161.
- **Q9** ⏳ parcial: o Windows Defender não achou ameaças no `.msix` 1.0.0.0 nem no `CamMicIndicator.exe` da 1.0.1.0. Falta o VirusTotal.
- **Q5** ✅ com ressalva: desinstalado com o app aberto, por `Remove-AppxPackage` (e não pela tela *Configurações → Apps*). Não ficou processo, item no Menu Iniciar, tarefa de inicialização, valor em `Run`, toast nem a pasta do pacote. Ressalva: o Windows manteve em HKCU a chave do app em `CurrentVersion\Notifications\Settings`, só com contadores internos (`LastNotificationAddedTime`, `PeriodicNotificationCount`); havia 7 chaves iguais de outros pacotes já desinstalados, e o MSIX não executa código do app na desinstalação para apagá-la.
- **Q8** ⏳: depois da publicação na Store.
- Observado: nesta máquina, o `settings.json` em `%APPDATA%\CamMicIndicator` já existia (versão Debug); o app empacotado gravou nele, e o arquivo continuou lá depois da desinstalação. A remoção das preferências precisa ser conferida numa máquina sem essa pasta (junto com o Q8).
- Numa reinstalação da 1.0.0.0, o log mostrou a tarefa de inicialização já ligada pelo pacote; o app a desligou para seguir a preferência salva. Falta conferir o conjunto numa máquina sem preferências salvas.
