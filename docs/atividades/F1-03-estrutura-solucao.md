# ATV-03 — Estrutura da solução e infraestrutura base

| Campo | Valor |
|---|---|
| Fase | 1 — MVP |
| Prioridade | Alta |
| Estimativa | 1 dia |
| Requisitos | RNF02, RNF03, RNF06, RNF07, RNF08, RNF09 |
| Seções da análise | 6, 6.1, 7.1, 7.4 (passo 1), 8.2.3 |
| Depende de | ATV-01 (go) |

## Objetivo
Criar o esqueleto da solução .NET 10 + WPF com a separação em camadas da seção 7.1, instância única, suporte a DPI Per-Monitor V2, textos isolados e o projeto de testes.

## Escopo
**Dentro**
- Solução e projetos:
  - `src/CamMicIndicator.Core` — domínio, detecção, agregador, serviços sem UI (`net10.0-windows10.0.19041.0`: o interop do Media Foundation gerado pelo CsWin32 exige uma versão mínima do Windows no TFM, senão o analisador CA1416 quebra o build).
  - `src/CamMicIndicator.App` — WPF, janelas, bandeja (`net10.0-windows10.0.19041.0`, necessário para toasts e APIs WinRT).
  - `tests/CamMicIndicator.Core.Tests` — xUnit.
- `app.manifest` com `PerMonitorV2`, `asInvoker`, `supportedOS` do Windows 10/11.
- Mutex de instância única + canal para a segunda instância pedir "abrir Configurações" (8.2.3).
- Leitura dos argumentos (`--autostart`).
- Arquivo de recursos (`Strings.resx`) para todos os textos da UI (RNF09).
- Constantes centrais do app: nome, nome do valor da chave `Run`, nome do mutex, pasta de dados.
- `Directory.Build.props` com `Nullable`, `TreatWarningsAsErrors`, versão.
- Pipeline de CI (build + testes) — opcional, mas recomendado.

**Fora**
- Qualquer lógica de detecção ou janela (atividades seguintes).

## Tarefas
- [ ] Criar a solução e os três projetos.
- [ ] Configurar `app.manifest` (DPI PMv2, `requestedExecutionLevel=asInvoker`).
- [ ] Implementar `SingleInstanceGuard` (mutex `Local\CamMicIndicator.SingleInstance` + named pipe ou mensagem de janela para "mostrar Configurações").
- [ ] Implementar `AppArguments` (`IsAutostart`).
- [ ] Criar `AppConstants` (nome provisório "CamMic Indicator" num único lugar — o nome final pode mudar).
- [ ] Criar `Strings.resx` (pt-BR) e usar só recursos na UI.
- [ ] `App.xaml` sem `StartupUri` (o app inicia sem janela).
- [ ] Log de depuração local opcional, **desligado por padrão** (seção 9).
- [ ] Workflow de CI `dotnet build` + `dotnet test`.

## Notas técnicas
- O nome provisório aparece em vários lugares (chave `Run`, pasta `%APPDATA%`, mutex). Centralizar evita retrabalho se o nome mudar (o repositório se chama *PrivacyNotifier*).
- Mutex com prefixo `Local\` (por sessão), para que sessões RDP diferentes possam rodar uma cópia cada.

## Fase de teste

### Cenários
| # | Ação | Esperado |
|---|---|---|
| E1 | `dotnet build` e `dotnet test` | Sucesso, sem *warnings* |
| E2 | Abrir o app | Processo roda sem janela, sem elevação (UAC não aparece) |
| E3 | Abrir o app duas vezes manualmente | A segunda instância sai; a primeira recebe o pedido "abrir Configurações" |
| E4 | Abrir com `--autostart` com outra instância rodando | A segunda sai em silêncio |
| E5 | Verificar DPI no Gerenciador de Tarefas (coluna "Reconhecimento de DPI") | "Por monitor (v2)" |

### DEVE
- Compilar e rodar os testes com um único comando.
- Rodar sem privilégios de administrador.
- Garantir uma única instância por sessão de usuário.
- Declarar Per-Monitor V2 no manifesto.
- Ter todos os textos de UI em arquivo de recursos.

### NÃO DEVE
- Exibir qualquer janela ao iniciar.
- Referenciar bibliotecas de rede, telemetria ou *analytics*.
- Ter o nome do app repetido em literais espalhados pelo código.
- Deixar a camada `Core` depender de WPF.

### Resultado esperado
Solução compilando, com CI verde, um executável que sobe em silêncio, respeita instância única e está pronto para receber os serviços das próximas atividades.

## Definição de pronto
- [ ] E1–E5 aprovados.
- [ ] README do repositório com instruções de build.
