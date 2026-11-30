[Back to the README](../README.md)

# Configuration reference

All settings are optional and go into the `MethodBoundaryAspect` element of `FodyWeavers.xml`:

```xml
<Weavers>
  <MethodBoundaryAspect SuppressRefStructWarnings="true">
    <DisableExecutionArgsOptimization Aspect="MyCompany.Logging.LogAttribute" />
    <DisableExecutionArgsOptimization Aspect="MyCompany.Plugins.PluginAttribute" />
    <DisableAspectInstanceReuse Aspect="MyCompany.Logging.CachingAttribute" />
  </MethodBoundaryAspect>
</Weavers>
```

| Setting | Effect |
|---|---|
| `SuppressRefStructWarnings="true"` | no build warnings for woven methods using [ref structs](ref-structs.md) |
| `<DisableExecutionArgsOptimization Aspect="..." />` | always provide all `MethodExecutionArgs` properties for this aspect, see [Providing only what is used](performance.md#providing-only-what-is-used) |
| `DisableExecutionArgsOptimization="true"` | the same for all aspects |
| `<DisableAspectInstanceReuse Aspect="..." />` | create this aspect for every call instead of sharing one instance, see [Aspect instances](performance.md#aspect-instances) |
| `DisableAspectInstanceReuse="true"` | the same for all aspects |

`Aspect` is the full type name of the aspect and matches the exact type only:

- a nested type is written as `Namespace.Outer+Inner`
- a generic aspect is written with the number of its type parameters: ``Ns.Validate`1``
- a build warning is written if the aspect is not applied to any woven method

Errors in the configuration fail the build with a message: a value other than `true`, `false`, `1` or `0` for a boolean setting, and an element without the `Aspect` attribute. An unknown setting (a typo) writes a [build warning](build-warnings.md#the-configuration).
