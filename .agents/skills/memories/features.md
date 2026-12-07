---
id: features
title: Feature Instructions
content: Feature Instructions about this Mod
---

# Agent Instructions for Capture Them (Continued)

## Mod Overview and Purpose
Capture Them (Continued) is an updated version of busted_bunny's RimWorld mod designed to simplify the process of capturing downed enemy pawns. This mod integrates a new work type, "Capture", which alleviates the manual task of selecting pawns for capture and automates the process using a work queue system. It aims to enhance gameplay by streamlining the capture mechanic, allowing players to focus on other aspects of colony management.

## Key Features and Systems
- **New Work Type:** Introduces a "Capture" work type (`CaptureThemCapture`, `naturalPriority: 1183`, `alwaysStartActive: true`) that falls between "Bed Rest" and "Basic" in the work priority menu.
- **Automation Tool:** Allows players to mark downed foreign humanlike pawns (excluding colonists, existing colony prisoners, Anomaly shamblers, and pawns already in bed) for capture using a new designation tool in the Orders menu.
- **Tool Accessibility:** The designation tool is also registered in `ReverseDesignatorDatabase`, making it directly accessible when selecting any eligible downed pawns not belonging to the player's faction.
- **Threat-Aware Capture Work:** Colonists assigned to Capture work skip targets when an active, visible hostile attacker is within a 40-cell horizontal radius (respecting fog-of-war visibility).
- **Automated Capture After Raid:** Automatically designates eligible downed hostile pawns for capture once an enemy raid concludes (via fleeing, all raiders incapacitated—downed, dead, or despawned—or raid Lord cleanup), configurable in Mod Settings (enabled by default). Displays a summary message via `ICaptureNotificationService` when one or more pawns are designated.
- **Biotech Mechanoid Support:** When RimWorld Biotech is active, Mod Options expose independent toggles (disabled by default) to allow hauling-capable mechanoids (`WorkTypeDefOf.Hauling`) and/or medical-capable mechanoids (`WorkTypeDefOf.Doctor`) to perform Capture work. Evaluated per `ThingDef` with duplicate-entry guards so modded mechanoids possessing both hauling and medical capabilities never receive duplicate `CaptureThemCapture` work entries or conflicting state changes, preserves externally configured Capture work, and synchronizes existing colony mechanoids at startup, on settings changes, and on save load.
- **Bed Search Negative Cache & Throttling:** When prisoner beds are full or unavailable on a map, subsequent non-forced WorkGiver scans are throttled with a tick-based negative cache (default 250 ticks) featuring overflow-safe 64-bit expiration tracking and automatic eviction on save-load tick rollbacks, while maintaining self-healing expiration and instant cache invalidation when prisoners transition to non-prisoner status. Forced capture jobs bypass cache throttling and consistently permit reservation-ignoring bed fallback, and job creation returns `null` rather than creating invalid jobs if no destination bed is available.
- **Compatibilities and Patches:**
  - Special patch compatibility with Misc. Robots++ integration.
  - Declared incompatible with *Go fXXing Capture them! Plus* (Workshop ID: `3340497788`, packageId: `Pa.Capturethem.patch`) in `About/About.xml` and `About/Manifest.xml`.
  - Translations available in English, Japanese, Simplified Chinese, French, and German.

