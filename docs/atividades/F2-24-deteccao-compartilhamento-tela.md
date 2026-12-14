# ATV-24 — Detecção automática de compartilhamento de tela (`DeviceKind.Screen`) — **Cancelada**

| Campo | Valor |
|---|---|
| Fase | 2 — Polimento |
| Status | **Cancelada em 14/12/2026 — compartilhamento de tela e borda removidos do escopo** |

## Motivo
Esta atividade detectaria a captura de tela pelas chaves `graphicsCapture*` do `ConsentStore`. A [ATV-02](F0-02-poc-deteccao-captura-tela.md) mostrou que essas chaves pararam de ser atualizadas e que não há outra fonte sem administrador ([resultado](../poc/resultado-captura-tela.md)). Sem fonte e sem a borda, a detecção de tela saiu do escopo.

O número foi mantido para não renumerar as demais atividades. Ver a análise, seção 4.7.
