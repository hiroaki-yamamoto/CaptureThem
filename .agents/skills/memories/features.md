---
id: features
title: Feature Instructions
content: Feature Instructions about this Mod
---

# Agent Instructions for Capture Them (Continued)

## Mod Overview and Purpose
Capture Them (Continued) is an updated version of busted_bunny's RimWorld mod designed to simplify the process of capturing downed enemy pawns. This mod integrates a new work type, "Capture", which alleviates the manual task of selecting pawns for capture and automates the process using a work queue system. It aims to enhance gameplay by streamlining the capture mechanic, allowing players to focus on other aspects of colony management.

## Key Features and Systems
- **New Work Type:** Introduces a "Capture" work type that falls between "Bed Rest" and "Basic" in the work priority menu.
- **Automation Tool:** Allows players to mark downed enemy pawns for capture using a new designation tool in the order menu.
- **Tool Accessibility:** The designation tool is easily accessible when selecting any downed pawns not belonging to the player's faction.
- **Automated Capture After Raid:** Automatically designates eligible downed hostile pawns for capture once an enemy raid concludes (via fleeing, all raiders downed, or raid Lord cleanup), configurable in Mod Settings.
- **Biotech Mechanoid Support:** When RimWorld Biotech is active, Mod Options expose independent toggles to allow hauling-capable mechanoids (`WorkTypeDefOf.Hauling`) and/or medical-capable mechanoids (`WorkTypeDefOf.Doctor`) to perform Capture work. Evaluated per `ThingDef` with duplicate-entry guards so modded mechanoids possessing both hauling and medical capabilities never receive duplicate `CaptureThemCapture` work entries or conflicting state changes, and existing colony mechanoids are synchronized at startup, on settings changes, and on save load.
- **Bed Search Negative Cache & Throttling:** When prisoner beds are full or unavailable on a map, subsequent searches are throttled with a tick-based negative cache (default 250 ticks) to eliminate wasted AI search cycles while maintaining self-healing capability and instant cache invalidation upon prisoner departures.
- **Compatibilities and Patches:**
  - Special patch compatibility with Misc. Robots++ integration.
  - Declared incompatible with *Go fXXing Capture them! Plus* (Workshop ID: `3340497788`, packageId: `Pa.Capturethem.patch`) in `About/About.xml` and `About/Manifest.xml`.
  - Translations available in English, Japanese, Simplified Chinese, French, and German.

## Coding Patterns and Conventions
- Adopts standard C# coding practices, using clear class and method naming conventions for easier readability and maintenance.
- All method names follow PascalCase, while variable names follow camelCase conventions.
- Proper use of access modifiers to encapsulate implementation details and expose necessary functionalities.
- Adheres strictly to **SOLID principles**:
  - **Single Responsibility Principle (SRP):** Split large responsibilities (designation management, target eligibility, threat assessment, bed allocation, notification, job creation, settings access, auto-capture orchestration, and Biotech mechanoid capture integration) into dedicated service interfaces (`ICaptureDesignationService`, `ICaptureEligibilityService`, `IThreatAssessmentService`, `IPrisonerBedAssignmentService`, `ICaptureNotificationService`, `ICaptureJobFactory`, `ICaptureSettingsService`, `IAutoCaptureService`, `IMechanoidCaptureService`).
  - **Open/Closed Principle (OCP):** Eligibility rules and threat assessments can be extended or modified via service implementations without modifying core UI or AI classes.
  - **Liskov Substitution Principle (LSP):** `Designator_CapturePawn` and `WorkGiver_CapturePrisoners` faithfully respect the contracts of base RimWorld classes (`Designator` and `WorkGiver_RescueDowned`).
  - **Interface Segregation Principle (ISP):** Clients depend only on the specific interfaces they require rather than a monolithic manager.
  - **Dependency Inversion Principle (DIP):** UI tools, WorkGivers, and Harmony patches depend on abstractions (`Interfaces/`), resolved through `CaptureThemServices` service locator which enables dependency injection and unit testing.
