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
- Ampliação (26/12/2026): mais 24 idiomas, 27 no total, com árabe e hebraico da direita para a esquerda.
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
- Cortar textos em botões e menus (alemão, húngaro e russo, por exemplo, são mais longos).
- Mudar nomes de chaves de registro ou valores do JSON conforme o idioma.

### Resultado esperado
O app pode ser usado em qualquer um dos 27 idiomas sem nenhum texto faltando ou cortado.

## Definição de pronto
- [x] Teste de chaves faltando passando (`Localization/TranslatedResourcesTests`, 18/12/2026; em todos os idiomas desde 26/12/2026).
- [x] 24 idiomas novos no app, no pacote e na ficha da Store (26/12/2026).
- [ ] Revisão das traduções por falantes nativos (feitas por IA).
- [ ] Revisão visual de todas as telas em cada idioma.

## Testes manuais

> Feitos pelo usuário, porque dependem de hardware, de apps reais, de reinício do Windows ou de conferência visual; o agente não consegue executá-los. Siga a sequência na ordem e, ao concluir cada teste, troque o status: ⏳ pendente · ✅ aprovado · ❌ reprovado · ➖ não se aplica · ☑️ encerrado pelo usuário em 27/12/2026, sem resultado individual registrado.

### Preparação
- Compile e abra o app (ou gere o pacote com `./installer/build-msix.ps1`). O teste de chaves faltando é automatizado.

### Sequência
1. **Trocar o idioma** ☑️: escolha cada idioma disponível nas Configurações (e reinicie, se pedido).
2. **Revisão visual** ☑️: para cada idioma, percorra o ícone (tooltip e painel), a bandeja, as Configurações, os toasts e o instalador. Esperado: tudo traduzido, sem textos cortados em botões e menus.
3. **Horários** ☑️: confira no tooltip e no histórico o formato da hora e da data. Esperado: o formato regional do Windows (a troca de idioma do app não muda o formato regional).
4. **Dados** ☑️: confira que o `settings.json` e o valor em `Run` não mudam de nome ao trocar de idioma.
5. **Igual ao Windows** ☑️: com "Igual ao Windows", troque o idioma de exibição do Windows (por exemplo português, francês, chinês tradicional e um idioma sem tradução, como grego) e reabra o app. Esperado: o idioma correspondente, e inglês no idioma sem tradução.
6. **Pacote** ☑️: instale o MSIX com o Windows em inglês e em outros idiomas do pacote. Esperado: nome e descrição do app no Iniciar e em Configurações → Aplicativos no idioma do Windows.
7. **Direita para a esquerda** ☑️: em árabe e em hebraico, abra as Configurações, o histórico, o painel do ícone, os menus (ícone, bandeja e app do painel) e uma pergunta (ex.: "Forçar encerramento..."). Esperado: tudo espelhado, inclusive a barra de título, com o ícone flutuante igual ao dos outros idiomas.

## Decisões de implementação (18/12/2026)
- Português (Brasil) é o idioma neutro (`Strings.resx`) e o *fallback* de qualquer chave; `Strings.en.resx` e `Strings.es.resx` têm todas as chaves.
- "Igual ao Windows" (padrão) usa o idioma de exibição do Windows quando é português (qualquer região), inglês ou espanhol; qualquer outro idioma recebe inglês.
- Só a cultura da interface muda (`CurrentUICulture`); datas e horas seguem o formato regional do Windows (`CurrentCulture`), com formatos padrão nos `.resx` (`{0:t}`, `{0:d}`, `{0:g}`).
- A troca vale na próxima abertura do app (o texto das Configurações avisa).
- No MSIX, nome e descrição vêm de `installer/msix/Strings/<idioma>/Resources.resw` (`ms-resource:`), indexados no `resources.pri`.

## Ampliação para 27 idiomas (26/12/2026)
- Idiomas novos: alemão, árabe, chinês simplificado e tradicional, coreano, dinamarquês, finlandês, francês, hebraico, holandês, húngaro, indonésio, italiano, japonês, norueguês (bokmål), polonês, português (Portugal), romeno, russo, sueco, tcheco, turco, ucraniano e vietnamita.
- **As traduções foram feitas por IA, sem revisão de falantes nativos.** Convém revisá-las antes de divulgar cada idioma.
- "Igual ao Windows": o português de qualquer região que não seja o Brasil recebe o texto de Portugal (antes recebia o brasileiro); o chinês é escolhido pela escrita ou pela região (Taiwan, Hong Kong e Macau = tradicional); as duas formas do norueguês recebem o bokmål.
- Os nomes dos idiomas, sempre escritos no próprio idioma, ficam só em `LanguageNames.resx`, fora dos arquivos traduzidos.
- Direita para a esquerda: `InterfaceCulture` espelha as janelas e os menus, e `MessageDialog` as caixas de mensagem. O ícone flutuante não muda.
- Textos longos: as opções das Configurações quebram em mais de uma linha, e a janela do histórico e suas colunas ficaram mais largas.
- Conferência automática feita nesta data, com um programa descartável que abriu as Configurações (600 e 480 px de largura), o histórico e o painel nos 27 idiomas: nenhum texto cortado. Ela não cobre menus, caixas de mensagem, toasts nem a barra de título.

## Como acrescentar um idioma
1. Copie `Strings.en.resx` para `Strings.<idioma>.resx` e traduza os valores, com as mesmas chaves e marcadores.
2. Acrescente o código do idioma em `AppLanguages.Choices` (Core), o nome dele em `LanguageNames.resx` e o código em `SatelliteResourceLanguages` (`CamMicIndicator.App.csproj`).
3. No pacote, crie `installer/msix/Strings/<idioma>/Resources.resw` e declare o idioma em `<Resources>` do `AppxManifest.xml`.
4. Crie a ficha da Store em `docs/loja/fichas/`.
