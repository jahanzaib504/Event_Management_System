# Architecture Reference

## 1. Scope and current-state note

This document describes the files currently present in this repository. The system is an event-management API project with a React frontend for event discovery, ticket reservations, organizer workflows, and permission-gated administration.

Event, ticket, registration, and category use cases are now separated into dedicated application services. Role creation, permission assignment, and soft deletion are exposed through a role-management service and controller. Users can hold multiple roles; built-in roles cannot be deleted or have their permissions changed, and users cannot change their own roles or the permissions of roles assigned to them. The Application project no longer references the API project; it still references Infrastructure directly for persistence contracts and `AppDbContext`.

The authenticated intelligence endpoint uses the existing Google GenAI SDK for native tool calling and SSE activity updates. Its allowlisted tools call existing application services, are filtered and reauthorized using the caller's permission claims, and persist user-scoped conversation/tool history and action audit records. `db5.sql` provisions the agent tables; apply it to the existing database before using the agent.

There are pre-existing, uncommitted changes in backend files in the working tree. This documentation reflects the current on-disk source and does not attempt to describe or undo those changes.

## 2. Project hierarchy

Generated/local content such as `bin/`, `obj/`, `.vs/`, `node_modules/`, and `Frontend/dist/` is omitted below. Environment-specific files are intentionally not listed.

