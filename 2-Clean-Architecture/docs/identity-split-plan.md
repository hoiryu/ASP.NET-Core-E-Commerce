# Identity 테이블 분리 계획 (users + asp_net_users)

## 배경

- 지금은 Domain `User` 와 Identity `ApplicationUser` 를 Table Splitting 으로 `users` 한 테이블에 저장한다 ([identity-plan.md](identity-plan.md)).
- 실무에서 흔한 구성(도메인 테이블과 Identity 테이블 분리, 같은 Id 로 1:1)으로 바꾼다.
  - 인증 방식을 바꿔도(외부 IdP 등) 도메인 `users` 는 그대로 남는다
  - Identity 스키마(프레임워크 소유)와 도메인 스키마(우리 소유)가 섞이지 않는다
  - 비밀번호 해시·stamp 가 업무 조회 테이블과 떨어진다
  - Table Splitting 의 공유 컬럼·nullable 계정 컬럼·삭제 시 함께 추적 같은 제약이 사라진다
- 바뀌지 않는 것: API(경로·요청·응답), 계정명 로그인, `IUsersRepository`·`IIdentityService`·`ICurrentUser`, `SaveChanges` 한 번으로 User 와 계정을 함께 저장하는 방식.

## 결정

| 항목 | 결정 |
|---|---|
| 테이블 | 도메인 `users`, 계정 `asp_net_users` (Identity 기본 이름 `AspNetUsers` + snake_case) |
| Identity 부가 테이블 | 기본 이름으로 되돌린다: `asp_net_roles`, `asp_net_role_claims`, `asp_net_user_roles`, `asp_net_user_claims`, `asp_net_user_logins`, `asp_net_user_tokens` (Jason Taylor 템플릿과 같음) |
| 관계 | `asp_net_users.id` = PK 이자 `users.id` 를 가리키는 FK (1:1, 같은 Id). Domain `User` 에는 내비게이션 없음 |
| 삭제 | FK `ON DELETE CASCADE`: `users` 행을 지우면 DB 가 계정과 Identity 부가 테이블 행을 지운다 |
| email | 양쪽에 둔다. `users.email`(도메인 검증·필터·응답·유니크), `asp_net_users.email`·`normalized_email`(Identity 이메일 인증·재설정용). 변경 시 `ChangeAccountEmail` 로 동기화 |

```
users (Domain User)                         asp_net_users (ApplicationUser)
──────────────────────────                  ──────────────────────────────────
id            PK  ◄──── FK, CASCADE ──────  id            PK
name                                        user_name / normalized_user_name (유니크)
email         유니크                         email / normalized_email
date_of_birth, gender, country_id,          password_hash, security_stamp, concurrency_stamp,
address, receive_news_letters               email_confirmed, phone_number*, two_factor_enabled,
                                            lockout_*, access_failed_count
```

## 변경

### Infrastructure

| 파일 | 변경 |
|---|---|
| `Data/Configurations/ApplicationUserConfiguration.cs` | `ToTable("users")` 삭제 (기본 `AspNetUsers` → `asp_net_users`). 관계를 `HasOne<User>().WithOne().HasForeignKey<ApplicationUser>(a => a.Id).OnDelete(DeleteBehavior.Cascade)` 로. `Email` 의 `HasColumnName("email")` 삭제 (길이 `User.EmailMaxLength`·`IsRequired` 는 유지). 주석을 "별도 테이블, 같은 Id" 로 |
| `Data/Configurations/UserConfiguration.cs` | `ToTable("users")`·`HasColumnName("email")` 와 Table Splitting 주석 삭제 (DbSet 이 없으므로 테이블 이름은 `ToTable("users")` 하나만 남긴다) |
| `Data/AppDbContext.cs` | Identity 테이블 이름을 `asp_net_*` 로 지정 (`IdentityDbContext` 가 `AspNetUsers` 등으로 직접 지정해 snake_case 규칙이 적용되지 않으므로 `ApplicationUser` 포함 7개). 계정 seed 는 그대로 (`asp_net_users` 로 들어감, FK 로 `users` 다음에 INSERT) |
| `Modules/Users/UsersRepository.cs` | `GetUsersByFilter`: 계정 함께 로드하는 부분 삭제. `ChangeAccountEmail(user)` → `Task ChangeAccountEmail(User user)` 로 바꿔 `FindAsync(user.Id)` 로 계정을 읽는다. `RemoveUsers`: 계정 삭제 표시 삭제 (DB cascade 가 지움) |
| `Identity/ApplicationUser.cs` | 주석만 "Domain User 와 같은 Id 의 별도 테이블(asp_net_users)" 로 |

### Application

| 파일 | 변경 |
|---|---|
| `Modules/Users/IUsersRepository.cs` | `void ChangeAccountEmail(User user)` → `Task ChangeAccountEmail(User user)`, 주석 수정 (삭제는 cascade) |
| `Modules/Users/UsersService.cs` | `await _usersRepository.ChangeAccountEmail(user)` |

Domain·Api 는 변경 없음.

### 마이그레이션 (개발 DB 라 다시 만든다)

1. `Data/Migrations/` 삭제
2. `dotnet ef database drop --force --project PersonManager.Infrastructure --startup-project PersonManager.Api`
3. `dotnet ef migrations add InitialCreate --project PersonManager.Infrastructure --startup-project PersonManager.Api --output-dir Data/Migrations`
4. `dotnet ef database update --project PersonManager.Infrastructure --startup-project PersonManager.Api`

생성된 마이그레이션에서 확인할 것:
- `users` 에 계정 컬럼이 없고, `asp_net_users` 의 bool·int 컬럼이 NOT NULL 로 생성됨
- `fk_asp_net_users_users_id` 가 `ON DELETE CASCADE`
- seed 100행이 `users`·`asp_net_users` 에 각각 들어감

### 문서

- `.claude/rules/architecture.md`: 알려진 타협의 Table Splitting 문장 → "로그인 계정은 `asp_net_users`(ApplicationUser)로 분리, `users.id` 와 같은 Id·FK cascade. email 은 양쪽에 두고 `ChangeAccountEmail` 로 동기화". "상속한 `IdentityDbContext.Users` 는 계정" 문장은 유지
- `docs/identity-plan.md`: 맨 위에 "테이블 분리로 바뀜 → identity-split-plan.md" 안내 추가 (기록은 남김)
- `api-query.md`: 변경 없음 (API 동일)

## 리스크

- 가입 시 INSERT 순서: EF 가 FK 를 보고 `users` → `asp_net_users` 순으로 실행하는지 (같은 `SaveChanges`)
- 계정을 추적하지 않은 채 `users` 를 삭제할 때 DB cascade 로 계정이 지워지는지
- 로그인 실패 횟수 저장(`SignInManager`)이 `asp_net_users` 만 UPDATE 하는지 (Table Splitting 이 없어 문제 없을 것으로 예상)

## 검증

- `dotnet build`, `dotnet ef migrations has-pending-model-changes`
- API 실행 후:
  - seed `test1` / `1q2w3e4r` 로그인 → 토큰으로 `GET /api/users` 200, 토큰 없이 401
  - 가입 → 로그인 → refresh 200, 대소문자만 다른 계정명 409, 중복 email 409, 짧은 비밀번호 400, 실패한 가입은 두 테이블 모두 행 없음
  - PATCH email → `users.email`·`asp_net_users.email`·`normalized_email` 변경, 이전 refresh token 401
  - DELETE → 두 테이블 모두 행 삭제, 삭제된 계정 로그인 401
- 검증 후 DB 를 drop → update 로 seed 상태로 되돌린다
