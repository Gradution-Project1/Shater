# Shater Database Architecture — Canonical Unified Schema Specification

## 1. Document Control & Architectural Standards

- **Project**: Shater (B2C MVP Gamified AI Block-Coding Platform for Kids 6–9)
- **Target DBMS**: Microsoft SQL Server 2022+ / Azure SQL Database
- **Framework**: .NET 10 Modular Monolith / Entity Framework Core 10 
- **Character Encoding**: UTF-8 (`NVARCHAR` with `Latin1_General_100_CI_AS_SC_UTF8` collation for bilingual Arabic/English content)
- **Time Standard**: Universal Coordinated Time (`DATETIME2`, `SYSUTCDATETIME()`)
- **Execution Model**: Client-side Blockly engine; database stores serialized AST/Toolbox/State JSON.

---

## 2. Global Naming & Referential Conventions

1. **Entity Identifiers**:
   - System and transactional tables use auto-incrementing surrogate keys: `BIGINT IDENTITY(1,1) PRIMARY KEY`.
   - Pedagogical catalog tables use semantic keys: `VARCHAR(50) PRIMARY KEY` (e.g. `course_scratch_foundations`, `chap_01_intro_events`, `les_01_welcome_scratch`, `q01_variables_box`).
2. **Foreign Key Alignment**:
   - Every foreign key matches the referenced column's data type, character set, and byte length exactly.
   - All references to `Lessons(lesson_id)` are `VARCHAR(50)`.
   - All references to `Courses(course_id)` are `VARCHAR(50)`.
   - All references to `Chapters(chapter_id)` are `VARCHAR(50)`.
   - All references to `QuizQuestions(question_id)` are `VARCHAR(50)`.
   - All references to `Users(user_id)` and `ChildProfiles(child_id)` are `BIGINT`.
3. **Auditability & Soft State**:
   - Auditable operational mutations are logged via `AuditLogs` where `target_entity_id` is typed as `NVARCHAR(50)` to accommodate both surrogate and semantic keys.
   - Temporal auditing is preserved with default timestamps (`created_at DATETIME2 DEFAULT SYSUTCDATETIME()`).

---

## 3. Data Dictionary by Architectural Phase

### Phase 1: Foundation — Authentication, Identity & Access Control

#### 3.1 `Users`
- **Origin**: Phase 1 (Foundation)
- **Purpose**: Central parent account identity, credential store, and administrative user registry.
- **Primary Key**: `user_id` (`BIGINT`, Identity)

| Column Name | Data Type | Nullable | Default | Constraints / Descriptions |
| :--- | :--- | :--- | :--- | :--- |
| `user_id` | `BIGINT` | No | `IDENTITY(1,1)` | Surrogate Primary Key |
| `email` | `NVARCHAR(255)` | No | — | Unique parent/admin login email address (`UNIQUE`) |
| `password_hash` | `NVARCHAR(500)` | Yes | `NULL` | Argon2id / PBKDF2 hash. Nullable for social OAuth-only accounts |
| `email_verified` | `BIT` | No | `0` | Boolean verification status flag |
| `oauth_provider` | `NVARCHAR(50)` | Yes | `NULL` | Identity provider ('google', 'apple', or NULL for local credentials) |
| `oauth_id` | `NVARCHAR(255)` | Yes | `NULL` | Federated provider subject/user identifier |
| `failed_login_attempts`| `INT` | No | `0` | Consecutive failed attempts counter for brute-force lockouts |
| `locked_until` | `DATETIME2` | Yes | `NULL` | Lockout expiration timestamp |
| `role` | `NVARCHAR(50)` | No | `'Parent'` | RBAC role: `'Parent'`, `'Admin'`. (Teacher role deferred to R2) |
| `status` | `NVARCHAR(50)` | No | `'Active'` | Account lifecycle: `'Active'`, `'Inactive'`, `'Suspended'` |
| `created_at` | `DATETIME2` | No | `SYSUTCDATETIME()`| Account registration UTC timestamp |

- **Indexes**:
  - `PK_Users`: Clustered on `(user_id)`
  - `UQ_Users_Email`: Unique Non-Clustered on `(email)`
  - `IX_Users_OAuth`: Non-Clustered on `(oauth_provider, oauth_id)` WHERE `oauth_provider IS NOT NULL`

---

#### 3.2 `ChildProfiles`
- **Origin**: Phase 1 (Foundation), cross-phase bridge anchor for Phases 2, 3, and 4
- **Purpose**: Sub-accounts for children aged 6–9, encapsulating gamified progress and mascot settings.
- **Primary Key**: `child_id` (`BIGINT`, Identity)

| Column Name | Data Type | Nullable | Default | Constraints / Descriptions |
| :--- | :--- | :--- | :--- | :--- |
| `child_id` | `BIGINT` | No | `IDENTITY(1,1)` | Surrogate Primary Key |
| `parent_id` | `BIGINT` | No | — | FK -> `Users(user_id)`. Parent account owner |
| `nickname` | `NVARCHAR(100)` | No | — | Screen name displayed to child and in Cubey dialogues |
| `avatar_id` | `NVARCHAR(100)` | Yes | `NULL` | Identifier of selected avatar character asset |
| `dob_year_month` | `DATE` | Yes | `NULL` | Truncated birthdate (YYYY-MM-01) for COPPA-compliant age gating |
| `stealth_level` | `INT` | Yes | `NULL` | Initial assessment placement level (1=Spark, 2=Flame, 3=Blaze) |
| `xp` | `INT` | No | `0` | Cumulative experience points accrued |
| `level` | `INT` | No | `1` | Current learner progression level |
| `coin_balance` | `INT` | No | `0` | Virtual currency balance available for customization |
| `streak_current` | `INT` | No | `0` | Consecutive active learning days |
| `mascot_personality`| `NVARCHAR(100)` | Yes | `NULL` | Mascot interaction profile ('Friendly', 'Curious', 'Challenger') |

- **Indexes & Foreign Keys**:
  - `PK_ChildProfiles`: Clustered on `(child_id)`
  - `FK_ChildProfiles_Users`: `parent_id` REFERENCES `Users(user_id)` ON DELETE CASCADE
  - `IX_ChildProfiles_Parent`: Non-Clustered on `(parent_id)`

---

#### 3.3 `ParentalConsents`
- **Origin**: Phase 1 (Foundation)
- **Purpose**: COPPA/GDPR-K regulatory consent tracking; gates child account activation.
- **Primary Key**: `consent_id` (`BIGINT`, Identity)

| Column Name | Data Type | Nullable | Default | Constraints / Descriptions |
| :--- | :--- | :--- | :--- | :--- |
| `consent_id` | `BIGINT` | No | `IDENTITY(1,1)` | Surrogate Primary Key |
| `parent_id` | `BIGINT` | No | — | FK -> `Users(user_id)`. Consenting parent |
| `child_id` | `BIGINT` | No | — | FK -> `ChildProfiles(child_id)`. Unique (1 consent per child) |
| `consent_version`| `NVARCHAR(50)` | No | — | Version string of legal policy agreed to (e.g. 'v1.0_2026') |
| `consent_timestamp`| `DATETIME2`| No | `SYSUTCDATETIME()`| Legal agreement UTC timestamp |
| `ip_address` | `NVARCHAR(45)` | Yes | `NULL` | IPv4/IPv6 address of consent confirmation |

- **Indexes & Constraints**:
  - `PK_ParentalConsents`: Clustered on `(consent_id)`
  - `UQ_ParentalConsents_Child`: Unique on `(child_id)`
  - `FK_ParentalConsents_Users`: `parent_id` REFERENCES `Users(user_id)`
  - `FK_ParentalConsents_Child`: `child_id` REFERENCES `ChildProfiles(child_id)`

---

#### 3.4 `UserSessions`
- **Origin**: Phase 1 (Foundation)
- **Purpose**: JWT refresh token management and device session revocation.
- **Primary Key**: `session_id` (`BIGINT`, Identity)

| Column Name | Data Type | Nullable | Default | Constraints / Descriptions |
| :--- | :--- | :--- | :--- | :--- |
| `session_id` | `BIGINT` | No | `IDENTITY(1,1)` | Surrogate Primary Key |
| `user_id` | `BIGINT` | No | — | FK -> `Users(user_id)` |
| `refresh_token_hash`| `NVARCHAR(500)`| No | — | Cryptographic hash of the active refresh token (`UNIQUE`) |
| `device_info` | `NVARCHAR(500)`| Yes | `NULL` | Browser User-Agent / client device metadata |
| `ip_address` | `NVARCHAR(45)` | Yes | `NULL` | Originating IP address |
| `expires_at` | `DATETIME2` | No | — | Refresh token expiration timestamp |
| `revoked_at` | `DATETIME2` | Yes | `NULL` | Revocation timestamp upon logout or session invalidation |
| `created_at` | `DATETIME2` | No | `SYSUTCDATETIME()`| Session initiation timestamp |

- **Indexes**:
  - `PK_UserSessions`: Clustered on `(session_id)`
  - `UQ_UserSessions_Token`: Unique Non-Clustered on `(refresh_token_hash)`
  - `IX_UserSessions_User`: Non-Clustered on `(user_id, expires_at)`

---

#### 3.5 `PasswordResetTokens`
- **Origin**: Phase 1 (Foundation)
- **Purpose**: Secure, time-limited tokens for account password recovery.
- **Primary Key**: `reset_token_id` (`BIGINT`, Identity)

| Column Name | Data Type | Nullable | Default | Constraints / Descriptions |
| :--- | :--- | :--- | :--- | :--- |
| `reset_token_id` | `BIGINT` | No | `IDENTITY(1,1)` | Surrogate Primary Key |
| `user_id` | `BIGINT` | No | — | FK -> `Users(user_id)` |
| `token_hash` | `NVARCHAR(500)`| No | — | SHA-256 hash of random reset secret (`UNIQUE`) |
| `expires_at` | `DATETIME2` | No | — | Expiration threshold (typical: 30–60 minutes) |
| `used_at` | `DATETIME2` | Yes | `NULL` | Consumption timestamp |
| `ip_address` | `NVARCHAR(45)` | Yes | `NULL` | Requesting client IP |
| `created_at` | `DATETIME2` | No | `SYSUTCDATETIME()`| Token issuance timestamp |

---

#### 3.6 `EmailVerificationTokens`
- **Origin**: Phase 1 (Foundation)
- **Purpose**: Email verification tokens issued during registration and email change flows.
- **Primary Key**: `verification_id` (`BIGINT`, Identity)

| Column Name | Data Type | Nullable | Default | Constraints / Descriptions |
| :--- | :--- | :--- | :--- | :--- |
| `verification_id`| `BIGINT` | No | `IDENTITY(1,1)` | Surrogate Primary Key |
| `user_id` | `BIGINT` | No | — | FK -> `Users(user_id)` |
| `token_hash` | `NVARCHAR(500)`| No | — | Hash of verification secret (`UNIQUE`) |
| `expires_at` | `DATETIME2` | No | — | Verification link expiration timestamp |
| `verified_at` | `DATETIME2` | Yes | `NULL` | Timestamp when verification was completed |
| `created_at` | `DATETIME2` | No | `SYSUTCDATETIME()`| Token creation timestamp |

---

#### 3.7 `Plans`
- **Origin**: Phase 1 (Foundation)
- **Purpose**: Subscription tiers (e.g., Free Trial, Monthly Family, Annual Family).
- **Primary Key**: `plan_id` (`BIGINT`, Identity)

| Column Name | Data Type | Nullable | Default | Constraints / Descriptions |
| :--- | :--- | :--- | :--- | :--- |
| `plan_id` | `BIGINT` | No | `IDENTITY(1,1)` | Surrogate Primary Key |
| `name` | `NVARCHAR(100)`| No | — | Plan tier name (`UNIQUE`) |
| `monthly_price` | `DECIMAL(10,2)`| No | `0.00` | Monthly price in standard currency |
| `annual_price` | `DECIMAL(10,2)`| No | `0.00` | Annualized discounted price |
| `max_children` | `INT` | No | `1` | Child profile allocation cap (MVP limit: up to 3) |
| `feature_flags_json`| `NVARCHAR(MAX)`| Yes | `NULL` | Serialized JSON feature entitlements |

