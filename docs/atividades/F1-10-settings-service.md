# ATV-10 — `SettingsService`: configurações em JSON

| Campo | Valor |
|---|---|
| Fase | 1 — MVP |
| Prioridade | Alta |
| Estimativa | 0,5–1 dia |
| Requisitos | RF06, RF10, RF11–RF14 |
| Seções da análise | 6.1, 8.1 |
| Depende de | ATV-03 |

## Objetivo
Ler e gravar `%APPDATA%\CamMicIndicator\settings.json` com o formato da seção 8.1, com valores padrão, validação e gravação segura.

## Escopo
**Dentro**
- Classe `AppSettings` com todas as propriedades de 8.1 e um campo `version` para migrações.
- Valores padrão quando o arquivo não existe.
- Validação e *clamp* (tamanho 24–64, opacidade 0,4–1,0, modo do ícone conhecido, lista de ignorados sem itens vazios ou repetidos).
- Gravação atômica (arquivo temporário + `File.Replace`).
- Evento `SettingsChanged` para a UI reagir na hora.
- Enums gravados como texto (`"OnlyWhenActive"`, `"Always"`).

> Correção (15/12/2026): a espessura e a cor da borda e os enums `AllMonitors`/`Solid` eram da borda de compartilhamento, que saiu do escopo (análise 4.7); não fazem parte do `settings.json`.

**Fora**
- Janela de Configurações (ATV-19).

## Tarefas
- [x] Modelar `AppSettings` + `IconPosition`.
- [x] `System.Text.Json` com `JsonStringEnumConverter`, `ReadCommentHandling = Skip`, `AllowTrailingCommas = true`.
- [x] Carregar com *fallback*: arquivo corrompido → renomear para `settings.json.bak` e usar padrões.
- [x] Gravar atômico e com *debounce* (ex.: ao arrastar o ícone, gravar só ao soltar).
- [x] Testes unitários (pasta temporária).

## Notas técnicas
- O exemplo da análise tem comentários `//`; JSON puro não aceita comentários, por isso `ReadCommentHandling.Skip` no leitor. O app grava sem comentários.
- `startWithWindows` é só a preferência; o estado real vem do `StartupService` (ATV-16).

## Fase de teste

### Cenários
| # | Ação | Esperado |
|---|---|---|
| C1 | Primeira execução (sem arquivo) | Padrões da seção 8.1 em memória; arquivo criado ao salvar |
| C2 | Salvar e reabrir | Valores iguais |
| C3 | `iconSize: 500` no arquivo | Valor ajustado para 64 |
| C4 | Arquivo com JSON inválido | App abre com padrões; `.bak` criado |
| C5 | Arquivo com comentários `//` | Lido normalmente |
| C6 | Propriedade desconhecida no arquivo | Ignorada, sem erro |
| C7 | Matar o processo durante a gravação | Arquivo anterior intacto (gravação atômica) |
| C8 | Alterar uma opção | `SettingsChanged` disparado |

### DEVE
- Usar os valores padrão da seção 8.1.
- Sobreviver a arquivo ausente, vazio ou corrompido.
- Gravar de forma atômica.
- Ajustar valores fora da faixa.

### NÃO DEVE
- Gravar o arquivo em outro lugar além de `%APPDATA%\CamMicIndicator`.
- Guardar histórico de uso ou dados de apps (só preferências e a lista de ignorados).
- Derrubar o app por causa de um arquivo inválido.
- Gravar a cada pixel durante o arraste do ícone.

### Resultado esperado
Configurações persistentes, robustas e reativas, prontas para serem usadas pelo ícone, bandeja, inicialização e, depois, pela janela de Configurações.

## Definição de pronto
- [x] C1–C8 aprovados (testes automatizados em `tests/CamMicIndicator.Core.Tests/Settings/`; o C7 simula a falha na gravação com um diretório no lugar do `.tmp` e com o arquivo bloqueado).