## Coding Patterns and Conventions
- Adopts standard C# coding practices, using clear class and method naming conventions for easier readability and maintenance.
- All method names follow PascalCase, while variable names follow camelCase conventions.
- Proper use of access modifiers to encapsulate implementation details and expose necessary functionalities.
- Adheres strictly to **SOLID principles**:
  - **Single Responsibility Principle (SRP):** Split large responsibilities (designation management, target eligibility, threat assessment, bed allocation, notification—including faction anger warnings, missing bed alerts, and post-raid auto-capture summaries—job creation, settings access, auto-capture orchestration, and Biotech mechanoid capture integration) into dedicated service interfaces (`ICaptureDesignationService`, `ICaptureEligibilityService`, `IThreatAssessmentService`, `IPrisonerBedAssignmentService`, `ICaptureNotificationService`, `ICaptureJobFactory`, `ICaptureSettingsService`, `IAutoCaptureService`, `IMechanoidCaptureService`). `CaptureThemSettings` directly implements `ICaptureSettingsStore` using default constants from `CaptureSettingsManager` as the single source of truth.
  - **Open/Closed Principle (OCP):** Eligibility rules, notification rules, and threat assessments can be extended or modified via policy and service implementations without modifying core UI or AI classes. `CaptureEligibilityService` delegates all work-eligibility decisions to `ICaptureEligibilityPolicy` using lazy reservation evaluation so adapters do not duplicate policy rules.
  - **Liskov Substitution Principle (LSP):** `Designator_CapturePawn` and `WorkGiver_CapturePrisoners` faithfully respect the contracts of base RimWorld classes (`Designator` and `WorkGiver_RescueDowned`).
  - **Interface Segregation Principle (ISP):** Clients depend only on the specific interfaces they require rather than monolithic managers; `MechanoidCaptureCoordinator<TDef, TWorkType, TPawn>` depends on segregated `IMechanoidDefCatalog<TDef, TWorkType>` and `IMechanoidPawnWorkAdapter<TDef, TWorkType, TPawn>` abstractions.
  - **Dependency Inversion Principle (DIP):** UI tools, WorkGivers, and Harmony patches depend on abstractions (`Interfaces/`), resolved through `CaptureThemServices`, where dependent default services dynamically resolve sibling services so individual service overrides propagate immediately. `CaptureThemServices` also exposes the shared `HarmonyEventCoordinator`.
- **Responsibility Separation for CI & Testability:**
  - `Source/CaptureThem.Core` contains pure domain models (`CaptureAcceptance`, `CellCoordinate`, `CaptureGuestStatus`, and immutable snapshots), core interfaces (`ICaptureEligibilityPolicy`, `ICaptureNotificationPolicy`, `ICaptureSettingsService`, `ICaptureSettingsStore`, `IPrisonerBedCache`, `IRaidDetectionPolicy`, `IThreatAssessmentPolicy`, `IMechanoidDefCatalog`, `IMechanoidPawnWorkAdapter`), policies (`CaptureEligibilityPolicy`, `ThreatAssessmentPolicy`, `CaptureNotificationPolicy`), the thread-safe tick-based `PrisonerBedCache`, `CaptureSettingsManager`, and workflow coordinators (`AutoCaptureCoordinator`, `MechanoidCaptureCoordinator`, `CaptureWorkGiverCoordinator`, `CaptureDesignatorCoordinator`, `CaptureHarmonyEventCoordinator`) with zero RimWorld, Unity, or Harmony dependencies.
  - `Source/Capture Them` (`CaptureThem.csproj`, targeting `net10.0`) acts as the thin RimWorld integration/adapter layer referencing `CaptureThem.Core`, `Krafs.Rimworld.Ref`, and `Lib.Harmony`, outputting both `CaptureThem.dll` and `CaptureThem.Core.dll` to `1.7/Assemblies`.
  - `Source/CaptureThem.Tests` references only `CaptureThem.Core` (no local RimWorld/Workshop DLL paths or `TestInitializer`), enabling deterministic `dotnet build` and `dotnet test` execution on GitHub Actions (`ubuntu-latest`) as well as locally.
- **Unit Testing:** Comprehensive MSTest suite in `Source/CaptureThem.Tests` covering all pure policies, caches, settings management, and workflow coordinators, runnable in CI (`.github/workflows/test.yml`), Visual Studio Test Explorer, and `dotnet test`.

