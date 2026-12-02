# ASP.NET Core Identity 도입 (users 테이블 하나, Table Splitting)

> **변경됨 (2026-12-01)**: 계정을 별도 테이블 `asp_net_users` 로 분리했다 → [identity-split-plan.md](identity-split-plan.md). 아래의 Table Splitting 내용은 기록으로 남긴다.

## 배경

- 모든 User 는 로그인 계정을 가진다. DB 에는 `users` 테이블 하나만 둔다.
- Domain `User` 의 규칙(`private` setter, `Create` 팩토리, `Validate*`)과 Clean Architecture 의존 방향은 유지한다.
- EF Core **Table Splitting** 으로 Domain `User` 와 Infrastructure `ApplicationUser : IdentityUser<Guid>` 를 같은 `users` 테이블·같은 PK 에 매핑한다.

## 목표

- ASP.NET Core Identity(Bearer 토큰)로 회원가입·로그인·토큰 갱신, 엔드포인트 인증 적용
- `users` 테이블 하나에 도메인 정보 + 계정 정보 저장
- Domain `User` 는 변경하지 않고, Identity 타입은 Infrastructure 에만 둔다

## 구조

```
users 테이블 (PK id 공유)
 ├─ Domain          User          name, email, date_of_birth, gender, country_id, address, receive_news_letters
 └─ Infrastructure  ApplicationUser   : IdentityUser<Guid>
                                  user_name(계정명), normalized_*, password_hash, security_stamp,
                                  concurrency_stamp, lockout_*, access_failed_count, phone_number*, two_factor_enabled
                                  email·normalized_email (User.Email 이 email 컬럼 공유)
```

- Principal = `User`, Dependent = `ApplicationUser` (`ApplicationUser.Id` 가 FK = PK). Domain `User` 에는 내비게이션을 두지 않는다.
- 이름은 `ApplicationUser` 로 한다. `IdentityUser` 는 기반 클래스와 이름이 같아 충돌하고, `UserIdentity` 는 `ClaimsIdentity`·`Modules/Identity` 와 의미가 겹친다.
- Identity 부가 테이블 이름은 `AspNet*` 대신 `roles`, `role_claims`, `user_roles`, `user_claims`, `user_logins`, `user_tokens` 로 한다.
- 상속한 `IdentityDbContext.Users` 는 계정(`ApplicationUser`)이라 `AppDbContext` 에 Domain `User` 용 `DbSet` 을 두지 않고, 코드에서는 `Set<User>()`·`Set<ApplicationUser>()` 로 구분해 쓴다.

### users 컬럼

Identity 가 정의한 컬럼을 기준으로 하고, Domain 은 같은 값을 따로 저장하지 않는다. Identity 표준 컬럼은 쓰지 않는 것도 `Ignore` 하지 않고 모두 유지한다.

| 컬럼 | 매핑 | 설명 |
|---|---|---|
| `id` | User·ApplicationUser 공유 | |
| `email` | ApplicationUser.Email + User.Email 공유 | Domain 용 email 컬럼을 따로 만들지 않음. 유니크 인덱스 |
| `normalized_email` | ApplicationUser | 이메일 조회 (`FindByEmailAsync`) |
| `user_name` | ApplicationUser | **계정명** (예: `hoi`, 로그인 ID). `name`(표시 이름, 예: `김아무개`)과 별개 |
| `normalized_user_name` | ApplicationUser | 로그인 조회, 유니크 인덱스 (대소문자 무시 중복 방지) |
| `password_hash` | ApplicationUser | |
| `security_stamp` | ApplicationUser | 비밀번호·email 변경 시 기존 refresh token 무효화 |
| `concurrency_stamp` | ApplicationUser | 동시성 토큰 |
| `email_confirmed` | ApplicationUser | 이메일 인증을 나중에 켤 수 있게 |
| `lockout_end`, `lockout_enabled`, `access_failed_count` | ApplicationUser | 로그인 실패 잠금 (5회) |
| `phone_number`, `phone_number_confirmed` | ApplicationUser | 전화번호 (선택 입력) |
| `two_factor_enabled` | ApplicationUser | 2FA 미사용이라 항상 false (표준 스키마 유지) |
| `name`, `date_of_birth`, `gender`, `country_id`, `address`, `receive_news_letters` | User (Domain) | |

- `user_name` 규칙: 최대 20자(`ApplicationUser.UserNameMaxLength`), Identity 기본 허용 문자(`a-z A-Z 0-9 - . _ @ +`), 대소문자 무시 유니크.
- 계정명 변경은 범위에 넣지 않았다 (필요하면 `IUsersRepository` 에 추가).

## 구현 파일

