# !spec REQ-A — Lambda Reclamacao Digital Processor

> ⛔ ATENÇÃO AGENTE: Nenhuma seção deste arquivo pode ser omitida ou removida.
> Em caso de conflito entre este arquivo e o SDD, o SDD prevalece.
> Nenhuma implementação ocorre sem o Plan da seção 9 aprovado explicitamente.

---

## 1. Objetivo

Processar mensagens enfileiradas na `fila-recepcao-digital`, construir a
entidade `Reclamacao` com o Rich Domain Model, persistir no DynamoDB com
status `Recebida` e publicar o evento `reclamacao.recebida` no EventBridge.

Esta Spec cobre exclusivamente o Lambda Reclamacao Digital Processor.
O Lambda Intake Handler é tratado como dependência externa com contrato
definido na seção 3 deste arquivo.

Está fora do escopo desta frente: classificação automática (REQ-B),
exposição via portal interno (REQ-C), integração com sistema legado (REQ-D)
e monitoramento de SLA (REQ-E).

---

## 2. Contexto e Dependências

O Lambda Intake Handler é responsável por validar o token JWT via Lambda
Authorizer, validar o contrato do payload recebido do sistema cliente,
gerar o `ReclamacaoId` como UUID v4, e enfileirar a mensagem na
`fila-recepcao-digital`. O Processor consome essa fila e assume que o
UUID já existe na mensagem — ele nunca gera um novo identificador.

### 2.1 Dependências obrigatórias antes da implementação

- [ ] Fila SQS `fila-recepcao-digital` provisionada com
      `VisibilityTimeout=30s`, `MaxReceiveCount=3` e DLQ associada
- [ ] Tabela DynamoDB provisionada com o schema da seção 11.5 do SDD,
      incluindo GSI-01 e GSI-02
- [ ] Item de contador atômico provisionado com
      `PK=CONTADOR#PROTOCOLO` e `SK=ANO#{YYYY}`
- [ ] EventBridge custom bus configurado com schema registry
      apontando para o schema de `reclamacao.recebida` da seção 10.2 do SDD
- [ ] Lambda Intake Handler produzindo mensagens na `fila-recepcao-digital`
      com o contrato definido na seção 3 deste arquivo

### 2.2 ADRs que governam esta frente

| ADR    | Decisão relevante para esta frente                                         |
|--------|----------------------------------------------------------------------------|
| ADR-01 | Lambda escolhido sobre ECS Fargate para workers de ingestão                |
| ADR-02 | SQS como buffer entre ingestão e processamento                             |
| ADR-04 | DynamoDB como store operacional com locking otimista via campo Version      |
| ADR-08 | CPF obrigatório — propagado pelo sistema autenticado de origem             |
| ADR-11 | Contador atômico no DynamoDB via UpdateItem ADD para geração de Protocolo  |
| ADR-12 | EventBridge como barramento de eventos central                             |
| ADR-15 | Canal digital como endpoint de integração autenticada server-to-server     |

---

## 3. Contrato de Entrada

Mensagem consumida da `fila-recepcao-digital`, produzida pelo
Lambda Intake Handler. O `ReclamacaoId` é sempre gerado pelo
Intake Handler antes de enfileirar — o Processor nunca o gera.

```csharp
public record DigitalSqsMessage(
    Guid   ReclamacaoId,      // UUID v4 gerado pelo Intake Handler
    string NomeCompleto,      // Obrigatório — recebido do sistema cliente
    string Email,             // Obrigatório — propagado pelo sistema autenticado
    string Cpf,               // Obrigatório — propagado pelo sistema autenticado
    string? Telefone,         // Opcional — omitido se não informado
    string TextoReclamacao    // Obrigatório — texto livre, máx 5000 chars
);
```

---

## 4. Contrato de Saída

### 4.1 Eventos publicados no EventBridge

Conforme schema canônico da seção 10.2 do SDD. Nenhum campo pode ser
adicionado, removido ou renomeado sem ADR registrado.