- **Responsibility Separation for CI & Testability:**
  - `Source/CaptureThem.Core` contains pure domain models (`CaptureAcceptance`, `CellCoordinate`, `CaptureGuestStatus`, and immutable snapshots), core interfaces, policies (`CaptureEligibilityPolicy`, `ThreatAssessmentPolicy`, `CaptureNotificationPolicy`), the tick-based `PrisonerBedCache`, `CaptureSettingsManager`, and workflow coordinators (`AutoCaptureCoordinator`, `MechanoidCaptureCoordinator`, `CaptureWorkGiverCoordinator`, `CaptureDesignatorCoordinator`, `CaptureHarmonyEventCoordinator`) with zero RimWorld, Unity, or Harmony dependencies.
  - `Source/Capture Them` (`CaptureThem.csproj`) acts as the thin RimWorld integration/adapter layer referencing `CaptureThem.Core`, `Krafs.Rimworld.Ref`, and `Lib.Harmony`, outputting both `CaptureThem.dll` and `CaptureThem.Core.dll` to `1.7/Assemblies`.
  - `Source/CaptureThem.Tests` references only `CaptureThem.Core` (no local RimWorld/Workshop DLL paths or `TestInitializer`), enabling deterministic `dotnet build` and `dotnet test` execution on GitHub Actions (`ubuntu-latest`) as well as locally.
- **Unit Testing:** Comprehensive MSTest suite in `Source/CaptureThem.Tests` covering all pure policies, caches, settings management, and workflow coordinators, runnable in CI (`.github/workflows/test.yml`), Visual Studio Test Explorer, and `dotnet test`.

## XML Integration
- **DesignationCategories.xml**: Defines the categories under which new designations appear.
- **Misc. Robots++ Integration (RPP_Races.xml)**: Provides work type definitions to integrate the capture function with Misc. Robots++.
- **ReturnToBedPatch.xml**: Adjustments to ensure pawns return captured individuals to beds effectively.

## Harmony Patching
- Harmony is used to apply non-invasive method patches for integrating new behaviors into RimWorld without altering its original code base.
- Patches include:
  - **LordToil_PanicFlee_Init.cs**: Postfix patch triggers automated capture of downed hostile pawns when raid enemies begin fleeing.
  - **Lord_Destroy.cs**: Postfix patch triggers automated capture of remaining downed hostile pawns when a raid Lord is destroyed.
  - **Lord_Notify_PawnDowned.cs**: Postfix patch checks if all raiders in a hostile raid Lord are downed and triggers automated capture.
  - **Pawn_GuestTracker_SetGuestStatus.cs**: Postfix patch ensures captured pawns are properly assigned guest status, and invalidates prisoner bed negative cache when pawns transition away from prisoner status.
  - **Pawn_HealthTracker_MakeUndowned.cs**: Prefix patch handles events when pawns regain consciousness.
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
- Relevant mod XML files are included as Solution Items under the solution folder named XML, these can be read and modified from within the solution.
- Use these in-solution XML files as the primary files for reference and modification.
- The `.agents/memories/features.md` file is included in the solution under the `.github` solution folder, so it should be read/modified from within the solution instead of using paths outside the solution. Update this file once only, as it and the parent-path solution reference point to the same file in this workspace.
- When making functional changes in this mod, ensure the documented features stay in sync with implementation; use the in-solution `.github` copy as the primary file.
- In the solution is also a project called Assembly-CSharp, containing a read-only version of the decompiled game source, for reference and debugging purposes.
- For any new documentation, update this features.md file rather than creating separate documentation files.


## Hard rules (must follow)
- Do NOT run commands that modify the repo (no git commit, git apply, dotnet format) unless explicitly asked.
- Prefer minimal reads: read only the smallest code region needed (around the suspicious lines).
- When mentioning SonarQube issues, automatically use the SonarQube MCP service to fetch and address issues instead of making inferred fixes without querying SonarQube first.
- When mentioning the rimworld log, automatically use the Rimworld MCP service to fetch the log.