---

#### 3.8 `Subscriptions`
- **Origin**: Phase 1 (Foundation)
- **Purpose**: User plan assignments, billing lifecycles, and Stripe subscription bindings.
- **Primary Key**: `subscription_id` (`BIGINT`, Identity)

| Column Name | Data Type | Nullable | Default | Constraints / Descriptions |
| :--- | :--- | :--- | :--- | :--- |
| `subscription_id`| `BIGINT` | No | `IDENTITY(1,1)` | Surrogate Primary Key |
| `user_id` | `BIGINT` | No | — | FK -> `Users(user_id)` |
| `plan_id` | `BIGINT` | No | — | FK -> `Plans(plan_id)` |
| `status` | `NVARCHAR(50)` | No | — | Status: `'Trialing'`, `'Active'`, `'PastDue'`, `'Cancelled'`, `'Expired'` |
| `stripe_subscription_id`| `NVARCHAR(255)`| Yes | `NULL` | External Stripe subscription reference (`UNIQUE`) |
| `start_date` | `DATETIME2` | No | — | Subscription initiation timestamp |
| `end_date` | `DATETIME2` | Yes | `NULL` | Scheduled renewal or expiry timestamp |
| `billing_cycle` | `NVARCHAR(20)` | No | `'Monthly'` | Frequency: `'Monthly'`, `'Annual'` |

---

#### 3.9 `MFADevices`
- **Origin**: Phase 1 (Foundation)
- **Purpose**: Multi-factor authentication factors (mandatory for Admins, optional for Parents).
- **Primary Key**: `mfa_id` (`BIGINT`, Identity)

| Column Name | Data Type | Nullable | Default | Constraints / Descriptions |
| :--- | :--- | :--- | :--- | :--- |
| `mfa_id` | `BIGINT` | No | `IDENTITY(1,1)` | Surrogate Primary Key |
| `user_id` | `BIGINT` | No | — | FK -> `Users(user_id)` |
| `method` | `NVARCHAR(20)` | No | `'TOTP'` | Auth mechanism: `'TOTP'`, `'SMS'` |
| `secret_hash` | `NVARCHAR(500)`| No | — | Encrypted TOTP secret / phone credential |
| `backup_codes_json`| `NVARCHAR(MAX)`| Yes | `NULL` | JSON array of hashed single-use recovery codes |
| `is_enabled` | `BIT` | No | `0` | Activation flag confirmed via verification |
| `verified_at` | `DATETIME2` | Yes | `NULL` | Timestamp of initial factor confirmation |
| `created_at` | `DATETIME2` | No | `SYSUTCDATETIME()`| Device registration timestamp |

---

#### 3.10 `AccountDeletionRequests`
- **Origin**: Phase 1 (Foundation)
- **Purpose**: GDPR Right-to-be-Forgotten compliance; provides 30-day grace period purge queue.
- **Primary Key**: `request_id` (`BIGINT`, Identity)

| Column Name | Data Type | Nullable | Default | Constraints / Descriptions |
| :--- | :--- | :--- | :--- | :--- |
| `request_id` | `BIGINT` | No | `IDENTITY(1,1)` | Surrogate Primary Key |
| `user_id` | `BIGINT` | No | — | FK -> `Users(user_id)` |
| `requested_at` | `DATETIME2` | No | `SYSUTCDATETIME()`| Deletion submission timestamp |
| `scheduled_purge_at`| `DATETIME2`| No | — | Scheduled permanent deletion (requested_at + 30 days) |
| `status` | `NVARCHAR(20)` | No | `'Pending'` | Status: `'Pending'`, `'Cancelled'`, `'Completed'` |
| `cancelled_at` | `DATETIME2` | Yes | `NULL` | Timestamp if parent revokes request during grace window |

---

#### 3.11 `Waitlist`
- **Origin**: Phase 1 (Foundation)
- **Purpose**: Records age-gated rejections (< 6 years old) or capacity overflows for marketing follow-up.
- **Primary Key**: `waitlist_id` (`BIGINT`, Identity)

| Column Name | Data Type | Nullable | Default | Constraints / Descriptions |
| :--- | :--- | :--- | :--- | :--- |
| `waitlist_id` | `BIGINT` | No | `IDENTITY(1,1)` | Surrogate Primary Key |
| `parent_email` | `NVARCHAR(255)`| No | — | Contact email address |
| `child_nickname`| `NVARCHAR(100)`| Yes | `NULL` | Optional prospective child nickname |
| `child_dob` | `DATE` | Yes | `NULL` | Prospective child birthdate |
| `reason` | `NVARCHAR(50)` | No | `'UnderAge'` | Categorization: `'UnderAge'`, `'OverCapacity'`, `'Other'` |
| `status` | `NVARCHAR(20)` | No | `'Pending'` | Outreach status: `'Pending'`, `'Notified'`, `'Converted'` |
| `converted_user_id`| `BIGINT` | Yes | `NULL` | FK -> `Users(user_id)` once successfully onboarded |
| `created_at` | `DATETIME2` | No | `SYSUTCDATETIME()`| Waitlist entry creation timestamp |

---

### Phase 2: Learning Content, Curriculum & Assessment Engine

#### 3.12 `Courses`
- **Origin**: Phase 2 (Learning Content & Progress)
- **Purpose**: Top-level curricular track catalog (Spark, Flame, Blaze).
- **Primary Key**: `course_id` (`VARCHAR(50)`, Semantic)

| Column Name | Data Type | Nullable | Default | Constraints / Descriptions |
| :--- | :--- | :--- | :--- | :--- |
| `course_id` | `VARCHAR(50)` | No | — | Semantic Primary Key (e.g. `'course_scratch_foundations'`) |
| `track` | `VARCHAR(20)` | No | `'Spark'` | Pedagogical track: `'Spark'` (Ages 6–9), `'Flame'`, `'Blaze'` |
| `title_ar` | `NVARCHAR(200)`| No | — | Course display title in Arabic |
| `title_en` | `VARCHAR(200)` | No | — | Course display title in English |
| `description_ar`| `NVARCHAR(MAX)`| Yes | `NULL` | Arabic syllabus summary |
| `description_en`| `VARCHAR(MAX)` | Yes | `NULL` | English syllabus summary |
| `status` | `VARCHAR(20)` | No | `'Draft'` | CMS status: `'Draft'`, `'UnderReview'`, `'Approved'`, `'Published'`, `'Archived'` |
| `version` | `INT` | No | `1` | Immutable major published version counter |
| `total_sessions`| `INT` | No | `6` | Curricular session count |
| `estimated_hours`| `DECIMAL(4,1)`| No | `12.0` | Anticipated completion hours |
| `total_xp` | `INT` | No | `1500` | Cumulative XP reward for completion |
| `thumbnail_url` | `VARCHAR(500)` | Yes | `NULL` | Roadmap visual asset URL |
| `created_at` | `DATETIME2` | No | `SYSUTCDATETIME()`| Course creation timestamp |
| `updated_at` | `DATETIME2` | Yes | `NULL` | Modification timestamp |

---

#### 3.13 `Chapters`
- **Origin**: Phase 2 (Learning Content & Progress)
- **Purpose**: Milestone nodes within a course roadmap.
- **Primary Key**: `chapter_id` (`VARCHAR(50)`, Semantic)

| Column Name | Data Type | Nullable | Default | Constraints / Descriptions |
| :--- | :--- | :--- | :--- | :--- |
| `chapter_id` | `VARCHAR(50)` | No | — | Semantic Primary Key (e.g. `'chap_01_intro_events'`) |
| `course_id` | `VARCHAR(50)` | No | — | FK -> `Courses(course_id)` |
| `title_ar` | `NVARCHAR(200)`| No | — | Arabic chapter display title |
| `title_en` | `VARCHAR(200)` | No | — | English chapter display title |
| `sequence_order`| `INT` | No | — | Sequential index within course (1, 2, 3...) |
| `description_ar`| `NVARCHAR(MAX)`| Yes | `NULL` | Arabic pedagogical narrative |
| `question_pool_min_size`| `INT` | No | `25` | Minimum pool depth validation rule (>= 2.5x quiz size) |
| `source_sessions_json`| `NVARCHAR(MAX)`| Yes | `NULL` | JSON array of source sessions (e.g. `[1, 2]`) |
| `created_at` | `DATETIME2` | No | `SYSUTCDATETIME()`| Creation timestamp |
| `updated_at` | `DATETIME2` | Yes | `NULL` | Update timestamp |

---

#### 3.14 `Lessons`
- **Origin**: Phase 2 (Learning Content & Progress)
- **Purpose**: Granular interactive Blockly coding units and exploratory challenges.
- **Primary Key**: `lesson_id` (`VARCHAR(50)`, Semantic)

| Column Name | Data Type | Nullable | Default | Constraints / Descriptions |
| :--- | :--- | :--- | :--- | :--- |
| `lesson_id` | `VARCHAR(50)` | No | — | Semantic Primary Key (e.g. `'les_01_welcome_scratch'`) |
| `chapter_id` | `VARCHAR(50)` | No | — | FK -> `Chapters(chapter_id)` |
| `title_ar` | `NVARCHAR(200)`| No | — | Arabic lesson title |
| `title_en` | `VARCHAR(200)` | No | — | English lesson title |
| `type` | `VARCHAR(50)` | No | — | Lesson archetype: `'concept_and_explore'`, `'coding_challenge'`, `'guided_project'`, `'capstone_project'`, `'milestone_quiz'` |
| `sequence_order`| `INT` | No | — | Order within chapter node (1, 2, 3...) |
| `estimated_minutes`| `INT` | No | `15` | Target completion time budget |
| `xp_reward` | `INT` | No | `100` | Base XP awarded on first passing completion |
| `content_json` | `NVARCHAR(MAX)`| No | — | JSON contract: outlines, blockly_config (allowed_blocks, toolbox), socratic_hints (Tier 1-3), mascot_dialogue |
| `expected_solution_json`| `NVARCHAR(MAX)`| Yes | `NULL` | Abstract Syntax Tree (AST) JSON representation for automated diff engine |
| `created_at` | `DATETIME2` | No | `SYSUTCDATETIME()`| Creation timestamp |
| `updated_at` | `DATETIME2` | Yes | `NULL` | Last modified timestamp |

---

#### 3.15 `Enrollments`
- **Origin**: Phase 2 (Learning Content & Progress)
- **Purpose**: Student course registrations and active bookmark pointers.
- **Primary Key**: `enrollment_id` (`BIGINT`, Identity)

| Column Name | Data Type | Nullable | Default | Constraints / Descriptions |
| :--- | :--- | :--- | :--- | :--- |
| `enrollment_id` | `BIGINT` | No | `IDENTITY(1,1)` | Surrogate Primary Key |
| `child_id` | `BIGINT` | No | — | FK -> `ChildProfiles(child_id)` |
| `course_id` | `VARCHAR(50)` | No | — | FK -> `Courses(course_id)` |
| `status` | `VARCHAR(20)` | No | `'NotStarted'` | Status: `'NotStarted'`, `'InProgress'`, `'Completed'` |
| `current_chapter_id`| `VARCHAR(50)`| Yes | `NULL` | FK -> `Chapters(chapter_id)`. Active bookmark node |
| `current_lesson_id` | `VARCHAR(50)`| Yes | `NULL` | FK -> `Lessons(lesson_id)`. Active bookmark lesson |
| `enrolled_at` | `DATETIME2` | No | `SYSUTCDATETIME()`| Enrollment initiation timestamp |
| `completed_at` | `DATETIME2` | Yes | `NULL` | Graduation/completion timestamp |

- **Constraints & Business Rules**:
  - `UQ_Enrollments_Child_Course`: Unique on `(child_id, course_id)`
  - Application Service enforces maximum 2 active (`status = 'InProgress'`) courses per child.

---

#### 3.16 `LessonProgress`
- **Origin**: Phase 2 (Learning Content & Progress)
- **Purpose**: Granular progress, workspace auto-save, and Learner Proficiency Score (LPS) metrics.
- **Primary Key**: `progress_id` (`BIGINT`, Identity)

