# ATV-07 — `ProcessResolver`: do PID ao app

| Campo | Valor |
|---|---|
| Fase | 1 — MVP |
| Prioridade | Alta |
| Estimativa | 1 dia |
| Requisitos | RF01, RF02 (sem falsos positivos), RF03, critério de aceite "inclusive quando o app é encerrado à força" |
| Seções da análise | 4.5 (encerrado à força, processos auxiliares, processo elevado), 10 (falsos positivos), 11.1 (T04, T07) |
| Depende de | ATV-04 |

## Objetivo
Implementar o `IProcessInspector` real: converter o PID informado pelos provedores (ATV-05 e ATV-06) no caminho do executável e, quando houver, no pacote do app, e confirmar se o processo ainda está rodando, para que o ícone apague quando um app é encerrado à força.

## Escopo
**Dentro**
- PID → caminho completo do executável, com `OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION)` + `QueryFullProcessImageName`.
- PID → *package family name* (`GetPackageFamilyName`), quando o processo for de um app empacotado, para o `AppInfoResolver` (ATV-08).
- Processo ainda vivo? (`GetExitCodeProcess` = `STILL_ACTIVE`, ou falha ao abrir por PID inexistente).
- Proteção contra reutilização de PID: identificar o processo por `(PID, horário de criação)` (`GetProcessTimes`).
- Cache por `(PID, horário de criação)`, para não abrir o mesmo processo a cada relatório.
- Política para processos inacessíveis (protegidos ou de outra sessão).

**Fora**
- Nome amigável e ícone (ATV-08, ATV-23).
- Agrupar processos auxiliares pelo processo pai: na PoC, o caminho do executável já basta para agrupar (ex.: `chrome.exe`). Reavaliar se algum app mostrar um executável auxiliar com nome diferente.

## Tarefas
- [x] Implementar `IProcessInspector` com P/Invoke gerado pelo CsWin32 (*wrapper* fino isolado e marcado com `[ExcludeFromCodeCoverage(Justification = "...")]`).
- [x] Caminho normalizado como `AppId` (minúsculas, `Path.GetFullPath`), igual ao contrato da ATV-04.
- [x] Política: se o processo existe mas não pode ser inspecionado (acesso negado), **manter o uso** com o `AppId` `pid:<n>` e o nome "Processo protegido (PID n)". Num indicador de privacidade, esconder um uso é pior que mostrar um nome genérico.
- [x] Usar a confirmação de "processo vivo" na leitura de segurança dos provedores (ATV-06) e numa conferência periódica dos usos da câmera.
- [x] Testes unitários com uma API de processos falsa.

## Notas técnicas
- `Process.MainModule.FileName` lança `Win32Exception` para processos elevados quando o app roda sem administrador, e é lento. Não usar.
- Na PoC, `QueryFullProcessImageName` resolveu todos os processos vistos (Câmera, Gravador de Som, Chrome e Discord) sem administrador.
- Se o Windows já avisar sozinho quando um app encerrado à força libera a câmera ou o microfone, a conferência periódica vira só segurança. Medir no V6 e no V7.
- Implementação (Etapa 1, 14/12/2026):
  - `ProcessInspector` (lógica testável) sobre `IProcessQueryApi`; o *wrapper* nativo é o `Win32ProcessQueryApi` (`OpenProcess`, `GetExitCodeProcess`, `GetProcessTimes`, `QueryFullProcessImageName`, `GetPackageFamilyName`).
  - Cache por PID com o horário de criação: cada chamada ainda abre o processo para confirmar que está vivo; o caminho e o pacote são lidos uma vez por processo. Sem horário de criação, não guarda. Ao encher (256), o cache recomeça.
  - `IsRunning` com horário de criação que não pode ser lido mantém o uso (não prova reutilização do PID).
  - O *family name* segue no campo opcional `DeviceUsage.PackageFamilyName` (fora da identidade do uso), para a ATV-08.
  - Câmera: o `CameraSensorProvider` confere os processos dos usos ativos a cada 3 s (`DefaultLivenessInterval`) com `IsRunning(PID, horário de criação)` e remove os que terminaram (log: `pid n is no longer running; usage removed`).
  - Microfone: a leitura de segurança do `AudioSessionProvider` (3 s) já inspeciona de novo cada processo; um processo encerrado sai como "não está rodando".
  - O nome "Processo protegido (PID n)" é texto de interface: fica para a ATV-08 (`Strings.resx`); até lá o Core usa `PID n`.

