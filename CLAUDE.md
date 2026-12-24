# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## What this is

A [Fody](https://github.com/Fody/Fody) weaver. Users derive aspects from `OnMethodBoundaryAspect` (overriding `OnEntry`/`OnExit`/`OnException`) and apply them to methods, classes or the assembly; at build time the weaver rewrites the IL of the target methods to call the aspects. The NuGet package `MethodBoundaryAspect.Fody` contains both the runtime attributes and the weaver.

## Where to read what

Read the README first: it is the user-facing description of what the weaver does, and the behavior described there is what the tests check.

| File | Content |
|---|---|
| `README.md` | introduction, quickstart, writing and applying aspects, changing the method behavior, limitations, troubleshooting |
| `docs/applying-aspects.md` | filters (names and visibilities the filters see), `[Conditional]` aspects, order and inheritance of several aspects, `[AspectOrderIndex]` |
| `docs/method-behavior.md` | the executor method, exceptions of the aspect, methods of structs, `ref` returns, changed arguments, `FlowBehavior` edge cases |
| `docs/async-methods.md` | timing of the calls, the tag in `OnException`, `FlowBehavior`, task-like types, runtime-async (.NET 11) |
| `docs/ref-structs.md` | `Span<T>` and pointers (`null` in `args`) |
| `docs/performance.md` | the optimizations (`ExecutionArgsUsageAnalyzer`, shared aspect instances, method infos), benchmark tables |
| `docs/configuration.md` | the settings of `FodyWeavers.xml` (schema: `src/MethodBoundaryAspect.Fody/MethodBoundaryAspect.Fody.xcf`) |
| `docs/build-warnings.md` | every warning and error of the weaver, when a warning fails the build (depends on the Fody version, update the table with Fody) |
| `docs/upgrading-to-version-3.md` | breaking changes of version 3, obsolete APIs, what is planned for version 4 |
| `CHANGELOG.md` | changes per release; the top section "x.y.z (not released yet)" collects the next release; "Planned for version 4" lists the announced breaking changes |
| `CONTRIBUTING.md`, `SECURITY.md` | how to build and test and what a change needs; reporting vulnerabilities |
| `src/MethodBoundaryAspect/PackageReadme.md` | the short README shown on nuget.org (keep it in line with the README) |
| `.github/workflows/main.yaml` | the CI: build, tests, coverage, pack, package smoke test, samples, publish on a `v*` tag |
| [Wiki](https://github.com/vescon/MethodBoundaryAspect.Fody/wiki) | step by step introduction, recipes to copy, FAQ. An own git repository (`https://github.com/vescon/MethodBoundaryAspect.Fody.wiki.git`), not versioned with the code: no reference there, link to `docs/`. The README links to its pages `Getting-started`, `Recipes` (`#caching`, `#using-a-logger-or-other-services`) and `FAQ` |
| `Samples/` | complete sample projects for .NET and .NET Framework, built and run by the CI |

## Commands

The CI (`.github/workflows/main.yaml`, Windows) does exactly this:

```bash
dotnet build --configuration Release src/MethodBoundaryAspect.Fody.sln -m:1 -nodeReuse:false
dotnet test src/MethodBoundaryAspect.Fody.UnitTests.NetFramework --configuration Release --no-build
dotnet test src/MethodBoundaryAspect.Fody.UnitTests.NetCore --configuration Release --no-build
dotnet test src/MethodBoundaryAspect.Fody.RuntimeTests --configuration Release --no-build
```

- **.NET 11:** RuntimeTests targets `net11.0`, so building the solution needs a .NET 11 SDK.
- The CI also runs the RuntimeTests as Debug build on net10.0: the compiler generates classes instead of structs for async state machines there (`dotnet build -c Debug` the weaver, then RuntimeTests `-f net10.0`).
- Single test: `dotnet test <project> -c Release --no-build --filter "FullyQualifiedName~ClassName.MethodName"`; RuntimeTests on one runtime: add `-f net8.0`.
- Coverage of the weaver (lines and branches, Cobertura XML in `TestResults/`): `dotnet test src/MethodBoundaryAspect.Fody.UnitTests.NetCore -c Release --no-build --settings src/MethodBoundaryAspect.Fody.UnitTests.NetCore/coverage.runsettings`. The settings limit the instrumentation to the weaver; with the test assemblies instrumented the weaver reads changed IL and tests fail. Only this suite is measured: the NetFramework suite has no collector, and in RuntimeTests the weaver runs during the build, not in the test process.
- Build with `-m:1 -nodeReuse:false`: a parallel build can fail with a locked `TestAssembly.NetFramework.dll` (it is built by two projects), and a reused MSBuild node may still hold a weaver DLL from another checkout ("Assembly with same name is already loaded").
- RuntimeTests uses the weaver DLL from `src/MethodBoundaryAspect.Fody/bin/<Configuration>` (no project reference), so building only RuntimeTests does not rebuild the weaver, and an incremental build does not re-weave. After changing the weaver, build `src/MethodBoundaryAspect.Fody` (or the solution) first, then RuntimeTests with `--no-incremental`.
- **Path length:** the NetFramework tests fail (PEVerify: "file name too long") and can hang when run from a deep path such as `.claude/worktrees/<name>`. Run them from a short path, e.g. `subst Q: <repo>` and `dotnet test` from `Q:\`, then `subst Q: /d`.
- Package smoke test (needs the package from `dotnet pack --configuration Release --no-build src/MethodBoundaryAspect -o Artifacts/Packages`): `powershell src/MethodBoundaryAspect.Fody.PackageSmokeTest/run.ps1` builds a project with the *packed* weaver (as a user does, `<MethodBoundaryAspect />`) for net8.0 and net48 and runs it. It is not part of the solution; CI runs it after the pack step.
- Benchmark (weaves with the local weaver, build it first; run it from the project folder, BenchmarkDotNet needs exactly one project file there): `cd src/MethodBoundaryAspect.Fody.Benchmark; dotnet run -c Release -f net10.0 -- --filter '*' --job short`. Without `--job short` the run takes 6-10 minutes. The results go to `BenchmarkDotNet.Artifacts/` (ignored by git).
- **Prerequisite:** the NetFramework tests and a few NetCore tests need the installed targeting pack of .NET Framework 4.6.2 (`FolderAssemblyResolver` reads it from `Program Files (x86)`); without it nearly all of them fail with `Failed to resolve mscorlib`.
- `Directory.Build.props`: C# 8, `TreatWarningsAsErrors`, strong-name signing.
- Versioning is GitVersion 7.0 (default config, run by the GitTools actions in the workflow): `+semver: major|minor` in a commit message bumps the version. Pushing a `v*` tag publishes to nuget.org. **Tag with three numbers (`v3.3.0`)**: GitVersion does not read `v3.3` as a version. The workflow step "Check the version" fails a tag build whose version does not match the tag.

## Projects

- `src/MethodBoundaryAspect` – runtime library and NuGet package (`OnMethodBoundaryAspect`, `MethodExecutionArgs`, `FlowBehavior`, ordering/filter attributes). Packs the weaver via FodyPackaging.
- `src/MethodBoundaryAspect.Fody` – the weaver. **netstandard2.0 only**, because Fody only loads that binary. Uses Mono.Cecil.
- `UnitTests.NetFramework` (net462, largest suite) – weaves `UnitTests.TestAssembly.NetFramework` (and a VB and an unverifiable test assembly) into a shadow copy `_<guid12>_..._Weaved_.dll`, runs PEVerify, loads it into a separate AppDomain and invokes methods via `AssemblyLoader`. Base classes: `MethodBoundaryAspectTestBase` (Shared), `MethodBoundaryAspectNetFrameworkTestBase`.
- `UnitTests.NetCore` (net8) – weaves `UnitTests.TestAssembly.NetCore`/`NetStandard` and a net462 copy, inspects the woven IL with Cecil or captures warnings; tests that weave the same assembly share an xUnit collection and run one after another.
- `RuntimeTests` (net462, net48, net481, net8.0, net9.0, net10.0, net11.0) – real Fody build with the local weaver (`<WeaverFiles ... WeaverClassNames="ModuleWeaver" />`), then plain xUnit tests of the woven code on each runtime. Its `FodyWeavers.xml` element is therefore `<ModuleWeaver>`; NuGet users write `<MethodBoundaryAspect>`. Aspects of another assembly come from `RuntimeTests.Aspects` (netstandard2.0, not woven). Prefer this project for behavior tests of woven code. It compiles with `LangVersion` 14 (generic attributes, extension blocks; `NewerLanguageFeaturesTests` for what the compilers of C# 12 to 14 emit); xUnit discovery on .NET Framework fails for some of them, so those tests are `#if NETCOREAPP`.
- Other projects: `UnitTests.Shared` (test base classes), `UnitTests.TestAssembly.*` (the assemblies woven by the unit tests, incl. a Visual Basic one and an external one for aspects of another assembly), `UnitTests.TestProgram.NetFramework`/`TestProgramAspects.Shared` (a small program with aspects, Fody disabled, referenced by the NetFramework tests), `Benchmark` (BenchmarkDotNet, see Commands), `PackageSmokeTest` (not in the solution, see Commands).

## Weaver architecture

`ModuleWeaver.Execute` (reads `FodyWeavers.xml` config, e.g. `SuppressRefStructWarnings`, `DisableExecutionArgsOptimization`) walks all types/nested types, collects aspects from the assembly, the class and its enclosing classes, and the method (property aspects from the property, accessor aspects from the accessor) and filters them (`[DisableWeaving]`, visibility via `AttributeTargetMemberAttributes`, Namespace/TypeName/MethodName regex filters, self-weaving). `AspectOrderer` sorts them (`[AspectOrderIndex]`, `[ProvideAspectRole]`/`[AspectRoleDependency]`).

`MethodWeaverFactory` drops aspects that override none of the three methods and picks:
- `MethodWeaver` (sync): moves the original body into a new private `$_executor_<Name>` method (`AggressiveInlining`) and rewrites the original method as: create arguments array → `MethodExecutionArgs` → aspect instances (a new instance **per call**, ctor args/properties/fields replayed from the attribute; a stateless aspect is shared instead, see below) → `OnEntry` per aspect with `FlowBehavior` checks → call executor → `OnExit` in reverse order → return; a try/catch with `OnException` is only emitted if an aspect overrides it. With multiple aspects each aspect's `MethodExecutionTag` is saved/restored around its calls.
- `AsyncMethodWeaver`: no executor method; setup is inserted into the kickoff method after the state machine is created, aspect instances and `MethodExecutionArgs` are stored in fields added to the state machine, and `OnException` is woven into the catch block of `MoveNext`, with its own copy of the `MethodExecutionArgs`, because it can run at the same time as `OnExit` (C# and Visual Basic patterns, the async method builders of the compiler incl. `async void`/`ValueTask`; a method with an own builder is woven with `OnEntry`/`OnExit` only, with an `OnException` aspect it is left alone and a warning is written).

IL generation layers: `InstructionBlockChainCreator` (high-level blocks: "call OnEntry", "set ReturnValue") → `InstructionBlockCreator` (instruction lists, boxing/casting) → `InstructionBlock`/`InstructionBlockChain` (appended/inserted via `ILProcessor`). Values are abstracted as `ILoadable`/`IPersistable` (`VariablePersistable`, `FieldPersistable`, `ArgumentLoadable`, `ArrayElementLoadable`, `ThisLoadable`). Generic types/methods need `FixTypeReference`/`FixMethodReference`.

`AspectInstanceReuseAnalyzer` decides, by analyzing the IL of the aspect hierarchy, if an aspect can be shared by all calls (no mutable state, trivial constructors and setters, `this` is not leaked). It is conservative on purpose: when in doubt the aspect is created per call. `AspectInstanceCompileTimeWeaver` generates the static class `OnMethodBoundaryAspectCompile.Aspects` with a lazily filled field and a getter per shared attribute; the weavers call the getter instead of `newobj`. Opt-out in `FodyWeavers.xml` (`DisableAspectInstanceReuse`, globally or per aspect). Keep the analyzer conservative: a wrongly shared aspect silently breaks user code.

`MethodInfoCompileTimeWeaver` generates the static class `OnMethodBoundaryAspectCompile.MethodInfos` with a field and a getter per woven method (`GetMethodInfo_<n>_<Name>`), which loads the `MethodBase` on its first call (`ldtoken` + `GetMethodFromHandle`, with the declaring type for methods of generic types) and caches it; there is no `.cctor`, so one method that can't be loaded doesn't break the others. Core-library references must be resolved from the *target* module (`MethodInfoCompileTimeWeaver`, `CoreLibraryReflectionImporter`), not via `typeof(...)` of the weaver's runtime, or .NET Framework targets break when building with `dotnet build`.

`ExecutionArgsUsageAnalyzer` analyzes the IL of the aspect methods and only provides the `MethodExecutionArgs` properties (`Arguments`, `ReturnValue` read/write, `Method`, `Instance`) that any aspect of the method uses; the code for `MethodExecutionTag` and `FlowBehavior` is only woven if an aspect uses them (`FlowBehavior` is checked per aspect). It is conservative: if `arg` escapes (passed to another method, stored, captured), all properties are provided; calls to non-virtual methods of the aspect hierarchy are followed; reference assemblies are never optimized. It can be disabled per aspect in `FodyWeavers.xml` (`<DisableExecutionArgsOptimization Aspect="Ns.Aspect" />`) or globally.

Special cases already handled (keep them working): ref structs (`Span<T>`) are passed as `null` and never boxed, with a build warning; `[AllowChangingInputArguments]` passes the (possibly changed) array elements to the executor and copies ref/out values back; byref returns; types with modifiers (`void modreq(IsExternalInit)` of init accessors/records, `int& modreq(InAttribute)` of `in` parameters and `ref readonly` returns of virtual methods; use `WithoutModifiers()` before checking `IsByReference` or void); generic classes/methods incl. foreign-assembly generics; Visual Basic async methods; unresolvable attribute base types; extension blocks of C# 14 (`ExtensionBlocks`: the nested grouping type `<G>$...` is not woven, the aspects of an extension property are read from it for the static accessor methods of the class).

## Conventions

- Changes to woven behavior should get a RuntimeTests test (runs on all seven runtimes); weaving-level details (emitted IL, warnings, config) go into UnitTests.NetCore.
- Behavior changes for users belong in the user documentation: the README (introduction, writing and applying aspects, troubleshooting; keep it short; tables with at most three narrow columns and no long code lines, it is read on phones as well) or the page of the topic in `docs/` (`applying-aspects`, `method-behavior`, `async-methods`, `ref-structs`, `performance`, `configuration`, `build-warnings`, `upgrading-to-version-3` with the breaking changes per major version), and in the section of the next version in CHANGELOG.md (a section "x.y.z (not released yet)" at the top; add it if the last section is a released version). The benchmark tables are in docs/performance.md. `ConfigurationWarningTests` checks the configuration examples of the README and of docs/configuration.md.