```csharp
// Conforme schema canônico da seção 10.2 do SDD
public record ReclamacaoRecebidaEvent(
    Guid           ReclamacaoId,     // Mesmo UUID recebido da fila SQS
    string         Canal,            // Sempre "Digital" nesta frente
    string         NomeReclamante,   // Nome completo normalizado
    string         Cpf,              // Formato: "000.000.000-00"
    string         Email,            // Formato RFC 5321
    string         TextoReclamacao,  // Texto sanitizado — máx 5000 chars
    string         Status,           // Sempre "Recebida" neste evento
    DateTimeOffset RecebidoEm        // UTC
);
```

### 4.2 Persistência no DynamoDB

Item persistido conforme modelagem canônica da seção 11.5 do SDD.
Campos escritos nesta frente:

| Atributo         | Valor                                          |
|------------------|------------------------------------------------|
| PK               | `RECLAMACAO#{ReclamacaoId}`                    |
| SK               | `METADATA`                                     |
| Protocolo        | Formato `YYYY-NNNNN` — gerado via ADR-11       |
| Canal            | `Digital`                                      |
| Status           | `Recebida`                                     |
| StatusGrupo      | `ATIVO`                                        |
| NomeReclamante   | Nome completo normalizado                      |
| Email            | Lowercase + trim                               |
| Cpf              | Formato `000.000.000-00`                       |
| Telefone         | Opcional — omitido se não informado            |
| TextoReclamacao  | Texto sanitizado conforme seção 5 passo [4]    |
| RecebidoEm       | ISO 8601 UTC                                   |
| PrazoSLA         | `RecebidoEm + 10 dias corridos` — ISO 8601 UTC |
| Version          | `1` — locking otimista via ADR-04              |

### 4.3 Outros contratos de saída

Não aplicável a esta frente.

---

## 5. Fluxo Feliz
SQS fila-recepcao-digital | ▼ [1] Deserializar SQSEvent Extrair DigitalSqsMessage do corpo da mensagem SQS | ▼ [2] Validar campos obrigatórios ReclamacaoId, NomeCompleto, Email, Cpf, TextoReclamacao Falha → lançar exceção de validação antes de qualquer operação de infraestrutura | ▼ [3] Verificar idempotência GetItem PK=RECLAMACAO#{ReclamacaoId} Item já existe → encerrar com sucesso (idempotência legítima) Item não existe → prosseguir | ▼ [4] Normalizar e sanitizar dados NomeCompleto → trim + title case Email → lowercase + trim Cpf → formato "000.000.000-00" TextoReclamacao → trim nas bordas, colapso de quebras de linha consecutivas para uma única, remoção de caracteres de controle (\0, \r, \t) | ▼ [5] Gerar Protocolo via contador atômico (ADR-11) UpdateItem ADD 1 no Sequencial PK=CONTADOR#PROTOCOLO / SK=ANO#{YYYY} Formatar como "{YYYY}-{Sequencial:D5}" | ▼ [6] Construir entidade Reclamacao via Rich Domain Model RecebidoEm = DateTimeOffset.UtcNow PrazoSLA = RecebidoEm + 10 dias corridos Status = Recebida Version = 1 Canal = Digital | ▼ [7] Persistir no DynamoDB PutItem com ConditionExpression: attribute_not_exists(PK) Campos conforme seção 4.2 | ▼ [8] Publicar ReclamacaoRecebidaEvent no EventBridge Schema conforme seção 4.1 e seção 10.2 do SDD | ▼ [9] Retornar com sucesso SQS deleta a mensagem automaticamente

---

## 6. Fluxos de Exceção

### 6.1 Payload inválido — campo obrigatório ausente ou nulo

**Condição:** Um ou mais campos obrigatórios do `DigitalSqsMessage`
estão ausentes ou nulos após deserialização.

**Comportamento:** O Lambda lança exceção de validação antes de qualquer
operação de infraestrutura. A mensagem não é confirmada. Retry não vai
resolver — o payload é estruturalmente inválido.