| Column Name | Data Type | Nullable | Default | Constraints / Descriptions |
| :--- | :--- | :--- | :--- | :--- |
| `progress_id` | `BIGINT` | No | `IDENTITY(1,1)` | Surrogate Primary Key |
| `child_id` | `BIGINT` | No | — | FK -> `ChildProfiles(child_id)` |
| `lesson_id` | `VARCHAR(50)` | No | — | FK -> `Lessons(lesson_id)` |
| `status` | `VARCHAR(20)` | No | `'NotStarted'` | Status: `'NotStarted'`, `'InProgress'`, `'Completed'`, `'Mastered'` |
| `lps_score` | `DECIMAL(5,2)`| No | `0.00` | Learner Proficiency Score (0.00–100.00%) |
| `stars_earned` | `INT` | No | `0` | Visual stars displayed to child (1–3) |
| `attempts` | `INT` | No | `0` | Execution / Run Code clicks count |
| `hints_used` | `INT` | No | `0` | Socratic hints consumed (reduces Hint Independence) |
| `time_spent_seconds`| `INT` | No | `0` | Active engagement duration |
| `last_workspace_json`| `NVARCHAR(MAX)`| Yes | `NULL` | Serialized Blockly workspace state for auto-resume |
| `completed_at` | `DATETIME2` | Yes | `NULL` | Completion timestamp |
| `updated_at` | `DATETIME2` | No | `SYSUTCDATETIME()`| Real-time auto-save timestamp |

- **Constraints**:
  - `UQ_LessonProgress_Child_Lesson`: Unique on `(child_id, lesson_id)`

---

#### 3.17 `ChapterAssessments`
- **Origin**: Phase 2 (Learning Content & Progress)
- **Purpose**: Milestone assessment parameters bound 1-to-1 with chapters.
- **Primary Key**: `assessment_id` (`BIGINT`, Identity)

| Column Name | Data Type | Nullable | Default | Constraints / Descriptions |
| :--- | :--- | :--- | :--- | :--- |
| `assessment_id` | `BIGINT` | No | `IDENTITY(1,1)` | Surrogate Primary Key |
| `chapter_id` | `VARCHAR(50)` | No | — | FK -> `Chapters(chapter_id)`. `UNIQUE` (1 per chapter) |
| `title_ar` | `NVARCHAR(200)`| No | — | Arabic assessment title |
| `title_en` | `VARCHAR(200)` | No | — | English assessment title |
| `pass_threshold`| `INT` | No | `70` | Passing percentage cutoff (70%) |
| `question_count`| `INT` | No | `10` | Randomized questions compiled per test attempt |
| `xp_reward` | `INT` | No | `150` | XP reward granted upon passing score |
| `pre_retry_hint_ar`| `NVARCHAR(MAX)`| Yes | `NULL` | Cubey secret weapon conceptual coaching hint shown prior to retry |
| `created_at` | `DATETIME2` | No | `SYSUTCDATETIME()`| Creation timestamp |

---

#### 3.18 `QuizQuestions`
- **Origin**: Phase 2 (Learning Content & Progress)
- **Purpose**: Centralized bank of assessment items across multiple formats.
- **Primary Key**: `question_id` (`VARCHAR(50)`, Semantic)

| Column Name | Data Type | Nullable | Default | Constraints / Descriptions |
| :--- | :--- | :--- | :--- | :--- |
| `question_id` | `VARCHAR(50)` | No | — | Semantic Primary Key (e.g. `'q01_variables_box'`) |
| `chapter_id` | `VARCHAR(50)` | Yes | `NULL` | FK -> `Chapters(chapter_id)`. Default association |
| `type` | `VARCHAR(50)` | No | — | Format: `'multiple_choice'`, `'block_selection'`, `'output_prediction'`, `'variable_concept'` |
| `topic` | `NVARCHAR(100)`| No | — | Pedagogical concept (e.g. 'Loops', 'Variables') for Knowledge Gap Detection |
| `prompt_ar` | `NVARCHAR(MAX)`| No | — | Arabic question prompt |
| `prompt_en` | `VARCHAR(MAX)` | Yes | `NULL` | English question prompt |
| `options_json` | `NVARCHAR(MAX)`| No | — | Valid JSON array of choices `[{id: 'A', text_ar: '...', image_url: '...'}]` |
| `correct_answer`| `VARCHAR(50)` | No | — | Key of correct option (e.g. `'A'`) |
| `explanation_ar`| `NVARCHAR(MAX)`| No | — | 1-sentence friendly Cubey explanation upon failure |
| `hint_ar` | `NVARCHAR(MAX)`| Yes | `NULL` | Optional contextual hint |
| `difficulty` | `VARCHAR(20)` | No | `'Easy'` | Difficulty level: `'Easy'`, `'Medium'`, `'Hard'` |
| `points` | `INT` | No | `10` | Point weighting for grading |
| `ai_generated` | `BIT` | No | `0` | Flagged if compiled via GPT-assisted CMS tool |
| `reviewed_by` | `VARCHAR(100)` | Yes | `NULL` | Human curator user/editor ID enforcing BR-008 |
| `created_at` | `DATETIME2` | No | `SYSUTCDATETIME()`| Item authoring timestamp |

---

#### 3.19 `ChapterQuestionPool`
- **Origin**: Phase 2 (Learning Content & Progress)
- **Purpose**: Many-to-many binding between chapters and question bank; supports pool depth validation.
- **Primary Key**: `pool_entry_id` (`BIGINT`, Identity)

| Column Name | Data Type | Nullable | Default | Constraints / Descriptions |
| :--- | :--- | :--- | :--- | :--- |
| `pool_entry_id` | `BIGINT` | No | `IDENTITY(1,1)` | Surrogate Primary Key |
| `chapter_id` | `VARCHAR(50)` | No | — | FK -> `Chapters(chapter_id)` |
| `question_id` | `VARCHAR(50)` | No | — | FK -> `QuizQuestions(question_id)` |
| `pool_min_size_met`| `BIT` | No | `0` | CMS publication flag: true when pool size >= 2.5x test size |

- **Constraints**:
  - `UQ_ChapterQuestionPool`: Unique on `(chapter_id, question_id)`

---

#### 3.20 `AssessmentAttempts`
- **Origin**: Phase 2 (Learning Content & Progress)
- **Purpose**: Assessment submission audit, dynamic question exclusions, and auto-scoring records.
- **Primary Key**: `attempt_id` (`BIGINT`, Identity)

| Column Name | Data Type | Nullable | Default | Constraints / Descriptions |
| :--- | :--- | :--- | :--- | :--- |
| `attempt_id` | `BIGINT` | No | `IDENTITY(1,1)` | Surrogate Primary Key |
| `child_id` | `BIGINT` | No | — | FK -> `ChildProfiles(child_id)` |
| `assessment_id` | `BIGINT` | No | — | FK -> `ChapterAssessments(assessment_id)` |
| `attempt_number`| `INT` | No | `1` | Sequential attempt counter (1, 2, 3...) |
| `question_ids_used_json`| `NVARCHAR(MAX)`| No| — | JSON array of questions presented (used as exclusion list for next retry) |
| `answers_json` | `NVARCHAR(MAX)`| Yes | `NULL` | Child responses and timing metadata |
| `score` | `DECIMAL(5,2)`| No | — | Percentage score achieved (0.00–100.00%) |
| `stars_earned` | `INT` | No | `0` | Stars attributed (1–3 stars) |
| `passed` | `BIT` | No | `0` | Boolean pass status (`score >= pass_threshold`) |
| `retry_hint_shown`| `BIT` | No | `0` | Tracks compliance with mandatory 5-second Cubey hint display |
| `created_at` | `DATETIME2` | No | `SYSUTCDATETIME()`| Submission timestamp |

---

#### 3.21 `StealthAssessmentResults`
- **Origin**: Phase 2 (Learning Content & Progress)
- **Purpose**: Unobtrusive diagnostic baseline screening determining initial learner placement.
- **Primary Key**: `result_id` (`BIGINT`, Identity)

| Column Name | Data Type | Nullable | Default | Constraints / Descriptions |
| :--- | :--- | :--- | :--- | :--- |
| `result_id` | `BIGINT` | No | `IDENTITY(1,1)` | Surrogate Primary Key |
| `child_id` | `BIGINT` | No | — | FK -> `ChildProfiles(child_id)`. `UNIQUE` (1 baseline per child) |
| `time_to_solve_seconds`| `INT` | No | — | Completion latency for introductory challenge |
| `hints_used` | `INT` | No | — | Hint assistance requests count |
| `attempts_count`| `INT` | No | — | Trial executions before reaching solution |
| `stealth_score` | `DECIMAL(5,2)`| No | — | Algorithmic screening diagnostic score |
| `assigned_level`| `VARCHAR(20)` | No | — | Initial track recommendation: `'Spark'`, `'Flame'`, `'Blaze'` |
| `assessed_at` | `DATETIME2` | No | `SYSUTCDATETIME()`| Screening completion timestamp |

---

#### 3.22 `OnboardingQuestionnaires`
- **Origin**: Phase 2 (Learning Content & Progress)
- **Purpose**: Initial learner profiling capturing prior experience, learning modality, and goals.
- **Primary Key**: `questionnaire_id` (`BIGINT`, Identity)

| Column Name | Data Type | Nullable | Default | Constraints / Descriptions |
| :--- | :--- | :--- | :--- | :--- |
| `questionnaire_id`| `BIGINT` | No | `IDENTITY(1,1)` | Surrogate Primary Key |
| `child_id` | `BIGINT` | No | — | FK -> `ChildProfiles(child_id)`. `UNIQUE` |
| `q1_prior_experience`| `VARCHAR(50)`| No | — | Prior exposure: `'none'`, `'scratch_jr'`, `'code_org'`, `'robotics'`, `'other'` |
| `q2_learning_style` | `VARCHAR(50)`| No | — | Modality preference: `'visual'`, `'storytelling'`, `'gaming'`, `'challenges'` |
| `q3_goal` | `VARCHAR(50)`| No | — | Creative goal: `'build_games'`, `'create_stories'`, `'curiosity'`, `'robotics'` |
| `submitted_at` | `DATETIME2` | No | `SYSUTCDATETIME()`| Questionnaire submission timestamp |

---

### Phase 3: AI Tutor & Interactive Coding

#### 3.23 `ChatSessions`
- **Origin**: Phase 3 (AI Tutor & Interactive Coding)
- **Purpose**: Conversational sessions between a child and Cubey (the AI tutor).
- **Primary Key**: `session_id` (`BIGINT`, Identity)

| Column Name | Data Type | Nullable | Default | Constraints / Descriptions |
| :--- | :--- | :--- | :--- | :--- |
| `session_id` | `BIGINT` | No | `IDENTITY(1,1)` | Surrogate Primary Key |
| `child_id` | `BIGINT` | No | — | FK -> `ChildProfiles(child_id)` |
| `lesson_id` | `VARCHAR(50)` | Yes | `NULL` | FK -> `Lessons(lesson_id)`. Reconciled semantic key |
| `started_at` | `DATETIME2` | No | `SYSUTCDATETIME()`| Session start timestamp |
| `ended_at` | `DATETIME2` | Yes | `NULL` | Session close timestamp |
| `total_turns` | `INT` | No | `0` | Running count of conversational dialogue exchanges (`CHECK >= 0`) |
| `total_tokens_used`| `INT` | No | `0` | Rollup sum of LLM tokens for billing and telemetry (`CHECK >= 0`) |
| `status` | `NVARCHAR(20)` | No | `'Active'` | Session status: `'Active'`, `'Ended'`, `'Flagged'` |

- **Indexes**:
  - `PK_ChatSessions`: Clustered on `(session_id)`
  - `IX_ChatSessions_Child`: Non-Clustered on `(child_id, started_at DESC)`

---

#### 3.24 `ChatMessages`
- **Origin**: Phase 3 (AI Tutor & Interactive Coding)
- **Purpose**: Granular dialogue turns, token telemetry, and child safety moderation results.
- **Primary Key**: `message_id` (`BIGINT`, Identity)

