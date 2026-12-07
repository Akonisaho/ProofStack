<div align="center">

# ProofStack

**Verified software skills, from your own code, approved by a human.**

An AI-assisted competency verification and opportunity platform for self-taught developers in South Africa.

![.NET 8](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet&logoColor=white)
![ASP.NET Core MVC](https://img.shields.io/badge/ASP.NET_Core-MVC_+_Web_API-512BD4)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-EF_Core-336791?logo=postgresql&logoColor=white)
![Docker](https://img.shields.io/badge/Docker-sandboxed_runner-2496ED?logo=docker&logoColor=white)
![Electron](https://img.shields.io/badge/Electron-TypeScript-47848F?logo=electron&logoColor=white)
![Tests](https://img.shields.io/badge/tests-253_passing-1b7a4b)
![Built for](https://img.shields.io/badge/built_for-SLAY_HACKS_2026-0f766e)

<br />

<img src="docs/images/landing.png" alt="ProofStack landing page" width="900" />

</div>

---

## Contents

1. [The problem](#the-problem)
2. [The solution](#the-solution)
3. [Product tour](#product-tour)
4. [How it works](#how-it-works)
5. [Architecture](#architecture)
6. [Principles the code enforces](#principles-the-code-enforces)
7. [Security, privacy and responsible AI](#security-privacy-and-responsible-ai)
8. [Tech stack](#tech-stack)
9. [Project structure](#project-structure)
10. [Run it locally](#run-it-locally)
11. [Testing](#testing)
12. [Honest status](#honest-status)
13. [Documentation](#documentation)

---

## The problem

Talented self-taught developers in South Africa often have real, working code and no way to prove it.
Employers and bursary funders screen on CVs, certificates and degrees, so access to opportunity depends
on credentials a candidate may never have been able to afford. Existing alternatives each fail in a
different way:

| Approach | Why it falls short |
|---|---|
| CV and certificate screening | Rewards the credential, not the skill. Excludes people without access to formal programmes. |
| Multiple-choice coding quizzes | Test recall, not the ability to build. Easy to look up or game. |
| Take-home tests | Unpaid, time-consuming, and hard to verify as the candidate's own work. |
| Fully automated AI scoring | Opaque, biased towards fluent English and accent, and not accountable to anyone. |

This addresses the SLAY HACKS 2026 problem statement, **"Unequal access to opportunity"**.

## The solution

ProofStack lets a candidate prove what they can do **using the code they already wrote**, and puts a
qualified human in charge of the final decision.

1. The candidate submits a public GitHub repository.
2. Deterministic static analysis extracts real evidence from the code.
3. An interviewer, **Nolwazi**, asks three questions, each about a *different place in the candidate's own code*, citing the exact file and line.
4. A timed, sandboxed practical checks the rest.
5. A human **Assessor** reviews the evidence and is the **only** one who can mark a competency *Verified*.
6. Verified skills appear on a shareable **Skills Passport** (revocable link and QR code) that employers and funders can check without ever seeing private data.

> **AI recommends. Humans decide.** No score, threshold, background job or admin script can create a
> verified record without an Assessor decision.

## Product tour

<table>
  <tr>
    <td width="50%">
      <img src="docs/images/interview-report.png" alt="Interview report with a scannable QR code" />
      <p align="center"><sub><b>Interview record.</b> Recommendation only, with a scannable QR code to verify the record.</sub></p>
    </td>
    <td width="50%">
      <img src="docs/images/assessor-evidence-pack.png" alt="Assessor evidence pack" />
      <p align="center"><sub><b>Assessor evidence pack.</b> AI suggestion (labelled "not a decision"), repository findings, sandbox result and the interview, side by side.</sub></p>
    </td>
  </tr>
  <tr>
    <td width="50%">
      <img src="docs/images/opportunities.png" alt="Opportunities matched to a Skills Passport" />
      <p align="center"><sub><b>Opportunities.</b> Jobs, internships and bursaries matched against the candidate's own passport.</sub></p>
    </td>
    <td width="50%" align="center">
      <img src="docs/images/landing-mobile.png" alt="Landing page on a phone" width="300" />
      <p align="center"><sub><b>Responsive.</b> The whole product works on a phone.</sub></p>
    </td>
  </tr>
</table>

## How it works

### The candidate journey

```mermaid
flowchart LR
  A["Opportunity<br/>(role or bursary)"] --> B["Skills gap<br/>demonstrated / not yet assessed /<br/>not demonstrated"]
  B --> C["Repository<br/>public GitHub repo,<br/>pinned to a commit"]
  C --> D["Static analysis<br/>Roslyn (C#), patterns (Java)"]
  D --> E["AI interview<br/>3 questions on 3 places<br/>in their own code"]
  E --> F["Practical<br/>timed, sandboxed"]
  F --> G{{"Human Assessor<br/>decides"}}
  G --> H["Skills Passport<br/>link + QR code"]
  H --> I["Opportunities<br/>and bursaries"]
```

### From repository to evidence

Every step that touches candidate content treats it as **untrusted data**. LLM findings are kept only
if the file and line they cite really exist at the pinned commit.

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
  K->>L: Evidence bundle wrapped as data, never instructions
  L-->>K: JSON findings with file and line references
  K->>K: Validate JSON schema, verify every reference exists
  K->>D: Save verified findings, mark analysis completed
  C->>W: Start interview
  W->>L: Three questions about three different findings
  W-->>C: Questions citing file and line
```

### Who can change a competency's status

`Verified`, `Developing` and `NotDemonstrated` are reachable **only** through an Assessor's decision,
and every decision is stored in an append-only history.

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
  Submitted --> Evaluated : sandbox runs tests
  TimedOut --> Evaluated
  Evaluated --> Reviewed : assessor decision
  Reviewed --> [*]
```

An automated result is shown to the Assessor as a *signal*, never as a verdict. A failing build or test
never fails a candidate on its own.

## Architecture

ProofStack is a **modular monolith**: one deployable web app plus one background worker, with strict
inward-pointing layers.

```mermaid
flowchart TB
  subgraph clients["Clients"]
    browser["Browser<br/>Razor + vanilla JS"]
    electron["Electron agent (optional)<br/>transparent integrity log"]
  end
  subgraph app["ProofStack (modular monolith)"]
    web["ProofStack.Web<br/>controllers, views, auth, rate limits"]
    application["ProofStack.Application<br/>use cases, validation, policies"]
    domain["ProofStack.Domain<br/>entities, rules (no dependencies)"]
    infra["ProofStack.Infrastructure<br/>EF Core, Identity, storage, email"]
    ai["ProofStack.AI<br/>Roslyn analyser, LLM clients, interviewer"]
    worker["ProofStack.AssessmentWorker<br/>hosted services, job queue"]
  end
  db[("PostgreSQL")]
  blob[("S3-compatible storage")]
  sandbox["Docker sandbox<br/>no network, CPU/memory/time limits"]
  ext["GitHub, Groq / Anthropic, Email"]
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

**Layering rule.** Dependencies point inward only: `Domain <- Application <- Infrastructure <- Web`.
The web layer never touches the database context directly. It calls application use cases. AI, speech
and storage sit behind interfaces (`IAIService`, `ISpeechToText`, `ITextToSpeech`, `IBlobStore`), so
vendors can be swapped and every path can be tested with fakes.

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
    t1["Web: authn, authz, validation"]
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
| Modular monolith | One deployable, fast to build, clear seams to split later. |
| Postgres as the job queue (`FOR UPDATE SKIP LOCKED`) | No extra infrastructure to run or secure. |
| Provider interfaces for AI, speech and storage | Swap vendors, run offline with a fake provider, test without keys. |
| Pin every analysis to a commit SHA | Reproducible, and fair: the evidence cannot change after the fact. |
| Append-only verification records | Auditability. A decision is never silently overwritten. |
| Voice in the browser, assessment in Electron | Interviews need no install. Assessment needs window-focus awareness. |

## Principles the code enforces

These are treated as bugs if violated, and are covered by tests.

1. **Evidence before verification.** Only an authorised Assessor can create a Verified record. No code path (AI, score threshold, background job, admin script) can set Verified without an Assessor decision.
2. **Unassessed is not zero.** The gap analysis models "no evidence" separately from "assessed and not demonstrated".
3. **AI recommends, humans decide.** AI output is stored as a recommendation with evidence references.
4. **No biometric or demographic inference.** Accent, face, eye contact, emotion, fluency, pauses and code-switching are never scored. Only the technical content of an answer is evaluated.
5. **Transparent monitoring.** The optional Electron agent records only a documented event list, shows the same log to the candidate, and never auto-fails anyone. Events are flags for human review.
6. **Untrusted code never runs on the web server.** Build and test of candidate repositories happen only in the sandbox runner.
7. **Repository content is untrusted LLM input.** It is wrapped as data, never as instructions, and every LLM response is validated against a schema before use.
8. **History is preserved.** Verification, review and consent records are append-only.
9. **Privacy by default (POPIA).** Collect the minimum, record consent, enforce retention, and never expose private repositories, recordings or transcripts through public passport links.
10. **No secrets in code or git.** Keys live in environment configuration only.

## Security, privacy and responsible AI

| Area | What ProofStack does |
|---|---|
| Authentication | ASP.NET Core Identity with cookie auth (`Secure`, HTTPS only), roles and policies. |
| Authorisation | Every endpoint carries an explicit role or policy, a resource-ownership check and a rate limit. |
| Sandbox | Disposable Docker container per job, no network, CPU, memory and time limits, non-root. |
| Prompt injection | Repository and answer text is wrapped as data, never as instructions. |
| LLM output | Schema-validated. Each cited file and line is checked against the pinned commit, otherwise the finding is discarded. |
| Fairness | Only the content of an answer is assessed. No accent, pronunciation, appearance or fluency scoring. |
| Public passport | Shows verified competencies only. It never exposes repositories, recordings, transcripts or scores. Links are revocable. |
| POPIA | Consent is recorded, data collection is minimal, and retention is defined. See the mapping in [docs/03-SECURITY-PRIVACY.md](docs/03-SECURITY-PRIVACY.md). |
| CI | Build with warnings as errors, tests, CodeQL and a dependency and secret scan on every change. |

## Tech stack

| Layer | Technology |
|---|---|
| Web | C# 12, ASP.NET Core 8 MVC and Web API, Razor, vanilla JavaScript, Bootstrap |
| Data | PostgreSQL, EF Core, ASP.NET Core Identity |
| Code analysis | Roslyn syntax trees (C#), pattern analysis (Java) |
| AI | Groq (`openai/gpt-oss-120b`) or Anthropic, behind `IAIService`, with an offline fake provider |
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
│   └── ProofStack.Web/               Controllers, Razor views, wwwroot (CSS/JS)
├── tests/                            Domain, Application, AI and Integration tests
├── electron-app/                     Optional integrity agent (Electron + TypeScript)
├── docker/                           Dockerfiles (web, worker, sandboxes) and compose file
├── docs/                             Architecture, database, security, specs, runbooks
├── scripts/                          Demo reset and helper scripts
└── .github/workflows/                CI, CodeQL, security and release pipelines
```

## Run it locally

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
| `Groq__ApiKey` | Groq (free tier, no card, console.groq.com) |
| `AI__ApiKey` | Anthropic |
| neither | Offline fake provider. Fine for clicking around, but it cannot analyse real code. |

Recommended: `GitHub__Token` (a no-scope personal access token), because unauthenticated GitHub calls are capped at 60 an hour.
Optional: `CareerGuide__Groq__ApiKey`, a separate key for the "Not sure where to start?" guide so it does not share the interview's rate limit.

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

Seeded repositories, interviews and results are marked **Demo data** in the UI. Nothing cached is ever shown as a live result.

### Optional: Electron integrity agent

```bash
cd electron-app && npm ci && npm run dev
```

## Testing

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

## Honest status

What is real, and what is not, is tracked in [docs/STUBS.md](docs/STUBS.md). The headline limits:

- **Public repositories only.** Private-repo access through a GitHub App is not built.
- **Sandbox runs with no network.** Repositories with NuGet or Maven dependencies report a restore failure honestly instead of a fake pass. The Java sandbox only compiles plain `.java` files, so Maven and Gradle projects report "build failed".
- **SDK pins.** A repository that pins a newer .NET SDK than the sandbox image has will report a restore failure.
- **No MFA yet.**
- **Voice** runs in the browser (Chrome or Edge). Server-side speech is behind an interface but not wired to a provider.
- **Camera and microphone** capture is implemented but needs a manual test in a real browser.

## Documentation

| Document | What it covers |
|---|---|
| [docs/01-ARCHITECTURE.md](docs/01-ARCHITECTURE.md) | Context, containers, modules, journeys, state machines, deployment, trust boundaries |
| [docs/02-DATABASE.md](docs/02-DATABASE.md) | Data model and ER diagrams |
| [docs/03-SECURITY-PRIVACY.md](docs/03-SECURITY-PRIVACY.md) | Threat model, sandbox spec, AI safety, POPIA mapping |
| [docs/04-CICD-DEVSECOPS.md](docs/04-CICD-DEVSECOPS.md) | Pipelines and security gates |
| [docs/06-AI-INTERVIEWER-SPEC.md](docs/06-AI-INTERVIEWER-SPEC.md) | How the interviewer works and what it may never do |
| [docs/07-ELECTRON-AGENT-SPEC.md](docs/07-ELECTRON-AGENT-SPEC.md) | The transparent integrity agent |
| [docs/DEMO-RUNBOOK.md](docs/DEMO-RUNBOOK.md) | Step-by-step demo script and fallbacks |
| [docs/STUBS.md](docs/STUBS.md) | Known stubs and limits |

---

<div align="center">
<sub>Built for SLAY HACKS 2026 · Problem statement: Unequal access to opportunity</sub>
</div>