```text
Event_Management_System/
├── architecture.md                         # This architectural reference
├── db1.sql                                  # Initial SQL Server schema and base roles
├── db2.sql                                  # Permission, user-role, and role-permission tables
├── db3.sql                                  # Follow-up schema edits (removes legacy columns)
├── db5.sql                                  # Agent conversation and action-audit tables
├── Backend/
│   ├── .gitignore
│   ├── .http                                 # Older, unrelated CRM request scratchpad
│   ├── Backend.slnx                          # Solution containing backend and focused test projects
│   ├── Backend.Api/
│   │   ├── Backend.Api.csproj                # ASP.NET Core Web API host
│   │   ├── Backend.Api.http                  # Example requests for the event API
│   │   ├── Program.cs                        # Service registration and HTTP pipeline
│   │   ├── appsettings.json                  # Default DB, JWT, and logging configuration
│   │   ├── appsettings.Development.json      # Development logging overrides
│   │   ├── Properties/launchSettings.json    # Local HTTP/HTTPS launch profiles
│   │   ├── Authorization/
│   │   │   ├── HasPermissionAttribute.cs     # Attribute that names a permission policy
│   │   │   ├── PermissionRequirement.cs      # Authorization requirement value
│   │   │   ├── PermissionAuthorizationHandler.cs # Checks the matching JWT claim
│   │   │   ├── PermissionPolicyProvider.cs   # Creates policies for permission names
│   │   │   └── PermissionSeeder.cs           # Adds missing permission catalog rows
│   │   ├── Controllers/
│   │   │   ├── AuthController.cs             # Registration and login endpoints
│   │   │   ├── UsersController.cs            # Profile and Admin user endpoints
│   │   │   ├── CategoriesController.cs       # Category CRUD endpoints
│   │   │   ├── EventsController.cs           # Public catalog and managed-event endpoints
│   │   │   ├── TicketsController.cs          # Event ticket-tier management
│   │   │   ├── RegistrationsController.cs    # Attendee registration lifecycle
│   │   │   ├── RolesController.cs            # Role and role-permission management
│   │   │   └── IntelligenceController.cs     # Authenticated SSE endpoint for the AI agent
│   │   ├── Documentation/
│   │   │   ├── ApiOperationAttribute.cs      # Per-action Swagger summary metadata
│   │   │   └── ApiOperationFilter.cs         # Adds summaries and bearer metadata
│   │   ├── Extensions/
│   │   │   └── AuthorizationExtensions.cs    # Registers custom RBAC services
│   │   └── Middlewares/
│   │       └── GlobalExceptionHandler.cs     # Converts exceptions to ApiError
│   ├── Backend.Application/
│   │   ├── Backend.Application.csproj        # Application dependencies
│   │   ├── DependencyInjection.cs            # Application service registrations
│   │   ├── Dtos/
│   │   │   ├── Api/
│   │   │   │   ├── ApiError.cs               # Standard error payload
│   │   │   │   └── ApiResponse.cs            # Success response envelope types
│   │   │   ├── Auth/
│   │   │   │   ├── AuthRegisterRequestDto.cs # Attendee registration input
│   │   │   │   └── AuthResponseDto.cs        # Auth response and login input contracts
│   │   │   ├── Events/
│   │   │   │   ├── CategoryDtos.cs           # Category requests and responses
│   │   │   │   ├── EventDtos.cs              # Event request, response, and status DTOs
│   │   │   │   ├── TicketDtos.cs             # Ticket request and response DTOs
│   │   │   │   └── RegistrationDtos.cs       # Reservation request and response DTOs
│   │   │   ├── Role/
│   │   │   │   └── RoleManagementDtos.cs     # Role and permission request/response DTOs
│   │   │   ├── Agent/
│   │   │   │   └── AgentChatDtos.cs           # Chat request and structured activity-event contracts
│   │   │   └── User/
│   │   │       └── UserResponseDto.cs        # User profile and role-change DTOs
│   │   ├── Exceptions/GloabalExceptions.cs   # Application exceptions and HTTP statuses
│   │   ├── Interfaces/
│   │   │   ├── IAuthService.cs               # Auth use-case contract
│   │   │   ├── ICurrentUserService.cs        # Current principal accessors
│   │   │   ├── ICategoryService.cs           # Category use-case contract
│   │   │   ├── IEventService.cs               # Event use-case contract
│   │   │   ├── ITicketService.cs              # Ticket use-case contract
│   │   │   ├── IRegistrationService.cs        # Registration use-case contract
│   │   │   ├── IRoleManagementService.cs     # Role and permission management contract
│   │   │   ├── ITokenService.cs              # JWT creation contract
│   │   │   ├── IUserService.cs               # User use-case contract
│   │   │   ├── IAgentService.cs               # Agent orchestration contract
│   │   │   └── IIntelligenceService.cs        # Gemini streaming/function-calling abstraction
│   │   ├── Services/
│   │       ├── AuthService.cs                # Registration/login workflow
│   │       ├── CurrentUserService.cs         # Claims-to-current-user adapter
│   │       ├── CategoryService.cs             # Category use cases
│   │       ├── EventService.cs                # Event catalog and event ownership
│   │       ├── TicketService.cs               # Ticket tiers and inventory
│   │       ├── RegistrationService.cs         # Ticket reservation lifecycle
│   │       ├── RoleManagementService.cs       # Roles and permission assignments
│   │       ├── TokenService.cs               # JWT and claims generation
│   │       ├── UserService.cs                # Profile and role use cases
│   │       ├── AgentService.cs               # Permission-aware tool-call loop and context
│   │       ├── AgentToolRegistry.cs          # Tool schemas, permissions, validation, handlers
│   │       └── IntelligenceService.cs        # Google GenAI streaming adapter
│   │   └── Authorization/Permissions.cs      # Permission keys and all-to-own mapping
│   ├── Backend.Application.Tests/
│   │   └── AgentToolRegistryTests.cs          # Agent permissions, validation, execution, context, and confirmation tests
│   ├── Backend.Domain/
│   │   ├── Backend.Domain.csproj             # Entity model project
│   │   └── Models/
│   │       ├── User.cs / Role.cs / Permission.cs # Identity and access entities
│   │       ├── UserRole.cs / RolePermission.cs   # RBAC join entities
│   │       ├── Category.cs / Event.cs            # Event catalog entities
│   │       ├── Ticket.cs / Registration.cs       # Ticketing and reservation entities
│   │       └── AgentConversation.cs / AgentActionAudit.cs # Persisted agent context/audit
│   └── Backend.Infrastructure/
│       ├── Backend.Infrastructure.csproj     # SQL Server / EF Core project
│       ├── DependencyInjection.cs            # DbContext and repository registrations
│       ├── Data/AppDbContext.cs               # DbSets, keys, relationships, and conventions
│       ├── Interfaces/
│       │   ├── IUserRepository.cs             # User and role persistence contract
│       │   ├── IRoleRepository.cs              # Roles and permission assignment persistence
│       │   ├── IEventRepository.cs            # Event queries and writes
│       │   ├── ICategoryRepository.cs          # Category queries and writes
│       │   ├── ITicketRepository.cs            # Ticket and inventory operations
│       │   ├── IRegistrationRepository.cs     # Registration queries and lifecycle operations
│       │   └── IAgentConversationRepository.cs # User-scoped conversation and audit persistence
│       └── Repositories/
│           ├── UserRepository.cs              # User and role EF operations
│           ├── RoleRepository.cs              # Role and role-permission EF operations
│           ├── EventRepository.cs             # Event EF queries and writes
│           ├── CategoryRespository.cs         # Category EF operations (file spelling as-is)
│           ├── TicketRepository.cs            # Ticket EF and inventory operations
│           ├── RegistrationRepository.cs      # Registration EF operations
│           └── AgentConversationRepository.cs # Conversation and audit EF operations
└── Frontend/
    ├── .gitignore
    ├── README.md                              # Frontend setup and feature overview
    ├── package.json / package-lock.json       # npm scripts and package versions
    ├── index.html                             # Browser entry document
    ├── vite.config.ts                         # Vite, React, and React Compiler plugins
    ├── eslint.config.js                       # ESLint configuration
    ├── tsconfig*.json                          # TypeScript project configuration
    ├── public/                                # favicon.svg and icons.svg static assets
    └── src/
        ├── main.tsx                           # React Router and React Query providers
        ├── App.tsx                            # Routes, session bootstrap, shell, and guards
        ├── api.ts                              # Axios base URL and JWT/session interceptors
        ├── App.css / index.css                # Gatherly design system and Tailwind import
        ├── features/
        │   ├── auth/                           # Sign-in and registration screens
        │   ├── events/                         # Public event discovery and ticket booking
        │   └── dashboard/                      # Attendee, organizer, and admin workspaces
        ├── services/                           # Typed API calls grouped by backend resource
        ├── shared/
        │   ├── auth/                           # Frontend permission checks for navigation/UI
        │   ├── components/                     # Shared form and loading components
        │   ├── hooks/                          # Shared query/pagination hooks
        │   ├── store/                          # Zustand current-user and permission state
        │   └── types/                          # API envelopes and backend DTO contracts
        └── utils/                              # Shared time formatting helpers
```

