# ATV-35 — Internacionalização (mais idiomas)

| Campo | Valor |
|---|---|
| Fase | 3 — Extras (opcional) |
| Prioridade | Baixa |
| Estimativa | 1 dia + tradução |
| Requisitos | RNF09 |
| Seções da análise | 3.2 (RNF09), 12 (Fase 3) |
| Depende de | ATV-03 (textos isolados), ATV-30 |

## Objetivo
Adicionar inglês (e, depois, espanhol) usando os arquivos de recursos que existem desde a ATV-03.

## Escopo
**Dentro**
- `Strings.en.resx` (e `Strings.es.resx`).
- Idioma segue o do Windows por padrão; opção de escolher nas Configurações (aplicar após reiniciar é aceitável).
- Formatos de hora/data pela cultura atual (`"desde 14:32"` × `"since 2:32 PM"`).
- Pacote MSIX multilíngue (nome e descrição do manifesto por idioma, no `resources.pri`).
- Verificação automática de chaves faltando entre os `.resx` (teste unitário).

## Fase de teste

### DEVE
- Mostrar toda a interface, toasts, bandeja e instalador no idioma escolhido.
- Usar o português como *fallback* para chaves sem tradução, sem quebrar.
- Formatar horários conforme a cultura.

### NÃO DEVE
- Ter textos fixos no código ou no XAML.
- Cortar textos em botões e menus (inglês e espanhol podem ser mais longos).
- Mudar nomes de chaves de registro ou valores do JSON conforme o idioma.

### Resultado esperado
O app pode ser usado em português, inglês e espanhol sem nenhum texto faltando ou cortado.

## Definição de pronto
- [x] Teste de chaves faltando passando (`Localization/TranslatedResourcesTests`, 18/12/2026).
- [ ] Revisão visual de todas as telas em cada idioma.

## Testes manuais

> Feitos pelo usuário, porque dependem de hardware, de apps reais, de reinício do Windows ou de conferência visual; o agente não consegue executá-los. Siga a sequência na ordem e, ao concluir cada teste, troque o status: ⏳ pendente · ✅ aprovado · ❌ reprovado · ➖ não se aplica.

### Preparação
- Compile e abra o app (ou gere o pacote com `./installer/build-msix.ps1`). O teste de chaves faltando é automatizado.

### Sequência
1. **Trocar o idioma** ⏳: escolha cada idioma disponível nas Configurações (e reinicie, se pedido).
2. **Revisão visual** ⏳: para cada idioma, percorra o ícone (tooltip e painel), a bandeja, as Configurações, os toasts e o instalador. Esperado: tudo traduzido, sem textos cortados em botões e menus.
3. **Horários** ⏳: confira no tooltip e no histórico o formato da hora e da data. Esperado: o formato regional do Windows (a troca de idioma do app não muda o formato regional).
4. **Dados** ⏳: confira que o `settings.json` e o valor em `Run` não mudam de nome ao trocar de idioma.
5. **Igual ao Windows** ⏳: com "Igual ao Windows", troque o idioma de exibição do Windows (português, inglês, espanhol e um quarto idioma, como francês) e reabra o app. Esperado: o idioma correspondente, e inglês no quarto idioma.
6. **Pacote** ⏳: instale o MSIX com o Windows em inglês e em espanhol. Esperado: nome e descrição do app no Iniciar e em Configurações → Aplicativos no idioma do Windows.

## Decisões de implementação (18/12/2026)
- Português (Brasil) é o idioma neutro (`Strings.resx`) e o *fallback* de qualquer chave; `Strings.en.resx` e `Strings.es.resx` têm todas as chaves.
- "Igual ao Windows" (padrão) usa o idioma de exibição do Windows quando é português (qualquer região), inglês ou espanhol; qualquer outro idioma recebe inglês.
- Só a cultura da interface muda (`CurrentUICulture`); datas e horas seguem o formato regional do Windows (`CurrentCulture`), com formatos padrão nos `.resx` (`{0:t}`, `{0:d}`, `{0:g}`).
- A troca vale na próxima abertura do app (o texto das Configurações avisa).
- No MSIX, nome e descrição vêm de `installer/msix/Strings/<idioma>/Resources.resw` (`ms-resource:`), indexados no `resources.pri` em pt-BR, en-US e es-ES.
