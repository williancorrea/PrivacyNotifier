# ATV-22 — `AudioSessionProvider` (WASAPI) para o microfone

| Campo | Valor |
|---|---|
| Fase | 2 — Polimento |
| Prioridade | Média |
| Estimativa | 2 dias |
| Requisitos | RF02, RF03 (enriquecido com PID) |
| Seções da análise | 4.2, 7.2, 10 (mitigação: alternativa ao registro) |
| Depende de | ATV-09 |

## Objetivo
Adicionar uma segunda fonte, oficial e documentada, para o uso do microfone, que traz o PID exato do processo e ajuda a confirmar ou descartar falsos positivos do registro.

## Escopo
**Dentro**
- `IMMDeviceEnumerator` → todos os endpoints `eCapture` ativos.
- Para cada endpoint: `IAudioSessionManager2` → `IAudioSessionEnumerator`; `IAudioSessionControl2::GetProcessId` + `GetState`.
- Eventos: `IAudioSessionNotification::OnSessionCreated`, `IAudioSessionEvents::OnStateChanged`, `IMMNotificationClient` (dispositivo adicionado/removido/padrão alterado).
- Sessão `AudioSessionStateActive` → `DeviceUsage(Microphone, AppId = caminho do processo, ProcessId = pid, Source = "WASAPI")`.
- Filtrar a sessão de "System Sounds" (`IsSystemSoundsSession`) e o próprio processo.
- Configuração para ligar/desligar este provedor (padrão: ligado).
- Tudo numa thread MTA dedicada (COM).

**Fora**
- Câmera (WASAPI não ajuda).

## Tarefas
- [ ] Interop COM (definir as interfaces manualmente ou usar uma biblioteca leve como NAudio só para Core Audio — avaliar o tamanho).
- [ ] Gerenciar o ciclo de vida dos objetos COM (liberar todos ao parar).
- [ ] Registrar/desregistrar *callbacks* corretamente.
- [ ] Integração com o agregador (deduplicação por `AppId`, preferindo a entrada com PID).
- [ ] Regra de reconciliação: se o registro diz "em uso" mas o WASAPI não vê sessão ativa por > X s, **manter** (o registro é a fonte principal; o WASAPI só enriquece) — revisar após os testes.

## Fase de teste

### Cenários
| # | Ação | Esperado |
|---|---|---|
| W1 | Gravador de Voz gravando | Sessão ativa com o PID correto |
| W2 | Discord em chamada | Uso com PID; agregador mostra 1 item (sem duplicata) |
| W3 | Dois microfones (USB + interno) usados por apps diferentes | Os dois detectados |
| W4 | Conectar/desconectar um microfone USB durante o uso | Sem erro; estado correto |
| W5 | Desligar o provedor nas configurações | Só o registro é usado |
| W6 | Parar/iniciar o provedor 100× | Sem vazamento de objetos COM/memória |
| W7 | Sons do sistema tocando | Não aparecem como uso do microfone |

### DEVE
- Informar o PID dos processos que usam o microfone.
- Reagir por evento (sem polling) às mudanças de sessão.
- Funcionar com vários dispositivos de captura.
- Liberar todos os objetos COM ao parar.

### NÃO DEVE
- Abrir o microfone ou iniciar uma sessão de captura.
- Criar itens duplicados na lista quando registro e WASAPI informam o mesmo app.
- Rodar COM na thread da UI.
- Listar sessões de "System Sounds" como uso.

### Resultado esperado
Detecção do microfone mais rica (PID) e mais robusta, com uma fonte alternativa caso o formato do registro mude.

## Definição de pronto
- [ ] W1–W7 aprovados.