### Directory responsibilities and boundaries

| Area | Responsibility and interaction |
|---|---|
| `Backend.Api` | Owns HTTP concerns: routing, model binding, validation responses, authentication/authorization middleware, Swagger, and exception-to-HTTP conversion. Controllers call Application service interfaces and should not implement persistence queries. |
| `Backend.Application` | Contains use-case services, service contracts, request/response DTOs, application authorization keys, and application exceptions. It references Infrastructure directly for repository contracts and the token service's `AppDbContext` access. |
| `Backend.Domain` | Contains the persisted business entities (`User`, `Event`, `Ticket`, and others). It has no separate domain-service or aggregate implementation visible in the source. |
| `Backend.Infrastructure` | Implements repositories using `AppDbContext`, configures SQL Server, and registers persistence dependencies. Most repository interfaces are physically located here; the category contract is also physically here but uses the `Backend.Domain.Interfaces` namespace. |
| `Frontend` | React 19 + TypeScript + Vite single-page client. Routes and screens live under `features`; typed services call the backend; Zustand stores current user/permissions; React Query manages remote data. |
| Root SQL scripts | SQL Server schema/setup artifacts outside the solution. They are the only visible database provisioning scripts; there is no checked-in EF migration set. |

## 3. Overall architecture

The backend is organized into four projects with familiar API, Application, Domain, and Infrastructure labels and a repository/service approach. The API project depends on Application and Infrastructure; Application depends on Domain and Infrastructure; Infrastructure depends on Domain. Because Application directly depends on Infrastructure (including `AppDbContext` in token generation), this is not a strict Clean/Onion architecture.

* `Backend.Api` references Application and Infrastructure.
* Application services use Infrastructure repository interfaces; `TokenService` directly uses `AppDbContext` and `IConfiguration`.
* Domain currently supplies entity types. The category repository interface has a Domain namespace but is compiled from a source file under the Infrastructure project.

```mermaid
flowchart LR
    API[Backend.Api<br/>controllers, middleware, auth]
    APP[Backend.Application<br/>services, DTOs, contracts]
    DOM[Backend.Domain<br/>entity models]
    INF[Backend.Infrastructure<br/>DbContext, repositories]
    DB[(SQL Server)]

    API --> APP
    API --> INF
    APP --> DOM
    APP --> INF
    INF --> DOM
    INF --> DB
```

The category repository interface is compiled into Infrastructure despite its `Backend.Domain.Interfaces` namespace. Permission constants are in Application so both Application services and API authorization can use them without an Application-to-API reference.

### Layers and responsibilities

| Layer/project | Current contents | Intended role |
|---|---|---|
| API | Seven MVC controllers, custom permission authorization, Swagger documentation filter, exception handler, startup | Translate HTTP requests into service calls and service results/errors into HTTP responses. |
| Application | `AuthService`, `UserService`, `CategoryService`, `EventService`, `TicketService`, `RegistrationService`, `RoleManagementService`, `TokenService`, `CurrentUserService`; DTOs and service interfaces | Implement use cases, validation beyond DTO annotations, ownership checks, mapping, and application error semantics. |
| Domain | Nine POCO entity classes | Represent persisted users, RBAC, events, tickets, categories, and registrations. No explicit domain behavior layer is evident. |
| Infrastructure | EF Core `AppDbContext`, repository interfaces and implementations, SQL Server configuration | Query and persist entities, including inventory updates and relation loading. |

### Request and data flow

The request flow is implemented through resource-specific service interfaces. Ticket listing is handled by `TicketService`, while the events controller exposes the nested public ticket route.

The authenticated `IntelligenceController` endpoint accepts a chat request and writes newline-delimited SSE activity events. `AgentService` orchestrates the bounded Gemini function-calling loop; `AgentToolRegistry` owns typed tool schemas, permission filtering/rechecks, argument validation, and handlers that delegate to existing Application services. `IntelligenceService` adapts the installed Google GenAI SDK.

```mermaid
sequenceDiagram
    participant C as HTTP client
    participant P as ASP.NET Core pipeline
    participant Ctrl as MVC controller
    participant S as Application service
    participant R as Repository
    participant EF as AppDbContext / EF Core
    participant DB as SQL Server

    C->>P: HTTP request (optional Bearer JWT)
    P->>P: Exception handling, HTTPS, CORS, authentication, authorization
    P->>Ctrl: Route + bind + validate request
    Ctrl->>S: Invoke use case with DTO and CancellationToken
    S->>R: Read/write entity data
    R->>EF: LINQ / SaveChanges / ExecuteUpdate
    EF->>DB: SQL
    DB-->>EF: Rows
    EF-->>R: Entities / update result
    R-->>S: Entity or operation result
    S-->>Ctrl: Response DTO or CustomException
    Ctrl-->>C: HTTP status + JSON body
```

Controllers generally accept `CancellationToken`, call an injected resource-specific service interface, and wrap successful payloads in `ApiResponse<T>` (or use non-generic `ApiResponse` for successful delete/cancel operations). Create actions return 201 with a `Location` header; other successful actions return 200. Services perform use-case checks and map entities to records; repositories execute EF Core queries and save changes. Error responses remain `ApiError` and are produced by validation or exception handling.

