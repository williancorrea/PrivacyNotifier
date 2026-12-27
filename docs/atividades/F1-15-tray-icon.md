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

## Tarefas
- [x] Integrar H.NotifyIcon.Wpf e criar `TrayIconViewModel`.
- [x] Ícones `.ico` multirresolução (16, 20, 24, 32 px) para os estados (`tools/TrayIcons/make_tray_icons.py`).
- [x] "Pausar notificações": estado **só em memória** (decisão de 15/12/2026; cada abertura do app começa com as notificações ligadas). Fica no `TrayIconViewModel.IsPaused` e também desenha a marca de pausa no ícone flutuante; o `NotificationService` (ATV-17) vai lê-lo.
- [ ] Ligar "Iniciar com o Windows" ao `StartupService`, refletindo o estado **real** — o item fica **desabilitado** até a ATV-16 (decisão de 15/12/2026).
- [x] Tratar `TaskbarCreated` (o H.NotifyIcon recria o ícone sozinho).
- [x] Encerramento limpo em "Sair" (parar provedores, salvar configurações, `Dispose` do ícone).
- "Configurações" fica desabilitado até a ATV-19.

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
- [x] B1–B7 encerrados (B1–B3 e B5–B7 ✅; B4 fica para a ATV-16). Decisão do usuário em 27/12/2026.

## Testes manuais

> Feitos pelo usuário, porque dependem de hardware, de apps reais, de reinício do Windows ou de conferência visual; o agente não consegue executá-los. Siga a sequência na ordem e, ao concluir cada teste, troque o status: ⏳ pendente · ✅ aprovado · ❌ reprovado · ➖ não se aplica · ☑️ encerrado pelo usuário em 27/12/2026, sem resultado individual registrado.

### Preparação
- Compile o app. Abra o Editor do Registro (`regedit`) em `HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run` para o B4.

### Sequência
1. **B1 — Ícone na bandeja** ✅: abra o app. Esperado: o ícone aparece na bandeja (talvez dentro da seta `^` de ícones ocultos).
2. **B2 — Uso da câmera** ✅: abra o app Câmera. Esperado: o ícone da bandeja muda e o tooltip mostra o app. Feche a Câmera.
3. **B3 — Pausar notificações** ✅ (1ª rodada ❌: marca de pausa longe do círculo, janela com 136 px de largura; corrigido e aprovado no reteste; toasts refeitos na ATV-17): no menu da bandeja, marque **Pausar notificações** e grave no Gravador de Som. Esperado: nenhum toast, mas o ícone flutuante aparece (com a marca de pausa) e o tooltip da bandeja ganha a linha "Notificações pausadas". Desmarque ao final. Os toasts só chegam na ATV-17; lá o B3 é refeito.
4. **B4 — Iniciar com o Windows** ☑️ (adiado para a ATV-16: feito no passo 7 dos testes manuais dela): desmarque **Iniciar com o Windows** e atualize o `regedit` (`F5`); depois marque de novo. Esperado: o valor `CamMicIndicator` some e volta.
5. **B5 — Reiniciar o Explorer** ✅: no Gerenciador de Tarefas, clique com o botão direito em **Windows Explorer** → **Reiniciar**. Esperado: o ícone volta à bandeja.
6. **B7 — Tema** ✅: em **Configurações → Personalização → Cores**, alterne entre claro e escuro. Esperado: o ícone fica visível nos dois.
7. **B6 — Sair** ✅: menu da bandeja → **Sair**. Esperado: o processo termina e nenhum ícone fantasma fica na bandeja (passe o mouse sobre ela).
