# Saas Storage Service

One solution with four projects targeting .NET 10:

- `API`: HTTP endpoints, application startup, and configuration.
- `Application`: use cases and interfaces for external services and persistence.
- `Domain`: entities and business rules, without references to other projects.
- `Infrastructure`: implementations of Application interfaces; database code belongs in `Persistence/`.

Project references:

```text
API            -> Application, Infrastructure
Application    -> Domain
Infrastructure -> Application, Domain
Domain         -> (none)
```

Each layer owns its service registration in `DependencyInjection.cs`. The API composes them in `Program.cs`:

```csharp
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
```

`AddApplication()` registers MediatR and discovers request/notification handlers in the Application assembly. `AddInfrastructure()` validates the TiDB configuration and registers `AppDbContext` with a scoped lifetime. Domain does not require a DI registration file.

MediatR 15.0.0 is installed in Application. Its license key can be supplied using `MEDIATR_LICENSE_KEY`, following the [MediatR license documentation](https://www.nuget.org/packages/MediatR/). No key is stored in source code.

Hot Chocolate 16.8.2 is installed in API. The GraphQL endpoint and Nitro IDE are available at `/graphql`. Both root resolver classes live in `API/Graphql/graphql.cs`: `graphql` exposes the `inquerydocuments` query, and `Mutation` exposes the `createdocument` mutation. `Program.cs` registers them with `AddQueryType<graphql>().AddMutationType<Mutation>()`.

The documents example follows `GraphQL Query -> ISender -> BaseHandler.Handle -> Document.List.Handler.HandleAsync -> IDocumentRepository -> DocumentRepository -> AppDbContext`:

```graphql
query {
  inquerydocuments(request: { userId: 1, page: 1, pageSize: 20 }) {
    responseMessage
    status
    errorCode
    data {
      id
      userId
      title
      category
      description
      fileName
      mimeType
      fileSize
      createdAt
      updatedAt
    }
  }
}
```

Create document metadata using the same `/graphql` endpoint:

```graphql
mutation {
  createdocument(request: {
    userId: 1
    title: "Invoice"
    category: "Finance"
    description: "March invoice"
    fileName: "invoice.pdf"
    objectKey: "documents/invoice.pdf"
    bucketName: "documents"
    mimeType: "application/pdf"
    fileSize: 128
  }) {
    responseMessage
    status
    errorCode
    data {
      id
      userId
      title
      category
      description
      fileName
      mimeType
      fileSize
      createdAt
      updatedAt
    }
  }
}
```

This mutation registers metadata for a file already stored in the supplied bucket/object key; it does not upload or verify the file in object storage. `description` is optional, `fileSize` is a nonnegative byte count (zero-byte files are allowed), and `userId` must be positive. Required text fields reject blank values and enforce the existing column limits: title 150, category 50, file name 255, object key 512, bucket name 63, and MIME type 100 characters. Description is limited to 65,535 UTF-8 bytes to fit the `text` column.

The handler calls `Validations.Validate` in `Application/Service/Mutations/Document/Create/validations.cs` before calling the repository. Validation returns a specific message for the failing rule. For example, a title longer than 150 characters returns `status: false`, `responseMessage: "title must not exceed 150 characters."`, `errorCode: "ssmf-400-1005"`, and `data: null`. A blank title uses the same error code with `responseMessage: "title is required."`. Values exactly at the field limits are accepted.

The create feature lives in `Application/Service/Mutations/Document/Create/`. The resolver sends its `Command` to MediatR, the handler validates it, and `IDocumentRepository.CreateDocumentAsync` inserts it using EF Core. The database generates the ID and timestamps. Success returns `status: true`, message `Document created successfully.`, and the saved `DocumentResponse`. The existing unique bucket/object key constraint rejects duplicate storage locations, including soft-deleted rows; the mutation returns `ssmf-409-1012` with null data. Unexpected database errors propagate through GraphQL. Create responses use `data.createdocument` and exclude bucket names and object keys.

`BaseHandler<TRequest, TData>` lives in `Application/Common/Handlers/` and implements MediatR's `IRequestHandler<TRequest, BaseResponse<TData>>`. Its public `Handle` method checks for null requests and cancellation, then calls the derived handler's protected `HandleAsync` and forwards the returned `BaseResponse<TData>` unchanged. It catches `ArgumentOutOfRangeException` from validation and returns an error response. Unexpected system exceptions and cancellation propagate. MediatR discovers the concrete handler through its inherited interface; the abstract base does not need separate DI registration.

`BaseResponse<T>` lives in `Application/Responses/` and contains `ResponseMessage`, boolean `Status`, nullable `Data`, and nullable `ErrorCode`. Handlers return `BaseResponse<T>.Success(data, responseMessage)` or `BaseResponse<T>.Error(responseMessage, statusCode, errorNumber)` without needing a local try/catch. Success defaults to message `"Success"`, status `true`, and no error code, including an empty document list. Error has status `false`, default/null data, and code `ssmf-{statusCode}-{errorNumber}`. The generic error defaults to `ssmf-400-1000`. BaseHandler preserves custom messages and explicit error codes from the handler rather than wrapping them as success.

Document validation codes are stable identifiers for error types, numbered sequentially rather than generated per request:

All predefined error messages and their status/error numbers are centralized in `Application/Common/Erros/Errors.cs`, grouped by resolver: `Errors.InqueryDocuments` belongs to `Query.inquerydocuments`, and `Errors.CreateDocument` belongs to `Mutation.createdocument`. Callers use factories such as `Errors.InqueryDocuments.InvalidPage()` and `Errors.CreateDocument.TitleTooLong()`. Infrastructure configuration exceptions use constants under `Errors.Configuration`. Validation rules remain in their validators/handlers; the existing response messages and error codes are preserved.

| Code | Meaning |
| --- | --- |
| `ssmf-400-1001` | Invalid userId |
| `ssmf-400-1002` | Invalid page |
| `ssmf-400-1003` | Invalid pageSize |
| `ssmf-400-1004` | Calculated offset is too large |
| `ssmf-400-1005` | Missing/blank title or title exceeds 150 characters |
| `ssmf-400-1006` | Missing/blank category or category exceeds 50 characters |
| `ssmf-400-1007` | Missing/blank fileName or fileName exceeds 255 characters |
| `ssmf-400-1008` | Missing/blank objectKey or objectKey exceeds 512 characters |
| `ssmf-400-1009` | Missing/blank bucketName or bucketName exceeds 63 characters |
| `ssmf-400-1010` | Missing/blank mimeType or mimeType exceeds 100 characters |
| `ssmf-400-1011` | Description exceeds 65,535 UTF-8 bytes |
| `ssmf-409-1012` | Bucket/object key already registered |

Select `errorCode` in GraphQL to receive it. The numeric status in the code classifies the application error; business error envelopes are still returned through the normal GraphQL response.

These fields live under GraphQL's standard outer `data.inquerydocuments` object. Validation failures now produce `status: false`, a readable `responseMessage`, and `data: null` inside the normal GraphQL response. Invalid GraphQL syntax/fields still use GraphQL's `errors` collection; unexpected system failures are not disguised as validation errors. The resolver only calls `sender.Send(request, cancellationToken)`.

The documents feature lives in `Application/Service/Query/Document/List/`: `Query.cs` defines the MediatR request, its fields, and default pagination values; `Handler.cs` defines `Handler : BaseHandler<Query, IReadOnlyList<DocumentResponse>>`. Its `HandleAsync` validates the request, calls the repository, and returns `BaseResponse<IReadOnlyList<DocumentResponse>>.Success(documents)`. `API/Graphql/graphql.cs` imports the Application feature namespace using a normal `using`, accepts `Query request`, and passes it directly to `ISender.Send`, without aliases or repeated business parameters. Its resolver class is named `graphql`, distinct from the Application request named `Query`; its GraphQL schema name is explicitly `Query`. Clients use `inquerydocuments(request: { ... })`.

The repository interface is in `Application/Interface/` and its implementation in `Infrastructure/Persistence/Repository/`. The response uses an Application DTO and excludes bucket names and object keys.

The query returns active documents for the requested user, ordered by ID descending. `userId` must be greater than zero, `page` defaults to 1 and must be positive, and `pageSize` defaults to 20 with a range of 1-100. The handler calculates the database offset as `(page - 1) * pageSize`; requests exceeding the supported offset range return a validation error. Invalid arguments return an error base response with `status: false`, the validation message, and `data: null`. Clients must use `page` and `pageSize` in place of the previous offset-based arguments.

This is a development example without authentication. The client-supplied `userId` selects the document owner and is not an authorization check; add authenticated ownership checks before exposing document queries or mutations to untrusted clients.

Build from the solution directory:

The repository's `NuGet.Config` uses nuget.org for these public packages, so restore does not depend on a machine-specific private feed.

```sh
dotnet build saas-storage-service.slnx
```

Run the MSTest unit tests from the solution directory:

```sh
dotnet test SaasStorage.UnitTest/SaasStorage.UnitTest.csproj
```

`SaasStorage.UnitTest` targets .NET 10 and is included in the solution, so its tests also appear in Visual Studio Test Explorer and run with `dotnet test saas-storage-service.slnx`. Tests cover response factories and error codes, base handler result forwarding and exception/cancellation behavior, document handler validation and page-to-offset conversion, create metadata mapping and field limits, conflict responses, and repository insertion/filtering/projection. Handler tests use a small repository stub; repository tests use EF Core InMemory. No API startup, configuration files, credentials, network access, or TiDB connection is required for these tests. InMemory checks do not exercise MySQL duplicate-key exceptions or database-generated timestamps.

Copy the configuration template for the environment you want to run. For Development:

```powershell
Copy-Item API/appsettings.example.json API/appsettings.Development.json
```

For Production, copy the template to `API/appsettings.Production.json` instead. Configure `ConnectionStrings:TiDb` in the local environment file:

```json
{
  "ConnectionStrings": {
    "TiDb": "Server=<host>;Port=4000;Database=<database>;User ID=<user>;Password=<password>;SslMode=VerifyFull"
  }
}
```

The Development and Production environment files are ignored by Git to keep database credentials out of source control. Only the template is committed. ASP.NET Core automatically loads `appsettings.json` and `appsettings.{Environment}.json`; environment variables and command-line configuration take precedence. Local environment files are included in build and publish output. The connection string can also be supplied through `ConnectionStrings__TiDb` without creating an environment file.

Infrastructure enforces TLS certificate and hostname verification. `Persistence/Context/AppDbContext.cs` exposes `Documents`, mapped to the existing `documents` table by `DocumentConfiguration`. The `Document` entity stays in Domain; EF Core and the MySQL provider stay in Infrastructure. Repositories can receive `AppDbContext` through constructor injection.

The mapping preserves unsigned integer columns, string lengths, nullable timestamps, indexes, and the unique bucket/object key constraint. `updated_at` is generated by the existing database `ON UPDATE CURRENT_TIMESTAMP` definition. No migration or schema creation runs automatically.

Start the API:

```sh
dotnet run --project API/SaasStorage.API.csproj --launch-profile http
```

Run using the Production configuration in PowerShell:

```powershell
$env:DOTNET_ENVIRONMENT = 'Production'
dotnet run --project API/SaasStorage.API.csproj --no-launch-profile
```

The HTTP launch profile selects Development. Use `--no-launch-profile` when choosing the environment explicitly.

The API listens on `http://localhost:5071`. In Development, the OpenAPI document is available at `/openapi/v1.json`.

In Development, `GET /health/db` runs a read-only `SELECT 1` against the configured database. It returns HTTP 200 with `Healthy` on success or HTTP 503 with `Unhealthy` on a database connection failure. It does not create or modify tables.

With the API running, verify connectivity in PowerShell:

```powershell
./tests/Test-DatabaseConnection.ps1
```

Validate the GraphQL endpoint, documents query, create mutation schema and validation, and parallel resolver scopes (these checks do not insert documents):

```powershell
./tests/Test-GraphQL.ps1
```

Use `-ExpectedStatus Unhealthy` to verify the failure response when testing an unavailable database. The configured database must already exist; application startup does not create it or run migrations.

Validate the documents mapping against the live database from the solution directory:

```sh
dotnet run --project tests/SaasStorage.PersistenceChecks
```

The checks first verify BaseHandler success/error forwarding, validation error conversion, and propagation of cancellation and system errors, then exercise document filtering and pagination with an in-memory test database. Live checks validate scoped context registration, column types, nullability, string lengths, indexes, and the MediatR documents query. They load the environment-specific configuration, defaulting to Development when no environment is selected, and support `ConnectionStrings__TiDb` overrides. They do not print document values or change the live schema or data.

In Visual Studio, open `saas-storage-service.slnx` and select `SaasStorage.API` as the startup project.

The root `Jenkinsfile` builds on the local Linux Jenkins Docker controller with the Pipeline and Git plugins. The controller image needs `libicu76` and `zip`; the .NET 10 SDK is installed on first build into the persistent Jenkins home under `tools/dotnet10`. The job reads `Jenkinsfile` from branch `main` of this repository and runs restore, Release build, unit tests, and API publish.

Open `http://localhost:8080/job/saas-storage-service/` and select **Build Now**. Successful builds archive `artifacts/saas-storage-service-api.zip` and `artifacts/tests/tests.trx`, downloadable from the build page. The ZIP contains the framework-dependent API publish output and requires the ASP.NET Core 10 runtime to run. Configure the database through environment variables or a local environment configuration file at deployment time; build artifacts do not contain local database credentials. Jenkins retains ten build records and artifacts from the last five builds. Local Jenkins setup files and credentials are excluded from Git under `.jenkins-local/`.