### Dependency injection

`Program.cs` composes services through `AddInfrastructureServices(configuration)` and `AddApplicationServices()`. Both application services and repositories are registered as scoped. `AppDbContext` is registered by `AddDbContext` (scoped by default); `IPasswordHasher<User>` is also scoped. `IHttpContextAccessor` is registered for the current-user implementation. The custom `IAuthorizationPolicyProvider` is singleton and the permission handler is scoped.

The Application and Infrastructure project extension methods are the registration entry points. Controller dependencies are constructor-injected. Category, event, ticket, registration, and role-management services are registered independently.

## 4. Backend/API architecture

### Controllers and endpoints

All controllers use `[ApiController]`, `api/...` route prefixes, and JSON response metadata. `AuthController` is public. Categories and registrations require authentication at controller level; user profile endpoints require authentication, and user listing/role assignment add the Admin role. Events expose public browse/detail/ticket routes and separately permission-protected management routes. Ticket and role management endpoints use custom permission policies.

| Controller | Route family | Main operations |
|---|---|---|
| `AuthController` | `/api/auth` | Register attendee, login. |
| `UsersController` | `/api/users` | Current profile read/update; Admin user listing and multi-role assignment, excluding self-assignment. |
| `CategoriesController` | `/api/categories` | List/get/create/update/soft-delete categories through `ICategoryService`. |
| `EventsController` | `/api/events` | Public search/detail; managed events; create/update/status update/soft-delete through `IEventService`. Public ticket listing delegates to `ITicketService`. |
| `TicketsController` | `/api/events/{eventId}/tickets` | Get/create/update/delete a ticket tier through `ITicketService`. |
| `RegistrationsController` | `/api/registrations` | Reserve tickets, list mine/all, read one, cancel via DELETE through `IRegistrationService`. |
| `RolesController` | `/api/roles` | List roles/permissions, create roles, replace a role's permission assignments, and soft-delete custom roles through `IRoleManagementService`. |
| `IntelligenceController` | `/api/intelligence/response` | Authenticated POST endpoint that streams structured agent activity and assistant output as SSE. |

`Backend.Api.http` is a convenient request collection, but it does not perfectly match the controllers: for example, its `POST .../cancel` example has no corresponding POST action in `RegistrationsController`; the controller's cancel operation is `DELETE /api/registrations/{id}`. `Backend/.http` is a legacy CRM scratchpad and is not an API contract for this application.

### Services and application contracts

* `AuthService` handles attendee registration and login, password hashing/verification, and auth response creation.
* `TokenService` reads roles and permissions through EF Core, constructs a signed JWT, and returns token metadata.
* `CurrentUserService` extracts user identity, role, name, email, and permission claims from `HttpContext`.
* `UserService` reads profiles, updates profile fields, and replaces a user's role set while preventing self-assignment changes.
* `CategoryService` handles category lifecycle and prevents deletion while events refer to a category.
* `EventService` handles published-event browsing and organizer-scoped event management.
* `TicketService` handles ticket tiers, event ownership checks, sales availability, and inventory persistence calls.
* `RegistrationService` handles reservations, registration ownership, cancellation, and inventory release.
* `RoleManagementService` creates and soft-deletes custom roles, lists the permission catalog, and replaces role-permission assignments while protecting built-in and caller-assigned roles. User-to-role assignment remains in `UserService`.
* `AgentService` maintains per-user chat context, handles general conversational questions as well as application requests, runs a bounded Gemini function-calling loop, streams activity events, requires confirmation for sensitive changes, and records tool outcomes.
* `AgentToolRegistry` exposes operations supported by existing application services; permission-based tools are filtered and rechecked against permission claims, while role-management tools are restricted and rechecked against the authenticated Admin role. Creating a custom role requires confirmation and creates it without permissions.
* `IntelligenceService` adapts the already-referenced Google GenAI SDK's native function calling and response streaming using the existing `ExternalApi:ModelApiKey` and `ExternalApi:ModelName` configuration keys.

There is no general-purpose object mapper in use: response mapping is written in service methods. `Mapster` is referenced by the Application project but no usage appears in the current source.

### Validation and errors

Request records use DataAnnotations such as `[Required]`, `[StringLength]`, `[Range]`, and `[EmailAddress]`. `[ApiController]` provides automatic model validation; `Program.cs` replaces the default invalid-model response with `ApiError`, including field errors and a trace ID. Resource-specific services also perform business checks (for example event time ordering, page bounds, ticket sale-window ordering, stock checks, and uniqueness/conflict checks).

Application exceptions derive from `CustomException` and carry an HTTP status: Bad Request (400), Unauthorized (401), Not Found (404), Conflict (409), or Forbidden (403). `GlobalExceptionHandler` turns these into `ApiError` JSON. Unhandled exceptions become a generic 500 response and are logged with `ILogger`; mapped non-500 exceptions are not logged there. Successful controller results use `ApiResponse<T>` or the non-generic `ApiResponse`; validation and exception errors intentionally remain `ApiError`.

### Logging and middleware order