**Destino:** Após `MaxReceiveCount=3`, vai para DLQ. Alarme CloudWatch
é acionado via SNS.

### 6.2 ReclamacaoId já existe — idempotência legítima no GetItem

**Condição:** O `GetItem` retorna um item existente com o mesmo
`ReclamacaoId`. A mensagem SQS foi entregue mais de uma vez pelo
mecanismo at-least-once.

**Comportamento:** O Processor encerra com sucesso sem nenhuma escrita
adicional. Nenhum evento é publicado.

**Destino:** Encerrar com sucesso. SQS deleta a mensagem normalmente.

### 6.3 ConditionalCheckFailedException no PutItem

**Condição:** O item foi criado por outra invocação concorrente entre
o `GetItem` e o `PutItem`.

**Comportamento:** Idêntico ao cenário 6.2 — idempotência legítima.
O Processor encerra com sucesso.

**Destino:** Encerrar com sucesso. SQS deleta a mensagem normalmente.

### 6.4 Falha ao gerar Protocolo — DynamoDB indisponível no contador

**Condição:** O `UpdateItem` do contador atômico lança exceção de
infraestrutura.

**Comportamento:** Exceção de infraestrutura propagada. A mensagem
não é confirmada. SQS aplica backoff com `VisibilityTimeout=30s`.

**Destino:** Retry automático pelo SQS. Após `MaxReceiveCount=3`,
vai para DLQ com alarme CloudWatch.

### 6.5 Falha na persistência da entidade — DynamoDB indisponível no PutItem

**Condição:** O `PutItem` da entidade lança exceção de infraestrutura
após o protocolo já ter sido gerado.

**Comportamento:** O protocolo gerado é perdido com gap na sequência.
Gap é aceito conforme ADR-11 — unicidade importa, não continuidade.
Exceção de infraestrutura propagada. Mensagem não confirmada.

**Destino:** Retry automático pelo SQS. Após `MaxReceiveCount=3`,
vai para DLQ com alarme CloudWatch.

### 6.6 Falha na publicação do evento no EventBridge

**Condição:** A entidade já foi persistida no DynamoDB. A publicação
no EventBridge falha por indisponibilidade.

**Comportamento:** Exceção propagada. Mensagem não confirmada. No
retry seguinte, o `GetItem` encontra o item existente e o fluxo de
idempotência do cenário 6.2 encerra com sucesso — sem reescrever o
DynamoDB e sem republicar o evento. Limitação arquitetural conhecida:
sem Outbox Pattern não há garantia de exatamente uma publicação.
Troca aceita explicitamente conforme ADR-12.

**Destino:** Retry automático pelo SQS. Se o retry cair no fluxo de
idempotência, encerra com sucesso. Caso contrário, após
`MaxReceiveCount=3`, vai para DLQ com alarme CloudWatch.

---

## 7. Design Patterns Aplicados

| Pattern            | Onde é aplicado                                     | Justificativa                                                                                  |
|--------------------|-----------------------------------------------------|------------------------------------------------------------------------------------------------|
| Rich Domain Model  | `Reclamacao.cs` — entidade de domínio               | Encapsula invariantes e transições de status. Nenhum serviço externo manipula propriedades diretamente. Tabela 11.4 do SDD é a fonte de verdade. |
| Command Handler    | `ProcessarReclamacaoDigitalCommandHandler.cs`        | Um caso de uso, um handler, uma responsabilidade. Orquestra todos os passos sem lógica no entry point. |
| Repository Pattern | `IReclamacaoRepository`, `IProtocoloRepository`     | Abstrai o DynamoDB. O handler nunca acessa o SDK da AWS diretamente. Garante testabilidade via mock. |
| Adapter Pattern    | `IEventPublisher` / `EventBridgePublisher`          | Abstrai o SDK do EventBridge. Única classe que conhece o mecanismo de publicação.              |
| Humble Object      | `Function.cs`                                       | Entry point burro. Deserializa o `SQSEvent`, resolve o handler via DI e delega. Zero lógica de negócio. |

---