## Fase de teste

### Cenários
| # | Ação | Esperado |
|---|---|---|
| V1 | PID de um processo vivo (fake) | Caminho normalizado |
| V2 | PID inexistente (fake) | "Não está rodando" |
| V3 | Processo vivo, acesso negado (fake) | Uso mantido como "Processo protegido (PID n)" |
| V4 | PID reutilizado por outro processo (fake, horário de criação diferente) | Não usa o cache do processo antigo |
| V5 | Processo de app empacotado (fake) | *Family name* informado |
| V6 | Real: abrir o app Câmera e encerrar pelo Gerenciador de Tarefas | Uso some em ≤ 5 s (T07) |
| V7 | Real: Meet no Chrome com câmera e microfone; encerrar o Chrome | Os dois usos somem em ≤ 5 s |
| V8 | Real: app elevado usando o microfone, com o indicador sem administrador | Uso mostrado com o caminho correto |

### DEVE
- Resolver o caminho do executável sem administrador para processos comuns e elevados.
- Detectar que o processo terminou.
- Manter o uso de processos que existem mas não podem ser inspecionados.
- Não confundir processos diferentes com o mesmo PID.

### NÃO DEVE
- Usar `Process.MainModule` como mecanismo principal.
- Abrir processos com permissões além de `PROCESS_QUERY_LIMITED_INFORMATION`.
- Lançar exceção para o provedor por falha em um processo específico.
- Vazar *handles* de processo.

### Resultado esperado
Cada uso informado pelos provedores chega ao agregador com o caminho do app (ou um nome genérico, se o processo for protegido), e encerrar um app à força apaga o ícone em até ~5 s.

## Definição de pronto
- [x] V1–V8 aprovados (V1–V5 automatizados em `ProcessInspectorTests`; V6–V8 manuais).
- [x] Política de "acesso negado = manter o uso" documentada no código.

## Testes manuais

> Feitos pelo usuário, porque dependem de hardware, de apps reais, de reinício do Windows ou de conferência visual; o agente não consegue executá-los. Siga a sequência na ordem e, ao concluir cada teste, troque o status: ⏳ pendente · ✅ aprovado · ❌ reprovado · ➖ não se aplica.

### Preparação
- Compile a solução na raiz do repositório: `dotnet build CamMicIndicator.slnx`.
- Abra o app com o log de depuração ligado: `src\CamMicIndicator.App\bin\Debug\net10.0-windows10.0.19041.0\CamMicIndicator.exe --debug-log`.
- Deixe o log aberto num editor que recarrega o arquivo: `%LOCALAPPDATA%\CamMicIndicator\logs\debug.log`.

### Sequência
1. **V6 — App Câmera encerrado à força** ✅ (14/12/2026: o próprio Media Foundation avisou; o uso sumiu no mesmo relatório, < 1 s)
   1. Abra o app **Câmera** e confira o uso no log.
   2. No Gerenciador de Tarefas → **Detalhes**, selecione `WindowsCamera.exe` → **Finalizar tarefa**; anote a hora.
   3. Esperado: o uso some em até 5 s.
2. **V7 — Chrome encerrado à força** ✅ (14/12/2026: microfone e câmera sumiram em < 1 s)
   1. Entre na pré-visualização do Meet com câmera e microfone; confira os dois usos no log.
   2. No Gerenciador de Tarefas → **Processos**, clique com o botão direito em **Google Chrome** → **Finalizar tarefa**; anote a hora.
   3. Esperado: os dois usos somem em até 5 s.
3. **V8 — App elevado usando o microfone** ✅ (14/12/2026: Brave como administrador; uso com `c:\program files\bravesoftware\brave-browser\application\brave.exe`)
   1. Abra um app que grava áudio (ex.: Audacity) com **Executar como administrador** e comece a gravar.
   2. Esperado: o uso aparece com o caminho correto do executável, mesmo com o indicador sem administrador.
