# ATV-09 — `UsageStateAggregator` e máquina de estados

| Campo | Valor |
|---|---|
| Fase | 1 — MVP |
| Prioridade | Alta |
| Estimativa | 1 dia |
| Requisitos | RF01, RF02, RF05, RF08, RNF05 |
| Seções da análise | 4.5 (vários apps), 7.2, 7.3, 7.4 |
| Depende de | ATV-04, ATV-05, ATV-06, ATV-07, ATV-08 |

## Objetivo
Juntar os provedores, deduplicar, calcular o estado (`Idle / Mic / Cam / Both`, e depois `Screen`), aplicar *debounce* e publicar transições para a UI e as notificações.

## Escopo
**Dentro**
- Assinatura de N provedores (`IDeviceUsageProvider`).
- Deduplicação por `(Kind, AppId)`: processos auxiliares do mesmo app (PIDs diferentes, mesmo executável) viram um único item.
- Cálculo do `UsageState` (flags).
- *Debounce* assimétrico:
  - **início de uso**: curto (~300 ms), para respeitar o RNF05 (< 1 s);
  - **fim de uso**: ~1 s, para evitar piscadas (7.4, passo 6).
- Evento `StateChanged(previous, current, IReadOnlyList<DeviceUsage> active, IReadOnlyList<DeviceUsage> started, IReadOnlyList<DeviceUsage> stopped)`.
- Ponto de extensão para a lista de ignorados (implementada na ATV-21).

**Fora**
- Exibição (UI) e toasts.

## Tarefas
- [ ] Implementar o agregador com `IClock`/temporizador injetável para testes determinísticos.
- [ ] Calcular `started`/`stopped` por app (para os toasts "começou"/"terminou").
- [ ] Garantir thread-safety (eventos de provedores chegam de threads diferentes).
- [ ] Leitura inicial ao iniciar (7.4, passo 2): publicar o estado atual mesmo que nada mude depois.
- [ ] Testes unitários cobrindo todas as transições da seção 7.3.

## Fase de teste

### Casos unitários
| # | Sequência | Esperado |
|---|---|---|
| A1 | Idle → mic inicia | `Microphone`, 1 evento |
| A2 | Mic → cam inicia | `Camera|Microphone` |
| A3 | Both → mic para | `Camera` |
| A4 | Cam → cam para | `Idle` após ~1 s |
| A5 | Mic para e volta em 200 ms | Nenhum evento (sem piscada) |
| A6 | Dois apps no mic; um para | Continua `Microphone`; lista atualizada (T08) |
| A7 | Mesmo uso informado por 2 provedores | 1 item na lista |
| A8 | Início do uso | Evento publicado em ≤ 300 ms (+ latência do provedor < 1 s total) |
| A9 | Estado inicial com câmera já em uso | Evento inicial `Camera` (T09) |
| A10 | Eventos simultâneos de threads diferentes | Sem exceção, estado consistente |

### DEVE
- Cobrir todas as transições do diagrama 7.3.
- Publicar o início de uso rápido o suficiente para o total ficar abaixo de 1 s.
- Segurar o fim de uso por ~1 s para evitar piscadas.
- Informar quais apps começaram e quais pararam em cada transição.
- Ser determinístico nos testes (sem `Thread.Sleep` real).

### NÃO DEVE
- Publicar eventos repetidos para o mesmo estado e mesma lista.
- Atrasar o início do uso pelo mesmo *debounce* do fim.
- Conhecer detalhes de registro, WASAPI ou WPF.

### Resultado esperado
Um único ponto de verdade do estado de uso, testado em todas as transições, que a UI e as notificações apenas assinam.

## Definição de pronto
- [ ] A1–A10 passando.
- [ ] Cobertura ≥ 90% no agregador.
