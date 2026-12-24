[Back to the README](../README.md)

# Upgrading to version 3

The configuration in `FodyWeavers.xml` is unchanged. Most projects only have to rebuild; this page lists where the behavior of existing code can change. All changes of each release with the reason are in the [CHANGELOG](../CHANGELOG.md).

## Changed in version 3.0

- **Only the `MethodExecutionArgs` properties that the aspects of a method use are provided** (see [Performance](performance.md)). Which properties are used is determined when the project using the aspect is woven. If the assembly of the aspect is replaced by a newer version (e.g. a plugin, a separately deployed library, or a binding redirect) and the project using the aspect is not rebuilt, the new aspect version gets `null` for the properties the old version didn't use (`Arguments`, `Method`, `Instance`, `ReturnValue`), and a `ReturnValue` or (since 3.7.0) a `FlowBehavior` it sets is ignored. Rebuild all projects using the aspect after changing it, or [disable the optimization](configuration.md) for this aspect.
- **A skipped method body returns the default value.** If an aspect skips the method body (`FlowBehavior.Return` in `OnEntry`, or `FlowBehavior.Continue`/`FlowBehavior.Return` in `OnException`) and no aspect sets `args.ReturnValue`, the method returns the default value of its return type. Version 2 threw a `NullReferenceException` for value types.
- **`MulticastAttributes.AnyVisibility` weaves methods of all visibilities** ([#132](https://github.com/vescon/MethodBoundaryAspect.Fody/issues/132)). In version 2 it had the same value as `MulticastAttributes.Public`, so aspects with `AttributeTargetMemberAttributes = MulticastAttributes.AnyVisibility` only hit public methods. Now private, protected and internal methods are woven as well, like for aspects without `AttributeTargetMemberAttributes`.
  - Use `MulticastAttributes.Public` to keep the previous behavior.
  - An explicit `MulticastAttributes.Default` also weaves all visibilities now (version 2: no methods at all).
  - The default value of the `AttributeTargetMemberAttributes` property (as read in aspect code at runtime) is `MulticastAttributes.AnyVisibility`, i.e. 126; in version 2 it was 64, the value of `Public`.
- **An exception thrown in `OnException` of an async method faults the returned task** ([#5](https://github.com/vescon/MethodBoundaryAspect.Fody/issues/5)). In version 2 it escaped the compiler-generated state machine: it was thrown synchronously to the caller if the method had not awaited anything yet (and the task never completed), otherwise it was unhandled on the thread pool and terminated the process.
- **Aspect classes are never woven** ([#70](https://github.com/vescon/MethodBoundaryAspect.Fody/issues/70)). No aspect is woven into a class derived from `OnMethodBoundaryAspect` or its nested classes, also if it is applied directly to one of their methods. Version 2 only skipped weaving an aspect into its own class: an assembly or class aspect was still woven into the other aspects of the assembly, which caused a `StackOverflowException` when two aspects were woven into each other, or when the `OnEntry` of the aspect was inherited from a base aspect in the same assembly.
- **Class and assembly aspects no longer hit the state machines of async and iterator methods** ([#66](https://github.com/vescon/MethodBoundaryAspect.Fody/issues/66)). In version 2 the aspect was additionally called with `args.Method.Name == "MoveNext"` each time an async method started or resumed after an `await`, and each time an iterator was advanced. The async or iterator method itself is still woven.

## Changed in later releases of version 3

The section 3.7.0 of the [CHANGELOG](../CHANGELOG.md) has a table with a risk rating.

- **Aspects without state are created once** and shared by all calls (3.5.0). Opt out with `DisableAspectInstanceReuse` (see [Aspect instances](performance.md#aspect-instances)).
- **Each aspect has its own `MethodExecutionTag`.** An aspect which did not set it sees `null`, not the tag of the aspect before it.
- **An aspect on the `get` or `set` accessor** (`int X { [Log] get; }`) is woven. It was silently ignored in version 2 and 3.0 to 3.6.
- **`[DisableWeaving]` on a property or event** is honored (3.5.0); finalizers and methods with `__arglist` are not woven.
- **`FlowBehavior` is reset before `OnException`.** `Continue` set in `OnEntry` no longer makes the method swallow a later exception.
- **`args.Arguments` in `OnExit` and `OnException`** hold the values of `ref` and `out` arguments after the call.
- **`OnException` of an async method gets its own `MethodExecutionArgs`** with the same values (3.8.0), see [Async methods](async-methods.md#the-args-of-onexception).
- **An aspect on a property of an extension block (C# 14)** is woven (3.8.0). It was silently ignored.
- **Skipped or swallowed methods** return a completed task (`Task`, `Task<T>`) and the default value instead of `null`; a `ref` returning method throws a `NotSupportedException` then.
- **New build warnings and errors.** The warnings can fail a build that treats warnings as errors, see [Warnings as errors](build-warnings.md#warnings-as-errors). All of them are listed in [Build warnings and errors](build-warnings.md):
  - unknown settings in `FodyWeavers.xml`
  - an aspect applied where it is ignored: a constructor, finalizer, field, event, parameter, return value or the module, an abstract, interface or `extern` method, a local function or lambda, a type without any method body
  - a method compiled with runtime-async
  - an invalid or very slow filter regular expression (error)

## Obsolete in version 3

- **`[ProvideAspectRole]` and `[AspectRoleDependency]`** will be removed in version 4, use [`[AspectOrderIndex]`](applying-aspects.md#several-aspects-on-one-method) instead. A build warning is written for each aspect using them. Until then:
  - If one aspect of a method uses a role, an `[AspectOrderIndex]` on any aspect of that method fails the build: the two ways of ordering exclude each other (the message doesn't name the aspect).
  - `AspectDependencyAction.None` still orders.
  - Known problems which are not fixed: a role is ignored if its aspect has no `[AspectRoleDependency]` itself, and a chain of dependencies (A after B, B after C) is rejected with an `InvalidAspectConfigurationException`.
- **`OnMethodBoundaryAspect.CompileTimeValidate`** will be removed in version 4. The weaver never calls it, it does not run the code of aspects.

## Planned for version 4

- the aspect roles and `CompileTimeValidate` are removed
- aspects applied directly to an event are woven (not woven in any version so far)
- the filter properties are no longer `virtual`, and the usage of some attributes is restricted
- the minimum .NET Framework is raised from 4.6.2 to 4.7.2
- methods compiled with runtime-async (.NET 11) are woven

The list with a risk rating is in the [CHANGELOG](../CHANGELOG.md#planned-for-version-4).
