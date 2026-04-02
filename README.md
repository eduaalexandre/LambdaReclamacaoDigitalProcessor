# LambdaReclamacaoDigitalProcessor

Worker de ingestão do canal digital do sistema bancário de gestão de
reclamações. Consome mensagens da fila SQS `fila-recepcao-digital`,
constrói a entidade `Reclamacao` via Rich Domain Model, persiste no
DynamoDB e publica o evento `reclamacao.recebida` no EventBridge.

Faz parte de um sistema maior documentado no SDD — Sistema de
Reclamações Bancárias. Este repositório cobre exclusivamente o
REQ-A Canal Digital, conforme especificado em `docs/specs/REQ-A.md`.

---

## Estrutura do Repositório
LambdaReclamacaoDigitalProcessor/ ├── docs/ │ ├── templates/ │ │ └── SPEC_TEMPLATE.md ← Template obrigatório para todas as Specs │ └── specs/ │ └── REQ-A.md ← Spec e Plan aprovados do canal digital │ ├── src/ │ └── ReclamacaoDigitalProcessor/ │ ├── Function.cs ← Entry point Lambda (Humble Object) │ ├── Startup.cs ← Configuração de DI │ │ │ ├── Application/ │ │ ├── Commands/ │ │ │ ├── ProcessarReclamacaoDigitalCommand.cs │ │ │ └── ProcessarReclamacaoDigitalCommandHandler.cs │ │ └── Interfaces/ │ │ ├── IReclamacaoRepository.cs │ │ ├── IProtocoloRepository.cs │ │ └── IEventPublisher.cs │ │ │ ├── Domain/ │ │ ├── Entities/ │ │ │ └── Reclamacao.cs ← Rich Domain Model │ │ ├── ValueObjects/ │ │ │ ├── Reclamante.cs │ │ │ ├── Classificacao.cs │ │ │ └── RespostaAtendente.cs │ │ ├── Enums/ │ │ │ ├── StatusReclamacao.cs │ │ │ ├── CanalReclamacao.cs │ │ │ └── CategoriaReclamacao.cs │ │ └── Exceptions/ │ │ ├── DomainException.cs │ │ └── TransicaoStatusInvalidaException.cs │ │ │ └── Infrastructure/ │ ├── DynamoDB/ │ │ ├── ReclamacaoRepository.cs │ │ ├── ProtocoloRepository.cs │ │ └── DynamoDbMapper.cs │ ├── EventBridge/ │ │ └── EventBridgePublisher.cs │ └── Sqs/ │ └── DigitalSqsMessage.cs │ ├── tests/ │ └── ReclamacaoDigitalProcessor.Tests/ │ ├── Application/ │ │ └── ProcessarReclamacaoDigitalCommandHandlerTests.cs │ ├── Domain/ │ │ └── ReclamacaoTests.cs │ └── Infrastructure/ │ └── ReclamacaoRepositoryTests.cs │ ├── .github/ │ └── workflows/ │ └── deploy.yml ← Pipeline CI/CD — executa na branch main │ ├── template.yaml ← AWS SAM — infraestrutura da Lambda └── README.md ← Este arquivo

---

## Pré-requisitos

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [AWS SAM CLI](https://docs.aws.amazon.com/serverless-application-model/latest/developerguide/install-sam-cli.html)
- [AWS CLI](https://aws.amazon.com/cli/) configurado com credenciais válidas
- [ReportGenerator](https://github.com/danielpalme/ReportGenerator) instalado globalmente

Instalar o ReportGenerator globalmente:


bash
Copiar

dotnet tool install -g dotnet-reportgenerator-globaltool




---

## Rodando os Testes Localmente

Executar a suíte completa com coleta de cobertura:


bash
Copiar

dotnet test --collect:"XPlat Code Coverage"




Gerar o relatório HTML de cobertura:


bash
Copiar

reportgenerator \
  -reports:"**/coverage.cobertura.xml" \
  -targetdir:"coveragereport" \
  -reporttypes:Html




Abrir o relatório gerado:


bash
Copiar

open coveragereport/index.html        # macOS
start coveragereport/index.html       # Windows
xdg-open coveragereport/index.html   # Linux




A cobertura mínima exigida é de **90% de linhas e branches** em todos
os namespaces. O pipeline de CI/CD falha automaticamente se esse
threshold não for atingido.

---

## Build e Deploy Local via SAM

Empacotar a Lambda:


bash
Copiar

sam build




Fazer deploy apontando para sua conta AWS:


bash
Copiar

sam deploy \
  --stack-name lambda-reclamacao-digital-processor \
  --region us-east-1 \
  --capabilities CAPABILITY_IAM \
  --no-confirm-changeset \
  --no-fail-on-empty-changeset




---

## Pipeline de CI/CD

O pipeline executa automaticamente em todo push na branch `main`.

As três etapas executadas em sequência são: build e testes com
verificação de cobertura mínima de 90% — o pipeline falha aqui se o
threshold não for atingido e nenhuma etapa seguinte é executada;
empacotamento via `sam build` com runtime `dotnet8`; e deploy via
`sam deploy` na stack `lambda-reclamacao-digital-processor`.

### Secrets obrigatórios no repositório GitHub

Antes do primeiro deploy, configure os seguintes secrets em
**Settings → Secrets and variables → Actions** no repositório:

| Secret                | Descrição                                              |
|-----------------------|--------------------------------------------------------|
| `AWS_ACCESS_KEY_ID`   | Access Key da conta AWS de destino do deploy           |
| `AWS_SECRET_ACCESS_KEY` | Secret Key correspondente ao Access Key              |
| `AWS_REGION`          | Região AWS de destino — ex: `us-east-1`               |

> ⛔ Nenhuma credencial AWS deve aparecer no código, no `template.yaml`
> ou no histórico do git. Qualquer commit contendo credenciais deve ser
> tratado como incidente de segurança — rotacionar as chaves imediatamente.

---

## Metodologia

Este repositório segue a metodologia SDD com fluxo sequencial
obrigatório: Research → Spec → Plan → Implement.

Toda alteração de escopo começa por uma atualização da Spec em
`docs/specs/REQ-A.md`, aprovada explicitamente antes de qualquer
implementação. O template base para novas Specs está em
`docs/templates/SPEC_TEMPLATE.md`.

Em caso de conflito entre qualquer arquivo deste repositório e o SDD,
o SDD prevalece.

---

## Decisões Arquiteturais

As decisões que governam este repositório estão registradas nos ADRs
do SDD. Os ADRs relevantes para esta frente são ADR-01, ADR-02,
ADR-04, ADR-08, ADR-11, ADR-12 e ADR-15.

Nenhuma decisão coberta por ADR deve ser alterada sem abertura formal
de novo ADR no SDD.