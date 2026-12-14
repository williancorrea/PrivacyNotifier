# ATV-22 — `AudioSessionProvider` (WASAPI) para o microfone — **Cancelada**

| Campo | Valor |
|---|---|
| Fase | 2 — Polimento |
| Status | **Cancelada em 14/12/2026 — absorvida pela [ATV-06](F1-06-audio-session-provider.md)** |

## Motivo
Esta atividade previa o WASAPI como **fonte complementar** do microfone, para trazer o PID e conferir o resultado do registro do CapabilityAccessManager.

As PoCs da Fase 0 mostraram que o registro parou de ser atualizado nas builds recentes do Windows ([resultado](../poc/resultado-deteccao.md)), e que o WASAPI detecta o microfone em tempo real e sem administrador ([resultado](../poc/resultado-deteccao-tempo-real.md)). Com isso, o WASAPI virou a **fonte principal** do microfone já no MVP, na ATV-06.

O número foi mantido para não renumerar as demais atividades.