Configured logging uses the normal ASP.NET Core logging configuration: default `Information`, framework `Warning`. The pipeline registers exception handling, HTTPS redirection, the named `AllowReactApp` CORS policy (currently restricted to the Vite localhost origin), JWT authentication, authorization, and controller mapping. Swagger UI is enabled only in Development. Permission seeding runs during startup before requests are served.

## 5. Authentication and authorization

### Authentication

The API uses JWT Bearer authentication, not ASP.NET Identity's user store. Password hashes are generated and checked using ASP.NET Core `IPasswordHasher<User>`. `AuthService` rejects inactive/deleted users at login and public registration creates an Attendee role association.

`TokenService` creates an HMAC-SHA256 signed JWT with:

| Claim | Purpose |
|---|---|
| `sub` and `ClaimTypes.NameIdentifier` | User ID. |
| `ClaimTypes.Name`, `ClaimTypes.Email` | Display name and email. |
| `jti` | Unique token identifier. |
| `ClaimTypes.Role` | Each active, non-deleted role. |
| `permission` | Each permission associated with the user's roles. |

The API validates issuer, audience, signing key, and token lifetime, with `ClockSkew = TimeSpan.Zero`. The configured lifetime is read from `JwtSettings:ExpirationInMinutes`. Startup requires a configured signing secret of at least 32 UTF-8 bytes. The sample configuration contains a development-style secret; deployments should supply a unique secret through protected configuration and never commit real credentials.

The response includes `RefreshToken`, but the token service currently returns an empty string for that value. There is no refresh-token endpoint or refresh-token persistence visible in the code.

### Authorization

Authorization combines built-in role attributes and custom permission policies:

1. `HasPermissionAttribute` names a policy using a permission string.
2. `PermissionPolicyProvider` creates a policy for names containing `:`.
3. `PermissionAuthorizationHandler` requires an authenticated principal and succeeds for an exact `permission` claim or the mapped broad permission for an own-scoped policy.
4. `TokenService` sources permission claims from active, non-deleted roles via `UserRoles -> RolePermissions -> Permissions`.
5. `PermissionSeeder` creates missing Permission rows from `Permissions` constants during API startup.

Permission constants cover users, tickets, events, registrations, and categories; role-management endpoints use the built-in `Admin` role claim rather than role-specific permission constants. `Permissions.GetAll()` uses reflection to enumerate string constants. Permission seeding does **not** create or assign roles, and it does not create `RolePermission` links. `db1.sql` seeds role names; `RolesController` exposes role creation and permission assignment, while an initial role-permission grant still needs to be provisioned by an existing authorized administrator or database setup.

The agent controller requires an authenticated principal. Tool discovery is restricted to that principal's permission claims and, for role-management tools, the Admin role claim; the registry rechecks authorization immediately before each operation. Existing services remain responsible for own-record/resource ownership checks. The model never receives user identity as a tool argument and does not access the database, make arbitrary HTTP calls, or invoke arbitrary application methods. General conversation does not require an application tool. There is no invoice model, service, or permission in the current application, so invoicing is not an available agent operation.

Built-in role checks remain on Admin-only operations in `UsersController`; ticket management uses custom permissions. User role assignment is exposed to Admin users through `UsersController`; it replaces the user's existing `UserRoles` and rejects self-assignment changes. The Admin, Organizer, and Attendee roles cannot be deleted or have their permissions modified. The caller also cannot delete a role assigned to them or change its permissions. Roles and permissions are embedded at token issuance, so changing role/permission associations does not alter an already-issued token's claims.

### Ownership, permissions, and missing features

`EventService`, `TicketService`, and `RegistrationService` perform resource ownership checks using `ICurrentUserService`. For single-record event access, event ownership is compared with `OrganizerId`; registration access compares `UserId`; ticket management first verifies access to the parent event. Each service bypasses that ownership check only when the caller has the corresponding broad permission (for example `events:update`).

`PermissionAuthorizationHandler` implements a narrow all-to-own mapping: broad `view`, `update`, or `delete` permissions satisfy their matching `...:own` endpoint policy for users, events, tickets, and registrations. This lets a controller protect a shared endpoint with the own-scoped capability while the service decides whether to constrain the record to the caller. This is the only permission implication; there is no general role hierarchy, wildcard permission, or resource-based authorization policy store.

Category authorization is global rather than owner-scoped. Ticket creation requires the caller to own the parent event unless they have the broad event-update permission. Public event browsing and ticket listing remain unauthenticated.

## 6. Database and persistence architecture

### Provider and schema management

EF Core 8 with the SQL Server provider is configured in `Backend.Infrastructure/DependencyInjection.cs`. The connection string key is `ConnectionStrings:DefaultConnection`; the checked-in default points to local SQL Server LocalDB. `AppDbContext` exposes nine `DbSet`s and configures keys, indexes, defaults, lengths, decimal types, and relationships through `OnModelCreating`.

No `Migrations/` directory or EF migration files are present. The root `db1.sql`, `db2.sql`, and `db3.sql` are hand-authored SQL scripts that appear to describe a staged schema setup and adjustment:

* `db1.sql` creates the core user, role, category, event, ticket, and registration tables, plus uniqueness/status constraints and base roles.
* `db2.sql` adds the permission catalog and many-to-many link tables.
* `db3.sql` removes the legacy `Users.RoleId` and `Permissions.Module` columns.
* `db5.sql` creates `AgentConversations` and `AgentActionAudits`, including user-scoped JSON conversation/tool history, pending confirmations, and action audit records. Apply this script before using the agent; database changes are not applied automatically at startup.