| Column Name | Data Type | Nullable | Default | Constraints / Descriptions |
| :--- | :--- | :--- | :--- | :--- |
| `message_id` | `BIGINT` | No | `IDENTITY(1,1)` | Surrogate Primary Key |
| `session_id` | `BIGINT` | No | — | FK -> `ChatSessions(session_id)` |
| `role` | `NVARCHAR(20)` | No | — | Turn author: `'User'`, `'Assistant'`, `'System'` |
| `content` | `NVARCHAR(MAX)`| No | — | Message dialogue text payload |
| `tokens_used` | `INT` | Yes | `NULL` | LLM token consumption for this individual turn (`CHECK >= 0`) |
| `safety_flagged`| `BIT` | No | `0` | Moderation filter result (1 = violation detected) |
| `safety_reason` | `NVARCHAR(200)`| Yes | `NULL` | Moderation category: `'PersonalInfo'`, `'Violence'`, `'OffTopic'` |
| `created_at` | `DATETIME2` | No | `SYSUTCDATETIME()`| Message generation timestamp |

- **Indexes**:
  - `PK_ChatMessages`: Clustered on `(message_id)`
  - `IX_ChatMessages_Session`: Non-Clustered on `(session_id, created_at)`
  - `IX_ChatMessages_Flagged`: Filtered Non-Clustered on `(session_id, created_at)` WHERE `safety_flagged = 1`

---

#### 3.25 `BlockDiffRequests`
- **Origin**: Phase 3 (AI Tutor & Interactive Coding)
- **Purpose**: Point-in-time snapshots of Blockly code analyzed by the AST Diff Engine for tiered hint generation.
- **Primary Key**: `diff_id` (`BIGINT`, Identity)

| Column Name | Data Type | Nullable | Default | Constraints / Descriptions |
| :--- | :--- | :--- | :--- | :--- |
| `diff_id` | `BIGINT` | No | `IDENTITY(1,1)` | Surrogate Primary Key |
| `child_id` | `BIGINT` | No | — | FK -> `ChildProfiles(child_id)` |
| `lesson_id` | `VARCHAR(50)` | No | — | FK -> `Lessons(lesson_id)`. Reconciled semantic key |
| `chat_session_id`| `BIGINT` | Yes | `NULL` | FK -> `ChatSessions(session_id)` if generated during chat |
| `child_workspace_json`| `NVARCHAR(MAX)`| No| — | Point-in-time Blockly serialization snapshot |
| `diff_summary` | `NVARCHAR(MAX)`| Yes | `NULL` | Human-readable pedagogical AST disparity summary |
| `similarity_score`| `DECIMAL(5,2)`| Yes | `NULL` | Distance metric (0.00–100.00%) |
| `hint_tier_delivered`| `INT` | Yes | `NULL` | Socratic hint tier delivered: `CHECK (hint_tier_delivered BETWEEN 1 AND 3)` |
| `created_at` | `DATETIME2` | No | `SYSUTCDATETIME()`| Analysis request timestamp |

- **Indexes**:
  - `PK_BlockDiffRequests`: Clustered on `(diff_id)`
  - `IX_BlockDiff_Child_Lesson`: Non-Clustered on `(child_id, lesson_id, created_at DESC)`

---

### Phase 4: Gamification, Operations & Monetization

#### 3.26 `Badges`
- **Origin**: Phase 4 (Gamification, Engagement & Operations)
- **Purpose**: Achievement badge metadata, automatic award rules, and reward bonuses.
- **Primary Key**: `badge_id` (`BIGINT`, Identity)

| Column Name | Data Type | Nullable | Default | Constraints / Descriptions |
| :--- | :--- | :--- | :--- | :--- |
| `badge_id` | `BIGINT` | No | `IDENTITY(1,1)` | Surrogate Primary Key |
| `name` | `NVARCHAR(100)`| No | — | Badge name (`UNIQUE`) |
| `category` | `NVARCHAR(100)`| Yes | `NULL` | Grouping category (e.g. 'Skill', 'Milestone', 'Social') |
| `description` | `NVARCHAR(MAX)`| Yes | `NULL` | Child-friendly description of how to unlock |
| `icon_url` | `NVARCHAR(1000)`| Yes | `NULL` | Visual icon asset URL |
| `badge_type` | `NVARCHAR(50)` | No | `'Manual'` | Category: `'LevelMilestone'`, `'ChapterComplete'`, `'Streak'`, `'ChallengeCount'`, `'Manual'` |
| `unlock_rule_json`| `NVARCHAR(MAX)`| Yes | `NULL` | Valid rule JSON (e.g. `{"type":"level_gte","value":11}`) |
| `xp_bonus` | `INT` | No | `0` | One-off XP reward upon unlocking |
| `coin_bonus` | `INT` | No | `0` | One-off virtual coin bonus |

---

#### 3.27 `BadgeEarned`
- **Origin**: Phase 4 (Gamification, Engagement & Operations)
- **Purpose**: Many-to-many relationship recording badges earned by children.
- **Primary Key**: `earned_id` (`BIGINT`, Identity)

| Column Name | Data Type | Nullable | Default | Constraints / Descriptions |
| :--- | :--- | :--- | :--- | :--- |
| `earned_id` | `BIGINT` | No | `IDENTITY(1,1)` | Surrogate Primary Key |
| `child_id` | `BIGINT` | No | — | FK -> `ChildProfiles(child_id)` |
| `badge_id` | `BIGINT` | No | — | FK -> `Badges(badge_id)` |
| `earned_at` | `DATETIME2` | No | `SYSUTCDATETIME()`| Timestamp when criteria was met |

- **Constraints**:
  - `UQ_BadgeEarned_Child_Badge`: Unique on `(child_id, badge_id)`

---

#### 3.28 `XPTransactions`
- **Origin**: Phase 4 (Gamification, Engagement & Operations)
- **Purpose**: Append-only immutable ledger tracking all XP and Coin mutations.
- **Primary Key**: `transaction_id` (`BIGINT`, Identity)

| Column Name | Data Type | Nullable | Default | Constraints / Descriptions |
| :--- | :--- | :--- | :--- | :--- |
| `transaction_id`| `BIGINT` | No | `IDENTITY(1,1)` | Surrogate Primary Key |
| `child_id` | `BIGINT` | No | — | FK -> `ChildProfiles(child_id)` |
| `event_type` | `NVARCHAR(50)` | No | — | Event archetype: `'LessonComplete'`, `'AssessmentPass'`, `'DailyChallenge'`, `'StreakBonus'`, `'BadgeEarned'`, `'PerfectScore'`, `'FreePlaySave'`, `'LevelUp'` |
| `xp_delta` | `INT` | No | `0` | Net change in experience points |
| `coin_delta` | `INT` | No | `0` | Net change in virtual coins |
| `source_entity_type`| `NVARCHAR(50)`| Yes | `NULL` | Source entity type ('Lesson', 'ChapterAssessment', 'DailyChallenge', 'Badge') |
| `source_entity_id`| `NVARCHAR(50)`| Yes | `NULL` | Polymorphic ID supporting both BIGINT and semantic VARCHAR keys |
| `created_at` | `DATETIME2` | No | `SYSUTCDATETIME()`| Ledger insertion timestamp |

- **Indexes**:
  - `PK_XPTransactions`: Clustered on `(transaction_id)`
  - `IX_XPTransactions_Child_Date`: Non-Clustered on `(child_id, created_at DESC)`
  - `UQ_XPTransactions_Deduplication`: Filtered Unique on `(child_id, event_type, source_entity_type, source_entity_id)` WHERE `source_entity_id IS NOT NULL`

---

#### 3.29 `DailyChallenges`
- **Origin**: Phase 4 (Gamification, Engagement & Operations)
- **Purpose**: Daily bite-sized puzzle missions authored by Admins.
- **Primary Key**: `challenge_id` (`BIGINT`, Identity)

| Column Name | Data Type | Nullable | Default | Constraints / Descriptions |
| :--- | :--- | :--- | :--- | :--- |
| `challenge_id` | `BIGINT` | No | `IDENTITY(1,1)` | Surrogate Primary Key |
| `title` | `NVARCHAR(200)`| No | — | Challenge title |
| `description` | `NVARCHAR(MAX)`| Yes | `NULL` | Arabic/English challenge instructions |
| `starter_workspace_json`| `NVARCHAR(MAX)`| Yes| `NULL` | Pre-configured Blockly starter workspace |
| `expected_solution_json`| `NVARCHAR(MAX)`| Yes| `NULL` | AST expected solution for automated grading |
| `difficulty` | `NVARCHAR(50)` | No | `'Easy'` | Difficulty: `'Easy'`, `'Medium'`, `'Hard'` |
| `xp_reward` | `INT` | No | `0` | Challenge XP payout |
| `coin_reward` | `INT` | No | `0` | Challenge Coin payout |
| `active_date` | `DATE` | No | — | Active calendar day (`UNIQUE`) |
| `curated_by` | `BIGINT` | No | — | FK -> `Users(user_id)`. Admin author |
| `second_reviewer_id`| `BIGINT`| No | — | FK -> `Users(user_id)`. Mandatory second reviewer (`CHECK <> curated_by`) |

---

#### 3.30 `ChallengeSubmissions`
- **Origin**: Phase 4 (Gamification, Engagement & Operations)
- **Purpose**: Child daily puzzle submissions and outcome tracking.
- **Primary Key**: `submission_id` (`BIGINT`, Identity)

| Column Name | Data Type | Nullable | Default | Constraints / Descriptions |
| :--- | :--- | :--- | :--- | :--- |
| `submission_id` | `BIGINT` | No | `IDENTITY(1,1)` | Surrogate Primary Key |
| `child_id` | `BIGINT` | No | — | FK -> `ChildProfiles(child_id)` |
| `challenge_id` | `BIGINT` | No | — | FK -> `DailyChallenges(challenge_id)` |
| `passed` | `BIT` | No | — | Pass/fail status verified by AST comparison |
| `submitted_at` | `DATETIME2` | No | `SYSUTCDATETIME()`| Submission timestamp |

- **Constraints**:
  - `UQ_ChallengeSubmissions_Child_Day`: Unique on `(child_id, challenge_id)` (one attempt counted per day)

---

#### 3.31 `Certificates`
- **Origin**: Phase 4 (Gamification, Engagement & Operations)
- **Purpose**: Verifiable course completion graduation credentials.
- **Primary Key**: `certificate_id` (`BIGINT`, Identity)

| Column Name | Data Type | Nullable | Default | Constraints / Descriptions |
| :--- | :--- | :--- | :--- | :--- |
| `certificate_id`| `BIGINT` | No | `IDENTITY(1,1)` | Surrogate Primary Key |
| `child_id` | `BIGINT` | No | — | FK -> `ChildProfiles(child_id)` |
| `course_id` | `VARCHAR(50)` | No | — | FK -> `Courses(course_id)`. Reconciled semantic key |
| `certificate_code`| `NVARCHAR(100)`| No | — | Verifiable structured code: `CERT-{year}-{track}-{course}-{child}-{seq}` (`UNIQUE`) |
| `pdf_blob_path` | `NVARCHAR(1000)`| No| — | Cloud storage URL for downloadable PDF document |
| `generated_at` | `DATETIME2` | No | `SYSUTCDATETIME()`| Issuance timestamp |

- **Constraints**:
  - `UQ_Certificates_Child_Course`: Unique on `(child_id, course_id)`

---

#### 3.32 `ScreenTimeConfig`
- **Origin**: Phase 4 (Gamification, Engagement & Operations)
- **Purpose**: Parental screen time restrictions, daily minute quotas, and quiet hours.
- **Primary Key**: `config_id` (`BIGINT`, Identity)

| Column Name | Data Type | Nullable | Default | Constraints / Descriptions |
| :--- | :--- | :--- | :--- | :--- |
| `config_id` | `BIGINT` | No | `IDENTITY(1,1)` | Surrogate Primary Key |
| `child_id` | `BIGINT` | No | — | FK -> `ChildProfiles(child_id)`. `UNIQUE` |
| `daily_limit_minutes`| `INT` | No | `60` | Daily usage budget (`CHECK > 0`) |
| `quiet_hours_start` | `TIME` | Yes | `NULL` | Bedtime lockout start time (e.g. 20:00:00) |
| `quiet_hours_end` | `TIME` | Yes | `NULL` | Bedtime lockout release time (e.g. 07:00:00) |

---

