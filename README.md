# MongoDB Integration Tests — .NET 10

Projeto de referência para testes de integração entre .NET 10 e MongoDB, com foco na compatibilidade de serialização e desserialização de GUIDs.

A proposta é estabelecer uma abordagem reproduzível para identificar incompatibilidades entre as representações de GUID utilizadas pela aplicação e os documentos efetivamente armazenados no MongoDB.

---

## 1. Objetivo

Problemas relacionados à representação de GUIDs podem gerar falhas de serialização, desserialização e consultas em ambientes de HML e produção.

O MongoDB suporta diferentes representações de GUID, incluindo:

- BSON Binary Standard.
- BSON Binary CSharpLegacy.
- BSON Binary JavaLegacy.
- BSON Binary PythonLegacy.
- BSON String.

A utilização de representações diferentes entre aplicações, documentos e consultas pode resultar em incompatibilidades difíceis de identificar durante o desenvolvimento.

Este projeto tem como objetivos:

- Validar o comportamento real do MongoDB Driver.
- Identificar incompatibilidades entre representações de GUID.
- Verificar os tipos BSON efetivamente armazenados.
- Validar a recuperação dos GUIDs sem perda de identidade.
- Identificar cenários que provocam `BsonSerializationException`.
- Reproduzir cenários de incompatibilidade entre representações Binary e String.
- Estabelecer uma referência para os testes de integração utilizados pela equipe.

## 2. Stack tecnológica

| Tecnologia | Finalidade |
|---|---|
| .NET 10 | Plataforma de desenvolvimento |
| C# | Linguagem |
| MongoDB.Driver | Comunicação com MongoDB |
| MongoDB Server | Banco de dados utilizado nos testes |
| Testcontainers for .NET | Gerenciamento de containers |
| Testcontainers.MongoDb | Inicialização do MongoDB |
| xUnit | Framework de testes |
| Docker | Execução da infraestrutura de testes |

O MongoDB utilizado nos testes é uma instância real executada em container. Não são utilizados mocks ou implementações simuladas do banco de dados.

## 3. Arquitetura

O projeto utiliza Testcontainers para disponibilizar uma instância isolada do MongoDB durante a execução da suíte.

Fluxo de execução:

```text
dotnet test
     |
     v
xUnit
     |
     v
MongoDbFixture
     |
     v
Testcontainers
     |
     v
MongoDB Container
     |
     v
MongoDB.Driver
     |
     v
Serialização / Desserialização BSON
     |
     v
Assertivas dos testes
```

### 3.1. Isolamento dos testes

A estratégia adotada consiste em:

- Um container MongoDB compartilhado pela classe de testes.
- Um MongoClient compartilhado pela fixture.
- Um banco de dados exclusivo por teste.
- Remoção do banco ao finalizar cada teste.
- Ausência de dependência entre a ordem de execução dos testes.

Essa abordagem reduz o custo de inicialização da infraestrutura sem compartilhar documentos entre cenários independentes.

## 4. Representações de GUID no MongoDB

O MongoDB representa GUIDs utilizando BSON Binary ou BSON String.

### 4.1. Standard

Representação recomendada para novas aplicações.

```csharp
[BsonGuidRepresentation(GuidRepresentation.Standard)]
public Guid Id { get; set; }
```

Características:

- BSON Binary.
- Subtype 4.
- Representação UUID Standard.
- Interoperabilidade entre diferentes linguagens e drivers.

### 4.2. CSharpLegacy

Representação legada utilizada historicamente pelo driver C#.

```csharp
[BsonGuidRepresentation(GuidRepresentation.CSharpLegacy)]
public Guid Id { get; set; }
```

Características:

- BSON Binary.
- Subtype 3.
- Ordem de bytes legada do C#.
- Pode apresentar incompatibilidade com GUIDs armazenados em outras representações Legacy.

### 4.3. JavaLegacy e PythonLegacy

Também utilizam BSON Binary subtype 3, mas possuem convenções próprias de ordenação dos bytes.

É importante destacar que o subtype 3, isoladamente, não identifica qual representação Legacy foi utilizada.

### 4.4. String

Representação textual do GUID.

```csharp
[BsonRepresentation(BsonType.String)]
public Guid Id { get; set; }
```

Características:

- BSON String.
- GUID armazenado em formato textual.
- Não utiliza BSON Binary.
- Exige compatibilidade entre o formato textual armazenado e o serializador utilizado.

### 4.5. Unspecified

Representação não definida.

```csharp
new GuidSerializer(GuidRepresentation.Unspecified);
```

O driver não possui informação suficiente para serializar um GUID como BSON Binary nesse contexto.