## 8. Estrutura de Diretórios
src/ ReclamacaoDigitalProcessor/ Function.cs ← Entry point Lambda (Humble Object) Startup.cs ← Configuração de DI

Application/
  Commands/
    ProcessarReclamacaoDigitalCommand.cs
    ProcessarReclamacaoDigitalCommandHandler.cs
  Interfaces/
    IReclamacaoRepository.cs
    IProtocoloRepository.cs
    IEventPublisher.cs

Domain/
  Entities/
    Reclamacao.cs                    ← Rich Domain Model
  ValueObjects/
    Reclamante.cs
    Classificacao.cs
    RespostaAtendente.cs
  Enums/
    StatusReclamacao.cs
    CanalReclamacao.cs
    CategoriaReclamacao.cs
  Exceptions/
    DomainException.cs
    TransicaoStatusInvalidaException.cs

Infrastructure/
  DynamoDB/
    ReclamacaoRepository.cs
    ProtocoloRepository.cs
    DynamoDbMapper.cs
  EventBridge/
    EventBridgePublisher.cs
  Sqs/
    DigitalSqsMessage.cs             ← Contrato de entrada desserializado
tests/ ReclamacaoDigitalProcessor.Tests/ Application/ ProcessarReclamacaoDigitalCommandHandlerTests.cs Domain/ ReclamacaoTests.cs Infrastructure/ ReclamacaoRepositoryTests.cs

.github/ workflows/ deploy.yml ← Pipeline CI/CD (TASK-A.9)

template.yaml ← AWS SAM — infraestrutura da Lambda README.md ← Comandos locais e secrets do CI/CD

---

## 9. Plan — Tasks Atômicas

> ⛔ ATENÇÃO AGENTE: O comando !implement só é válido após esta seção
> estar preenchida e aprovada explicitamente. Não avance para a próxima
> Task sem confirmar que a atual passou nos testes com cobertura mínima
> de 90%.

### TASK-A.1 — Estrutura do projeto e configuração de DI

Criar o projeto `ReclamacaoDigitalProcessor` com a estrutura de
diretórios exata definida na seção 8. Configurar o `Startup.cs` com
o container de DI registrando todas as interfaces e implementações.
Configurar o `Function.cs` como Humble Object que deserializa o
`SQSEvent` e delega ao handler. Nenhuma lógica de negócio nesta
task — apenas scaffolding e wiring.

**Critério de conclusão:** Projeto compila, DI resolve todas as
dependências, `Function.cs` delega corretamente ao handler mockado.

### TASK-A.2 — Domain Model: enums, Value Objects e entidade Reclamacao

Implementar os enums `StatusReclamacao`, `CanalReclamacao` e
`CategoriaReclamacao` conforme seção 11.3 do SDD. Implementar os
Value Objects `Reclamante`, `Classificacao` e `RespostaAtendente`
conforme seção 11.2 com suas validações internas. Implementar a
entidade `Reclamacao` com todas as propriedades da seção 11.1, as
invariantes `EstaEncerrada`, `SlaEmRisco` e `SlaViolado`, e o método
`TransicionarStatus` validando a tabela 11.4 e lançando
`TransicaoStatusInvalidaException` para transições inválidas.

**Critério de conclusão:** Testes cobrem todas as transições válidas
da tabela 11.4, todas as tentativas de transição inválida lançam
exceção de domínio, e todos os Value Objects rejeitam dados inválidos.
Cobertura mínima de 90% no namespace `Domain`.

### TASK-A.3 — Interfaces de infraestrutura e contrato de entrada SQS

Definir as interfaces `IReclamacaoRepository`, `IProtocoloRepository`
e `IEventPublisher` no namespace `Application/Interfaces`. Implementar
o record `DigitalSqsMessage` com todos os campos do contrato de entrada
definido na seção 3. Nenhuma implementação concreta nesta task —
apenas contratos.

**Critério de conclusão:** Interfaces compilam, `DigitalSqsMessage`
deserializa corretamente um payload JSON de exemplo com campos
obrigatórios e opcionais, incluindo `Telefone` ausente.