#### 3.33 `ScreenTimeEvents`
- **Origin**: Phase 4 (Gamification, Engagement & Operations)
- **Purpose**: Real-time audit log of screen time limit triggers, extensions, and unauthorized attempts.
- **Primary Key**: `event_id` (`BIGINT`, Identity)

| Column Name | Data Type | Nullable | Default | Constraints / Descriptions |
| :--- | :--- | :--- | :--- | :--- |
| `event_id` | `BIGINT` | No | `IDENTITY(1,1)` | Surrogate Primary Key |
| `child_id` | `BIGINT` | No | — | FK -> `ChildProfiles(child_id)` |
| `event_type` | `NVARCHAR(50)` | No | — | Category: `'LimitReached'`, `'ExtensionGranted'`, `'BypassAttempt'` |
| `metadata_json` | `NVARCHAR(MAX)`| Yes | `NULL` | JSON metadata (e.g. `{"minutes_granted": 15}`) |
| `triggered_by` | `BIGINT` | Yes | `NULL` | FK -> `Users(user_id)`. Parent granting extension or NULL for system |
| `event_timestamp`| `DATETIME2` | No | `SYSUTCDATETIME()`| Event timestamp |

---

#### 3.34 `Payments`
- **Origin**: Phase 4 (Gamification, Engagement & Operations)
- **Purpose**: Stripe financial charge audit and payment intent status tracking.
- **Primary Key**: `payment_id` (`BIGINT`, Identity)

| Column Name | Data Type | Nullable | Default | Constraints / Descriptions |
| :--- | :--- | :--- | :--- | :--- |
| `payment_id` | `BIGINT` | No | `IDENTITY(1,1)` | Surrogate Primary Key |
| `user_id` | `BIGINT` | No | — | FK -> `Users(user_id)`. Paying parent |
| `subscription_id`| `BIGINT` | Yes | `NULL` | FK -> `Subscriptions(subscription_id)` |
| `stripe_payment_intent_id`| `NVARCHAR(255)`| No| — | Stripe idempotency key (`UNIQUE`) |
| `amount` | `DECIMAL(10,2)`| No | — | Amount charged (`CHECK >= 0`) |
| `currency` | `NVARCHAR(3)` | No | `'USD'` | ISO 4217 currency code |
| `status` | `NVARCHAR(50)` | No | — | Stripe status: `'requires_payment_method'`, `'requires_confirmation'`, `'requires_action'`, `'processing'`, `'succeeded'`, `'canceled'` |
| `paid_at` | `DATETIME2` | Yes | `NULL` | Succeeded charge timestamp |
| `created_at` | `DATETIME2` | No | `SYSUTCDATETIME()`| Record creation timestamp |

---

#### 3.35 `Notifications`
- **Origin**: Phase 4 (Gamification, Engagement & Operations)
- **Purpose**: Omnichannel notifications dispatched to parents or children.
- **Primary Key**: `notification_id` (`BIGINT`, Identity)

| Column Name | Data Type | Nullable | Default | Constraints / Descriptions |
| :--- | :--- | :--- | :--- | :--- |
| `notification_id`| `BIGINT` | No | `IDENTITY(1,1)` | Surrogate Primary Key |
| `user_id` | `BIGINT` | Yes | `NULL` | FK -> `Users(user_id)`. Parent recipient |
| `child_id` | `BIGINT` | Yes | `NULL` | FK -> `ChildProfiles(child_id)`. Child recipient |
| `channel` | `NVARCHAR(20)` | No | `'Push'` | Channel: `'Push'`, `'Email'`, `'InApp'` |
| `category` | `NVARCHAR(50)` | No | `'Progress'`| Category: `'Achievement'`, `'Progress'`, `'Payment'`, `'System'` |
| `title` | `NVARCHAR(200)`| No | — | Subject or headline |
| `body` | `NVARCHAR(MAX)`| No | — | Notification body content |
| `payload_json` | `NVARCHAR(MAX)`| Yes | `NULL` | Deep link or context metadata |
| `status` | `NVARCHAR(20)` | No | `'Pending'` | Delivery state: `'Pending'`, `'Sent'`, `'Failed'`, `'Read'` |
| `sent_at` | `DATETIME2` | Yes | `NULL` | Dispatch timestamp |
| `read_at` | `DATETIME2` | Yes | `NULL` | Acknowledgment timestamp |
| `created_at` | `DATETIME2` | No | `SYSUTCDATETIME()`| Record creation timestamp |

- **Constraints**:
  - `CK_Notifications_Recipient`: `CHECK ((user_id IS NOT NULL AND child_id IS NULL) OR (user_id IS NULL AND child_id IS NOT NULL))`

---

#### 3.36 `NotificationPreferences`
- **Origin**: Phase 4 (Gamification, Engagement & Operations)
- **Purpose**: Per-user channel and topic opt-in preferences.
- **Primary Key**: `preference_id` (`BIGINT`, Identity)

| Column Name | Data Type | Nullable | Default | Constraints / Descriptions |
| :--- | :--- | :--- | :--- | :--- |
| `preference_id` | `BIGINT` | No | `IDENTITY(1,1)` | Surrogate Primary Key |
| `user_id` | `BIGINT` | No | — | FK -> `Users(user_id)` |
| `channel` | `NVARCHAR(20)` | No | — | Channel: `'Push'`, `'Email'` |
| `category` | `NVARCHAR(50)` | No | — | Category: `'Achievement'`, `'Progress'`, `'Payment'`, `'System'` |
| `is_enabled` | `BIT` | No | `1` | Opt-in toggle (default enabled) |

- **Constraints**:
  - `UQ_NotificationPreferences`: Unique on `(user_id, channel, category)`

---

#### 3.37 `AuditLogs`
- **Origin**: Phase 4 (Gamification, Engagement & Operations)
- **Purpose**: Tamper-evident operational audit trail for sensitive actions.
- **Primary Key**: `log_id` (`BIGINT`, Identity)

| Column Name | Data Type | Nullable | Default | Constraints / Descriptions |
| :--- | :--- | :--- | :--- | :--- |
| `log_id` | `BIGINT` | No | `IDENTITY(1,1)` | Surrogate Primary Key |
| `actor_user_id` | `BIGINT` | No | — | FK -> `Users(user_id)`. Performing Admin or Parent |
| `action` | `NVARCHAR(100)`| No | — | Operation code (e.g. `'Course.Publish'`, `'Account.Delete'`) |
| `target_entity_type`| `NVARCHAR(50)`| No| — | Target entity domain (e.g. `'Course'`, `'Lesson'`, `'User'`) |
| `target_entity_id`| `NVARCHAR(50)`| No | — | Reconciled identifier supporting both numeric and semantic keys |
| `before_json` | `NVARCHAR(MAX)`| Yes | `NULL` | Pre-mutation entity snapshot |
| `after_json` | `NVARCHAR(MAX)`| Yes | `NULL` | Post-mutation entity snapshot |
| `ip_address` | `NVARCHAR(45)` | Yes | `NULL` | Originating IP address |
| `created_at` | `DATETIME2` | No | `SYSUTCDATETIME()`| Immutable insertion timestamp |

- **Security & Performance**:
  - App role granted `INSERT` only (no `UPDATE` or `DELETE` permissions).
  - `IX_AuditLogs_Target`: Non-Clustered on `(target_entity_type, target_entity_id, created_at DESC)`

---

## 4. Comprehensive Consolidated Transact-SQL DDL Script

