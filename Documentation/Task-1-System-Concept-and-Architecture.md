# Task 1: System Concept and Architecture

## 1. System concept

The Campus Services Management System (CSMS) is an application for requesting and coordinating services at a university. A student signs in, submits a request (for example, for a maintenance or IT service), and checks its status. Staff sign in to see requests assigned to them, work on those requests, and update their status. An administrator may manage user accounts and the service categories available in the system.

The system keeps requests and their status in one place. This gives students a way to follow their requests and gives staff a shared view of the work they need to handle.

Typical request statuses might be **Submitted**, **Assigned**, **In Progress**, **Waiting for Student**, **Completed**, or **Cancelled**. The application should enforce which status changes are allowed and who is allowed to make them. The exact statuses and permitted changes can be agreed as part of later requirements.

## 2. Main users and responsibilities

| User | Main responsibilities |
|---|---|
| Student | Sign in; create a service request; view only their own requests; update permitted details, such as a description or contact information when the request allows it; and follow the request status. |
| Staff member | Sign in; view service requests assigned to them; review request details; and update the status as work progresses. |
| Administrator (optional) | Manage user accounts, roles, and service categories. An administrator may also support assignment and configuration, if included in the agreed requirements. |

The system must check both identity (who signed in) and authorization (what that user is allowed to do). For example, a student should not be able to access another student's request by changing an identifier in a request to the API.

## 3. Concept map

```mermaid
flowchart TD
    Student[Student] -->|signs in, creates and follows| Client[MAUI Blazor Hybrid client]
    Staff[Staff member] -->|signs in, works on assigned requests| Client
    Admin[Administrator (optional)] -->|manages users and categories| Client

    Client -->|HTTPS requests and responses| API[ASP.NET Core Web API]
    API -->|validates identity and permissions| Auth[Identity and JWT authentication]
    API -->|calls application use cases| App[Application layer]
    App -->|uses entities and business rules| Domain[Domain layer]
    App -->|uses persistence and service contracts| Infra[Infrastructure layer]
    Infra -->|Entity Framework Core| DB[(Relational database, initially SQLite)]

    Domain --- Request[Service request and status rules]
    App --- UseCases[Create, view, update, assign and track requests]
    DB --- Data[Users, roles, categories and service requests]
```

In this diagram, the client communicates with the API over HTTP; it does not connect to the database. The API uses the application layer to perform operations. Business rules are represented in the domain and application layers, while infrastructure provides the database implementation.

## 4. Responsibilities of the main parts

| Part | Responsibility in this system |
|---|---|
| Frontend (MAUI Blazor Hybrid client) | Presents screens for signing in and working with requests. Collects user input, displays results and status, and calls the API using `HttpClient`. It can provide convenient input checks, but it is not the security boundary and does not access the database directly. |
| API (ASP.NET Core Web API) | Provides HTTP endpoints for the client. Validates incoming requests, authenticates users, applies authorization checks, calls application operations, and returns suitable responses. |
| Business logic (Application and Domain) | Defines and coordinates system operations and rules. Examples include who can view or update a request, which fields can be changed, how a request is assigned, and which status transitions are allowed. The domain contains core entities and rules; the application coordinates use cases through interfaces. |
| Database and data access (Infrastructure) | Stores and retrieves persistent data, such as users, roles, categories, service requests, assignments, and status information. Entity Framework Core maps application data to a relational database. SQLite is a practical initial choice for local development; another relational database can be considered later. |

The API is the only application component that accesses persistence. This keeps database credentials and database operations out of the client and allows the server to enforce the same rules for every client.

## 5. MAUI Blazor Hybrid and MAUI XAML

Both approaches can create a cross-platform .NET MAUI application. They differ mainly in how the user interface is built.

| Aspect | .NET MAUI Blazor Hybrid | Native .NET MAUI XAML |
|---|---|---|
| UI technology | Razor components using HTML and CSS, rendered inside an embedded Blazor WebView. | XAML markup and .NET code using native MAUI controls. |
| C# and web skills | Uses C# with familiar web UI concepts; useful when the developer already knows or wants to learn HTML and CSS. | Uses C# with XAML and MAUI's native control and layout model. |
| UI reuse | Razor components and web-style layout can be reused across pages; a shared web UI may be easier if a web client is added later, though a Hybrid app is still a native app package. | Shares much application code across MAUI platforms, while the UI is expressed using MAUI controls. |
| Platform integration | Can call native platform capabilities through .NET MAUI and supported interop, but the UI itself is hosted in a WebView. | Uses native MAUI controls and has a direct fit with MAUI APIs for platform-specific UI and interaction. |
| Suitability for this project | A reasonable fit for a form- and list-based campus service app, especially for a student familiar with web development. | A reasonable fit when native-control UI or a primarily XAML-based MAUI learning goal is preferred. |

Neither option is universally better. Blazor Hybrid is selected here for a straightforward, web-style interface built with C# and Razor. XAML remains a valid choice if native MAUI controls or XAML experience is a project priority.

## 6. Architecture style comparison

