---
paths:
  - "PersonManager.*/**"
  - "PersonManager.slnx"
---

# 아키텍처 (Clean Architecture)

## 계층과 참조

| 계층 | 프로젝트 | 역할 | 참조 |
|---|---|---|---|
| Presentation | `PersonManager.Api` | Minimal API Endpoints, Endpoint Filter, ExceptionHandler, Program.cs | Application (Infrastructure 는 DI 조립만) |
| Infrastructure | `PersonManager.Infrastructure` | AppDbContext, Configurations, Seeds, Migrations, Unit of Work·Repository 구현, Gridify 매퍼, 실행 시간 로깅 프록시 | Application |
| Application | `PersonManager.Application` | 유스케이스: Service, Unit of Work·Repository 인터페이스, DTO, Mappings, 검증, 예외, `[LogExecutionTime]` | Domain |
| Domain | `PersonManager.Domain` | Entity, Enum, 불변식(규칙)과 도메인 계산, DomainException | 없음 |

```
Presentation ──► Application ──► Domain
     ┆                ▲
     ┆ DI 조립        │
     └┄┄┄┄┄► Infrastructure
```

- 의존은 안쪽으로만 향한다. 안쪽 계층은 바깥 계층의 타입을 쓰지 않는다.
- Presentation 은 `Program.cs` 의 `AddInfrastructure(config)`·`AddExecutionTimeLogging()` 에서만 Infrastructure 를 쓴다.
- Repository 인터페이스는 **Application** 에 둔다 (Use Case 가 정의, Infrastructure 가 구현).
- 저장은 유스케이스(Service)가 `IUnitOfWork.SaveChanges()` 로 한 번만 한다. Repository 는 추가(`Add*`)·조회·삭제 표시(`Remove*`)만 하고 저장하지 않는다. 같은 Scope 의 `AppDbContext` 를 공유하므로 여러 Repository 의 변경이 트랜잭션 하나로 저장된다.

## 계층별 규칙

| 계층 | 규칙 |
|---|---|
| Domain | `PackageReference`·`ProjectReference` 없음. Entity 는 attribute·`virtual` 내비게이션·EF 타입 금지 (매핑은 Fluent API 로만). setter 는 `private`, 생성은 `private` 기본 생성자(EF 용) + `Create` 팩토리로만. 변경은 Entity 메서드(`Rename`, `ChangeEmail` 등)로만 하고, 규칙은 `private` `Validate*` 에 두어 위반 시 `DomainException`. 최대 길이는 Entity 상수(`NameMaxLength` 등)로 두고 Configuration 이 사용 |
| Application | EF·Gridify·Serilog·Castle 패키지 금지 (참조는 `Microsoft.Extensions.DependencyInjection.Abstractions` 만). 로깅이 필요하면 `ILogger`, 현재 시각은 `TimeProvider` 주입. 입력 검증은 `ValidationHelper` 로 스스로 한다 (Presentation 은 DataAnnotations 검증을 하지 않음). 다른 요청에서 Entity 를 가리키는 입력은 `*Reference { Id }` DTO 로 받는다 (`*Response` 를 입력으로 쓰지 않음) |
| Infrastructure | EF·Gridify·Castle 은 여기서만. `ListQuery` → `GridifyQuery`, `Paging<T>` → `PagedResult<T>` 변환. 쓰기(`SaveChangesAsync`)는 `UnitOfWork` 에서만 하고 `.TranslateDbExceptions()` 로 감싸 Application 예외로 변환 |
| Presentation | Application 타입만 사용 (예외 처리용 `DomainException` 제외). `ApiExceptionHandler` 는 Application 예외(`InvalidRequestException` → 400, `ConflictException` → 409), `DomainException`(→ 400), 바인딩 오류(`BadHttpRequestException`)만 처리 |

## 폴더 구조

