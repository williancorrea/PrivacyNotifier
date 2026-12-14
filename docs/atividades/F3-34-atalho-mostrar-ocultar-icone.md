# ATV-34 — `HotkeyService` e atalho global para mostrar ou ocultar o ícone

| Campo | Valor |
|---|---|
| Fase | 3 — Extras (opcional) |
| Prioridade | Baixa |
| Estimativa | 1 dia |
| Requisitos | Novo (12, Fase 3) |
| Seções da análise | 5.5, 12 |
| Depende de | ATV-14 |

## Objetivo
Permitir ocultar ou reexibir o ícone flutuante por um atalho global de teclado, configurável.

> O `HotkeyService` era da ATV-28 (atalho da borda), cancelada junto com a borda em 14/12/2026. Ele passou para esta atividade.

## Escopo
**Dentro**
- `HotkeyService`: `RegisterHotKey` numa janela de mensagens (`HwndSource` oculto) com `MOD_NOREPEAT`.
- Novo atalho configurável (sem padrão, ou sugestão `Ctrl+Alt+I`) e opção "Sem atalho".
- Ação: alterna "Ocultar até o próximo uso" (mesma regra da ATV-14) — o ícone volta sozinho no próximo uso.
- Campo de captura de atalho nas Configurações (pressionar a combinação desejada).
- Exibir o atalho nas Configurações e no menu da bandeja.
- Falha ao registrar (atalho já em uso por outro app) → aviso nas Configurações e na bandeja, sem quebrar o app.

## Tarefas
- [ ] Serviço `IHotkeyService.Register(id, gesture, callback)`.
- [ ] Parser e formatação de `"Ctrl+Alt+I"`.
- [ ] Re-registrar ao alterar a configuração; `UnregisterHotKey` ao sair.
- [ ] Bloquear combinações reservadas (ex.: só uma tecla sem modificador, `Win+L`).

## Fase de teste

### Cenários
| # | Ação | Esperado |
|---|---|---|
| H1 | Pressionar o atalho com o ícone visível | Ícone oculto até o próximo uso |
| H2 | Pressionar de novo | Ícone volta |
| H3 | Atalho pressionado com outro app em foco | Funciona; o foco não muda |
| H4 | Trocar para `Ctrl+Shift+F12` | Novo atalho funciona; o antigo não |
| H5 | Escolher um atalho já usado por outro app | Aviso claro; app continua funcionando |
| H6 | Manter a tecla pressionada | Um único disparo (`MOD_NOREPEAT`) |
| H7 | "Sem atalho" | Nenhum atalho registrado |
| H8 | Ocultar pelo atalho e iniciar um novo uso | Ícone reaparece |

### DEVE
- Ocultar e reexibir o ícone com qualquer app em foco.
- Fazer o ícone reaparecer no próximo uso, mesmo que o usuário esqueça.
- Informar quando o atalho não puder ser registrado.
- Liberar o atalho ao sair do app.

### NÃO DEVE
- Desligar a detecção ou os toasts (só esconde o ícone).
- Esconder o ícone para sempre.
- Usar *hook* de teclado de baixo nível (`WH_KEYBOARD_LL`) — parece *keylogger* para antivírus (riscos, seção 10).
- Registrar combinações sem modificador.
- Roubar o foco ao disparar.

### Resultado esperado
O usuário tira o ícone do caminho temporariamente com um atalho, sem perder o aviso do próximo uso e sem interferir em outros apps.

## Definição de pronto
- [ ] H1–H8 aprovados.