| 계층 | 파일 |
|---|---|
| Domain | 변경 없음 |
| Application | `Common/IIdentityService` (`Login(userName, password)`, `Refresh(refreshToken)`), `Common/ICurrentUser`. `Users/Dtos/UserCreateRequest` → `UserRegisterRequest` (`UserName`·`Password`·`PhoneNumber` 추가), `IUsersService.CreateUsers` → `RegisterUser` (한 건), `IUsersRepository.AddUsers(users)` → `AddUser(user, userName, password, phoneNumber)` (계정도 함께 추가), `ChangeAccountEmail(user)` 추가. 계정 전용 인터페이스는 두지 않고 `IUsersRepository` 로 통일 |
| Infrastructure | csproj 에 `FrameworkReference Microsoft.AspNetCore.App`, `Microsoft.AspNetCore.Identity.EntityFrameworkCore 10.0.12` (프레임워크에 포함된 `Microsoft.Extensions.DependencyInjection.Abstractions` 참조는 제거). `Identity/ApplicationUser`, `Identity/IdentityService`(`IIdentityService` 구현), `Data/Configurations/ApplicationUserConfiguration`, `UserConfiguration` 에 `ToTable("users")`, `AppDbContext : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>`, `UsersRepository` 가 `UserManager<ApplicationUser>` 로 계정도 함께 추가·조회·email 변경·삭제, `DependencyInjection` 에 Identity·인증 등록 |
| Api | `Common/CurrentUser`(`ICurrentUser` 구현), `Modules/Users/UsersEndpoints` 에 register·login·refresh(익명, `LoginRequest`·`RefreshRequest`) 추가, 기존 일괄 생성 `POST /api/users` 삭제, GET·PATCH·DELETE 는 `RequireAuthorization()`. countries 그룹 `RequireAuthorization()`. Program.cs 에 `AddHttpContextAccessor`·`ICurrentUser` 등록, `UseAuthentication()`·`UseAuthorization()`(UseRouting 뒤) |

### DI 등록 (`AddInfrastructure`)

```csharp
services
	.AddIdentityCore<ApplicationUser>(options =>
	{
		options.Password.RequiredLength = 8;          // 영문 소문자 + 숫자 8자 이상
		options.Password.RequireUppercase = false;
		options.Password.RequireNonAlphanumeric = false;
		options.Lockout.MaxFailedAccessAttempts = 5;
	})
	.AddRoles<IdentityRole<Guid>>()
	.AddSignInManager()
	.AddEntityFrameworkStores<AppDbContext>();
services.AddAuthentication(IdentityConstants.BearerScheme).AddBearerToken(IdentityConstants.BearerScheme);
services.AddAuthorization();
services.AddScoped<IIdentityService, IdentityService>();
```

## 엔드포인트

```
POST /api/users/register   UserRegisterRequest {userName, password, name, email, phoneNumber?, dateOfBirth, gender, country, address, receiveNewsLetters}  (익명) → UserResponse
POST /api/users/login      {userName, password} → {tokenType, accessToken, expiresIn, refreshToken}  (익명, 실패 시 401)
POST /api/users/refresh    {refreshToken} → 새 토큰  (익명, 만료·security stamp 변경 시 401)
GET·PATCH·DELETE /api/users, /api/countries 전체  (로그인 필요)
```

- `MapIdentityApi` 는 쓰지 않는다. 그 `/register` 는 도메인 User 없이 계정만 만들려 해서 `users` 의 필수 컬럼(name 등) 때문에 실패하고, 로그인 ID 도 email 이다.
- 모두 Api `UsersEndpoints.MapUsersEndpoints()` 에서 매핑한다. Api 는 Application 타입만 쓴다.
  - User 생성은 가입으로만 한다 (일괄 생성 `POST /api/users` 는 없앰). `users` 는 로그인 정보를 함께 가진 테이블이다.
  - register: `IUsersService.RegisterUser(request)`.
  - login·refresh: Application 의 `IIdentityService` 를 호출한다 (Jason Taylor Clean Architecture 템플릿과 같은 방식, 유스케이스 `IUsersService` 와 분리). 구현(Infrastructure `IdentityService`)이 `SignInManager<ApplicationUser>`·`BearerTokenOptions.RefreshTokenProtector` 로 MapIdentityApi 와 같은 방식으로 처리하고, 성공하면 Bearer 핸들러가 **현재 HTTP 응답에 토큰을 직접 쓴다**. 그래서 엔드포인트는 성공 시 `TypedResults.Empty`, 실패 시 401 만 반환한다.
  - 로그인 요청은 계정명용 `LoginRequest(UserName, Password)` 를 쓴다 (Identity 기본 LoginRequest 는 email).

## 저장 방식

`UserManager.CreateAsync`·`SetEmailAsync` 등은 내부에서 `SaveChanges` 를 호출하므로 쓰지 않는다. `UsersRepository` 는 `UserManager` 의 **검증·해시·정규화만** 쓰고 계정을 추적만 한다. 그래서 별도 트랜잭션 없이 기존 규칙대로 `IUnitOfWork.SaveChanges()` 한 번으로 User 와 계정이 같은 행에 저장된다.