The entity model reflects the post-adjustment many-to-many role design: `User` has `UserRoles`, not a `RoleId`, and `Permission` has no `Module` property. No startup migration or database-creation step is configured. The database must already exist and have a schema compatible with the model; the startup seeder only inserts missing permission rows.

### Entities and relationships

```mermaid
erDiagram
    USERS ||--o{ USER_ROLES : has
    ROLES ||--o{ USER_ROLES : assigned
    ROLES ||--o{ ROLE_PERMISSIONS : grants
    PERMISSIONS ||--o{ ROLE_PERMISSIONS : included
    USERS ||--o{ EVENTS : organizes
    CATEGORIES ||--o{ EVENTS : classifies
    EVENTS ||--o{ TICKETS : offers
    USERS ||--o{ REGISTRATIONS : makes
    TICKETS ||--o{ REGISTRATIONS : reserves

    USERS {
        int Id PK
        string Email UK
        string FullName
        string PasswordHash
        bool IsActive
        bool IsDeleted
    }
    ROLES {
        int Id PK
        string Name UK
    }
    USER_ROLES {
        int UserId PK, FK
        int RoleId PK, FK
    }
    PERMISSIONS {
        int Id PK
        string Name UK
    }
    ROLE_PERMISSIONS {
        int RoleId PK, FK
        int PermissionId PK, FK
    }
    CATEGORIES {
        int Id PK
        string Name UK
    }
    EVENTS {
        int Id PK
        int OrganizerId FK
        int CategoryId FK
        string Status
        datetime StartTime
        datetime EndTime
    }
    TICKETS {
        int Id PK
        int EventId FK
        decimal Price
        int QuantityAvailable
    }
    REGISTRATIONS {
        int Id PK
        int UserId FK
        int TicketId FK
        int Quantity
        decimal TotalPrice
        string Status
    }
```

All entities use integer identity-style IDs except the join entities, whose composite primary keys are `(UserId, RoleId)` and `(RoleId, PermissionId)`. `Users.Email`, `Roles.Name`, `Categories.Name`, and `Permissions.Name` are unique. SQL scripts define `Event.Status` and `Registration.Status` check constraints and SQL cascade behavior for selected relationships; the EF model configures relationships and keys but does not repeat those check constraints in `OnModelCreating`.

The models include created/updated audit fields and active/deleted flags. Soft deletion is explicitly implemented for events and tickets and is used by category logic; repository query filters are hand-written rather than global EF filters. Filtering is not uniform across every repository method, so callers should use the intended service workflows rather than assume all repository reads exclude inactive/deleted rows.

### Repository behavior and transaction boundaries

Repositories encapsulate EF queries and generally call `SaveChangesAsync` within each write method. Event queries eager-load category, organizer, and tickets where response mapping needs them; registration queries include ticket/event details. Ticket inventory uses conditional `ExecuteUpdateAsync` to reserve a requested quantity only when enough remains and a second operation to release stock.

There is no visible shared Unit of Work or explicit transaction spanning repositories. In particular, registration creation reserves inventory and then inserts a registration through separate repository operations, and cancellation updates registration status and releases inventory separately. The atomic conditional stock update protects the individual inventory decrement; it does not by itself make the whole multi-step workflow one transaction.

## 7. Functional modules and relationships

| Module | Main service/controller | Repositories and entities | Main interaction |
|---|---|---|---|
| Authentication | `AuthController`, `AuthService`, `TokenService` | `IUserRepository`; `User`, `UserRole`, `Role`, `RolePermission`, `Permission` | Register attendee and hash password; login verifies hash; token service reads role/permission data and emits claims. |
| User profiles and roles | `UsersController`, `UserService`, `CurrentUserService` | `IUserRepository`; `User`, `UserRole`, `Role` | Read/update current profile; Admin can list users or replace multiple role assignments, but cannot change their own. |
| Categories | `CategoriesController`, `CategoryService` | Category contract/repository; `Category`, `Event` | List/update categories; service prevents deletion when events reference category. |
| Event catalog and management | `EventsController`, `EventService` | `IEventRepository`, category repository; `Event`, `Category`, `User`, `Ticket` | Public published-event search/detail; organizer-scoped management, conflict validation, status changes, ownership checks. |
| Ticket tiers and inventory | `TicketsController`, `EventsController`, `TicketService` | `ITicketRepository`, `IEventRepository`; `Ticket`, `Event` | Manage ticket tiers under authorized events; publish available sales-window tiers. |
| Registrations | `RegistrationsController`, `RegistrationService` | `IRegistrationRepository`, `ITicketRepository`; `Registration`, `Ticket`, `Event`, `User` | Register attendee for tickets, enforce ownership and availability, cancel registration, adjust stock. |
| Role and permission management | `RolesController`, `RoleManagementService` | `IRoleRepository`; `Role`, `Permission`, `RolePermission` | Create roles, list permissions, replace a role's permission set, and soft-delete custom roles with built-in/self-role protections. |
| AI agent | `IntelligenceController`, `AgentService`, `AgentToolRegistry` | `IAgentConversationRepository`; `AgentConversation`, `AgentActionAudit`; existing role and event/ticket/registration/category services | General conversational responses plus Gemini function calling with permission/role checks, confirmation gates, persisted conversation/tool history, and structured SSE progress events. |
| Frontend | Event, auth, dashboard, and admin screens | Typed Axios services; Zustand user/permission store | Browses events, reserves tickets, manages owned events/ticket tiers, edits profile, and exposes multi-role assignment and protected role-management tools when allowed. |