| Architecture | Basic idea | Advantages | Considerations for this project |
|---|---|---|---|
| Three-tier architecture | Separates presentation, application/business logic, and data storage into three broad tiers. | Simple to explain and suitable for a small application. Makes it clear that the UI, processing, and persistence have different jobs. | The tiers can still become tightly coupled internally unless their responsibilities and dependency rules are defined. |
| N-tier architecture | Divides an application into multiple logical or physical layers, such as client, API, services, data access, and database. | Supports separation of responsibilities and can suit larger systems or separately deployed services. | “More tiers” do not automatically mean better design. Extra layers can add complexity and indirection that a small assignment may not need. |
| Clean Architecture | Organizes code around business rules and use cases. Infrastructure and UI depend inward on abstractions and core policy; the core does not depend on database or UI frameworks. | Keeps important rules less dependent on implementation choices; supports testing and replacing infrastructure; gives clear project responsibilities. | Requires care with project references and interfaces. It can feel like extra structure if the system is extremely small. |

These are related but not identical concepts. Three-tier and N-tier describe broad ways to divide a system. Clean Architecture emphasizes the direction of source-code dependencies and keeping business rules independent. A Clean Architecture solution can also be deployed as a small number of tiers; it does not require many servers or services.

### Proposed project responsibilities and references

| Project | Responsibility | Main project references |
|---|---|---|
| `Campus.Domain` | Entities and core business rules, such as service request behavior and status invariants. | No dependency on the other solution projects. |
| `Campus.Application` | Use cases, DTOs, service interfaces, and application-level coordination. | `Campus.Domain`. |
| `Campus.Infrastructure` | Concrete database access and implementations of application interfaces. | `Campus.Application` and `Campus.Domain`. |
| `Campus.API` | HTTP endpoints, authentication and authorization configuration, and dependency-injection composition. | `Campus.Application` and `Campus.Infrastructure`. |
| `Campus.Client` | MAUI Blazor Hybrid user interface and API client services using `HttpClient`. | No direct reference to Infrastructure or database code; communicates with `Campus.API` over HTTP. |

The API is the composition point: it registers the application and infrastructure implementations with dependency injection. Constructor injection makes required services visible to the classes that use them and allows implementations to be substituted in tests.

## 7. Alternative technologies and approaches

| Alternative | What it would mean | Why it could be chosen or not chosen |
|---|---|---|
| ASP.NET Core MVC or Razor Pages instead of a separate MAUI client | Build a browser-based user interface hosted by the server. | Can simplify deployment for a web-only requirement. The requested project needs a MAUI client, so a separate API and Hybrid app better match the intended mobile-client architecture. |
| React, Angular, or another web frontend | Build a browser UI in a JavaScript or TypeScript framework and call the API. | Offers a large web ecosystem, but introduces a different frontend language and toolchain alongside C#. |
| Native MAUI XAML | Build the client UI with XAML and native MAUI controls. | A valid MAUI alternative; it may be preferable when native controls and XAML are the learning goals. |
| Direct client-to-database access | Let a client connect to the database without an API. | Not suitable here: it exposes data access to the client, makes authorization harder to enforce consistently, and violates the requirement that the client use the API. |
| SQL Server or PostgreSQL instead of SQLite | Use a server-oriented relational database. | Better suited to many deployment scenarios or concurrent users, but typically involves more local setup. SQLite keeps initial local development simple; the persistence implementation can be changed behind interfaces if requirements grow. |
| Minimal APIs instead of controllers | Define HTTP endpoints with ASP.NET Core route handlers. | Can reduce boilerplate for a small API. Controllers are a familiar, explicit structure for a beginner and make the assignment's API boundary easy to identify. |
| Microservices | Split functionality into independently deployed services. | Can help large systems with independent scaling and ownership, but adds deployment and communication complexity. It is unnecessary for the initial scope of a university assignment. |

The proposed technologies are not the only workable choices. The selection favors the stated assignment requirements, a consistent C#/.NET development experience, and a manageable local setup.

## 8. Technology justification

Clean Architecture with an ASP.NET Core Web API and a .NET MAUI Blazor Hybrid client is suitable for this project for the following reasons:

1. **It matches the required technologies.** The server uses ASP.NET Core, the client uses .NET MAUI Blazor Hybrid, and both can be developed in C#.
2. **It establishes a clear security boundary.** The client sends requests to the API rather than connecting to SQLite. The API can authenticate users and check whether a student owns a request or a staff member is assigned to it.
3. **It separates responsibilities.** The domain and application projects hold core rules and use cases; infrastructure handles persistence; the API exposes operations; and the client presents the user interface.
4. **It supports simpler testing and change.** Application interfaces can be tested independently of a live database, and a persistence implementation can be replaced without putting database code in the client.
5. **It is proportionate to the assignment.** The architecture creates understandable boundaries without requiring microservices or multiple servers. SQLite makes initial local development accessible, while the API and relational data model leave room for a different database if needed.
6. **It supports a form-based interface.** Blazor components are appropriate for screens such as sign-in, request forms, request lists, and status details. The client can use `HttpClient` to call the API.

ASP.NET Core Identity can provide user and role management, while JWT bearer authentication can allow the client to present an access token when calling protected API endpoints. Authorization must still be enforced by the API for each operation. The exact identity configuration, data model, endpoints, and UI are implementation tasks and are not part of this architecture concept document.

## Summary

The CSMS gives students a way to submit and track campus service requests and gives staff a way to manage requests assigned to them. An optional administrator can manage users and categories. A MAUI Blazor Hybrid client calls an ASP.NET Core Web API; the API invokes application use cases and is the only application component that accesses persistence. Clean Architecture provides project boundaries that keep business rules separate from the user interface and database implementation while remaining manageable for the assignment's initial scope.