- 예외: 로그인 실패 횟수·잠금은 `SignInManager` 가 직접 저장한다 (계정 컬럼만 UPDATE).

## 흐름

- **가입** (`UsersService.RegisterUser`): 검증 → Country 존재 확인 → `User.Create` → `IUsersRepository.AddUser(user, userName, password, phoneNumber)` (User 추가로 Id 가 정해진 뒤 같은 Id 의 계정 추가) → `SaveChanges` 한 번. 실패하면 User·계정 모두 저장 안 됨. 요청에 비밀번호가 있어 `[LogExecutionTime]` 에 파라미터를 남기지 않는다.
  - `AddUser` 의 계정 처리: `UserManager.UserValidators`(허용 문자·계정명 중복 DB 조회)·`PasswordValidators` 검사 → `PasswordHasher` 로 해시, `NormalizeName`·`NormalizeEmail`, 무작위 SecurityStamp, `LockoutEnabled` → `Set<ApplicationUser>().Add`.
  - 계정명 중복(`DuplicateUserName`)은 `ConflictException`(409), 그 외 Identity 검증 실패는 `InvalidRequestException`(400). 동시 가입으로 겹친 계정명과 email 중복은 유니크 인덱스가 막는다(409).
- **이메일 변경** (`UsersService.UpdateUsers`): `User.ChangeEmail` 로 형식 검증 후 `IUsersRepository.ChangeAccountEmail(user)` 로 (GetUsersByFilter 가 함께 추적한) 계정의 `Email`·`NormalizedEmail` 을 같은 값으로 변경 (공유 컬럼 충돌 없음). `SetEmailAsync` 와 같이 `EmailConfirmed = false`, SecurityStamp·ConcurrencyStamp 갱신.
- **수정·삭제 대상 조회** (`UsersRepository.GetUsersByFilter`): 같은 행의 `ApplicationUser` 도 Id 로 함께 추적한다.
- **삭제** (`UsersRepository.RemoveUsers`): User 와 추적 중인 같은 Id 의 계정을 함께 삭제 표시 (Table Splitting 이라 둘 다 삭제해야 행이 DELETE 됨). Identity 부가 테이블은 DB cascade.
- **현재 사용자**: Application 은 `ICurrentUser.Id` 만 사용한다 (= `users.id`, 토큰의 NameIdentifier claim).

## Table Splitting 설정 (`ApplicationUserConfiguration`)

- `ToTable("users")` (User 와 동일), `HasOne<User>().WithOne().HasForeignKey<ApplicationUser>(a => a.Id)`
- `Property(a => a.Email).HasColumnName("email").HasMaxLength(User.EmailMaxLength).IsRequired()` — User 쪽(`UserConfiguration` 도 `HasColumnName("email")`)과 길이·nullability 를 맞춘다
- `UserName`·`NormalizedUserName` 길이는 `ApplicationUser.UserNameMaxLength`(20), `NormalizedEmail` 길이는 `User.EmailMaxLength`
- `IdentityDbContext` 기본 설정(AspNetUsers, 길이 256) 뒤에 적용되도록 `base.OnModelCreating` 을 먼저 호출한다.

## 마이그레이션

기존 마이그레이션(`Data/Migrations/` 전체)은 지우고 Identity 를 포함한 초기 마이그레이션 하나로 다시 만든다. Api 시작 시 Serilog 가 SQL Server 에 연결하므로 마이그레이션 생성에도 DB 가 떠 있어야 한다.

1. `docker compose up -d`
2. 기존 DB 삭제 (이력 테이블 `__EFMigrationsHistory` 가 남아 있으면 새 InitialCreate 가 적용되지 않음)
   `dotnet ef database drop --project PersonManager.Infrastructure --startup-project PersonManager.Api`
3. `dotnet ef migrations add InitialCreate --project PersonManager.Infrastructure --startup-project PersonManager.Api --output-dir Data/Migrations`
   (폴더가 없으면 기본 위치 `Migrations/` 에 생기므로 `--output-dir` 필수)
4. `dotnet ef database update --project PersonManager.Infrastructure --startup-project PersonManager.Api`

- 생성된 SQL 은 `dotnet ef migrations script` 로 확인한다 (공유 `email` 컬럼 하나, 계정 컬럼 nullable, seed 100행에 계정 값 포함).

## Seed (`Data/Seeds/users.json`)

seed User 100명에게도 계정을 넣는다. JSON 파일은 하나로 두고, 같은 JSON 을 `UserSeedRow`·`ApplicationUserSeedRow` 두 레코드로 읽어 각각 `HasData` 에 넘긴다 (Table Splitting 이라 같은 행으로 합쳐짐).

