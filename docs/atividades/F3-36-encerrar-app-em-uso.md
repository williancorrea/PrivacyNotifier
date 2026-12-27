# ATV-36 — Forçar o encerramento do app em uso

| Campo | Valor |
|---|---|
| Fase | 3 — Extras (opcional) |
| Prioridade | Baixa |
| Estimativa | 1 dia |
| Requisitos | Novo (Fase 3) |
| Seções da análise | 4.5 (`ProcessResolver`, acesso negado), 7.2 (leitura de segurança), 10 (riscos), 12 |
| Depende de | ATV-07, ATV-09, ATV-14, ATV-21 |

## Objetivo
Permitir que o usuário, ao ver no painel um app usando a câmera ou o microfone sem querer, **tente forçar o encerramento** desse app direto do painel, sem abrir o Gerenciador de Tarefas.

> Pedido do usuário em 16/12/2026. Exemplo: o painel mostra "Gravador de Som do Windows — desde 13:36" e o usuário quer derrubar o app na hora.

## Alteração de 26/12/2026 (pedido do usuário)
O botão direito não era intuitivo: cada app do painel ganhou um botão **✕** no fim da linha, com a dica "Forçar encerramento...". Usa o mesmo comando e a mesma confirmação do menu, que continua disponível. O botão não aparece para os usos `pid:<n>`, que não podem ser encerrados.

Testes manuais novos:
1. **X-1** ✅: passe o mouse no ícone e no **✕**. Esperado: o botão fica vermelho e mostra a dica.
2. **X-2** ✅: clique no **✕** e responda "Não". Esperado: nada é encerrado.
3. **X-3** ✅: clique no **✕** e responda "Sim". Esperado: o app é encerrado e o ícone some.

## Escopo
**Dentro**
- Item novo no menu de botão direito de cada app do painel (o mesmo da ATV-21): `"Forçar encerramento..."` (Force close...).
- Confirmação antes de encerrar (caixa de mensagem, botão padrão "Não"), com o nome do app, o PID e o aviso de que dados não salvos serão perdidos. Para navegadores, avisar que **todas** as abas e janelas podem fechar.
- Encerramento com `OpenProcess(PROCESS_TERMINATE)` + `TerminateProcess`, **sem administrador**: só funciona em processos do próprio usuário e não elevados.
- Encerrar o processo que o provedor informou (`DeviceUsage.ProcessId`), conferindo antes que o PID ainda é o mesmo processo (hora de início, `IProcessInspector.IsRunning(pid, startTimeUtc)`), para não matar um processo que reaproveitou o PID.
- Quando o app tem mais de um uso (ex.: câmera e microfone), encerrar cada PID distinto uma vez.
- Resultado mostrado ao usuário (caixa de mensagem ou toast, a decidir na Etapa 1): encerrado · já tinha terminado · acesso negado (processo elevado, de outro usuário ou protegido) · recusado (processo protegido pela lista abaixo).
- Depois do encerramento, pedir um `Refresh` ao agregador para o ícone apagar logo, sem esperar a leitura de segurança (≤ 5 s).
- Registro no log de depuração (app, PID, resultado, código do erro Win32).

**Fora**
- Fechar "com educação" (`WM_CLOSE` nas janelas do app) antes de forçar — pode virar uma opção futura; se for necessário, perguntar antes.
- Encerrar a árvore de processos ou todos os processos do mesmo executável (ex.: todos os `chrome.exe`).
- Encerrar apps empacotados pelo `AppResourceGroupInfo`/`AppDiagnosticInfo` (exige consentimento do usuário e capacidade de diagnóstico).
- Pedir elevação (UAC) para encerrar processos elevados — o app roda sem administrador (RNF02).
- Encerrar automaticamente, por regra ou por atalho global, sem confirmação.
- Item no menu da bandeja.

