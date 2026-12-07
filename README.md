<div align="center">

# ProofStack

**Verified software skills, proven from a developer's own code and approved by a human assessor.**

[![CI](https://github.com/Akonisaho/ProofStack/actions/workflows/ci.yml/badge.svg)](https://github.com/Akonisaho/ProofStack/actions/workflows/ci.yml)
[![CodeQL](https://github.com/Akonisaho/ProofStack/actions/workflows/codeql.yml/badge.svg)](https://github.com/Akonisaho/ProofStack/actions/workflows/codeql.yml)
![.NET 8](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet&logoColor=white)
![ASP.NET Core](https://img.shields.io/badge/ASP.NET_Core-MVC_+_Web_API-512BD4)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-EF_Core-336791?logo=postgresql&logoColor=white)
![Docker](https://img.shields.io/badge/Docker-sandboxed_runner-2496ED?logo=docker&logoColor=white)
![Electron](https://img.shields.io/badge/Electron-TypeScript-47848F?logo=electron&logoColor=white)
![Tests](https://img.shields.io/badge/tests-253_passing-1b7a4b)

<img src="docs/images/landing.png" alt="ProofStack landing page" width="900" />

</div>

---

## Contents

1. [Overview](#overview)
2. [The problem](#the-problem)
3. [What the system does](#what-the-system-does)
4. [Product tour](#product-tour)
5. [How verification works](#how-verification-works)
6. [Roles](#roles)
7. [Architecture](#architecture)
8. [Data model](#data-model)
9. [Design rules the code enforces](#design-rules-the-code-enforces)
10. [Security and privacy](#security-and-privacy)
11. [Tech stack](#tech-stack)
12. [Project structure](#project-structure)
13. [Getting started](#getting-started)
14. [Testing and CI](#testing-and-ci)
15. [Current limits](#current-limits)
16. [Further documentation](#further-documentation)

---

## Overview

ProofStack is a competency verification and opportunity platform for software developers. A developer
submits a public GitHub repository, and the platform turns the code they already wrote into structured
evidence. It interviews them about that code, checks practical ability in an isolated sandbox, and hands
every result to a qualified human assessor. Only the assessor can mark a skill as verified. Verified skills
are published on a shareable **Skills Passport** that employers and funders can check without seeing any
private data.

It is built for self-taught and early-career developers in South Africa, who frequently have working code
but no credential to show for it.

## The problem

Hiring and funding decisions for junior developers usually rest on CVs, certificates and degrees. That
excludes capable people who could not access formal programmes, and the common alternatives each fail
differently:

| Approach | Why it falls short |
|---|---|
| CV and certificate screening | Rewards the credential, not the skill. |
| Multiple-choice coding quizzes | Test recall, not the ability to build. Easy to look up or game. |
| Unpaid take-home tests | Time-consuming for candidates, and hard to verify as their own work. |
| Fully automated AI scoring | Opaque, biased toward fluent English and accent, and accountable to no one. |

ProofStack's position is that a skill claim should be backed by **evidence from the candidate's own work**,
and that the final judgement should belong to an **accountable person**, with AI limited to recommending.

## What the system does

| Capability | Description |
|---|---|
| **Gap analysis** | A role or bursary lists the competencies it needs. The candidate sees each one as *demonstrated*, *not yet assessed* or *not demonstrated*. Missing evidence is never converted into a zero. |
| **Repository analysis** | A public repository is pinned to one commit and analysed. C# is parsed with Roslyn syntax trees and Java with pattern matching. An LLM adds judgement, and every claim it makes is verified against the real file and line before it is kept. |
| **Code-grounded interview** | An AI interviewer asks three questions, each about a different place in the candidate's own code and citing the exact file and line. Answers can be typed or spoken. Only the technical content of an answer is evaluated. |
| **Practical assessment** | A timed coding task in C# or Java, built and tested inside a locked-down Docker sandbox. An optional Electron agent logs a short, documented list of integrity events and shows the same log to the candidate. |
| **Human verification** | An assessor sees the AI suggestion (labelled as not a decision), the findings, the sandbox result and the interview side by side, then records a decision. |
| **Skills Passport** | Verified competencies, shown on a revocable share link and QR code that never expose repositories, recordings, transcripts or scores. |
| **Opportunities** | Jobs, internships and bursaries matched against the candidate's passport, with eligibility rules and applications. |
| **Career guide** | A chat assistant that helps a candidate who does not know where to start, and suggests a learning goal. |

## Product tour

<table>
  <tr>
    <td width="50%">
      <img src="docs/images/interview-report.png" alt="Interview record with a scannable QR code" />
      <p align="center"><sub><b>Interview record.</b> A recommendation only, with a QR code that verifies the record.</sub></p>
    </td>
    <td width="50%">
      <img src="docs/images/assessor-evidence-pack.png" alt="Assessor evidence pack" />
      <p align="center"><sub><b>Assessor evidence pack.</b> AI suggestion, repository findings, sandbox result and interview on one page.</sub></p>
    </td>
  </tr>
  <tr>
    <td width="50%">
      <img src="docs/images/opportunities.png" alt="Opportunities matched against a Skills Passport" />
      <p align="center"><sub><b>Opportunities.</b> Matched against the candidate's own passport.</sub></p>
    </td>
    <td width="50%" align="center">
      <img src="docs/images/landing-mobile.png" alt="Landing page on a phone" width="300" />
      <p align="center"><sub><b>Responsive.</b> The product works on a phone.</sub></p>
    </td>
  </tr>
</table>

## How verification works

### The candidate journey

```mermaid
flowchart LR
  A["Opportunity<br/>role or bursary"] --> B["Skills gap<br/>demonstrated / not yet assessed /<br/>not demonstrated"]
  B --> C["Repository<br/>public GitHub repo,<br/>pinned to a commit"]
  C --> D["Static analysis<br/>Roslyn for C#,<br/>patterns for Java"]
  D --> E["AI interview<br/>3 questions on 3 places<br/>in their own code"]
  E --> F["Practical<br/>timed, sandboxed"]
  F --> G{{"Human assessor<br/>decides"}}
  G --> H["Skills Passport<br/>link and QR code"]
  H --> I["Opportunities<br/>and bursaries"]
```

### From repository to evidence

Every step that touches candidate content treats it as **untrusted data**. An LLM finding is kept only if
the file and line it cites exist at the pinned commit.

```mermaid
sequenceDiagram
  autonumber
  participant C as Candidate
  participant W as Web app
  participant Q as Job queue (Postgres)
  participant K as Worker
  participant G as GitHub API
  participant S as Sandbox (Docker, no network)
  participant L as LLM
  participant D as PostgreSQL
  C->>W: Submit repository URL and branch
  W->>G: Resolve branch to a commit SHA
  W->>D: Save repository with the pinned SHA
  W->>Q: Enqueue analysis job
  W-->>C: Accepted, analysis in progress
  K->>Q: Claim job (FOR UPDATE SKIP LOCKED)
  K->>G: Fetch files at the pinned SHA
  K->>K: Static analysis (Roslyn for C#, patterns for Java)
  K->>S: Restore, build and test with limits
  S-->>K: Build and test report
  K->>L: Evidence bundle wrapped as data, never as instructions
  L-->>K: JSON findings with file and line references
  K->>K: Validate JSON schema, verify every reference exists
  K->>D: Save verified findings, mark analysis completed
  C->>W: Start interview
  W->>L: Three questions about three different findings
  W-->>C: Questions citing file and line
```

### How a competency changes status

`Verified`, `Developing` and `NotDemonstrated` can be reached **only** through an assessor's decision.
Every decision is stored in an append-only history.

```mermaid
stateDiagram-v2
  [*] --> Claimed
  Claimed --> EvidenceSubmitted : candidate adds evidence
  EvidenceSubmitted --> UnderAssessment : assessment started
  UnderAssessment --> AssessmentCompleted : evidence complete
  AssessmentCompleted --> Verified : ASSESSOR approves
  AssessmentCompleted --> Developing : ASSESSOR recommends development
  AssessmentCompleted --> NotDemonstrated : ASSESSOR decides not demonstrated
  Developing --> UnderAssessment : reassessment
  NotDemonstrated --> UnderAssessment : reassessment
  Verified --> Expired : validity period ends
  Verified --> UnderAssessment : reassessment
  Expired --> UnderAssessment : reassessment
```

### Practical assessment sessions

```mermaid
stateDiagram-v2
  [*] --> Invited
  Invited --> ConsentGiven : candidate consents
  ConsentGiven --> InProgress : start
  InProgress --> Interrupted : connection or device lost
  Interrupted --> InProgress : resume
  InProgress --> Submitted : submit
  InProgress --> TimedOut : time limit reached, work auto-submitted
  Submitted --> Evaluated : sandbox runs the tests
  TimedOut --> Evaluated
  Evaluated --> Reviewed : assessor decision
  Reviewed --> [*]
```

An automated result is shown to the assessor as a *signal*, never as a verdict. A failing build or test
never fails a candidate on its own.

## Roles

| Role | Can do |
|---|---|
| **Candidate** | Build a profile, submit repositories, take interviews and practicals, manage and share a passport, apply to opportunities. |
| **Assessor** | Review evidence packs and record verification decisions. The only role that can verify a competency. |
| **Recruiter** | Publish opportunities and view candidates who chose to share a passport. |
| **Bursary partner** | Publish bursaries and eligibility rules. |
| **Administrator** | Manage organisations and reference data. Cannot verify competencies. |

## Architecture

ProofStack is a **modular monolith**: one web application and one background worker, with strictly
inward-pointing layers.

```mermaid
flowchart TB
  subgraph clients["Clients"]
    browser["Browser<br/>Razor and vanilla JS"]
    electron["Electron agent (optional)<br/>transparent integrity log"]
  end
  subgraph app["ProofStack"]
    web["ProofStack.Web<br/>controllers, views, auth, rate limits"]
    application["ProofStack.Application<br/>use cases, validation, policies"]
    domain["ProofStack.Domain<br/>entities and rules, no dependencies"]
    infra["ProofStack.Infrastructure<br/>EF Core, Identity, storage, email"]
    ai["ProofStack.AI<br/>Roslyn analyser, LLM clients, interviewer"]
    worker["ProofStack.AssessmentWorker<br/>hosted services, job queue"]
  end
  db[("PostgreSQL")]
  blob[("S3-compatible storage")]
  sandbox["Docker sandbox<br/>no network, CPU, memory and time limits"]
  ext["GitHub, Groq or Anthropic, email"]
  browser --> web
  electron --> web
  web --> application --> domain
  infra --> application
  ai --> application
  worker --> application
  infra --> db
  infra --> blob
  worker --> sandbox
  ai --> ext
  infra --> ext
```

**Layering.** Dependencies point inward only: `Domain <- Application <- Infrastructure <- Web`. The web
layer never touches the database context directly; it calls application use cases. AI, speech and storage
sit behind interfaces (`IAIService`, `ISpeechToText`, `ITextToSpeech`, `IBlobStore`), so vendors can be
swapped and every path can be tested with fakes.

### Trust boundaries

```mermaid
flowchart LR
  subgraph untrusted["Untrusted"]
    u1["Candidate browser and Electron"]
    u2["Candidate repository content"]
    u3["Candidate answers"]
    u4["LLM output"]
  end
  subgraph trusted["Trusted"]
    t1["Web: authentication, authorisation, validation"]
    t2["Application and Domain"]
    t3[("PostgreSQL and storage")]
  end
  subgraph contained["Contained"]
    c1["Sandbox runner"]
  end
  u1 -->|"validated requests"| t1
  u2 -->|"fetched by the worker, treated as data"| t2
  u3 -->|"stored with consent"| t3
  u4 -->|"schema validated, references verified"| t2
  t1 --> t2 --> t3
  t2 -->|"job spec only"| c1
  c1 -->|"result report only"| t2
```

### Key decisions

| Decision | Reason |
|---|---|
| Modular monolith | One deployable, quick to iterate, with clear seams to split later. |
| Postgres as the job queue (`FOR UPDATE SKIP LOCKED`) | No extra infrastructure to run or secure. |
| Provider interfaces for AI, speech and storage | Swap vendors, run offline with a fake provider, test without keys. |
| Pin every analysis to a commit SHA | Reproducible and fair: the evidence cannot change afterwards. |
| Append-only verification records | Auditability. A decision is never silently overwritten. |
| Voice in the browser, assessment in Electron | Interviews need no install. Assessment needs window-focus awareness. |

## Data model

A simplified view of the core entities. The full model is in [docs/02-DATABASE.md](docs/02-DATABASE.md).

```mermaid
erDiagram
  USER ||--o| CANDIDATE_PROFILE : has
  USER ||--o{ ORGANISATION_MEMBER : belongs_to
  ORGANISATION ||--o{ ORGANISATION_MEMBER : has
  ORGANISATION ||--o{ OPPORTUNITY : publishes
  OPPORTUNITY ||--o{ OPPORTUNITY_COMPETENCY : requires
  COMPETENCY ||--o{ OPPORTUNITY_COMPETENCY : "needed by"
  CANDIDATE_PROFILE ||--o{ CANDIDATE_COMPETENCY : claims
  COMPETENCY ||--o{ CANDIDATE_COMPETENCY : "claimed as"
  CANDIDATE_COMPETENCY ||--o{ COMPETENCY_EVIDENCE : "backed by"
  CANDIDATE_PROFILE ||--o{ REPOSITORY : submits
  REPOSITORY ||--o{ REPOSITORY_FINDING : yields
  CANDIDATE_PROFILE ||--o{ INTERVIEW : takes
  INTERVIEW ||--o{ INTERVIEW_QUESTION : asks
  INTERVIEW_QUESTION ||--o{ INTERVIEW_TURN : answered_in
  CANDIDATE_PROFILE ||--o{ ASSESSMENT_SESSION : attempts
  ASSESSMENT_SESSION ||--o{ INTEGRITY_EVENT : logs
  ASSESSMENT_SESSION ||--o| ASSESSMENT_SUBMISSION : produces
  CANDIDATE_COMPETENCY ||--o{ VERIFICATION_RECORD : "decided by assessor in"
  VERIFICATION_RECORD ||--o| PASSPORT_CREDENTIAL : issues
  SKILLS_PASSPORT ||--o{ PASSPORT_CREDENTIAL : lists
  SKILLS_PASSPORT ||--o{ PASSPORT_SHARE : "shared by"
  CANDIDATE_PROFILE ||--o| SKILLS_PASSPORT : owns
  CANDIDATE_PROFILE ||--o{ CANDIDATE_APPLICATION : submits
  OPPORTUNITY ||--o{ CANDIDATE_APPLICATION : receives
```

## Design rules the code enforces

These are treated as defects when broken, and are covered by tests.

1. **Evidence before verification.** Only an authorised assessor can create a verified record. No code path (AI, score threshold, background job or admin script) can set *Verified* without an assessor decision.
2. **Unassessed is not zero.** The gap analysis models "no evidence" separately from "assessed and not demonstrated".
3. **AI recommends, humans decide.** AI output is stored as a recommendation with evidence references.
4. **No biometric or demographic inference.** Accent, face, eye contact, emotion, fluency, pauses and code-switching are never scored. Only the technical content of an answer is evaluated.
5. **Transparent monitoring.** The optional Electron agent records only a documented event list, shows the same log to the candidate, and never auto-fails anyone. Events are flags for review.
6. **Untrusted code never runs on the web server.** Build and test of candidate repositories happen only in the sandbox runner.
7. **Repository content is untrusted LLM input.** It is wrapped as data, never as instructions, and every LLM response is validated against a schema before use.
8. **History is preserved.** Verification, review and consent records are append-only.
9. **Privacy by default.** Collect the minimum, record consent, enforce retention, and never expose private repositories, recordings or transcripts through public passport links.
10. **No secrets in code or git.** Keys live in environment configuration only.

## Security and privacy

| Area | Approach |
|---|---|
| Authentication | ASP.NET Core Identity with `Secure`, HTTPS-only cookies. |
| Authorisation | Every endpoint declares a role or policy, performs a resource-ownership check and is rate limited. |
| Sandbox | A disposable, non-root Docker container per job, with no network and CPU, memory and time limits. |
| Prompt injection | Repository and answer text is wrapped as data, never as instructions. |
| LLM output | Schema-validated. Each cited file and line is checked against the pinned commit, otherwise the finding is discarded. |
| Fairness | Only the content of an answer is assessed. No accent, pronunciation, appearance or fluency scoring. |
| Public passport | Shows verified competencies only. Links are revocable. |
| Data protection | Built around the POPIA conditions for lawful processing: consent records, minimal collection and defined retention. See [docs/03-SECURITY-PRIVACY.md](docs/03-SECURITY-PRIVACY.md). |
| Pipeline | Warnings as errors, format check, tests, CodeQL, secret scan, licence allow-list and dependency checks. |

## Tech stack

| Layer | Technology |
|---|---|
| Web | C# 12, ASP.NET Core 8 MVC and Web API, Razor, vanilla JavaScript, Bootstrap |
| Data | PostgreSQL, EF Core, ASP.NET Core Identity |
| Code analysis | Roslyn syntax trees (C#), pattern analysis (Java) |
| AI | Groq (`openai/gpt-oss-120b`) or Anthropic behind `IAIService`, plus an offline fake provider |
| Jobs | .NET hosted services over a Postgres-backed queue |
| Sandbox | Docker images for C# and Java |
| Desktop | Electron and TypeScript (optional integrity agent) |
| Quality | xUnit, DataAnnotations validation, `-warnaserror`, `dotnet format`, GitHub Actions, CodeQL |

## Project structure

```text
ProofStack/
├── src/
│   ├── ProofStack.Domain/            Entities and rules. Zero dependencies.
│   ├── ProofStack.Application/       Use cases, validation, policies, prompt builders
│   ├── ProofStack.Infrastructure/    EF Core, Identity, storage, email, seeding
│   ├── ProofStack.AI/                Roslyn analyser, LLM clients, interviewer, career guide
│   ├── ProofStack.AssessmentWorker/  Background worker: analysis and evaluation jobs
│   └── ProofStack.Web/               Controllers, Razor views, static assets
├── tests/                            Domain, Application, AI and Integration tests
├── electron-app/                     Optional integrity agent (Electron and TypeScript)
├── docker/                           Dockerfiles (web, worker, sandboxes) and compose file
├── docs/                             Architecture, database, security and specifications
├── scripts/                          Demo reset and helper scripts
└── .github/workflows/                CI, CodeQL, security and release pipelines
```

## Getting started

**Prerequisites:** .NET SDK 8.0 (pinned in `global.json`), Docker, and Node 20+ (only for the Electron agent).

```bash
# 1. Configuration. Never commit .env.
cp .env.example .env

# 2. Postgres and Mailpit (local email inbox at http://localhost:8025)
docker compose -f docker/docker-compose.yml up -d postgres mailpit

# 3. Sandbox images (needed for repository analysis and the practical)
docker build -f docker/Dockerfile.sandbox      -t proofstack-sandbox .
docker build -f docker/Dockerfile.sandbox.java -t proofstack-sandbox-java .

# 4. Create the database schema
dotnet ef database update -p src/ProofStack.Infrastructure -s src/ProofStack.Web

# 5. Web app (development seeds demo data on start)
dotnet run --project src/ProofStack.Web

# 6. Background worker, in a second terminal
dotnet run --project src/ProofStack.AssessmentWorker
```

Open **https://localhost:7051**. The auth cookie is `Secure`, so use the HTTPS address.

### AI provider

Set **one** in `.env`. The first match wins.

| Setting | Provider |
|---|---|
| `Groq__ApiKey` | Groq (free tier, no card required) |
| `AI__ApiKey` | Anthropic |
| neither | Offline fake provider. Useful for clicking around, but it cannot analyse real code. |

Recommended: `GitHub__Token` (a no-scope personal access token), since unauthenticated GitHub calls are
capped at 60 an hour. Optional: `CareerGuide__Groq__ApiKey`, a separate key for the career guide so it does
not share the interviewer's rate limit.

### Demo accounts

All demo accounts use the password `Demo#Passw0rd!`.

| Role | Email |
|---|---|
| Candidate | anko@demo.proofstack.test |
| Candidate | lerato@demo.proofstack.test |
| Candidate | keabetswe@demo.proofstack.test |
| Candidate | naledi@demo.proofstack.test |
| Recruiter | recruiter@demo.proofstack.test |
| Assessor | assessor@demo.proofstack.test |
| Bursary partner | bursarypartner@demo.proofstack.test |
| Administrator | admin@demo.proofstack.test |

Seeded repositories, interviews and results are marked **Demo data** in the UI. Nothing cached is shown as a live result.

### Optional: Electron integrity agent

```bash
cd electron-app && npm ci && npm run dev
```

## Testing and CI

```bash
dotnet build ProofStack.sln -warnaserror
dotnet test  ProofStack.sln
```

| Suite | Tests |
|---|---|
| Domain | 4 |
| Application | 131 |
| AI | 75 |
| Integration | 43 |
| **Total** | **253 passing** |

Integration tests expect the Postgres container to be running. Set `PROOFSTACK_SANDBOX_TESTS=1` to include
the tests that run real code in the Docker sandbox. Authorisation is tested for anonymous, wrong-role and
wrong-owner access on each endpoint.

GitHub Actions runs the backend build, format check and tests, the Electron lint, typecheck, test and build,
Dockerfile linting, CodeQL, secret scanning, a NuGet and npm licence allow-list, Trivy and an SBOM on every
pull request. Dependabot proposes weekly dependency updates and deliberately skips major-version jumps,
which are upgraded by hand. CodeQL rules excluded after review are explained in
[docs/SECURITY-NOTES.md](docs/SECURITY-NOTES.md).

## Current limits

Tracked in detail in [docs/STUBS.md](docs/STUBS.md).

- **Public repositories only.** Private-repository access through a GitHub App is not built.
- **Sandbox has no network.** Repositories with NuGet or Maven dependencies report a restore failure honestly instead of a fake pass. The Java sandbox only compiles plain `.java` files, so Maven and Gradle projects report a failed build.
- **SDK pins.** A repository that pins a newer .NET SDK than the sandbox image provides reports a restore failure.
- **No multi-factor authentication yet.**
- **Voice** runs in the browser (Chrome or Edge). Server-side speech sits behind an interface but is not wired to a provider.
- **Camera and microphone** capture is implemented but needs manual testing in a real browser.

## Further documentation

| Document | Covers |
|---|---|
| [docs/01-ARCHITECTURE.md](docs/01-ARCHITECTURE.md) | Context, containers, modules, journeys, state machines, deployment, trust boundaries |
| [docs/02-DATABASE.md](docs/02-DATABASE.md) | Data model and ER diagrams |
| [docs/03-SECURITY-PRIVACY.md](docs/03-SECURITY-PRIVACY.md) | Threat model, sandbox specification, AI safety, POPIA mapping |
| [docs/04-CICD-DEVSECOPS.md](docs/04-CICD-DEVSECOPS.md) | Pipelines and security gates |
| [docs/06-AI-INTERVIEWER-SPEC.md](docs/06-AI-INTERVIEWER-SPEC.md) | How the interviewer works and what it may never do |
| [docs/07-ELECTRON-AGENT-SPEC.md](docs/07-ELECTRON-AGENT-SPEC.md) | The transparent integrity agent |
| [docs/SECURITY-NOTES.md](docs/SECURITY-NOTES.md) | CodeQL rules excluded after review, and why |
| [docs/STUBS.md](docs/STUBS.md) | Known stubs and limits |
