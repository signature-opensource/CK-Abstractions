# CK.AppBuilder.Abstractions

The levels of the CKomposable configuration (the AppContext aspects, the party features, the client features) and the
entry point of the generated code of an App. The configuration itself (the configurable types, their options, the
singletons, the configuration models and attributes, the compiled configuration) is declared in CK.Abstractions, see
[its configuration](../CK.Abstractions/Configuration/README.md). Like CK.Abstractions, this package holds almost no
logic: the App builder (CK.AppBuilder), the engines and the tools (the configurator) give these declarations their
meaning. The run time reads the generated code of an App through [`ICKomposableMap`](ICKomposableMap.cs) (see
[The generated map](#the-generated-map)).

## The three levels

A configuration applies at three levels. Each level has its configurable types (a package decorated by the attribute of
its level), their options (packages configured in the section of their owner) and an owner kind (what the options of the
level attach to):

| Level | Configurable type | Option attribute | Owner kind | Built by |
|---|---|---|---|---|
| AppContext aspects | [`[AppContextAspect]`](AppAspects/AppContextAspectAttribute.cs) | [`[AppContextAspectOption]`](AppAspects/AppContextAspectOptionAttribute.cs) | [`IAppContextAspect`](AppAspects/IAppContextAspect.cs) | the Builder, once for all the Apps of its AppContext |
| Party features | [`[PartyFeature]`](Party/PartyFeatureAttribute.cs) | [`[PartyFeatureOption]`](Party/PartyFeatureOptionAttribute.cs) | [`IApplicationIdentityFeatureDriver`](Party/IApplicationIdentityFeatureDriver.cs) | the AppIdentity engine, per party |
| Client features | [`[PartyClientFeature]`](PartyClient/PartyClientFeatureAttribute.cs) | [`[PartyClientFeatureOption]`](PartyClient/PartyClientFeatureOptionAttribute.cs) | [`IPartyClientFeature`](PartyClient/IPartyClientFeature.cs) | the AppIdentity engine, per client of a party |

The owner kind of the AppContext aspects is a marker: what an aspect does (its `Apply`) is engine side, in
`IAppContextAspectApply` (CK.Engine.Configuration), because it works on the App builder model. The party features and
the client features are both party components ([`IPartyComponent`](Party/IPartyComponent.cs)): their options are
[`IPartyComponentOption<TOwner>`](Party/IPartyComponentOption.cs). A client also states facts about itself with
[`[PartyClientFact]`](PartyClient/PartyClientFactAttribute.cs) (a key and an optional value).

## The generated map

[`ICKomposableMap`](ICKomposableMap.cs) is the entry point of the generated code of an App: the engine implements it, and
the host loads it before anything else (before its configuration and its DI container). It exposes the
`CompiledConfiguration` of the App (see [the compiled configuration](../CK.Abstractions/Configuration/README.md#the-compiled-configuration)).