```mermaid
flowchart TD
    AUTH[Authentication] --> USER[Users and roles]
    AUTH --> RBAC[JWT roles and permission claims]
    RBAC --> API[Protected API actions]
    EVT[Event catalog and management] --> CAT[Categories]
    EVT --> TIX[Ticket tiers and inventory]
    REG[Registrations] --> TIX
    REG --> USER
    TIX --> EVT
    FE[React SPA] --> AUTH[Auth and session state]
    FE --> EVTUI[Event discovery and booking]
    FE --> DASH[Attendee and organizer workspace]
    FE --> ADMIN[Permission-gated admin tools]
    AUTH --> API[ASP.NET Core API]
    EVTUI --> API
    DASH --> API
    ADMIN --> API
```

The arrows represent functional dependencies, not separate deployable services. All backend modules live in the same API host and share the SQL Server database.

## 8. Frontend architecture

The frontend package uses React 19, TypeScript, Vite, React Router, React Query, Zustand, Axios, Tailwind CSS 4, and Lucide icons. `main.tsx` mounts the app with `BrowserRouter` and `QueryClientProvider`. `App.tsx` provides the shared header/footer, public routes, authenticated workspace routes, and permission guards.

The authenticated shell hosts `ChatbotSection`; its typed intelligence service POSTs the bearer token and incrementally parses SSE activity and assistant-response events. The chatbot renders tool progress, failures, follow-up questions, and confirmation controls.

| Route | Responsibility |
|---|---|
| `/` | Search and browse public events. |
| `/events/:id` | View published event details, available ticket tiers, and reserve tickets. |
| `/login`, `/register` | Authenticate or create an attendee account. |
| `/dashboard` | View/cancel own registrations and update the signed-in profile. |
| `/manage` | View managed events; create/update, publish/cancel, or delete events; manage ticket tiers. |
| `/admin` | Manage categories, roles/permissions, all registrations, and users' multiple role assignments when the corresponding access is available. |

`services/` contains resource-oriented Axios calls and unwraps the backend's `ApiResponse<T>.data`; non-generic success responses (delete/cancel) use `ApiResult`. Error payloads continue to use the backend `ApiError` contract and are shown through inline states or toast notifications. The Axios instance reads `VITE_API_BASE_URL` when supplied and otherwise targets `http://localhost:5330/api`.

The user store keeps the current profile, permission names, and bootstrap loading state. The JWT and expiration timestamp are stored in browser local storage; the request interceptor attaches the bearer token and clears expired credentials, while the response interceptor clears the session on 401. Frontend permission checks only control visible navigation/routes; backend policies and service ownership checks remain the security boundary. React Query handles loading, caching, and invalidation for API-backed pages. `App.css` supplies the application design system and responsive layouts; `index.css` imports Tailwind CSS.

`npm run build` runs the TypeScript project build and Vite production bundling; `npm run lint` runs ESLint. The repository has no frontend automated test suite.

## 9. Coding conventions and technical choices

### Existing conventions

* **Backend language/runtime:** C# with nullable reference types and implicit usings enabled; projects target `net8.0`.
* **Names:** PascalCase types and public methods; interfaces begin with `I`; controllers use plural resource names; DTOs commonly end with `Request`, `Response`, or `Dto`.
* **Organization:** API controllers, Application services/interfaces/DTOs, Domain models, and Infrastructure data/repositories are separated by project/folder.
* **DI:** constructor injection; scoped application services and repositories; extension methods group registrations.
* **Async:** I/O workflows return `Task`/`Task<T>`, use `Async` suffix on most operations, and generally accept/pass `CancellationToken`.
* **DTOs:** C# `record` types are used for most API request/response contracts; input records use DataAnnotations. Entity classes are not intended as HTTP response types.
* **HTTP:** lower-case resource routes under `/api`; action methods use HTTP verb attributes and explicit response metadata for Swagger.
* **Time:** event and ticket times use `DateTimeOffset` in request/response DTOs and are converted to UTC `DateTime` for persistence.
* **Persistence:** EF Core LINQ, eager loading, `AsNoTracking` for several reads, and repository interfaces/implementations.
* **Frontend:** `.tsx` for React components, `.ts` for Vite configuration, ES modules, TypeScript, and ESLint.

### Inconsistencies to account for

These are observations about the current source, not conventions to copy:

1. Application directly references Infrastructure and `TokenService` directly queries `AppDbContext`, so the project structure is layered but not strict Clean/Onion architecture.
2. `Backend.Infrastructure/Interfaces/ICategoryRepository.cs` resides in Infrastructure but declares the `Backend.Domain.Interfaces` namespace; other repository contracts use `Backend.Infrastructure.Interfaces`.
3. The database scripts are not EF migrations, and there is no migration execution at startup.
4. Permission rows are seeded, but role-permission mappings are not. Role-management endpoints require an existing authorized administrator to make initial assignments.
5. The auth response includes an empty refresh token; no refresh-token flow is implemented.
6. Successful API responses use the `ApiResponse` envelope, while validation and exception errors use the separate `ApiError` shape. Status values are strings rather than domain enums. Manual entity-to-DTO mapping is used despite the Mapster dependency.
7. Focused backend agent tests are in `Backend.Application.Tests`; the frontend has no automated test project.
8. `Backend.Api.http` still includes a `POST .../cancel` example that does not match the controller, whose cancellation route is `DELETE /api/registrations/{id}`; treat controllers as the route source of truth.

## 10. Guidelines for future AI development

### Mandatory: preserve the architecture that exists

1. **Do not add behavior to the wrong layer.** HTTP binding/status codes belong in controllers; use-case decisions and DTO mapping belong in Application services; SQL/EF operations belong in repositories and `AppDbContext`.
2. **Use request/response DTOs at API boundaries.** Do not expose EF entities directly from controllers.
3. **Reuse existing services, interfaces, repositories, DTOs, and entities.** Extend the established event-management module where appropriate instead of creating parallel implementations.
4. **Follow naming and async conventions.** Use PascalCase C# members, `I`-prefixed interfaces, resource-based `/api` routes, async I/O, and propagate `CancellationToken`.
5. **Use the existing exception and validation mechanism.** Use DataAnnotations for request shape rules and application exceptions for use-case failures; preserve the `ApiError` contract and status mapping.
6. **Preserve authentication and authorization semantics.** Use Bearer JWT, existing roles/permission constants and attributes, and explicit owner checks. Do not treat an `own` permission as an implied all-resource permission.
7. **Preserve repository use and soft-delete semantics.** Respect `IsActive`/`IsDeleted` and use the domain service workflow rather than bypassing it with controller-level EF queries.
8. **Avoid changing unrelated or pre-existing work.** Inspect the worktree and affected call sites before making edits; do not replace user changes or silently alter existing behavior.
9. **Keep frontend boundaries consistent.** Use React Router for routes, resource-oriented modules under `features/`, typed calls under `services/`, shared DTO contracts under `shared/types/`, React Query for server state, and the Zustand user store for session/permission state.
10. **Treat client-side permission checks as presentation only.** Continue enforcing authorization in the backend; never rely on hidden controls or route guards to secure an API operation.

### Mandatory permission-scope rule

For shared own/all endpoints, preserve both layers of authorization: the API policy allows either the exact own permission or its explicitly mapped broad permission, and the service applies the caller's ownership filter unless that broad permission is present. When adding a new own/all capability, update both its explicit mapping in `Permissions.GetAllScopePermissionFor` and the relevant service's owner check; do not introduce wildcard or implicit permission inheritance. Keep role-to-permission changes in `RoleManagementService`/`IRoleRepository`, not in controllers.

### Recommended, not yet established as a project convention

* Add focused tests for new use cases and authorization boundaries; there is currently no visible test framework or test project to follow.
* Introduce EF migrations or another documented, repeatable schema deployment process before changing entities/schema. The existing SQL scripts alone do not provide automated migration execution.
* Consider an explicit transaction for multi-repository operations such as reserving stock plus creating a registration, and changing registration status plus releasing stock.
* Keep secrets, live tokens, and environment-specific connection strings out of source control; use protected configuration for deployment.
* Keep API calls typed to backend DTOs and unwrap only the success envelope; preserve `ApiError` handling and invalidate relevant React Query keys after writes.

## 11. Source-of-truth files

For future changes, the most useful implementation entry points are:

* Startup and registrations: `Backend/Backend.Api/Program.cs`, `Backend/Backend.Application/DependencyInjection.cs`, `Backend/Backend.Infrastructure/DependencyInjection.cs`.
* HTTP contract and authorization: `Backend/Backend.Api/Controllers/`, `Backend/Backend.Api/Authorization/`.
* Use cases and contracts: `Backend/Backend.Application/Services/`, `Backend/Backend.Application/Interfaces/`, `Backend/Backend.Application/Dtos/`.
* Entity model and EF mapping: `Backend/Backend.Domain/Models/`, `Backend/Backend.Infrastructure/Data/AppDbContext.cs`.
* Queries and writes: `Backend/Backend.Infrastructure/Interfaces/`, `Backend/Backend.Infrastructure/Repositories/`.
* Role permission rules: `Backend/Backend.Application/Authorization/Permissions.cs` and `Backend/Backend.Api/Authorization/PermissionAuthorizationHandler.cs`.
* Current schema setup: root `db1.sql`, `db2.sql`, `db3.sql`, and `db5.sql` for agent persistence.
* Agent tools, orchestration, SSE contracts, and persistence: `Backend/Backend.Application/Services/AgentService.cs`, `AgentToolRegistry.cs`, `Backend/Backend.Api/Controllers/IntelligenceController.cs`, and `Backend/Backend.Infrastructure/Repositories/AgentConversationRepository.cs`.
* Current frontend entry point and route guards: `Frontend/src/main.tsx` and `Frontend/src/App.tsx`; feature screens are under `Frontend/src/features/`, with backend API calls in `Frontend/src/services/`.

