# ATV-08 — `AppInfoResolver`: nome amigável dos apps

| Campo | Valor |
|---|---|
| Fase | 1 — MVP |
| Prioridade | Alta |
| Estimativa | 0,5–1 dia |
| Requisitos | RF03, RF07 |
| Seções da análise | 4.5 (navegadores), 7.2 |
| Depende de | ATV-04 |

## Objetivo
Transformar `AppId` (caminho do executável, com o *family name* do pacote quando o processo for empacotado) em um nome legível para o tooltip, o painel e os toasts. O ícone do app fica para a ATV-23.

## Escopo
**Dentro**
- Win32: `FileVersionInfo.FileDescription` → `ProductName` → nome do arquivo sem extensão (nessa ordem).
- Empacotados: nome de exibição do pacote (`PackageManager.FindPackagesForUser("")` → `DisplayName`), com *fallback* para a parte legível do *family name* (ex.: `Microsoft.WindowsCamera` → "WindowsCamera").
- Navegadores conhecidos (Chrome, Edge, Firefox, Brave, Opera): sufixo "(aba do navegador)".
- Cache por `AppId`.

**Fora**
- Ícones (ATV-23).
- Tradução de nomes.

## Tarefas
- [ ] Implementar `IAppInfoResolver.Resolve(string appId) → AppInfo(DisplayName, IsBrowser)`.
- [ ] Tabela de navegadores conhecidos por nome do executável.
- [ ] Cache em memória (dicionário thread-safe).
- [ ] Tratar arquivo inexistente ou sem informação de versão.
- [ ] Testes unitários com resolvedor de arquivo falso.

## Fase de teste

### Cenários
| # | Entrada | Esperado |
|---|---|---|
| R1 | `c:\program files\google\chrome\application\chrome.exe` | "Google Chrome (aba do navegador)" |
| R2 | `c:\program files\windowsapps\microsoft.windowscamera_…\windowscamera.exe` com *family name* `Microsoft.WindowsCamera_8wekyb3d8bbwe` | "Câmera" (nome localizado do pacote) |
| R3 | Executável sem `FileDescription` | Nome do arquivo sem extensão |
| R4 | Caminho de arquivo que não existe mais | Nome do arquivo, sem exceção |
| R5 | Mesmo `AppId` resolvido 1000 vezes | Leitura do arquivo só uma vez (cache) |
| R6 | Teams, Zoom, Discord, OBS reais | Nomes legíveis |

### DEVE
- Sempre retornar algum nome (nunca vazio ou nulo).
- Indicar quando o app é um navegador.
- Usar cache para não reler o arquivo a cada atualização.

### NÃO DEVE
- Bloquear a thread da UI (a resolução roda fora dela ou já vem resolvida do provedor).
- Lançar exceção para arquivos ausentes, sem permissão ou corrompidos.
- Fazer consulta de rede (ex.: buscar nome na Store).

### Resultado esperado
O tooltip e os toasts mostram nomes como "Microsoft Teams", "Câmera", "Google Chrome (aba do navegador)" em vez de caminhos de arquivo.

## Definição de pronto
- [ ] R1–R6 aprovados.

## Testes manuais

> Feitos pelo usuário, porque dependem de hardware, de apps reais, de reinício do Windows ou de conferência visual; o agente não consegue executá-los. Siga a sequência na ordem e, ao concluir cada teste, troque o status: ⏳ pendente · ✅ aprovado · ❌ reprovado · ➖ não se aplica.

### Preparação
- Compile a solução na raiz do repositório: `dotnet build CamMicIndicator.slnx`.
- Abra o app com o log de depuração ligado: `src\CamMicIndicator.App\bin\Debug\net10.0-windows10.0.19041.0\CamMicIndicator.exe --debug-log`.
- Deixe o log aberto num editor que recarrega o arquivo: `%LOCALAPPDATA%\CamMicIndicator\logs\debug.log`.
- Teste só os apps que tiver instalados; marque os outros como ➖.

### Sequência
1. **R6 — Nomes de apps reais** ⏳
   1. Use a câmera ou o microfone em cada app: Teams, Zoom, Discord e OBS.
   2. Esperado: nomes legíveis no log (e no tooltip, depois da ATV-14), como "Microsoft Teams", e nunca o caminho do arquivo.
