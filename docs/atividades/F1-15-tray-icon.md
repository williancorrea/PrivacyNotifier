# ATV-15 — Ícone e menu da bandeja (`TrayIcon`)

| Campo | Valor |
|---|---|
| Fase | 1 — MVP |
| Prioridade | Alta |
| Estimativa | 0,5–1 dia |
| Requisitos | RF09, RF10 (item do menu) |
| Seções da análise | 6.1 (H.NotifyIcon.Wpf), 8.2.6, 12 (Fase 1) |
| Depende de | ATV-03, ATV-09 |

## Objetivo
Dar ao app uma presença permanente na bandeja do sistema, com menu para as ações principais e indicação discreta do estado.

## Escopo
**Dentro**
- Ícone na bandeja com **H.NotifyIcon.Wpf**.
- Ícone da bandeja muda conforme o estado (neutro / em uso), além do ícone flutuante.
- Tooltip da bandeja: "CamMic Indicator — nada em uso" / "Câmera: Teams".
- Menu:
  - **Pausar notificações** (marcável; afeta só os toasts, não o ícone flutuante) — RF09.
  - **Iniciar com o Windows** (marcável; usa o `StartupService`, ATV-16).
  - **Configurações** (desabilitado ou abre uma janela mínima até a ATV-19).
  - **Sair**.
- Recriar o ícone se o Explorer reiniciar (`TaskbarCreated`).
- Remover o ícone ao sair (sem "ícone fantasma").

**Fora**
- Itens da borda de compartilhamento (Fase 2, ATV-27).

## Tarefas
- [ ] Integrar H.NotifyIcon.Wpf e criar `TrayIconViewModel`.
- [ ] Ícones `.ico` multirresolução (16, 20, 24, 32 px) para os estados.
- [ ] Ligar "Pausar notificações" ao `NotificationService` (estado só em memória ou persistido — decidir e documentar).
- [ ] Ligar "Iniciar com o Windows" ao `StartupService`, refletindo o estado **real**.
- [ ] Tratar `TaskbarCreated`.
- [ ] Encerramento limpo em "Sair" (parar provedores, salvar configurações, `Dispose` do ícone).

## Fase de teste

### Cenários
| # | Ação | Esperado |
|---|---|---|
| B1 | Iniciar o app | Ícone aparece na bandeja |
| B2 | Usar a câmera | Ícone da bandeja muda; tooltip mostra o app |
| B3 | Marcar "Pausar notificações" e usar o microfone | Sem toast; ícone flutuante continua aparecendo |
| B4 | Desmarcar/marcar "Iniciar com o Windows" | Valor removido/criado na chave `Run` (T19) |
| B5 | Reiniciar o `explorer.exe` | Ícone volta à bandeja |
| B6 | "Sair" | Processo termina; nenhum ícone fantasma |
| B7 | Tema claro e escuro do Windows | Ícone visível nos dois |

### DEVE
- Estar sempre visível na bandeja enquanto o app roda (ou na área de ícones ocultos, conforme o Windows).
- Refletir o estado real de "Iniciar com o Windows".
- Sobreviver ao reinício do Explorer.
- Encerrar o processo por completo em "Sair".

### NÃO DEVE
- Deixar ícone fantasma após sair.
- Desativar o ícone flutuante quando as notificações estão pausadas.
- Mostrar um estado de "Iniciar com o Windows" diferente do registro.

### Resultado esperado
Bandeja funcional, com o estado de uso visível e acesso às ações principais do MVP, sincronizada com o registro de inicialização.

## Definição de pronto
- [ ] B1–B7 aprovados.