```
PersonManager.Domain/
  Common/                                    Guard (불변식 검사 공통 함수)
  Common/Exceptions/                         DomainException
  Modules/Identity/{Users,Countries}/        Entity, Enum
PersonManager.Application/
  Common/Exceptions/                         InvalidRequestException, ConflictException
  Common/Helpers/                            ValidationHelper
  Common/Interfaces/                         IUnitOfWork
  Common/Logging/                            [LogExecutionTime]
  Common/Queries/                            ListQuery, PagedResult<T>
  Modules/Identity/{Users,Countries}/        I*Service, *Service, I*Repository, *Mappings, Dtos/
  DependencyInjection.cs                     AddApplication()
PersonManager.Infrastructure/
  Data/                                      AppDbContext, UnitOfWork, Configurations/, Seeds/(JSON + SeedRows), Migrations/
  Common/Extensions/                         GridifyExtensions, DbExceptionExtensions
  Common/Logging/                            ExecutionTimeLoggingInterceptor, AddExecutionTimeLogging
  Modules/Identity/{Users,Countries}/        *Repository, *GridifyMapper
  DependencyInjection.cs                     AddInfrastructure(IConfiguration)
PersonManager.Api/
  Common/ExceptionHandlers/                  ApiExceptionHandler
  Endpoints/Common/                          Dtos/, EndpointFilters/, Parameters/ListQueryParameters
  Endpoints/Modules/Identity/{Users,Countries}/  *Endpoints
  Program.cs
```

- namespace 는 `{프로젝트명}.{폴더 경로}` (예: `PersonManager.Application.Modules.Identity.Users.Dtos`).

## 모듈 추가 순서

1. Domain: `Modules/{그룹}/{모듈}/` 에 Entity (`private` setter, `Create` 팩토리, 변경 메서드, `Validate*` 규칙)
2. Application: `I*Repository`, `I*Service`, `*Service`(`[LogExecutionTime]`), `*Mappings`, `Dtos/` → `AddApplication()` 에 `AddScoped` 등록 (`[LogExecutionTime]` 이 있으면 `AddExecutionTimeLogging()` 이 자동으로 프록시로 감쌈)
3. Infrastructure: `*Configuration`, `AppDbContext` 의 `DbSet`, `*Repository`, `*GridifyMapper` → `AddInfrastructure()` 에 등록
4. Presentation: `*Endpoints` → `Program.cs` 에서 `Map*Endpoints()`
5. 마이그레이션: `dotnet ef migrations add <이름> --project PersonManager.Infrastructure --startup-project PersonManager.Api`

## 알려진 타협

- `ListQuery.Filter` 와 bulk 수정·삭제의 filter 는 Gridify 문법 문자열이다 (Application 은 패키지는 모르지만 문법은 따른다).
- Gridify 매퍼의 `GenerateMappings` 때문에 Entity 속성 이름이 곧 API 필터 필드 이름이다.
- bulk 수정·삭제는 대상 Entity 를 건수 제한 없이 모두 메모리로 읽는다. 수정은 `*Mappings.ApplyTo` 가 Entity 메서드를 호출하고, 삭제 규칙이 생기면 Service 에서 `Remove*` 전에 Entity 메서드로 검사한다.
- 조회와 저장 사이의 동시 수정은 막지 않는다 (필요하면 `rowversion` 동시성 토큰 추가).
- Seed JSON 은 setter 가 `private` 인 Entity 로 바로 읽을 수 없어 `SeedRows` 레코드로 읽어 `HasData` 에 넘긴다 (속성 이름으로 매칭).
- Id 는 저장할 때 EF Core 가 SQL Server 정렬 순서에 맞는 순차 Guid 로 생성한다 (`Create` 직후에는 `Guid.Empty`). Guid v7 은 SQL Server 가 마지막 6바이트부터 비교해 클러스터드 인덱스가 단편화되므로 쓰지 않는다.
- 이메일·국가 이름 중복은 DB 유니크 인덱스, Country 삭제 시 User 의 country null 처리는 DB FK(`SetNull`)가 맡는다.
