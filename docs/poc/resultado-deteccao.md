# Resultado — PoC de detecção de câmera e microfone (ATV-01)

> Atividade: [ATV-01](../atividades/F0-01-poc-deteccao-camera-microfone.md) · Ferramenta: [`tools/PocDetection`](../../tools/PocDetection/README.md)
> Status: **a preencher**

## Ambiente

| Item | Valor |
|---|---|
| Data do teste | |
| Windows (edição, versão e build — `winver`) | |
| Câmera | |
| Microfone | |
| Comando usado | `dotnet run --project tools/PocDetection -- --log docs/poc/poc-deteccao.log` |

## Roteiro

Preencha **Câmera** e **Microfone** com ✅ (detectado), ❌ (não detectado) ou — (não se aplica). A **latência** é o valor `latency=` da linha `+`. Em **Detectado por**, anote se veio da notificação ou do POLL.

| # | Ação | Câmera | Microfone | Entrada no registro (chave / app) | Latência | Detectado por | Observações |
|---|---|---|---|---|---|---|---|
| P1 | Abrir o app Câmera do Windows | | | | | | |
| P2 | Gravar no Gravador de Voz | | | | | | |
| P3a | Google Meet no Chrome | | | | | | |
| P3b | Google Meet no Edge | | | | | | |
| P4a | Teams com câmera e microfone | | | | | | |
| P4b | Zoom com câmera e microfone | | | | | | |
| P5 | Discord só com áudio | | | | | | |
| P6 | OBS capturando a webcam | | | | | | |
| P7 | Matar o app pelo Gerenciador de Tarefas durante o uso | | | | | | `Stop` continuou 0 (entrada presa)? |
| P8 | Iniciar a PoC com a câmera já em uso (`--once`) | | | | | | |

## Verificações da Fase de teste

### DEVE
- [ ] Detectou o início de uso de câmera e microfone nos apps do roteiro.
- [ ] Mostrou o caminho do executável (Win32) ou o nome do pacote (Store).
- [ ] Reagiu em menos de 1 s (latências acima).
- [ ] Rodou como usuário comum, sem elevação.
- [ ] Detectou o uso já em andamento na primeira leitura (P8).

### NÃO DEVE
- [ ] A PoC **não** aparece em *Configurações → Privacidade → Câmera/Microfone → Atividade recente*.
- [ ] Nenhuma chave do registro foi alterada pela PoC.
- [ ] CPU parada (~0%) enquanto nada muda (Gerenciador de Tarefas / Process Explorer).
- [ ] Nenhuma conexão de rede da PoC (Monitor de Recursos → Rede).

## Observações

- Entradas de HKLM (serviços, `svchost` etc.):
- Comportamento das entradas presas (P7) — orienta a ATV-07:
- Diferenças entre Windows 10 e 11 (se testado):
- Notificações perdidas (linhas "POLL"):

## Decisão

- [ ] **Go** — seguir com a Opção A (registro) como fonte principal.
- [ ] **No-go** — rever a arquitetura. Motivo:
