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
- [x] Cenários acima encerrados, incluindo retenção com datas simuladas. Decisão do usuário em 27/12/2026.
- [x] Seção 9 da análise e o "Sobre" atualizados para refletir a opção (17/12/2026; também a 1.3 e o exemplo da 8.1).

## Testes manuais

> Feitos pelo usuário, porque dependem de hardware, de apps reais, de reinício do Windows ou de conferência visual; o agente não consegue executá-los. Siga a sequência na ordem e, ao concluir cada teste, troque o status: ⏳ pendente · ✅ aprovado · ❌ reprovado · ➖ não se aplica · ☑️ encerrado pelo usuário em 27/12/2026, sem resultado individual registrado.

### Preparação
- Compile e abra o app. A retenção com datas simuladas é coberta por teste automatizado.

### Sequência
1. **Desligado por padrão** ☑️: numa instalação nova, use a câmera. Esperado: nenhum arquivo de histórico criado.
2. **Registro dos usos** ☑️: ligue o histórico, abra e feche o app Câmera e grave no Gravador de Som. Esperado: os dois usos no histórico, com início e fim.
3. **Apagar** ☑️: use **Apagar histórico**. Esperado: a lista fica vazia e o arquivo é apagado.
4. **Desligar** ☑️: desligue a opção e use a câmera de novo. Esperado: o app pergunta se apaga o histórico já guardado e nada novo é gravado.
5. **Janela** ☑️: com alguns usos registrados, abra o histórico pela bandeja ("Histórico", só visível com a opção ligada) e pelas Configurações ("Abrir histórico"). Esperado: filtros por dia ("Hoje" no dia atual), dispositivo e app funcionando; fim e duração corretos; o tema segue o claro/escuro do Windows.