Uma tentativa de serialização pode provocar:

```text
MongoDB.Bson.BsonSerializationException:
GuidSerializer cannot serialize a Guid when GuidRepresentation is Unspecified.
```

Esse cenário é importante porque permite identificar configurações ausentes ou inconsistentes.

## 5. Cenários de testes

A suíte foi organizada para validar os comportamentos mais relevantes relacionados à compatibilidade de GUIDs.

### 5.1. Standard GUID

**Objetivo:** validar a gravação e recuperação de um GUID utilizando a representação Standard.

Validações:

- Inserção no MongoDB.
- Recuperação pelo MongoDB.Driver.
- Igualdade entre GUID original e recuperado.
- Tipo BSON Binary.
- Subtype 4.
- Representação Standard.

Resultado esperado: sucesso.

### 5.2. CSharpLegacy GUID

**Objetivo:** validar documentos que utilizam a representação histórica do driver C#.

Validações:

- Inserção utilizando CSharpLegacy.
- Recuperação utilizando a mesma representação.
- Igualdade do GUID original e recuperado.
- Tipo BSON Binary.
- Subtype 3.
- Representação CSharpLegacy.

Resultado esperado: sucesso quando gravação e leitura utilizam a mesma representação.

### 5.3. String GUID

**Objetivo:** validar GUIDs armazenados como BSON String.

Validações:

- Inserção como string.
- Recuperação pelo modelo tipado.
- Igualdade entre GUID original e recuperado.
- Tipo BSON String.
- Conteúdo textual do identificador.

Resultado esperado: sucesso.

### 5.4. Unspecified GUID

**Objetivo:** demonstrar o comportamento do driver quando não existe representação definida para serialização de GUID.

Validações:

- Criação de GuidSerializer com representação Unspecified.
- Tentativa de serialização.
- Verificação da exceção lançada.

Resultado esperado:

`BsonSerializationException`.

### 5.5. Incompatibilidade Standard x CSharpLegacy

**Objetivo:** demonstrar o comportamento de desserialização quando um documento armazenado em CSharpLegacy é lido por um modelo configurado para Standard.

Validações:

- Inserção de documento BSON bruto.
- Utilização de GUID Binary Legacy.
- Leitura através de um modelo configurado para Standard.
- Verificação do comportamento do serializador.

Resultado esperado: incompatibilidade de representação detectada pelo driver.

Observação: a exceção específica deve ser validada de acordo com o cenário e a versão do MongoDB.Driver. Não se deve assumir que toda incompatibilidade entre representações produz `BsonSerializationException`.

## 6. Estrutura do projeto

```text
MongoDB.GuidCompatibility.POC/
│
├── Documents/
│   ├── GuidDocument.cs
│   ├── LegacyGuidDocument.cs
│   └── StringGuidDocument.cs
│
├── Repositories/
│   └── GuidRepository.cs
│
└── tests/
    └── MongoDB.GuidCompatibility.POC.Tests/
        │
        ├── Fixtures/
        │   ├── MongoDbFixture.cs
        │   └── MongoTestDatabase.cs
        │
        └── GuidRepositoryIntegrationTests.cs
```

## 7. Pré-requisitos

Para executar o projeto localmente, são necessários:

- .NET 10 SDK.
- Docker Desktop ou Docker Engine.
- Docker em execução.
- Acesso à internet para restauração dos pacotes e download da imagem MongoDB, quando necessário.

Verificar o SDK:

```powershell
dotnet --list-sdks
```

Verificar o Docker:

```powershell
docker version
docker info
```

## 8. Executando os testes

Na raiz da solução:

### Restaurar dependências

```powershell
dotnet restore
```

### Executar todos os testes

```powershell
dotnet test
```

O Testcontainers será responsável por:

1. Inicializar o container MongoDB.
2. Disponibilizar a connection string.
3. Permitir a execução dos testes.
4. Encerrar o container ao finalizar a fixture.

Não é necessário instalar um servidor MongoDB diretamente na máquina.

### Executar um teste específico

Exemplo:

```powershell
dotnet test --filter "FullyQualifiedName~Standard_guid"
```

Executar os testes relacionados a CSharpLegacy:

```powershell
dotnet test --filter "FullyQualifiedName~CSharpLegacy"
```

Executar o cenário Unspecified:

```powershell
dotnet test --filter "FullyQualifiedName~Unspecified"
```

Listar os testes disponíveis:

```powershell
dotnet test --list-tests
```

## 9. Configuração da versão do MongoDB

Por padrão, o projeto utiliza:

```text
mongo:8.0
```

A imagem pode ser configurada por variável de ambiente:

