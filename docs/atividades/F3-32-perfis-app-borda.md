# ATV-32 — Perfis de app para a borda (Zoom, Teams, Meet)

| Campo | Valor |
|---|---|
| Fase | 3 — Extras (opcional) |
| Prioridade | Baixa |
| Estimativa | 2–3 dias |
| Requisitos | RF15, RF16 (alvo automático) |
| Seções da análise | 4.7 (Fonte 2), 5.6.1 ("Automático + perfil de app"), 7.1 (`ShareAppHeuristics`) |
| Depende de | ATV-27 |

## Objetivo
Tentar descobrir **qual** monitor ou janela está sendo compartilhado, identificando as barras e molduras que os apps de reunião mostram durante o compartilhamento.

## Escopo
**Dentro**
- `ShareAppHeuristics` como provedor opcional, com perfis por app (arquivo de dados, não código fixo):
  - processo, classe de janela e/ou padrão de título;
  - regra de alvo (ex.: "monitor onde está a moldura do Zoom").
- Detecção com `EnumWindows` + `SetWinEventHook(EVENT_OBJECT_SHOW/HIDE, WINEVENT_OUTOFCONTEXT)`.
- Perfis **desligados por padrão**; liga-se por app nas Configurações.
- Se a heurística falhar, cair para o alvo padrão (ATV-27).
- Perfis iniciais: Zoom, Teams, Chrome/Edge (barra "Você está compartilhando").

**Fora**
- Leitura de memória ou injeção em outros processos.

## Fase de teste

### DEVE
- Posicionar a borda no monitor correto quando o perfil reconhecer a moldura do app.
- Cair para o alvo padrão sem erro quando não reconhecer.
- Funcionar com o Windows e o app em português e em inglês (ou documentar a limitação).

### NÃO DEVE
- Ficar ligado por padrão.
- Injetar código ou ler memória de outros processos.
- Quebrar o app quando o app de reunião for atualizado (falha deve ser silenciosa e registrada).

### Resultado esperado
Para os apps com perfil ligado, a borda automática aparece no monitor certo na maioria dos casos; nos demais, o comportamento padrão continua valendo.

## Definição de pronto
- [ ] Testado com as versões atuais de Zoom, Teams e Meet (Chrome/Edge), em dois idiomas.
- [ ] Tabela de compatibilidade atualizada.