## XML Integration
- **Defs/Designations.xml & Defs/WorkGivers.xml**: Define the `CaptureThemCapture` designation, `WorkTypeDef`, and `WorkGiverDef` (`CaptureThem.WorkGiver_CapturePrisoners`).
- **Patches/DesignationCategories.xml**: Registers `CaptureThem.Designator_CapturePawn` under the `Orders` designation category.
- **Patches/Misc. Robots++/RPP_Races.xml**: Adds `CaptureThemCapture` work type definitions to Misc. Robots++ Omni V and ER I–V robots.
- **Patches/ReturnToBedPatch.xml**: Reassigns vanilla `TakePrisonerToBed` WorkGiver to the `CaptureThemCapture` work type with `emergency` set to `false`.

## Harmony Patching
- Harmony is used to apply non-invasive method patches for integrating new behaviors into RimWorld without altering its original code base.
- Patches include:
  - **LordToil_PanicFlee_Init.cs**: Postfix patch triggers automated capture of downed hostile pawns when raid enemies begin fleeing.
  - **Lord_Destroy.cs**: Postfix patch triggers automated capture of remaining downed hostile pawns when a raid Lord is destroyed.
  - **Lord_Notify_PawnDowned.cs**: Postfix patch checks if all raiders in a hostile raid Lord are incapacitated (downed, dead, or despawned) and triggers automated capture.
  - **Pawn_GuestTracker_SetGuestStatus.cs**: Postfix patch removes the capture designation when a pawn becomes a `Prisoner`, and invalidates the prisoner bed negative cache when a pawn transitions to any non-prisoner status (`Guest` or `Slave`).
  - **Pawn_HealthTracker_MakeUndowned.cs**: Prefix patch removes the capture designation when a downed pawn recovers and is no longer downed.
  - **Pawn_WorkSettings_ExposeData.cs**: Postfix patch synchronizes Biotech colony mechanoid work settings on `LoadSaveMode.PostLoadInit` after loading a saved game.
  - **ReverseDesignatorDatabase_InitDesignators.cs**: Postfix patch adds the capture designator tool to the game's UI.

## Suggestions for Agents
- **Pattern Recognition**: Automatically extend method stubs for existing class patterns, particularly in Designator and HarmonyPatch classes.
- **Consistent Code Formatting**: Suggest consistent formatting styles for XML files to maintain readability.
- **Efficient Patch Writing**: Assist in writing efficient Harmony patches by suggesting common patterns for prefix and postfix usage.
- **Mod Compatibility Handling**: Recommend practices for better handling of mod compatibility and conflict avoidance.
- **Localization Support**: Provide boilerplate for additional language support by referencing existing translation methods.
- **Error Logging Enhancements**: Propose enhanced error-logging features for better debugging and user support.

By adhering to these guidelines and leveraging the capabilities of Agents, contributors can effectively maintain and enhance the Capture Them (Continued) mod to provide a seamless experience for RimWorld players.

This instruction file provides detailed guidance to developers and contributors working on the Capture Them (Continued) mod, ensuring consistent development and effective use of tooling.

## Project Solution Guidelines
- Relevant mod XML files are included as Solution Items under the solution folder named `XML` in `Source/Capture Them.slnx`; use these as the primary files for reference and modification.
- `Source/Capture Them.slnx` contains three projects: `CaptureThem.Core`, `CaptureThem` (`Source/Capture Them/CaptureThem.csproj`), and `CaptureThem.Tests`.
- This feature instruction document lives at `.agents/skills/memories/features.md`.
- When making functional or architectural changes in this mod, keep `.agents/skills/memories/features.md` in sync with the implementation rather than creating separate documentation files.


## Hard rules (must follow)
- Do NOT run commands that modify the repo (no git commit, git apply, dotnet format) unless explicitly asked.
- Prefer minimal reads: read only the smallest code region needed (around the suspicious lines).
- When mentioning SonarQube issues, automatically use the SonarQube MCP service to fetch and address issues instead of making inferred fixes without querying SonarQube first.
- When mentioning the rimworld log, automatically use the Rimworld MCP service to fetch the log.