```sql
-- =============================================================================
-- Shater Database — Complete Consolidated DDL (Phases 1–4)
-- Canonical Database Architecture Specification
-- =============================================================================

USE master;
GO

IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = N'ShaterDB')
BEGIN
    CREATE DATABASE ShaterDB COLLATE Latin1_General_100_CI_AS_SC_UTF8;
END
GO

USE ShaterDB;
GO

-- =============================================================================
-- PHASE 1: FOUNDATION (AUTH, USERS, SUBSCRIPTIONS)
-- =============================================================================

CREATE TABLE Users (
    user_id BIGINT IDENTITY(1,1) NOT NULL,
    email NVARCHAR(255) NOT NULL,
    password_hash NVARCHAR(500) NULL,
    email_verified BIT NOT NULL CONSTRAINT DF_Users_EmailVerified DEFAULT 0,
    oauth_provider NVARCHAR(50) NULL,
    oauth_id NVARCHAR(255) NULL,
    failed_login_attempts INT NOT NULL CONSTRAINT DF_Users_FailedAttempts DEFAULT 0,
    locked_until DATETIME2 NULL,
    role NVARCHAR(50) NOT NULL CONSTRAINT DF_Users_Role DEFAULT N'Parent',
    status NVARCHAR(50) NOT NULL CONSTRAINT DF_Users_Status DEFAULT N'Active',
    created_at DATETIME2 NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_Users PRIMARY KEY CLUSTERED (user_id),
    CONSTRAINT UQ_Users_Email UNIQUE (email)
);

CREATE TABLE ChildProfiles (
    child_id BIGINT IDENTITY(1,1) NOT NULL,
    parent_id BIGINT NOT NULL,
    nickname NVARCHAR(100) NOT NULL,
    avatar_id NVARCHAR(100) NULL,
    dob_year_month DATE NULL,
    stealth_level INT NULL,
    xp INT NOT NULL CONSTRAINT DF_ChildProfiles_XP DEFAULT 0,
    level INT NOT NULL CONSTRAINT DF_ChildProfiles_Level DEFAULT 1,
    coin_balance INT NOT NULL CONSTRAINT DF_ChildProfiles_Coins DEFAULT 0,
    streak_current INT NOT NULL CONSTRAINT DF_ChildProfiles_Streak DEFAULT 0,
    mascot_personality NVARCHAR(100) NULL,
    CONSTRAINT PK_ChildProfiles PRIMARY KEY CLUSTERED (child_id),
    CONSTRAINT FK_ChildProfiles_Users FOREIGN KEY (parent_id) REFERENCES Users(user_id) ON DELETE CASCADE
);

CREATE TABLE ParentalConsents (
    consent_id BIGINT IDENTITY(1,1) NOT NULL,
    parent_id BIGINT NOT NULL,
    child_id BIGINT NOT NULL,
    consent_version NVARCHAR(50) NOT NULL,
    consent_timestamp DATETIME2 NOT NULL CONSTRAINT DF_ParentalConsents_Timestamp DEFAULT SYSUTCDATETIME(),
    ip_address NVARCHAR(45) NULL,
    CONSTRAINT PK_ParentalConsents PRIMARY KEY CLUSTERED (consent_id),
    CONSTRAINT UQ_ParentalConsents_Child UNIQUE (child_id),
    CONSTRAINT FK_ParentalConsents_Users FOREIGN KEY (parent_id) REFERENCES Users(user_id),
    CONSTRAINT FK_ParentalConsents_Child FOREIGN KEY (child_id) REFERENCES ChildProfiles(child_id)
);

CREATE TABLE UserSessions (
    session_id BIGINT IDENTITY(1,1) NOT NULL,
    user_id BIGINT NOT NULL,
    refresh_token_hash NVARCHAR(500) NOT NULL,
    device_info NVARCHAR(500) NULL,
    ip_address NVARCHAR(45) NULL,
    expires_at DATETIME2 NOT NULL,
    revoked_at DATETIME2 NULL,
    created_at DATETIME2 NOT NULL CONSTRAINT DF_UserSessions_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_UserSessions PRIMARY KEY CLUSTERED (session_id),
    CONSTRAINT UQ_UserSessions_RefreshToken UNIQUE (refresh_token_hash),
    CONSTRAINT FK_UserSessions_Users FOREIGN KEY (user_id) REFERENCES Users(user_id) ON DELETE CASCADE
);

CREATE TABLE PasswordResetTokens (
    reset_token_id BIGINT IDENTITY(1,1) NOT NULL,
    user_id BIGINT NOT NULL,
    token_hash NVARCHAR(500) NOT NULL,
    expires_at DATETIME2 NOT NULL,
    used_at DATETIME2 NULL,
    ip_address NVARCHAR(45) NULL,
    created_at DATETIME2 NOT NULL CONSTRAINT DF_PasswordReset_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_PasswordResetTokens PRIMARY KEY CLUSTERED (reset_token_id),
    CONSTRAINT UQ_PasswordReset_Token UNIQUE (token_hash),
    CONSTRAINT FK_PasswordReset_Users FOREIGN KEY (user_id) REFERENCES Users(user_id) ON DELETE CASCADE
);

CREATE TABLE EmailVerificationTokens (
    verification_id BIGINT IDENTITY(1,1) NOT NULL,
    user_id BIGINT NOT NULL,
    token_hash NVARCHAR(500) NOT NULL,
    expires_at DATETIME2 NOT NULL,
    verified_at DATETIME2 NULL,
    created_at DATETIME2 NOT NULL CONSTRAINT DF_EmailVerification_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_EmailVerificationTokens PRIMARY KEY CLUSTERED (verification_id),
    CONSTRAINT UQ_EmailVerification_Token UNIQUE (token_hash),
    CONSTRAINT FK_EmailVerification_Users FOREIGN KEY (user_id) REFERENCES Users(user_id) ON DELETE CASCADE
);

CREATE TABLE Plans (
    plan_id BIGINT IDENTITY(1,1) NOT NULL,
    name NVARCHAR(100) NOT NULL,
    monthly_price DECIMAL(10,2) NOT NULL CONSTRAINT DF_Plans_MonthlyPrice DEFAULT 0.00,
    annual_price DECIMAL(10,2) NOT NULL CONSTRAINT DF_Plans_AnnualPrice DEFAULT 0.00,
    max_children INT NOT NULL CONSTRAINT DF_Plans_MaxChildren DEFAULT 1,
    feature_flags_json NVARCHAR(MAX) NULL,
    CONSTRAINT PK_Plans PRIMARY KEY CLUSTERED (plan_id),
    CONSTRAINT UQ_Plans_Name UNIQUE (name)
);

CREATE TABLE Subscriptions (
    subscription_id BIGINT IDENTITY(1,1) NOT NULL,
    user_id BIGINT NOT NULL,
    plan_id BIGINT NOT NULL,
    status NVARCHAR(50) NOT NULL,
    stripe_subscription_id NVARCHAR(255) NULL,
    start_date DATETIME2 NOT NULL,
    end_date DATETIME2 NULL,
    billing_cycle NVARCHAR(20) NOT NULL CONSTRAINT DF_Subscriptions_BillingCycle DEFAULT N'Monthly',
    CONSTRAINT PK_Subscriptions PRIMARY KEY CLUSTERED (subscription_id),
    CONSTRAINT UQ_Subscriptions_StripeId UNIQUE (stripe_subscription_id),
    CONSTRAINT FK_Subscriptions_Users FOREIGN KEY (user_id) REFERENCES Users(user_id),
    CONSTRAINT FK_Subscriptions_Plans FOREIGN KEY (plan_id) REFERENCES Plans(plan_id)
);

CREATE TABLE MFADevices (
    mfa_id BIGINT IDENTITY(1,1) NOT NULL,
    user_id BIGINT NOT NULL,
    method NVARCHAR(20) NOT NULL CONSTRAINT DF_MFADevices_Method DEFAULT N'TOTP',
    secret_hash NVARCHAR(500) NOT NULL,
    backup_codes_json NVARCHAR(MAX) NULL,
    is_enabled BIT NOT NULL CONSTRAINT DF_MFADevices_IsEnabled DEFAULT 0,
    verified_at DATETIME2 NULL,
    created_at DATETIME2 NOT NULL CONSTRAINT DF_MFADevices_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_MFADevices PRIMARY KEY CLUSTERED (mfa_id),
    CONSTRAINT FK_MFADevices_Users FOREIGN KEY (user_id) REFERENCES Users(user_id) ON DELETE CASCADE
);

CREATE TABLE AccountDeletionRequests (
    request_id BIGINT IDENTITY(1,1) NOT NULL,
    user_id BIGINT NOT NULL,
    requested_at DATETIME2 NOT NULL CONSTRAINT DF_AccountDeletion_RequestedAt DEFAULT SYSUTCDATETIME(),
    scheduled_purge_at DATETIME2 NOT NULL,
    status NVARCHAR(20) NOT NULL CONSTRAINT DF_AccountDeletion_Status DEFAULT N'Pending',
    cancelled_at DATETIME2 NULL,
    CONSTRAINT PK_AccountDeletionRequests PRIMARY KEY CLUSTERED (request_id),
    CONSTRAINT FK_AccountDeletion_Users FOREIGN KEY (user_id) REFERENCES Users(user_id) ON DELETE CASCADE
);

CREATE TABLE Waitlist (
    waitlist_id BIGINT IDENTITY(1,1) NOT NULL,
    parent_email NVARCHAR(255) NOT NULL,
    child_nickname NVARCHAR(100) NULL,
    child_dob DATE NULL,
    reason NVARCHAR(50) NOT NULL CONSTRAINT DF_Waitlist_Reason DEFAULT N'UnderAge',
    status NVARCHAR(20) NOT NULL CONSTRAINT DF_Waitlist_Status DEFAULT N'Pending',
    converted_user_id BIGINT NULL,
    created_at DATETIME2 NOT NULL CONSTRAINT DF_Waitlist_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_Waitlist PRIMARY KEY CLUSTERED (waitlist_id),
    CONSTRAINT FK_Waitlist_ConvertedUser FOREIGN KEY (converted_user_id) REFERENCES Users(user_id)
);

-- =============================================================================
-- PHASE 2: LEARNING CONTENT & PROGRESS
-- =============================================================================

CREATE TABLE Courses (
    course_id VARCHAR(50) NOT NULL,
    track VARCHAR(20) NOT NULL CONSTRAINT DF_Courses_Track DEFAULT 'Spark',
    title_ar NVARCHAR(200) NOT NULL,
    title_en VARCHAR(200) NOT NULL,
    description_ar NVARCHAR(MAX) NULL,
    description_en VARCHAR(MAX) NULL,
    status VARCHAR(20) NOT NULL CONSTRAINT DF_Courses_Status DEFAULT 'Draft',
    version INT NOT NULL CONSTRAINT DF_Courses_Version DEFAULT 1,
    total_sessions INT NOT NULL CONSTRAINT DF_Courses_TotalSessions DEFAULT 6,
    estimated_hours DECIMAL(4,1) NOT NULL CONSTRAINT DF_Courses_EstimatedHours DEFAULT 12.0,
    total_xp INT NOT NULL CONSTRAINT DF_Courses_TotalXP DEFAULT 1500,
    thumbnail_url VARCHAR(500) NULL,
    created_at DATETIME2 NOT NULL CONSTRAINT DF_Courses_CreatedAt DEFAULT SYSUTCDATETIME(),
    updated_at DATETIME2 NULL,
    CONSTRAINT PK_Courses PRIMARY KEY CLUSTERED (course_id)
);

CREATE TABLE Chapters (
    chapter_id VARCHAR(50) NOT NULL,
    course_id VARCHAR(50) NOT NULL,
    title_ar NVARCHAR(200) NOT NULL,
    title_en VARCHAR(200) NOT NULL,
    sequence_order INT NOT NULL,
    description_ar NVARCHAR(MAX) NULL,
    question_pool_min_size INT NOT NULL CONSTRAINT DF_Chapters_PoolMinSize DEFAULT 25,
    source_sessions_json NVARCHAR(MAX) NULL,
    created_at DATETIME2 NOT NULL CONSTRAINT DF_Chapters_CreatedAt DEFAULT SYSUTCDATETIME(),
    updated_at DATETIME2 NULL,
    CONSTRAINT PK_Chapters PRIMARY KEY CLUSTERED (chapter_id),
    CONSTRAINT FK_Chapters_Courses FOREIGN KEY (course_id) REFERENCES Courses(course_id) ON DELETE CASCADE
);

CREATE TABLE Lessons (
    lesson_id VARCHAR(50) NOT NULL,
    chapter_id VARCHAR(50) NOT NULL,
    title_ar NVARCHAR(200) NOT NULL,
    title_en VARCHAR(200) NOT NULL,
    type VARCHAR(50) NOT NULL,
    sequence_order INT NOT NULL,
    estimated_minutes INT NOT NULL CONSTRAINT DF_Lessons_EstMinutes DEFAULT 15,
    xp_reward INT NOT NULL CONSTRAINT DF_Lessons_XPReward DEFAULT 100,
    content_json NVARCHAR(MAX) NOT NULL,
    expected_solution_json NVARCHAR(MAX) NULL,
    created_at DATETIME2 NOT NULL CONSTRAINT DF_Lessons_CreatedAt DEFAULT SYSUTCDATETIME(),
    updated_at DATETIME2 NULL,
    CONSTRAINT PK_Lessons PRIMARY KEY CLUSTERED (lesson_id),
    CONSTRAINT FK_Lessons_Chapters FOREIGN KEY (chapter_id) REFERENCES Chapters(chapter_id) ON DELETE CASCADE
);

CREATE TABLE Enrollments (
    enrollment_id BIGINT IDENTITY(1,1) NOT NULL,
    child_id BIGINT NOT NULL,
    course_id VARCHAR(50) NOT NULL,
    status VARCHAR(20) NOT NULL CONSTRAINT DF_Enrollments_Status DEFAULT 'NotStarted',
    current_chapter_id VARCHAR(50) NULL,
    current_lesson_id VARCHAR(50) NULL,
    enrolled_at DATETIME2 NOT NULL CONSTRAINT DF_Enrollments_EnrolledAt DEFAULT SYSUTCDATETIME(),
    completed_at DATETIME2 NULL,
    CONSTRAINT PK_Enrollments PRIMARY KEY CLUSTERED (enrollment_id),
    CONSTRAINT UQ_Enrollments_Child_Course UNIQUE (child_id, course_id),
    CONSTRAINT FK_Enrollments_Child FOREIGN KEY (child_id) REFERENCES ChildProfiles(child_id) ON DELETE CASCADE,
    CONSTRAINT FK_Enrollments_Courses FOREIGN KEY (course_id) REFERENCES Courses(course_id),
    CONSTRAINT FK_Enrollments_CurrentChapter FOREIGN KEY (current_chapter_id) REFERENCES Chapters(chapter_id),
    CONSTRAINT FK_Enrollments_CurrentLesson FOREIGN KEY (current_lesson_id) REFERENCES Lessons(lesson_id)
);

CREATE TABLE LessonProgress (
    progress_id BIGINT IDENTITY(1,1) NOT NULL,
    child_id BIGINT NOT NULL,
    lesson_id VARCHAR(50) NOT NULL,
    status VARCHAR(20) NOT NULL CONSTRAINT DF_LessonProgress_Status DEFAULT 'NotStarted',
    lps_score DECIMAL(5,2) NOT NULL CONSTRAINT DF_LessonProgress_LPS DEFAULT 0.00,
    stars_earned INT NOT NULL CONSTRAINT DF_LessonProgress_Stars DEFAULT 0,
    attempts INT NOT NULL CONSTRAINT DF_LessonProgress_Attempts DEFAULT 0,
    hints_used INT NOT NULL CONSTRAINT DF_LessonProgress_Hints DEFAULT 0,
    time_spent_seconds INT NOT NULL CONSTRAINT DF_LessonProgress_TimeSpent DEFAULT 0,
    last_workspace_json NVARCHAR(MAX) NULL,
    completed_at DATETIME2 NULL,
    updated_at DATETIME2 NOT NULL CONSTRAINT DF_LessonProgress_UpdatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_LessonProgress PRIMARY KEY CLUSTERED (progress_id),
    CONSTRAINT UQ_LessonProgress_Child_Lesson UNIQUE (child_id, lesson_id),
    CONSTRAINT FK_LessonProgress_Child FOREIGN KEY (child_id) REFERENCES ChildProfiles(child_id) ON DELETE CASCADE,
    CONSTRAINT FK_LessonProgress_Lessons FOREIGN KEY (lesson_id) REFERENCES Lessons(lesson_id)
);

CREATE TABLE ChapterAssessments (
    assessment_id BIGINT IDENTITY(1,1) NOT NULL,
    chapter_id VARCHAR(50) NOT NULL,
    title_ar NVARCHAR(200) NOT NULL,
    title_en VARCHAR(200) NOT NULL,
    pass_threshold INT NOT NULL CONSTRAINT DF_ChapterAssessments_PassThreshold DEFAULT 70,
    question_count INT NOT NULL CONSTRAINT DF_ChapterAssessments_QuestionCount DEFAULT 10,
    xp_reward INT NOT NULL CONSTRAINT DF_ChapterAssessments_XPReward DEFAULT 150,
    pre_retry_hint_ar NVARCHAR(MAX) NULL,
    created_at DATETIME2 NOT NULL CONSTRAINT DF_ChapterAssessments_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_ChapterAssessments PRIMARY KEY CLUSTERED (assessment_id),
    CONSTRAINT UQ_ChapterAssessments_Chapter UNIQUE (chapter_id),
    CONSTRAINT FK_ChapterAssessments_Chapters FOREIGN KEY (chapter_id) REFERENCES Chapters(chapter_id) ON DELETE CASCADE
);

CREATE TABLE QuizQuestions (
    question_id VARCHAR(50) NOT NULL,
    chapter_id VARCHAR(50) NULL,
    type VARCHAR(50) NOT NULL,
    topic NVARCHAR(100) NOT NULL,
    prompt_ar NVARCHAR(MAX) NOT NULL,
    prompt_en VARCHAR(MAX) NULL,
    options_json NVARCHAR(MAX) NOT NULL,
    correct_answer VARCHAR(50) NOT NULL,
    explanation_ar NVARCHAR(MAX) NOT NULL,
    hint_ar NVARCHAR(MAX) NULL,
    difficulty VARCHAR(20) NOT NULL CONSTRAINT DF_QuizQuestions_Difficulty DEFAULT 'Easy',
    points INT NOT NULL CONSTRAINT DF_QuizQuestions_Points DEFAULT 10,
    ai_generated BIT NOT NULL CONSTRAINT DF_QuizQuestions_AIGenerated DEFAULT 0,
    reviewed_by VARCHAR(100) NULL,
    created_at DATETIME2 NOT NULL CONSTRAINT DF_QuizQuestions_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_QuizQuestions PRIMARY KEY CLUSTERED (question_id),
    CONSTRAINT FK_QuizQuestions_Chapters FOREIGN KEY (chapter_id) REFERENCES Chapters(chapter_id)
);

CREATE TABLE ChapterQuestionPool (
    pool_entry_id BIGINT IDENTITY(1,1) NOT NULL,
    chapter_id VARCHAR(50) NOT NULL,
    question_id VARCHAR(50) NOT NULL,
    pool_min_size_met BIT NOT NULL CONSTRAINT DF_QuestionPool_MinSizeMet DEFAULT 0,
    CONSTRAINT PK_ChapterQuestionPool PRIMARY KEY CLUSTERED (pool_entry_id),
    CONSTRAINT UQ_ChapterQuestionPool UNIQUE (chapter_id, question_id),
    CONSTRAINT FK_QuestionPool_Chapters FOREIGN KEY (chapter_id) REFERENCES Chapters(chapter_id),
    CONSTRAINT FK_QuestionPool_Questions FOREIGN KEY (question_id) REFERENCES QuizQuestions(question_id)
);

CREATE TABLE AssessmentAttempts (
    attempt_id BIGINT IDENTITY(1,1) NOT NULL,
    child_id BIGINT NOT NULL,
    assessment_id BIGINT NOT NULL,
    attempt_number INT NOT NULL,
    question_ids_used_json NVARCHAR(MAX) NOT NULL,
    answers_json NVARCHAR(MAX) NULL,
    score DECIMAL(5,2) NOT NULL,
    stars_earned INT NOT NULL CONSTRAINT DF_AssessmentAttempts_Stars DEFAULT 0,
    passed BIT NOT NULL CONSTRAINT DF_AssessmentAttempts_Passed DEFAULT 0,
    retry_hint_shown BIT NOT NULL CONSTRAINT DF_AssessmentAttempts_RetryHint DEFAULT 0,
    created_at DATETIME2 NOT NULL CONSTRAINT DF_AssessmentAttempts_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_AssessmentAttempts PRIMARY KEY CLUSTERED (attempt_id),
    CONSTRAINT FK_AssessmentAttempts_Child FOREIGN KEY (child_id) REFERENCES ChildProfiles(child_id) ON DELETE CASCADE,
    CONSTRAINT FK_AssessmentAttempts_Assessment FOREIGN KEY (assessment_id) REFERENCES ChapterAssessments(assessment_id)
);

CREATE TABLE StealthAssessmentResults (
    result_id BIGINT IDENTITY(1,1) NOT NULL,
    child_id BIGINT NOT NULL,
    time_to_solve_seconds INT NOT NULL,
    hints_used INT NOT NULL,
    attempts_count INT NOT NULL,
    stealth_score DECIMAL(5,2) NOT NULL,
    assigned_level VARCHAR(20) NOT NULL,
    assessed_at DATETIME2 NOT NULL CONSTRAINT DF_StealthAssessment_AssessedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_StealthAssessmentResults PRIMARY KEY CLUSTERED (result_id),
    CONSTRAINT UQ_StealthAssessment_Child UNIQUE (child_id),
    CONSTRAINT FK_StealthAssessment_Child FOREIGN KEY (child_id) REFERENCES ChildProfiles(child_id) ON DELETE CASCADE
);

CREATE TABLE OnboardingQuestionnaires (
    questionnaire_id BIGINT IDENTITY(1,1) NOT NULL,
    child_id BIGINT NOT NULL,
    q1_prior_experience VARCHAR(50) NOT NULL,
    q2_learning_style VARCHAR(50) NOT NULL,
    q3_goal VARCHAR(50) NOT NULL,
    submitted_at DATETIME2 NOT NULL CONSTRAINT DF_Onboarding_SubmittedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_OnboardingQuestionnaires PRIMARY KEY CLUSTERED (questionnaire_id),
    CONSTRAINT UQ_Onboarding_Child UNIQUE (child_id),
    CONSTRAINT FK_Onboarding_Child FOREIGN KEY (child_id) REFERENCES ChildProfiles(child_id) ON DELETE CASCADE
);

-- =============================================================================
-- PHASE 3: AI TUTOR & INTERACTIVE CODING
-- =============================================================================

CREATE TABLE ChatSessions (
    session_id BIGINT IDENTITY(1,1) NOT NULL,
    child_id BIGINT NOT NULL,
    lesson_id VARCHAR(50) NULL,
    started_at DATETIME2 NOT NULL CONSTRAINT DF_ChatSessions_StartedAt DEFAULT SYSUTCDATETIME(),
    ended_at DATETIME2 NULL,
    total_turns INT NOT NULL CONSTRAINT DF_ChatSessions_Turns DEFAULT 0,
    total_tokens_used INT NOT NULL CONSTRAINT DF_ChatSessions_Tokens DEFAULT 0,
    status NVARCHAR(20) NOT NULL CONSTRAINT DF_ChatSessions_Status DEFAULT N'Active',
    CONSTRAINT PK_ChatSessions PRIMARY KEY CLUSTERED (session_id),
    CONSTRAINT CK_ChatSessions_Turns CHECK (total_turns >= 0),
    CONSTRAINT CK_ChatSessions_Tokens CHECK (total_tokens_used >= 0),
    CONSTRAINT FK_ChatSessions_Child FOREIGN KEY (child_id) REFERENCES ChildProfiles(child_id) ON DELETE CASCADE,
    CONSTRAINT FK_ChatSessions_Lessons FOREIGN KEY (lesson_id) REFERENCES Lessons(lesson_id)
);

CREATE TABLE ChatMessages (
    message_id BIGINT IDENTITY(1,1) NOT NULL,
    session_id BIGINT NOT NULL,
    role NVARCHAR(20) NOT NULL,
    content NVARCHAR(MAX) NOT NULL,
    tokens_used INT NULL,
    safety_flagged BIT NOT NULL CONSTRAINT DF_ChatMessages_SafetyFlagged DEFAULT 0,
    safety_reason NVARCHAR(200) NULL,
    created_at DATETIME2 NOT NULL CONSTRAINT DF_ChatMessages_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_ChatMessages PRIMARY KEY CLUSTERED (message_id),
    CONSTRAINT CK_ChatMessages_Tokens CHECK (tokens_used IS NULL OR tokens_used >= 0),
    CONSTRAINT FK_ChatMessages_Session FOREIGN KEY (session_id) REFERENCES ChatSessions(session_id) ON DELETE CASCADE
);

CREATE TABLE BlockDiffRequests (
    diff_id BIGINT IDENTITY(1,1) NOT NULL,
    child_id BIGINT NOT NULL,
    lesson_id VARCHAR(50) NOT NULL,
    chat_session_id BIGINT NULL,
    child_workspace_json NVARCHAR(MAX) NOT NULL,
    diff_summary NVARCHAR(MAX) NULL,
    similarity_score DECIMAL(5,2) NULL,
    hint_tier_delivered INT NULL,
    created_at DATETIME2 NOT NULL CONSTRAINT DF_BlockDiff_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_BlockDiffRequests PRIMARY KEY CLUSTERED (diff_id),
    CONSTRAINT CK_BlockDiff_Similarity CHECK (similarity_score IS NULL OR (similarity_score >= 0.00 AND similarity_score <= 100.00)),
    CONSTRAINT CK_BlockDiff_HintTier CHECK (hint_tier_delivered IS NULL OR (hint_tier_delivered BETWEEN 1 AND 3)),
    CONSTRAINT FK_BlockDiff_Child FOREIGN KEY (child_id) REFERENCES ChildProfiles(child_id) ON DELETE CASCADE,
    CONSTRAINT FK_BlockDiff_Lessons FOREIGN KEY (lesson_id) REFERENCES Lessons(lesson_id),
    CONSTRAINT FK_BlockDiff_ChatSessions FOREIGN KEY (chat_session_id) REFERENCES ChatSessions(session_id)
);

-- =============================================================================
-- PHASE 4: GAMIFICATION, ENGAGEMENT & OPERATIONS
-- =============================================================================

CREATE TABLE Badges (
    badge_id BIGINT IDENTITY(1,1) NOT NULL,
    name NVARCHAR(100) NOT NULL,
    category NVARCHAR(100) NULL,
    description NVARCHAR(MAX) NULL,
    icon_url NVARCHAR(1000) NULL,
    badge_type NVARCHAR(50) NOT NULL CONSTRAINT DF_Badges_Type DEFAULT N'Manual',
    unlock_rule_json NVARCHAR(MAX) NULL,
    xp_bonus INT NOT NULL CONSTRAINT DF_Badges_XPBonus DEFAULT 0,
    coin_bonus INT NOT NULL CONSTRAINT DF_Badges_CoinBonus DEFAULT 0,
    CONSTRAINT PK_Badges PRIMARY KEY CLUSTERED (badge_id),
    CONSTRAINT UQ_Badges_Name UNIQUE (name)
);

CREATE TABLE BadgeEarned (
    earned_id BIGINT IDENTITY(1,1) NOT NULL,
    child_id BIGINT NOT NULL,
    badge_id BIGINT NOT NULL,
    earned_at DATETIME2 NOT NULL CONSTRAINT DF_BadgeEarned_EarnedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_BadgeEarned PRIMARY KEY CLUSTERED (earned_id),
    CONSTRAINT UQ_BadgeEarned_Child_Badge UNIQUE (child_id, badge_id),
    CONSTRAINT FK_BadgeEarned_Child FOREIGN KEY (child_id) REFERENCES ChildProfiles(child_id) ON DELETE CASCADE,
    CONSTRAINT FK_BadgeEarned_Badges FOREIGN KEY (badge_id) REFERENCES Badges(badge_id)
);

CREATE TABLE XPTransactions (
    transaction_id BIGINT IDENTITY(1,1) NOT NULL,
    child_id BIGINT NOT NULL,
    event_type NVARCHAR(50) NOT NULL,
    xp_delta INT NOT NULL CONSTRAINT DF_XPTransactions_XPDelta DEFAULT 0,
    coin_delta INT NOT NULL CONSTRAINT DF_XPTransactions_CoinDelta DEFAULT 0,
    source_entity_type NVARCHAR(50) NULL,
    source_entity_id NVARCHAR(50) NULL,
    created_at DATETIME2 NOT NULL CONSTRAINT DF_XPTransactions_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_XPTransactions PRIMARY KEY CLUSTERED (transaction_id),
    CONSTRAINT FK_XPTransactions_Child FOREIGN KEY (child_id) REFERENCES ChildProfiles(child_id) ON DELETE CASCADE
);

CREATE TABLE DailyChallenges (
    challenge_id BIGINT IDENTITY(1,1) NOT NULL,
    title NVARCHAR(200) NOT NULL,
    description NVARCHAR(MAX) NULL,
    starter_workspace_json NVARCHAR(MAX) NULL,
    expected_solution_json NVARCHAR(MAX) NULL,
    difficulty NVARCHAR(50) NOT NULL CONSTRAINT DF_DailyChallenges_Difficulty DEFAULT N'Easy',
    xp_reward INT NOT NULL CONSTRAINT DF_DailyChallenges_XP DEFAULT 0,
    coin_reward INT NOT NULL CONSTRAINT DF_DailyChallenges_Coins DEFAULT 0,
    active_date DATE NOT NULL,
    curated_by BIGINT NOT NULL,
    second_reviewer_id BIGINT NOT NULL,
    CONSTRAINT PK_DailyChallenges PRIMARY KEY CLUSTERED (challenge_id),
    CONSTRAINT UQ_DailyChallenges_ActiveDate UNIQUE (active_date),
    CONSTRAINT CK_DailyChallenges_DistinctReviewers CHECK (second_reviewer_id <> curated_by),
    CONSTRAINT FK_DailyChallenges_Curator FOREIGN KEY (curated_by) REFERENCES Users(user_id),
    CONSTRAINT FK_DailyChallenges_Reviewer FOREIGN KEY (second_reviewer_id) REFERENCES Users(user_id)
);

CREATE TABLE ChallengeSubmissions (
    submission_id BIGINT IDENTITY(1,1) NOT NULL,
    child_id BIGINT NOT NULL,
    challenge_id BIGINT NOT NULL,
    passed BIT NOT NULL,
    submitted_at DATETIME2 NOT NULL CONSTRAINT DF_ChallengeSubmissions_SubmittedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_ChallengeSubmissions PRIMARY KEY CLUSTERED (submission_id),
    CONSTRAINT UQ_ChallengeSubmissions_Child_Day UNIQUE (child_id, challenge_id),
    CONSTRAINT FK_ChallengeSubmissions_Child FOREIGN KEY (child_id) REFERENCES ChildProfiles(child_id) ON DELETE CASCADE,
    CONSTRAINT FK_ChallengeSubmissions_Challenge FOREIGN KEY (challenge_id) REFERENCES DailyChallenges(challenge_id)
);

CREATE TABLE Certificates (
    certificate_id BIGINT IDENTITY(1,1) NOT NULL,
    child_id BIGINT NOT NULL,
    course_id VARCHAR(50) NOT NULL,
    certificate_code NVARCHAR(100) NOT NULL,
    pdf_blob_path NVARCHAR(1000) NOT NULL,
    generated_at DATETIME2 NOT NULL CONSTRAINT DF_Certificates_GeneratedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_Certificates PRIMARY KEY CLUSTERED (certificate_id),
    CONSTRAINT UQ_Certificates_Child_Course UNIQUE (child_id, course_id),
    CONSTRAINT UQ_Certificates_Code UNIQUE (certificate_code),
    CONSTRAINT FK_Certificates_Child FOREIGN KEY (child_id) REFERENCES ChildProfiles(child_id) ON DELETE CASCADE,
    CONSTRAINT FK_Certificates_Courses FOREIGN KEY (course_id) REFERENCES Courses(course_id)
);

CREATE TABLE ScreenTimeConfig (
    config_id BIGINT IDENTITY(1,1) NOT NULL,
    child_id BIGINT NOT NULL,
    daily_limit_minutes INT NOT NULL CONSTRAINT DF_ScreenTimeConfig_Limit DEFAULT 60,
    quiet_hours_start TIME NULL,
    quiet_hours_end TIME NULL,
    CONSTRAINT PK_ScreenTimeConfig PRIMARY KEY CLUSTERED (config_id),
    CONSTRAINT UQ_ScreenTimeConfig_Child UNIQUE (child_id),
    CONSTRAINT CK_ScreenTimeConfig_Limit CHECK (daily_limit_minutes > 0),
    CONSTRAINT FK_ScreenTimeConfig_Child FOREIGN KEY (child_id) REFERENCES ChildProfiles(child_id) ON DELETE CASCADE
);

CREATE TABLE ScreenTimeEvents (
    event_id BIGINT IDENTITY(1,1) NOT NULL,
    child_id BIGINT NOT NULL,
    event_type NVARCHAR(50) NOT NULL,
    metadata_json NVARCHAR(MAX) NULL,
    triggered_by BIGINT NULL,
    event_timestamp DATETIME2 NOT NULL CONSTRAINT DF_ScreenTimeEvents_Timestamp DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_ScreenTimeEvents PRIMARY KEY CLUSTERED (event_id),
    CONSTRAINT FK_ScreenTimeEvents_Child FOREIGN KEY (child_id) REFERENCES ChildProfiles(child_id) ON DELETE CASCADE,
    CONSTRAINT FK_ScreenTimeEvents_Users FOREIGN KEY (triggered_by) REFERENCES Users(user_id)
);

CREATE TABLE Payments (
    payment_id BIGINT IDENTITY(1,1) NOT NULL,
    user_id BIGINT NOT NULL,
    subscription_id BIGINT NULL,
    stripe_payment_intent_id NVARCHAR(255) NOT NULL,
    amount DECIMAL(10,2) NOT NULL,
    currency NVARCHAR(3) NOT NULL CONSTRAINT DF_Payments_Currency DEFAULT N'USD',
    status NVARCHAR(50) NOT NULL,
    paid_at DATETIME2 NULL,
    created_at DATETIME2 NOT NULL CONSTRAINT DF_Payments_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_Payments PRIMARY KEY CLUSTERED (payment_id),
    CONSTRAINT UQ_Payments_StripeIntent UNIQUE (stripe_payment_intent_id),
    CONSTRAINT CK_Payments_Amount CHECK (amount >= 0.00),
    CONSTRAINT FK_Payments_Users FOREIGN KEY (user_id) REFERENCES Users(user_id),
    CONSTRAINT FK_Payments_Subscriptions FOREIGN KEY (subscription_id) REFERENCES Subscriptions(subscription_id)
);

CREATE TABLE Notifications (
    notification_id BIGINT IDENTITY(1,1) NOT NULL,
    user_id BIGINT NULL,
    child_id BIGINT NULL,
    channel NVARCHAR(20) NOT NULL CONSTRAINT DF_Notifications_Channel DEFAULT N'Push',
    category NVARCHAR(50) NOT NULL CONSTRAINT DF_Notifications_Category DEFAULT N'Progress',
    title NVARCHAR(200) NOT NULL,
    body NVARCHAR(MAX) NOT NULL,
    payload_json NVARCHAR(MAX) NULL,
    status NVARCHAR(20) NOT NULL CONSTRAINT DF_Notifications_Status DEFAULT N'Pending',
    sent_at DATETIME2 NULL,
    read_at DATETIME2 NULL,
    created_at DATETIME2 NOT NULL CONSTRAINT DF_Notifications_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_Notifications PRIMARY KEY CLUSTERED (notification_id),
    CONSTRAINT CK_Notifications_Recipient CHECK ((user_id IS NOT NULL AND child_id IS NULL) OR (user_id IS NULL AND child_id IS NOT NULL)),
    CONSTRAINT FK_Notifications_Users FOREIGN KEY (user_id) REFERENCES Users(user_id) ON DELETE CASCADE,
    CONSTRAINT FK_Notifications_Child FOREIGN KEY (child_id) REFERENCES ChildProfiles(child_id)
);

CREATE TABLE NotificationPreferences (
    preference_id BIGINT IDENTITY(1,1) NOT NULL,
    user_id BIGINT NOT NULL,
    channel NVARCHAR(20) NOT NULL,
    category NVARCHAR(50) NOT NULL,
    is_enabled BIT NOT NULL CONSTRAINT DF_NotificationPrefs_Enabled DEFAULT 1,
    CONSTRAINT PK_NotificationPreferences PRIMARY KEY CLUSTERED (preference_id),
    CONSTRAINT UQ_NotificationPreferences_User_Channel_Cat UNIQUE (user_id, channel, category),
    CONSTRAINT FK_NotificationPrefs_Users FOREIGN KEY (user_id) REFERENCES Users(user_id) ON DELETE CASCADE
);

CREATE TABLE AuditLogs (
    log_id BIGINT IDENTITY(1,1) NOT NULL,
    actor_user_id BIGINT NOT NULL,
    action NVARCHAR(100) NOT NULL,
    target_entity_type NVARCHAR(50) NOT NULL,
    target_entity_id NVARCHAR(50) NOT NULL,
    before_json NVARCHAR(MAX) NULL,
    after_json NVARCHAR(MAX) NULL,
    ip_address NVARCHAR(45) NULL,
    created_at DATETIME2 NOT NULL CONSTRAINT DF_AuditLogs_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_AuditLogs PRIMARY KEY CLUSTERED (log_id),
    CONSTRAINT FK_AuditLogs_Users FOREIGN KEY (actor_user_id) REFERENCES Users(user_id)
);

-- =============================================================================
-- PERFORMANCE INDEXES (NON-CLUSTERED & FILTERED)
-- =============================================================================

CREATE NONCLUSTERED INDEX IX_Users_OAuth ON Users (oauth_provider, oauth_id) WHERE oauth_provider IS NOT NULL;
CREATE NONCLUSTERED INDEX IX_ChildProfiles_Parent ON ChildProfiles (parent_id);
CREATE NONCLUSTERED INDEX IX_UserSessions_User_Expiry ON UserSessions (user_id, expires_at);
CREATE NONCLUSTERED INDEX IX_Chapters_Course_Seq ON Chapters (course_id, sequence_order);
CREATE NONCLUSTERED INDEX IX_Lessons_Chapter_Seq ON Lessons (chapter_id, sequence_order);
CREATE NONCLUSTERED INDEX IX_Enrollments_Child_Status ON Enrollments (child_id, status);
CREATE NONCLUSTERED INDEX IX_LessonProgress_Child_Status ON LessonProgress (child_id, status);
CREATE NONCLUSTERED INDEX IX_AssessmentAttempts_Child_Assessment ON AssessmentAttempts (child_id, assessment_id, attempt_number DESC);
CREATE NONCLUSTERED INDEX IX_QuizQuestions_Chapter_Topic ON QuizQuestions (chapter_id, topic);
CREATE NONCLUSTERED INDEX IX_ChatSessions_Child_Started ON ChatSessions (child_id, started_at DESC);
CREATE NONCLUSTERED INDEX IX_ChatMessages_Session_Created ON ChatMessages (session_id, created_at);
CREATE NONCLUSTERED INDEX IX_ChatMessages_Flagged ON ChatMessages (session_id, created_at) WHERE safety_flagged = 1;
CREATE NONCLUSTERED INDEX IX_BlockDiff_Child_Lesson_Created ON BlockDiffRequests (child_id, lesson_id, created_at DESC);
CREATE NONCLUSTERED INDEX IX_XPTransactions_Child_Created ON XPTransactions (child_id, created_at DESC);
CREATE UNIQUE NONCLUSTERED INDEX UQ_XPTransactions_Deduplication ON XPTransactions (child_id, event_type, source_entity_type, source_entity_id) WHERE source_entity_id IS NOT NULL;
CREATE NONCLUSTERED INDEX IX_ScreenTimeEvents_Child_Time ON ScreenTimeEvents (child_id, event_timestamp DESC);
CREATE NONCLUSTERED INDEX IX_Notifications_User_Status ON Notifications (user_id, status, created_at DESC) WHERE user_id IS NOT NULL;
CREATE NONCLUSTERED INDEX IX_Notifications_Child_Status ON Notifications (child_id, status, created_at DESC) WHERE child_id IS NOT NULL;
CREATE NONCLUSTERED INDEX IX_AuditLogs_Target_Time ON AuditLogs (target_entity_type, target_entity_id, created_at DESC);
GO
```