### TASK-A.4 — Command e CommandHandler: fluxo feliz

Implementar o record `ProcessarReclamacaoDigitalCommand` com os campos
vindos do `DigitalSqsMessage`. Implementar o
`ProcessarReclamacaoDigitalCommandHandler` cobrindo o fluxo feliz
completo conforme seção 5: validação de campos obrigatórios,
verificação de idempotência via `IReclamacaoRepository`, normalização
dos dados, geração de protocolo via `IProtocoloRepository`, construção
da entidade `Reclamacao` via Rich Domain Model, persistência via
`IReclamacaoRepository`, e publicação do evento via `IEventPublisher`.

**Critério de conclusão:** Teste unitário do fluxo feliz passa com
todas as dependências mockadas. Handler orquestra os passos na ordem
exata da seção 5. Cobertura mínima de 90% no handler.

### TASK-A.5 — CommandHandler: todos os fluxos de exceção

Cobrir no handler todos os fluxos de exceção definidos na seção 6:
payload inválido com campo obrigatório ausente (6.1), idempotência
legítima detectada no `GetItem` (6.2), `ConditionalCheckFailedException`
no `PutItem` tratada como idempotência (6.3), falha de infraestrutura
no contador de protocolo (6.4), falha de infraestrutura na persistência
da entidade (6.5), e falha na publicação do evento no EventBridge com
comportamento de idempotência no retry (6.6).

**Critério de conclusão:** Cada fluxo de exceção tem pelo menos um
teste unitário dedicado. Nenhum teste acessa infraestrutura real.
Cobertura mínima de 90% no handler incluindo branches de exceção.

### TASK-A.6 — Implementações de infraestrutura: DynamoDB

Implementar `ReclamacaoRepository` com os métodos `GetByIdAsync` para
verificação de idempotência e `PutAsync` com
`ConditionExpression: attribute_not_exists(PK)`. Implementar
`ProtocoloRepository` com o `UpdateItem ADD` via contador atômico
conforme seção 11.6 do SDD. Implementar `DynamoDbMapper` para
conversão bidirecional entre a entidade `Reclamacao` e o
`Dictionary<string, AttributeValue>`, cobrindo todos os campos da
seção 11.5 incluindo campos opcionais e o campo `Version`.

**Critério de conclusão:** Testes unitários com DynamoDB mockado via
interface do SDK. Mapper cobre todos os campos da seção 11.5 sem
omissões. Cobertura mínima de 90% no namespace `Infrastructure/DynamoDB`.

### TASK-A.7 — Implementação de infraestrutura: EventBridge

Implementar `EventBridgePublisher` construindo o `PutEventsRequest`
com o schema exato do evento `reclamacao.recebida` definido na seção
10.2 do SDD. O `Source`, `DetailType` e o shape do `Detail` devem ser
idênticos ao schema canônico. Nenhum campo extra ou renomeado é enviado
ao barramento.

**Critério de conclusão:** Teste unitário verifica que o payload
enviado ao EventBridge corresponde ao schema da seção 10.2. SDK do
EventBridge mockado via interface. Cobertura mínima de 90% no
namespace `Infrastructure/EventBridge`.

### TASK-A.8 — Configuração de cobertura e validação final

Configurar o Coverlet no projeto de testes com threshold de 90% de
linhas e branches. Configurar o `ReportGenerator` para geração de
relatório HTML local. Adicionar o comando de verificação de cobertura
no `README.md`. Executar a suíte completa e confirmar que todos os
fluxos definidos na Spec têm cobertura.

**Critério de conclusão:** `dotnet test --collect:"XPlat Code Coverage"`
retorna cobertura igual ou superior a 90% em todos os namespaces.
Nenhum teste falha. Relatório HTML gerado sem erros.

### TASK-A.9 — Pipeline de CI/CD

