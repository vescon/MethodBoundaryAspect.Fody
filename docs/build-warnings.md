[Back to the README](../README.md)

# Build warnings and errors

The weaver writes a build warning instead of failing if it leaves something as it is or ignores a setting.

## A method is not woven

`Method '...' is not woven: ...` is written for a method the weaver can't weave, the message names the reason. The method stays as it is, all other methods are woven. [`[DisableWeaving]`](../README.md#excluding-methods-disableweaving) on the method removes the warning.

| Reason | What to do |
|---|---|
| an async method of a task-like type with its own builder (e.g. `UniTask`) has an aspect with `OnException` | use aspects with `OnEntry` and `OnExit` only, see [Task-like types](async-methods.md#task-like-types-with-their-own-async-method-builder) |
| the method is compiled with runtime-async (.NET 11, `<Features>runtime-async=on</Features>`) | see the [workarounds](async-methods.md#runtime-async-methods-net-11) |
| the method has a variable argument list (`__arglist`) | not supported, the method would lose these arguments |
| the compiler did not create the state machine of an async method in the expected way | please [report it](https://github.com/vescon/MethodBoundaryAspect.Fody/issues) with the message |

## An aspect or a value is ignored

| Warning | Cause | What to do |
|---|---|---|
| `Method '...' uses ref struct values ...` | the method has `Span<T>` or other [ref structs](ref-structs.md) in its signature, they are `null` for the aspect | `SuppressRefStructWarnings="true"` or `[DisableWeaving]` |
| `Aspect '...' is applied to the constructor/finalizer/field/event/parameter ..., where it is ignored` | an aspect is applied where the weaver never reads it (the compiler accepts it, the aspect attribute has no `[AttributeUsage]`) | apply the aspect to the method, property, class or assembly |
| `Aspect '...' is applied to the interface/abstract class/delegate/enum '...', where it is ignored` | the type (and its nested types) has no method with a body, and aspects are [not inherited](applying-aspects.md#several-aspects-on-one-method) by the classes which implement or derive from it | apply the aspect to the implementing or derived classes |
| `Aspect '...' is applied to the interface/abstract/extern method (or property) ..., where it is ignored` | the method has no body to weave, and aspects are [not inherited](applying-aspects.md#several-aspects-on-one-method) by the methods which override or implement it | apply the aspect to the overrides and implementations |
| `Aspect '...' is applied to the local function or lambda ..., where it is ignored` | local functions and lambdas are not woven | move the code to a method and apply the aspect there |
| `Aspect '...' sets NamespaceFilter ...` | a filter is set in the constructor of the aspect or by overriding the property, the weaver ignores it | set it [where the aspect is applied](applying-aspects.md#filtering-by-name-and-visibility) |
| `Aspect '...' uses [ProvideAspectRole] or [AspectRoleDependency] ...` | the obsolete roles are used | use [`[AspectOrderIndex]`](applying-aspects.md#several-aspects-on-one-method) |

## The configuration

| Warning | Cause | What to do |
|---|---|---|
| `Aspect '...' configured in DisableExecutionArgsOptimization/DisableAspectInstanceReuse ... was not found` | the aspect named in `FodyWeavers.xml` is not applied to any woven method | use the full type name, or remove the entry |
| `Unknown setting '...' in FodyWeavers.xml is ignored` | a typo in the `MethodBoundaryAspect` element (e.g. `SupressRefStructWarnings`) | see the [Configuration reference](configuration.md) |

## Warnings as errors

The warnings of the weaver have no warning code, so they cannot be switched off with `NoWarn`. Whether they fail the build depends on how warnings are treated as errors and on the Fody version (tested with Fody 6.7.0, which the package brings along, and 6.9.3):

| Setting | Fody 6.7.0 | Fody 6.9.3 |
|---|---|---|
| `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>` in the project | stays a warning | error |
| `<MSBuildTreatWarningsAsErrors>true</MSBuildTreatWarningsAsErrors>` in the project | error | error |
| `dotnet build -warnaserror` | error | error |

## Errors

An invalid setup fails the build with a message that names the aspect, the method or the setting:

- an invalid regular expression in a filter (`Aspect '...' has an invalid regular expression in ...`), or one that takes longer than 30 seconds to match (`Aspect '...' needs too long to match ...`)
- two different aspects of a method with the same order index, or an index for only some of them: `Method '...' could not be woven: ...`
- `A different copy of assembly 'MethodBoundaryAspect.Fody' is already loaded`: a running build process uses another version of the weaver, see [Troubleshooting](../README.md#the-build-fails-after-changing-the-version-of-the-package)
- an invalid value in `FodyWeavers.xml`, see the [Configuration reference](configuration.md)
