The declarations of the CKomposable configuration: what is configurable at the three levels (AppContext aspects, party
features, client features) and in the singletons of an App, their options, their configuration models and the
configuration attributes.

Main types: `IConfigurableTypeAttribute` and `TypeActivation` (the configurable types), `IConfigurableOption<TOwner>` and
`IConfigurableOptionAttribute` (their options), `[ConfigurationModel]` and `IConfigurationModel` (the models, designated
by the constructor of their owner), `[Compile]`, `[Init]` and `[Run]` (the levels), the `[Configuration...]` attributes
(`[ConfigurationSection]` for a singleton), and the declarations of each level: `[AppContextAspect]`, `[PartyFeature]`,
`[PartyClientFeature]` with their option attributes and owner kinds. At run time, `ICKomposableMap` (the entry point of
the generated code of an App) exposes its `CompiledConfiguration`.

See the [README](https://github.com/signature-opensource/CK-Abstractions/blob/stable/CK.AppBuilder.Abstractions/README.md).
