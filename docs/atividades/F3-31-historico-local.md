# ATV-31 — Histórico local opcional ("quem usou a câmera hoje")

| Campo | Valor |
|---|---|
| Fase | 3 — Extras (opcional) |
| Prioridade | Baixa |
| Estimativa | 1,5 dia |
| Requisitos | Novo (fora do escopo do MVP — 1.3) |
| Seções da análise | 1.3 (fora do escopo), 9 ("não guarda histórico"), 12 (Fase 3) |
| Depende de | ATV-09, ATV-19 |

## Objetivo
Oferecer, **só se o usuário ligar**, um histórico local das sessões de uso (app, dispositivo, início, fim), para responder "quem usou a câmera hoje?".

## Escopo
**Dentro**
- Opção "Guardar histórico local" **desligada por padrão** (mantém a promessa da seção 9 para quem não ligar).
- Registro por transição: `{ kind, appId, displayName, startUtc, endUtc }`.
- Armazenamento local em `%APPDATA%\CamMicIndicator\history.jsonl` (ou SQLite, se for preciso filtrar muito).
- Retenção configurável (7 / 30 / 90 dias), com limpeza automática.
- Janela "Histórico" com filtro por dia, dispositivo e app.
- Botão "Apagar histórico".
- Desligar a opção pergunta se apaga o histórico existente.

**Fora**
- Exportar ou enviar o histórico para qualquer lugar.

## Fase de teste

### DEVE
- Ficar desligado por padrão.
- Registrar início e fim de cada uso enquanto ligado.
- Respeitar a retenção configurada.
- Apagar tudo quando o usuário pedir.

### NÃO DEVE
- Gravar nada com a opção desligada.
- Sair da máquina (rede, nuvem, sincronização).
- Crescer sem limite.
- Registrar conteúdo de áudio, vídeo ou tela — só metadados.

### Resultado esperado
Usuários que querem auditoria têm um histórico simples e local; os demais continuam com um app que não guarda nada.

## Definição de pronto
- [ ] Cenários acima verificados, incluindo retenção com datas simuladas.
- [ ] Seção 9 da análise e o "Sobre" atualizados para refletir a opção.
