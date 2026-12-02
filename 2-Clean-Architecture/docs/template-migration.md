# Jason Taylor 템플릿 방식 마이그레이션 (2026-12-01)

기존 Repository·UnitOfWork·Service 구조를 [Jason Taylor Clean Architecture 템플릿](https://github.com/jasontaylordev/CleanArchitecture) 방식으로 바꿨다. 현재 구조·규칙은 `.claude/rules/architecture.md`, API 는 `.claude/rules/api-query.md` 참고.

## 바뀐 것

| 항목 | 전 | 후 |
|---|---|---|
| 데이터 접근 | `I*Repository` + `IUnitOfWork` | `IApplicationDbContext` 직접 사용 |
| 유스케이스 | `*Service` | Command/Query + Handler (Mediator) |
| 검증 | `ValidationHelper`(DataAnnotations) | FluentValidation + `ValidationBehaviour` |
| 실행 시간 로깅 | `[LogExecutionTime]` + Castle 프록시 | `LoggingBehaviour`·`PerformanceBehaviour` |
| 엔드포인트 | `Map*Endpoints()` | `IEndpointGroup` 자동 등록 |
| 예외 → 응답 | `ApiExceptionHandler` (`detail` 문자열) | `ProblemDetailsExceptionHandler` (검증 오류는 `errors` 사전) |
| 로그인 | 직접 구현 login·refresh, 계정명 로그인 | `MapIdentityApi` (email 로그인, manage/* 추가) |
| 가입 | `UserRegisterRequest` (userName 포함) | `RegisterUserCommand` (계정명 = email) |
| 폴더 | `Modules/Users` | `Entities`·`Enums`·`Exceptions`(Domain), `{기능}/Commands·Queries`(Application) |
| DbContext | `AppDbContext` | `ApplicationDbContext` |
| 일괄 수정·삭제 응답 | `{ "count": 3 }` (`MutationResponse`) | `3` (숫자) |
| 영향받은 행 수 로그 | 요청 로그의 `AffectedCount` (`MutationEndpointFilter`) | `LoggingBehaviour` 의 별도 로그 |

## 템플릿과 다르게 둔 것

- **Mediator(MIT)** 사용: MediatR 은 v13부터 상용 라이선스. `AddMediator` 는 소스 생성기가 있는 Api 에서 등록.
- **Rich Domain Model 유지**: private setter·`Create`·`Validate*`·`DomainException`. 감사 컬럼·도메인 이벤트 없음.
- **기존 API 유지**: Gridify 필터·정렬·페이징, filter 일괄 PATCH·DELETE, 국가 일괄 생성, 소문자 경로.
- **가입은 직접 구현**: User 와 계정을 함께 만들어야 해서 MapIdentityApi 의 register 를 `WithOrder(-1)` 로 대체.
- **Gridify 는 Infrastructure**: 핸들러는 포트 `IListQueryService` 만 알고, 구현(`GridifyListQueryService`)과 매퍼는 `Infrastructure/Gridify`.
- 수동 매핑(AutoMapper 없음), DB Initialiser·Aspire·Scalar·역할 seed 없음.

## 마이그레이션

개발 DB 라 `Data/Migrations` 를 지우고 `InitialCreate` 를 다시 만들었다 (seed `users.json` 의 `UserName` 제거, 계정명 = email).

## 검증 결과

빌드 경고 0, `has-pending-model-changes` 변경 없음. E2E: 토큰 없이 401, email 로그인·refresh·manage/info 200, 가입 200(두 테이블 각 1행), 중복 email 409, 짧은 비밀번호·빈 이름·없는 국가 400(실패 시 두 테이블 0행), 잘못된 필터 필드 400, email PATCH 시 양쪽 테이블 동기화·이전 refresh 401, DELETE cascade, 국가 생성·중복 409·PATCH·DELETE(User country null), 로그에 비밀번호 없음.