각 행에 `UserName`·`PhoneNumber`·`PasswordHash` 를 추가했다. 나머지 계정 값은 `ApplicationUserSeedRow.ToSeed()` 에서 계산한다.

```json
{
	"Id": "00000000-0000-0000-0001-000000000001",
	"Name": "김아무개",
	"Email": "test1@mail.com",
	...
	"ReceiveNewsLetters": false,
	"UserName": "test1",
	"PhoneNumber": "010-0000-0001",
	"PasswordHash": "AQAAAAIAAYagAAAAEHLN25IOGQxSg30utfOL+yx+scVsWlNVECvJP5AYLCBY7hDZ8s9tXRrXtkJE5gDk1g=="
}
```

- 계정명은 이메일 앞부분과 같게 `test1` ~ `test100`, 전화번호는 `010-0000-0001` ~ `010-0000-0100`.
- 비밀번호는 모두 `1q2w3e4r`. `PasswordHasher` 로 한 번만 해시한 값을 모든 행에 넣었다 (해시는 매번 salt 가 달라 코드에서 만들면 마이그레이션마다 `HasData` 값이 바뀐다). 평문은 JSON 에 넣지 않는다.

**계정 값 (`ApplicationUserSeedRow.ToSeed()`)**

| 컬럼 | 값 | 이유 |
|---|---|---|
| `Id`, `Email` | User 행과 같은 값 | 같은 행 (공유 PK·공유 email 컬럼) |
| `UserName`, `PhoneNumber`, `PasswordHash` | JSON 값 | |
| `NormalizedUserName` | `UserName.ToUpperInvariant()` | Identity 기본 정규화(`UpperInvariantLookupNormalizer`)와 같아야 로그인 조회가 맞음 |
| `NormalizedEmail` | `Email.ToUpperInvariant()` | 〃 |
| `SecurityStamp` | `Id.ToString("N").ToUpperInvariant()` | `HasData` 는 고정값이어야 함 (운영 계정은 무작위) |
| `ConcurrencyStamp` | `Id.ToString()` | 〃 |
| `EmailConfirmed` | `true` | |
| `LockoutEnabled` | `true` | Identity 기본값 |
| `AccessFailedCount` | `0` | |
| `PhoneNumberConfirmed`, `TwoFactorEnabled` | `false` | |

- seed 로그인 확인: `POST /api/users/login {"userName":"test1","password":"1q2w3e4r"}`

## 규칙 문서

`.claude/rules/architecture.md`·`api-query.md` 에 반영했다.

- 로그인·토큰 갱신은 `IIdentityService` 으로 하고, 구현이 HTTP 응답에 토큰을 직접 쓴다는 점 기록
- Identity 타입(`ApplicationUser`, `UserManager`, `SignInManager`)은 Infrastructure 에서만, Application 은 `IUsersRepository`·`IIdentityService`·`ICurrentUser` 만 사용
- 계정은 추적만 하고 `IUnitOfWork.SaveChanges()` 로 함께 저장 (알려진 타협에 기록)
- api-query.md 에 생성 시 계정 필드, 인증 엔드포인트, seed 계정 추가

## 리스크 확인 결과 (2026-11-30, 마이그레이션 `InitialCreate`)

- 공유 `email` 컬럼: `nvarchar(40) NOT NULL` 하나로 생성됨 (nullability 충돌 없음). 계정 컬럼은 예상대로 nullable
- `concurrency_stamp`·seed: 충돌 없음. seed 100행이 User·계정 값을 합친 `InsertData` 하나로 생성됨
- 삭제: User 와 함께 추적한 계정을 같이 삭제하면 행이 지워지고 이후 로그인 401

## 검증 결과 (2026-11-30, 로컬 SQL Server)

| 시나리오 | 결과 |
|---|---|
| 토큰 없이 `GET /api/users` | 401 |
| seed `test1` / `1q2w3e4r` 로그인 → 토큰으로 `GET /api/users` | 200 |
| 틀린 비밀번호 로그인 | 401 (`access_failed_count` 증가) |
| 가입 (`hoi`) → 새 계정 로그인 → refresh | 200 / 200 / 200 |
| 대소문자만 다른 계정명 `Hoi` 가입 | 409 `Username 'Hoi' is already taken.` |
| 이미 있는 email 가입 | 409 (유니크 인덱스) |
| 짧은 비밀번호 (`abc`) | 400 `Passwords must be at least 8 characters.` |
| 허용되지 않는 계정명 문자 (`호이`) | 400 |
| 실패한 가입의 users 행 | 남지 않음 |
| PATCH 로 email 변경 | `email`·`normalized_email` 변경, `email_confirmed` = 0, 이전 refresh token 401 |
| DELETE 후 삭제된 계정 로그인 | 401 |

검증 후 DB 는 drop → update 로 seed 상태로 되돌렸다.