Criar o workflow `.github/workflows/deploy.yml` configurado para
executar exclusivamente em push na branch `main`. O pipeline executa
em três etapas sequenciais: build e testes com verificação de cobertura
mínima de 90% — pipeline falha aqui se o threshold não for atingido;
empacotamento via `sam build` com runtime `dotnet8`; e deploy via
`sam deploy` apontando para a stack `lambda-reclamacao-digital-processor`.

Criar o `template.yaml` do SAM declarando a função Lambda com runtime
`dotnet8`, trigger SQS apontando para a `fila-recepcao-digital` com
`BatchSize: 1` e `VisibilityTimeout=30s`, e permissões IAM mínimas:
`dynamodb:GetItem`, `dynamodb:PutItem` e `dynamodb:UpdateItem` na
tabela de reclamações e no contador de protocolo, e
`events:PutEvents` no EventBridge custom bus.

As credenciais AWS são lidas dos secrets do repositório
`AWS_ACCESS_KEY_ID`, `AWS_SECRET_ACCESS_KEY` e `AWS_REGION` —
nunca hardcoded no arquivo de workflow.

**Critério de conclusão:** Push na branch `main` dispara o workflow,
todas as três etapas passam com sucesso, a Lambda é deployada na conta
AWS com o handler e a trigger SQS configurados corretamente. Nenhuma
credencial aparece no código ou no histórico do git.

---

## 10. Política de Testes

> Esta seção é transversal a todas as frentes e não pode ser alterada
> por decisão de frente. Alterações nesta política exigem novo ADR.

A cobertura mínima exigida é de **90% de linhas e branches** para todo
o código desta frente. O agente não avança para a próxima Task sem que
a cobertura do escopo implementado atinja esse threshold.

**Regras obrigatórias:**

Nenhum teste unitário pode depender de infraestrutura real. Toda
integração com serviços externos — DynamoDB, EventBridge, SQS, SES,
Amazon Bedrock, Textract e quaisquer outros serviços AWS — é
obrigatoriamente abstraída por interfaces e mockada via Moq.
Testes de integração real não fazem parte do escopo deste ciclo.

Os fluxos que devem ter cobertura garantida são: o fluxo feliz
completo, todos os fluxos de exceção da seção 6, todas as transições
de status válidas da tabela 11.4 do SDD, e todas as tentativas de
transição inválida que devem lançar exceção de domínio.

**Tooling padrão:**

| Ferramenta      | Finalidade                                   |
|-----------------|----------------------------------------------|
| xUnit           | Estrutura de testes                          |
| Moq             | Mocks de interfaces de infraestrutura        |
| Coverlet        | Coleta de cobertura de código                |
| ReportGenerator | Geração de relatório HTML local de cobertura |

**Comando de verificação local:**


bash
Copiar

dotnet test --collect:"XPlat Code Coverage" && \
reportgenerator \
  -reports:"**/coverage.cobertura.xml" \
  -targetdir:"coveragereport" \
  -reporttypes:Html




---

## 11. Definition of Done

> A frente está concluída somente quando TODAS as condições abaixo
> forem verdadeiras e aprovadas explicitamente pelo responsável humano.

- [ ] O fluxo feliz completo da seção 5 está implementado e funcional
      end-to-end.
- [ ] Todos os fluxos de exceção da seção 6 estão implementados e
      cobertos por testes dedicados.
- [ ] A cobertura mínima de 90% de linhas e branches está atingida em
      todos os namespaces, verificada pelo Coverlet.
- [ ] Nenhum teste acessa infraestrutura real — DynamoDB, EventBridge
      e SQS são mockados via interfaces.
- [ ] Os contratos de entrada e saída estão em conformidade com as
      seções 10 e 11 do SDD — nenhum campo adicionado, removido ou
      renomeado sem ADR registrado.
- [ ] As transições de status da entidade `Reclamacao` respeitam
      integralmente a tabela 11.4 do SDD.
- [ ] O pipeline de CI/CD executa com sucesso na branch `main` —
      build, testes com cobertura e deploy passam sem erros.
- [ ] Nenhuma credencial AWS aparece no código ou no histórico do git.