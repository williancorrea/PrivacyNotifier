# ATV-06 — `CapabilityAccessProvider`: monitoramento em tempo real

| Campo | Valor |
|---|---|
| Fase | 1 — MVP |
| Prioridade | Alta |
| Estimativa | 1 dia |
| Requisitos | RF01, RF02, RNF01, RNF05 |
| Seções da análise | 4.1 ("Como monitorar"), 7.2, 7.4 |
| Depende de | ATV-05 |

## Objetivo
Fazer o provedor reagir às mudanças do registro em menos de 1 s, com custo de CPU praticamente zero em repouso, usando `RegNotifyChangeKeyValue` e um polling de segurança.

## Escopo
**Dentro**
- Thread de fundo dedicada que espera em `RegNotifyChangeKeyValue` (`bWatchSubtree = TRUE`, filtro `LAST_SET | NAME`, assíncrono com evento) nas chaves `webcam` e `microphone` de HKCU e HKLM.
- `WaitForMultipleObjects` com os eventos de notificação + evento de parada + *timeout* do polling (padrão 3 s).
- A cada acordar: reler (ATV-05), comparar com o estado anterior e disparar `UsageChanged` só se houver diferença.
- Rearmar a notificação após cada disparo.
- Recriar a observação se a chave for apagada e recriada.
- `Start()` / `Stop()` idempotentes, com encerramento limpo.

**Fora**
- Debounce e cálculo do estado agregado (ATV-09).

## Tarefas
- [ ] P/Invoke de `RegOpenKeyEx`, `RegNotifyChangeKeyValue`, `RegCloseKey` (ou `SafeRegistryHandle`).
- [ ] Loop de espera com `WaitHandle.WaitAny`.
- [ ] Comparação de estados (conjunto de `(Kind, AppId)`).
- [ ] Polling de segurança configurável (2–5 s).
- [ ] Encerramento limpo em `Stop()` e `Dispose()`.
- [ ] Teste de integração usando a chave de teste em `HKCU\Software\CamMicIndicatorTests` (o caminho base deve ser injetável).

## Fase de teste

### Cenários
| # | Ação | Esperado |
|---|---|---|
| M1 | Gravar `Stop=0` na chave de teste | `UsageChanged` em < 1 s |
| M2 | Gravar `Stop>0` | `UsageChanged` com a lista vazia em < 1 s |
| M3 | Criar nova subchave de app ativa | Detectada |
| M4 | Apagar e recriar a chave observada | Observação continua funcionando |
| M5 | Escrever o mesmo valor duas vezes | Nenhum evento duplicado |
| M6 | `Stop()` e depois `Start()` | Volta a funcionar sem vazar *handles* |
| M7 | Repouso por 10 min (Process Explorer) | CPU ~0%, *handles* estáveis |
| M8 | Abrir o app Câmera do Windows (real) | Evento em < 1 s |

### DEVE
- Disparar `UsageChanged` em menos de 1 s após a mudança no registro.
- Ficar bloqueado (sem consumir CPU) enquanto nada muda, acordando só no polling.
- Disparar o evento apenas quando o conjunto de usos ativos mudar.
- Encerrar a thread em menos de 500 ms ao chamar `Stop()`.
- Continuar funcionando após falhas pontuais de leitura (registrar e seguir).

### NÃO DEVE
- Usar *busy loop* ou `Thread.Sleep` curto como mecanismo principal.
- Vazar *handles* de registro ou de eventos (contagem estável em M6/M7).
- Disparar o evento na thread da UI (a troca de thread é responsabilidade da camada de cima).
- Morrer silenciosamente: uma exceção na thread deve ser registrada e a observação reiniciada.

### Resultado esperado
Provedor que, ligado, informa mudanças de uso da câmera e do microfone em tempo real, com CPU próxima de zero em repouso e sem vazamento de recursos.

## Definição de pronto
- [ ] M1–M8 aprovados.
- [ ] Medição de CPU/handles anexada ao PR.
