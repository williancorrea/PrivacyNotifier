# ATV-07 — `ProcessValidator`: descartar entradas "presas"

| Campo | Valor |
|---|---|
| Fase | 1 — MVP |
| Prioridade | Alta |
| Estimativa | 1 dia |
| Requisitos | RF01, RF02 (sem falsos positivos), critério de aceite "inclusive quando o app é encerrado à força" |
| Seções da análise | 4.5 (entrada presa), 10 (falsos positivos), 11.1 (T07) |
| Depende de | ATV-05, resultado do P7 da ATV-01 |

## Objetivo
Evitar que o ícone fique aceso para sempre quando um app trava ou é morto com `LastUsedTimeStop = 0`, conferindo se existe processo vivo para cada entrada ativa.

## Escopo
**Dentro**
- Win32 (`NonPackaged`): existe processo rodando com aquele caminho de imagem?
- Empacotados: existe processo cujo *package family name* corresponde à subchave?
- Cache do snapshot de processos por leitura (uma enumeração por ciclo, não uma por entrada).
- Política para processos inacessíveis (elevados/protegidos).

**Fora**
- Obter PID exato do uso (isso vem do WASAPI na ATV-22).

## Tarefas
- [ ] Enumerar processos e obter o caminho com `OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION)` + `QueryFullProcessImageName` (funciona sem admin para a maioria dos processos).
- [ ] Para empacotados: `GetPackageFamilyName` no *handle* do processo e comparação com o nome da subchave.
- [ ] Comparação de caminhos sem diferenciar maiúsculas/minúsculas e normalizada (`Path.GetFullPath`).
- [ ] Política: se o processo existe mas não pode ser inspecionado (acesso negado), **considerar vivo** (falso positivo é menos grave que falso negativo num indicador de privacidade).
- [ ] Entradas de HKLM de serviços (`svchost.exe`, etc.): validar pelo caminho normalmente.
- [ ] Integrar ao `CapabilityAccessProvider` via `IProcessValidator`.
- [ ] Testes unitários com `IProcessInspector` falso.

## Notas técnicas
- `Process.MainModule.FileName` lança `Win32Exception` para processos elevados quando o app roda sem admin, e é lento. Preferir `QueryFullProcessImageName`.
- O polling de segurança (ATV-06) é o que detecta o processo morto, já que o registro não muda. Por isso o T07 aceita até ~5 s.

## Fase de teste

### Cenários
| # | Ação | Esperado |
|---|---|---|
| V1 | Entrada ativa com processo vivo (fake) | Mantida |
| V2 | Entrada ativa sem processo (fake) | Descartada |
| V3 | Processo vivo, acesso negado (fake) | Mantida |
| V4 | Caminho com maiúsculas diferentes | Mantida |
| V5 | Pacote com processo do mesmo *family name* | Mantida |
| V6 | Real: abrir app Câmera e matar pelo Gerenciador de Tarefas | Ícone/estado some em ≤ 5 s (T07) |
| V7 | Real: Chrome com Meet, matar o Chrome | Some em ≤ 5 s |
| V8 | 200+ processos rodando | Validação completa em < 50 ms |

### DEVE
- Descartar entradas cujo processo não existe mais.
- Manter entradas de processos que existem mas não podem ser inspecionados.
- Fazer uma única enumeração de processos por ciclo de leitura.
- Funcionar sem administrador.

### NÃO DEVE
- Usar `Process.MainModule` como mecanismo principal.
- Descartar um uso legítimo por causa de diferença de maiúsculas ou de formato do caminho.
- Abrir processos com permissões além de `PROCESS_QUERY_LIMITED_INFORMATION`.
- Lançar exceção para o provedor por falha em um processo específico.

### Resultado esperado
Ao matar à força um app que usa câmera ou microfone, o estado volta a "sem uso" em até ~5 s, sem afetar usos legítimos, inclusive de apps elevados.

## Definição de pronto
- [ ] V1–V8 aprovados.
- [ ] Política de "acesso negado = vivo" documentada no código.