```powershell
$env:MONGODB_IMAGE = "mongo:8.0"
dotnet test
```

Para reproduzir os ambientes superiores, recomenda-se utilizar a mesma versão do MongoDB Server utilizada em HML e produção.

As versões devem ser fixadas e controladas, evitando a utilização de `latest`.

## 10. Boas práticas para GUIDs

A padronização recomendada para novos desenvolvimentos é utilizar:

```csharp
[BsonGuidRepresentation(GuidRepresentation.Standard)]
public Guid Id { get; set; }
```

Recomendações:

1. Definir explicitamente a representação dos GUIDs nos modelos persistidos.
2. Evitar depender de configurações globais implícitas.
3. Não misturar representações Standard, Legacy e String sem uma estratégia definida.
4. Garantir que filtros e consultas utilizem a representação compatível com os documentos.
5. Validar os tipos BSON efetivamente armazenados.
6. Preservar testes de compatibilidade para documentos históricos.
7. Avaliar a migração dos documentos Legacy antes de alterar a representação de uma coleção existente.

**Importante:** alterar a representação configurada no modelo não converte automaticamente os documentos existentes no MongoDB.

Uma migração de CSharpLegacy para Standard deve considerar a leitura utilizando a representação original e a gravação utilizando a nova representação, com validação da identidade dos GUIDs.

## 11. Cuidados com filtros e consultas

Um detalhe importante identificado durante a implementação está relacionado à utilização de coleções tipadas como `BsonDocument`.

Exemplo:

```csharp
var rawCollection = database
    .GetCollection<BsonDocument>("guid_documents");
```

Nesse contexto, não se deve presumir que o driver herdará a representação configurada no modelo C#.

Ao construir filtros BSON manualmente, a representação precisa ser explícita.

Exemplo Standard:

```csharp
var binaryId = new BsonBinaryData(
    id,
    GuidRepresentation.Standard);

var filter = Builders<BsonDocument>.Filter.Eq(
    "_id",
    binaryId);
```

Exemplo CSharpLegacy:

```csharp
var binaryId = new BsonBinaryData(
    id,
    GuidRepresentation.CSharpLegacy);

var filter = Builders<BsonDocument>.Filter.Eq(
    "_id",
    binaryId);
```

Esse cuidado é necessário para evitar falhas de serialização durante a construção de consultas.

## 12. Integração com CI/CD

A proposta é executar os testes de integração automaticamente durante o pipeline.

Fluxo sugerido:

```text
Pull Request
     |
     v
Restore
     |
     v
Build
     |
     v
Start MongoDB Container
     |
     v
Run Integration Tests
     |
     v
Publish Test Results
     |
     v
Pipeline Success / Failure
```

O agente de CI precisa ter Docker disponível e permissão para iniciar containers.

Os testes devem ser executados antes da aprovação do Pull Request.

## 13. Critérios para adoção do padrão

O padrão poderá ser adotado pela equipe quando:

- Todos os cenários de GUID estiverem automatizados.
- Os testes Standard, CSharpLegacy e String passarem.
- O cenário Unspecified demonstrar a exceção esperada.
- O comportamento de incompatibilidade entre representações estiver documentado.
- A versão do MongoDB utilizada for compatível com HML e produção.
- A suíte puder ser executada localmente e no CI/CD.
- Os testes forem independentes e reproduzíveis.

## 14. Referências oficiais

- MongoDB C# Driver — GUID Serialization:  
  https://www.mongodb.com/docs/drivers/csharp/current/serialization/guids/

- MongoDB C# Driver — Serialization:  
  https://www.mongodb.com/docs/drivers/csharp/current/serialization/

- MongoDB C# Driver — Compatibility:  
  https://www.mongodb.com/docs/drivers/compatibility/

- Testcontainers for .NET — MongoDB:  
  https://dotnet.testcontainers.org/modules/mongodb/

- Testcontainers for .NET:  
  https://dotnet.testcontainers.org/

- xUnit:  
  https://xunit.net/

---

## 15. Conclusão

Este projeto demonstra como utilizar MongoDB real em testes automatizados de integração, reproduzindo cenários de compatibilidade entre diferentes representações de GUID.

A proposta é utilizar essa estrutura como referência para os projetos da equipe, antecipando incompatibilidades que poderiam aparecer somente em HML ou produção.

Mais do que verificar se um documento foi inserido e recuperado, a suíte busca garantir que os identificadores persistidos mantenham sua representação e identidade ao longo de todo o ciclo de gravação e leitura.

**Objetivo final:** reduzir incidentes relacionados à serialização e desserialização BSON e estabelecer uma estratégia consistente de persistência de GUIDs nas aplicações .NET.