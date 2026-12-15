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
- [x] Implementar `IAppInfoResolver.Resolve(string appId) → AppInfo(DisplayName, IsBrowser)` (recebe também o *package family name*, que vem no `DeviceUsage`).
- [x] Tabela de navegadores conhecidos por nome do executável.
- [x] Cache em memória (dicionário thread-safe).
- [x] Tratar arquivo inexistente ou sem informação de versão.
- [x] Testes unitários com resolvedor de arquivo falso.

## Fase de teste

### Cenários
| # | Entrada | Esperado |
|---|---|---|
| R1 | `c:\program files\google\chrome\application\chrome.exe` | "Google Chrome (aba do navegador)" |
| R2 | `c:\program files\windowsapps\microsoft.windowscamera_…\windowscamera.exe` com *family name* `Microsoft.WindowsCamera_8wekyb3d8bbwe` | "Câmera do Windows" (nome localizado do pacote; o enunciado original dizia "Câmera", mas o pacote em pt-BR se chama assim) |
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
O tooltip e os toasts mostram nomes como "Microsoft Teams", "Câmera do Windows", "Google Chrome (aba do navegador)" em vez de caminhos de arquivo.

## Definição de pronto
- [x] R1–R6 aprovados (R1–R5 em testes unitários; R1, R2 e R6 também em testes de integração).

## Testes de integração (substituem os testes manuais)

Os cenários R1, R2 e R6 dependiam de apps reais, mas o nome não depende de usar a câmera ou o microfone: basta ler o arquivo ou o pacote instalado. Por isso viraram testes automatizados com `[Trait("Category", "Integration")]` em `tests/CamMicIndicator.Core.Tests/Apps/AppInfoResolverIntegrationTests.cs`, com o `FileVersionReader` e o `PackageInfoReader` reais. Cada teste termina sem verificar nada quando o app ou o pacote não está instalado (ex.: Windows Server do CI).

| Cenário | Teste automatizado |
|---|---|
| R1 | Navegadores instalados (Chrome, Edge, Firefox, Brave) → "<nome> (aba do navegador)" |
| R2 | Pacote `Microsoft.WindowsCamera_8wekyb3d8bbwe` → o nome localizado do pacote ("Câmera do Windows" em pt-BR), igual ao lido pelo `PackageInfoReader` |
| R6 | Teams (pacote), OBS, Zoom e Discord → nomes legíveis; e todos os processos em execução → nunca lança nem devolve nome vazio |

Não há teste manual nesta atividade. A conferência do nome no tooltip fica com a ATV-14.