## Tarefas
- [x] Core: `IProcessTerminator.Terminate(pid, startTimeUtc)` → `TerminateResult` (`Terminated`, `NotRunning`, `AccessDenied`, `Refused`, `Failed` + código Win32).
- [x] Core: `AppTerminationGuard` — recusa o próprio processo do CamMic Indicator, o PID 0/4, os `pid:<n>` sem processo resolvido e executáveis críticos do sistema (`csrss`, `wininit`, `winlogon`, `lsass`, `services`, `smss`, `svchost`, `dwm`, `explorer`, `audiodg`, `fontdrvhost`), comparando pelo caminho em `%SystemRoot%\System32` e não só pelo nome.
- [x] Core: `AppTerminator` — junta os PIDs distintos dos usos do app, aplica a guarda, pede a confirmação (`IAppTerminationConfirmation`), chama o terminador, registra no log e pede o `Refresh` do agregador.
- [x] Core: `DeviceAppEntry.CanTerminate` e `IndicatorViewModel.TerminateAppCommand` → evento `TerminateAppRequested` (mesmo padrão do `IgnoreAppCommand`).
- [x] App: `Win32ProcessTerminator` (P/Invoke fino, `SafeProcessHandle`, marcado com `[ExcludeFromCodeCoverage]`), `AppTerminationConfirmation` (caixa de mensagem), item no menu do painel, textos no `Strings.resx`.
- [x] Registrar a decisão e os limites (sem admin, sem `WM_CLOSE`) no "Sobre" ou no README.

## Notas técnicas
- `TerminateProcess` é assíncrono: esperar o *handle* sinalizar (`WaitForSingleObject`, até ~2 s) antes de declarar `Terminated`; se não sinalizar, informar que o pedido foi enviado.
- Abrir o processo com `PROCESS_TERMINATE | PROCESS_QUERY_LIMITED_INFORMATION | SYNCHRONIZE` e conferir a hora de início pelo mesmo *handle* (`GetProcessTimes`), para fechar a janela entre a conferência e o encerramento.
- `ERROR_ACCESS_DENIED` (5) → `AccessDenied`; `ERROR_INVALID_PARAMETER` (87) ao abrir → `NotRunning`.
- **Navegadores:** o PID da sessão de áudio costuma ser um processo utilitário (serviço de áudio do Chrome/Edge). Encerrá-lo corta o áudio, mas o navegador pode recriá-lo e o uso voltar. Documentar isso na confirmação e no "Sobre"; não tentar achar o processo principal nesta atividade.
- **Apps empacotados** (ex.: Gravador de Som, Câmera): `TerminateProcess` funciona no processo do usuário; o Windows pode reabrir o app se ele estiver suspenso pelo PLM. Validar no teste manual.
- A caixa de confirmação é uma janela comum e pode receber o foco (como a da ATV-21); o ícone flutuante continua sem roubar o foco (RNF04).
- Nenhuma conexão de rede, nenhuma injeção de código, nada de `DebugActiveProcess`/`SeDebugPrivilege`.

## Decisões de implementação (19/12/2026)
- Resultado por caixa de mensagem (não toast), logo depois da confirmação; "Não" não mostra nada.
- Resultados: encerrado · pedido enviado (o processo não terminou em 2 s) · já tinha terminado · acesso negado · recusado · falha (com o código do Windows). Com vários PIDs, mostra o mais importante (falha, acesso negado, recusado, pedido enviado, encerrado, já terminado).
- Antes de encerrar, o `AppTerminator` confere pelo `IProcessInspector` que o PID ainda é o mesmo executável do app e que começou antes do uso; o `Win32ProcessTerminator` confere de novo a hora de início no mesmo *handle* que encerra.
- O P/Invoke ficou em `Core/Platform` (junto do `Win32ProcessQueryApi`, com o CsWin32 do Core), marcado com `[ExcludeFromCodeCoverage]`.
- O `Refresh` do agregador só reaplica o que os provedores já informaram: o ícone apaga quando o provedor vê o fim (evento da sessão de áudio ou da câmera; senão, a leitura de segurança de 3 s). O E1 pode levar até ~3 s em vez de ≤ 1 s.
- O item fica desabilitado (não some) para os usos `pid:<n>`.
- Limites no "Sobre" das Configurações (sem administrador, processos do Windows e o próprio indicador nunca são encerrados, processo auxiliar de navegador).

## Fase de teste

