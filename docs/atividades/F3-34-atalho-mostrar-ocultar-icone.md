# ATV-34 — Atalho global para mostrar ou ocultar o ícone

| Campo | Valor |
|---|---|
| Fase | 3 — Extras (opcional) |
| Prioridade | Baixa |
| Estimativa | 0,5 dia |
| Requisitos | Novo (12, Fase 3) |
| Seções da análise | 5.5, 12 |
| Depende de | ATV-14, ATV-28 |

## Objetivo
Permitir ocultar ou reexibir o ícone flutuante por atalho de teclado, reaproveitando o `HotkeyService`.

## Escopo
**Dentro**
- Novo atalho configurável (sem padrão, ou sugestão `Ctrl+Alt+I`).
- Ação: alterna "Ocultar até o próximo uso" (mesma regra da ATV-14) — o ícone volta sozinho no próximo uso.
- Exibir o atalho nas Configurações e no menu da bandeja.

## Fase de teste

### DEVE
- Ocultar e reexibir o ícone com qualquer app em foco.
- Fazer o ícone reaparecer no próximo uso, mesmo que o usuário esqueça.
- Detectar conflito com o atalho da borda e com outros apps.

### NÃO DEVE
- Desligar a detecção ou os toasts (só esconde o ícone).
- Esconder o ícone para sempre.
- Usar *hook* de teclado de baixo nível.

### Resultado esperado
O usuário tira o ícone do caminho temporariamente com um atalho, sem perder o aviso do próximo uso.

## Definição de pronto
- [ ] Cenários acima verificados.
