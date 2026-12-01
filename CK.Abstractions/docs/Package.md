The contracts of the Real Objects, Poco, Auto Services and configuration features of the CKomposable framework, with
the engine attributes.

Main types: `IRealObject` (true singletons modeling the outside world), `IPoco` (data transfer objects any package can
enrich), `IAutoService` with its scoped, singleton and ambient variants (automatic DI configuration), the
assembly-level attributes (`[IsModel]`, `[SkippedAssembly]`, `[AddType]`...), the `EngineAttribute` base class, the
mapping contracts of abstractions (`ISingleMappingAttribute`, `IMultipleMappingAttribute`, `INotMappedAttribute`) and
the configuration: `IConfigurableTypeAttribute`, `[ConfigurableRealObject]` (a real object configured by its
AppContext), `[ConfigurableSingleton]` (a singleton configured by its App), `IConfigurablePackageAttribute` and
`IConfigurableOption<TOwner>`, `IConfigurationModel` (a configuration model), `[Compile]`, `[Init]` and `[Run]`, the
`[Configuration...]` attributes and `CompiledConfiguration`.

See the [README](https://github.com/signature-opensource/CK-Abstractions/blob/stable/CK.Abstractions/README.md).