### Cenários
| # | Ação | Esperado |
|---|---|---|
| E1 | Botão direito no Gravador de Som (gravando) → "Forçar encerramento..." → "Sim" | App encerrado; ícone apaga em ≤ 1 s após o `Refresh` |
| E2 | Mesma ação → "Não" | Nada acontece; app continua gravando |
| E3 | App usando câmera e microfone (ex.: Câmera gravando vídeo) | Uma confirmação só; processo encerrado uma vez; os dois usos somem |
| E4 | App elevado ("Executar como administrador") usando o microfone | Mensagem de acesso negado; app continua; CamMic Indicator continua funcionando |
| E5 | Uso com `pid:<n>` (processo protegido) | Item desabilitado ou ausente |
| E6 | App fecha sozinho entre abrir o menu e confirmar | Mensagem "já tinha terminado"; nenhum outro processo é encerrado |
| E7 | PID reaproveitado por outro processo (teste automatizado com dublê) | `Refused`/`NotRunning`; o processo novo não é encerrado |
| E8 | Navegador com microfone (ex.: site de gravação) | Confirmação com o aviso de navegador; resultado registrado no log |
| E9 | Processo do sistema na guarda (teste automatizado) | `Refused` sem chamar o terminador |
| E10 | Integração: iniciar um processo filho de teste e encerrá-lo pelo `Win32ProcessTerminator` | `Terminated`; processo não existe mais |

### DEVE
- Pedir confirmação antes de qualquer encerramento.
- Conferir o PID e a hora de início antes de encerrar.
- Informar o resultado (encerrado, já terminado, acesso negado, recusado).
- Funcionar sem administrador e falhar de forma clara quando o processo for elevado ou de outro usuário.
- Registrar a ação no log de depuração (quando ligado).
- Manter o uso visível até o Windows ou a leitura de segurança confirmar que ele acabou.

### NÃO DEVE
- Encerrar o próprio CamMic Indicator, processos críticos do sistema ou um processo que reaproveitou o PID.
- Encerrar sem confirmação ou encerrar mais processos do que os PIDs informados.
- Pedir elevação, usar `SeDebugPrivilege`, injetar código ou abrir a câmera/o microfone.
- Esconder o uso no painel antes de o processo terminar de fato.
- Travar a UI enquanto espera o processo terminar.
- Ter textos fixos no código ou no XAML (RNF09).

### Resultado esperado
O usuário derruba, do próprio painel e com uma confirmação, um app que está usando a câmera ou o microfone, sabendo na hora se deu certo ou por que não deu.

## Definição de pronto
- [x] E1–E10 encerrados (E7, E9 e E10 automatizados e aprovados em 19/12/2026; os demais na rodada final). Decisão do usuário em 27/12/2026.
- [x] Testes do Core com 100% de cobertura do código novo; P/Invoke isolado e marcado com `[ExcludeFromCodeCoverage]`.
- [x] `dotnet build` sem avisos.

## Testes manuais

> Feitos pelo usuário, porque dependem de hardware, de apps reais, de reinício do Windows ou de conferência visual; o agente não consegue executá-los. Siga a sequência na ordem e, ao concluir cada teste, troque o status: ⏳ pendente · ✅ aprovado · ❌ reprovado · ➖ não se aplica · ☑️ encerrado pelo usuário em 27/12/2026, sem resultado individual registrado.

### Preparação
- Compile e abra o app com `--debug-log`. Tenha o Gravador de Som, o app Câmera e um navegador com um site que use o microfone.

### Sequência
1. **E2 — Cancelar** ☑️: grave no Gravador de Som, abra o painel, botão direito no app → "Forçar encerramento..." → "Não". Esperado: nada muda.
2. **E1 — Encerrar** ☑️: repita e escolha "Sim". Esperado: o Gravador fecha e o ícone apaga em até ~1 s.
3. **E3 — Câmera e microfone** ☑️: grave um vídeo no app Câmera e encerre pelo painel. Esperado: uma confirmação só e os dois usos somem.
4. **E4 — App elevado** ☑️: abra um gravador "Como administrador", use o microfone e tente encerrar. Esperado: mensagem de acesso negado e o app continua.
5. **E6 — App já fechado** ☑️: abra o menu, feche o app por fora e confirme. Esperado: mensagem "já tinha terminado".
6. **E8 — Navegador** ☑️: use o microfone num site e encerre pelo painel. Esperado: aviso de navegador na confirmação; anote se o uso voltou (processo recriado).
7. **E5 — Processo protegido** ☑️: se aparecer um uso "Processo protegido (PID n)", confira que a opção não está disponível (➖ se não aparecer).
