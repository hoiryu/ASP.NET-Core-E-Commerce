---
paths:
  - "PersonManager.*/**"
  - "PersonManager.slnx"
---

# 아키텍처 (Clean Architecture, Jason Taylor 템플릿 방식)

## 계층과 참조

| 계층           | 프로젝트                       | 역할                                                                                       | 참조                        |
| -------------- | ------------------------------ | ------------------------------------------------------------------------------------------ | --------------------------- |
| Api            | `PersonManager.Api`            | 엔드포인트 그룹, 예외 → ProblemDetails, 현재 사용자, Mediator 등록, Program.cs             | Application, Infrastructure |
| Infrastructure | `PersonManager.Infrastructure` | ApplicationDbContext, Configurations, Seeds, Migrations, Gridify, Identity                 | Application                 |
| Application    | `PersonManager.Application`    | Command·Query 핸들러, Validator, DTO, Behaviours, 포트 인터페이스                          | Domain                      |
| Domain         | `PersonManager.Domain`         | Entity, Enum, 불변식(규칙)과 도메인 계산, DomainException                                  | 없음                        |

```
Api ──► Application ──► Domain
 │          ▲
 └──► Infrastructure
```

- 의존은 안쪽으로만 향한다. Application 은 Infrastructure·Api 를 모른다.
- Repository·Unit of Work 는 두지 않는다. 핸들러가 `IApplicationDbContext`(DbSet 노출)를 직접 쓰고 `SaveChangesAsync` 를 한 번 호출한다 (템플릿 ADR-001).
- 유스케이스는 요청 하나당 Command/Query + Handler 하나. 엔드포인트는 `ISender.Send` 로 넘기기만 한다.
- 포트는 `Application/Common/Interfaces` 에 둔다. 구현: `IApplicationDbContext` → `Infrastructure/Data`, `IListQueryService` → `Infrastructure/Gridify`, `IIdentityService` → `Infrastructure/Identity`, `IUser` → `Api/Common`.

## 계층별 규칙

| 계층           | 규칙 |
| -------------- | ---- |
| Domain         | `PackageReference`·`ProjectReference` 없음. Entity 는 `BaseEntity`(Guid Id) 상속. attribute·`virtual` 내비게이션·EF 타입 금지 (매핑은 Fluent API). setter 는 `private`, 생성은 `Create` 팩토리, 변경은 Entity 메서드로만. 규칙 위반은 `Validate*` 에서 `DomainException`. 최대 길이는 Entity 상수로 두고 Configuration 이 사용 |
| Application    | 허용 패키지: EF Core, FluentValidation, Mediator.Abstractions (Gridify 는 Infrastructure, 핸들러는 `IListQueryService` 로 filter·정렬·페이징). 요청 검증은 `*CommandValidator`(메시지 `"[Users] Name can't be blank"` 형식), 참조 존재 확인도 validator. 현재 시각은 `TimeProvider`, 로깅은 `ILogger`. 매핑은 수동(`*Mappings`). 다른 Entity 를 가리키는 입력은 `*Reference { Id }` |
| Infrastructure | EF 프로바이더·Gridify(`*GridifyMapper`, `GridifyListQueryService`)·Identity(`ApplicationUser`, `UserManager`)는 여기서만. `ApplicationDbContext.SaveChangesAsync` override 가 DB 제약 위반을 Application 예외로 변환 (유니크·참조 → `ConflictException`, null·길이·범위 → `ValidationException`) |
| Api            | 엔드포인트는 `Endpoints/` 의 `IEndpointGroup` 구현 (`MapEndpoints` 가 자동 등록, 경로 `/api/{클래스 이름 소문자}`). 핸들러는 이름 있는 메서드 (이름 = 엔드포인트 이름). Infrastructure 타입은 DI 조립과 `MapIdentityApi<ApplicationUser>` 에서만 |

## Behaviours (Mediator 파이프라인, 바깥 → 안쪽)

1. `LoggingBehaviour`: 요청 이름·사용자 Id, 완료 후 영향받은 행 수 (반환값이 `int` 또는 컬렉션일 때). 요청 본문은 비밀번호가 있을 수 있어 남기지 않음
2. `UnhandledExceptionBehaviour`: 예상 못 한 예외만 Error 로그 (검증·충돌·도메인·권한 예외 제외)
3. `AuthorizationBehaviour`: 요청 클래스의 `[Authorize(Roles/Policy)]` 확인 → 401/403
4. `ValidationBehaviour`: validator 실행 → `ValidationException` (400)
5. `PerformanceBehaviour`: 500ms 초과 경고

## 폴더 구조

```
PersonManager.Domain/
  Common/          BaseEntity, Guard
  Entities/        User, Country
  Enums/           Gender
  Exceptions/      DomainException
PersonManager.Application/
  Common/              AuthorizeAttribute
  Common/Behaviours/   Logging, UnhandledException, Authorization, Validation, Performance
  Common/Exceptions/   ValidationException, ConflictException, ForbiddenAccessException
  Common/Interfaces/   IApplicationDbContext, IListQueryService, IIdentityService, IUser
  Common/Dtos/         ListQuery, PagedResult<T>, Result
  {기능}/              *Mappings (Countries: CountryReference, CountryValidationExtensions)
    Commands/{UseCase}/  {UseCase}.cs (Command + Handler), {UseCase}CommandValidator.cs
    Queries/{UseCase}/   {UseCase}.cs (Query + Handler), *Dto.cs
  DependencyInjection.cs   AddApplicationServices()
PersonManager.Infrastructure/
  Data/            ApplicationDbContext, DbExceptionExtensions, Configurations/, Seeds/, Migrations/
  Gridify/         GridifyListQueryService (IListQueryService 구현), *GridifyMapper
  Identity/        ApplicationUser, IdentityService, IdentityResultExtensions
  DependencyInjection.cs   AddInfrastructureServices()
PersonManager.Api/
  Endpoints/       Users, Countries (IEndpointGroup)
  Common/          IEndpointGroup, WebApplicationExtensions, EndpointRouteBuilderExtensions,
                   ProblemDetailsExceptionHandler, ListQueryParameters, CurrentUser (IUser)
  DependencyInjection.cs   AddApiServices() (AddMediator 포함)
  Program.cs
```

- namespace 는 `{프로젝트명}.{폴더 경로}` (예: `PersonManager.Application.Users.Commands.RegisterUser`). DI 확장 메서드는 `Microsoft.Extensions.DependencyInjection`.

## 기능 추가 순서

1. Domain: `Entities/` 에 Entity
2. Application: `IApplicationDbContext` 에 DbSet, `{기능}/Commands|Queries/{UseCase}/` 에 요청·핸들러·validator·DTO, (핸들러·validator 는 자동 등록)
3. Infrastructure: `Data/Configurations/*Configuration`, `ApplicationDbContext` 의 DbSet, 목록 조회가 있으면 `Gridify/*GridifyMapper` 를 `AddInfrastructureServices()` 에 등록
4. Api: `Endpoints/{기능}.cs` (`IEndpointGroup`, 자동 등록)
5. 마이그레이션: `dotnet ef migrations add <이름> --project PersonManager.Infrastructure --startup-project PersonManager.Api --output-dir Data/Migrations`

## 알려진 타협

- 디스패처는 MediatR(v13+ 상용 라이선스) 대신 Mediator(MIT, 소스 생성기). 소스 생성기가 실행 프로젝트에 있어야 해서 `AddMediator` 를 Api 의 `AddApiServices` 에서 호출한다 (`Assemblies` = Application, `ServiceLifetime.Scoped`). 핸들러는 `ValueTask` 반환.
- filter·orderBy 는 Gridify 문법 문자열이다 (Application 은 패키지는 모르지만 문법은 따른다). `GenerateMappings` 때문에 Entity 속성 이름이 곧 API 필터 필드 이름이다.
- bulk 수정·삭제는 대상 Entity 를 건수 제한 없이 메모리로 읽는다. 조회와 저장 사이의 동시 수정은 막지 않는다.
- Seed JSON 은 `private` setter 때문에 `SeedRows` 레코드로 읽어 `HasData` 에 넘긴다.
- Id 는 `Add` 시점에 EF Core 가 순차 Guid 로 정한다 (Guid v7 은 클러스터드 인덱스 단편화로 쓰지 않음).
- email·국가 이름 중복은 DB 유니크 인덱스, Country 삭제 시 User 의 country null 처리는 FK(`SetNull`)가 맡는다.
- 로그인 계정은 `ApplicationUser` 로 별도 테이블 `asp_net_users` (PK = `users.id` FK, `ON DELETE CASCADE`). 계정명 = email. email 은 양쪽에 두고 PATCH 시 `IIdentityService.ChangeEmailAsync` 로 맞춘다. Identity 테이블 이름은 `ApplicationDbContext` 에서 `asp_net_*` 로 지정.
- `IdentityDbContext.Users` 는 계정이라, Domain User 는 `IApplicationDbContext.Users` 명시적 구현(`Set<User>()`)으로만 노출한다.
- 로그인·refresh·manage 는 `MapIdentityApi`, 가입만 직접 구현한 `RegisterUserCommand` 가 `WithOrder(-1)` 로 MapIdentityApi 의 register 를 대신한다. 핸들러가 User 를 추적만 하고 `UserManager.CreateAsync` 가 같은 DbContext 로 저장해 User·계정이 한 트랜잭션으로 저장된다.
- `/api/users/manage/info` 의 email 변경은 확인 메일 기반인데 메일 발송기가 NoOp 이라 완료되지 않는다. email 변경은 `PATCH /api/users` 로만 한다.
